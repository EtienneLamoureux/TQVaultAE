using System.Collections.Concurrent;
using TQVaultAE.Application.Affinity;
using TQVaultAE.Application.Contracts.Providers;
using TQVaultAE.Application.Contracts.Services;
using TQVaultAE.Domain.Entities;
using TQVaultAE.Domain.Helpers;

namespace TQVaultAE.Services;

/// <inheritdoc cref="IRecordChoiceService"/>
public class RecordChoiceService(IDatabase database, IDatabaseMaps maps, IArzFileProvider records, ILootTableCollectionProvider affixes, ITranslationService translation)
	: IRecordChoiceService
{
	private const string SetRecordField = "itemSetName", SetNameField = "setName";

	/// <summary>The folders whose items no player gets: developer tests, monster gear, decor.</summary>
	private static readonly string[] OutOfPlayFolders = ["sandbox", "dev", "creature", "creatures", "effects", "skills", "scenery"];

	private static readonly string[] RelicClasses = [Item.ICLASS_RELIC, Item.ICLASS_CHARM];

	/// <summary>The classes of every item a vault can hold.</summary>
	private static readonly string[] ItemClassPatterns = [.. ItemKinds.Aliases.Values.SelectMany(patterns => patterns).Distinct()];

	/// <summary>The records of each field read once, for the maps loaded then.</summary>
	private readonly ConcurrentDictionary<(AffinityField Field, string Maps), IReadOnlyDictionary<string, RecordChoice>> _read = new();

	/// <inheritdoc/>
	public IReadOnlyList<RecordChoice> Choices(AffinityField field, IReadOnlyList<AffinityItem> loaded)
	{
		ArgumentNullException.ThrowIfNull(loaded);
		var read = this._read.GetOrAdd((field, string.Join('|', maps.LoadedMapFolders.Order(StringComparer.OrdinalIgnoreCase))), key => this.Read(key.Field));
		var choices = new Dictionary<string, RecordChoice>(read, StringComparer.OrdinalIgnoreCase);
		foreach (var owned in loaded.SelectMany(item => Carried(field, item)).GroupBy(record => record, StringComparer.OrdinalIgnoreCase))
		{
			var choice = choices.GetValueOrDefault(owned.Key) ?? new RecordChoice(owned.Key, this.NameOf(owned.Key));
			choices[owned.Key] = choice with { Owned = owned.Count() };
		}

		return [.. choices.Values.OrderBy(choice => choice.Name, StringComparer.CurrentCultureIgnoreCase).ThenBy(choice => choice.Record, StringComparer.OrdinalIgnoreCase)];
	}

	private Dictionary<string, RecordChoice> Read(AffinityField field)
	{
		var choices = new Dictionary<string, RecordChoice>(StringComparer.OrdinalIgnoreCase);
		// The base game first: a record a mod overrides keeps the name the game gives it
		foreach (var map in maps.LoadedMapFolders.OrderBy(folder => folder.Length > 0))
		{
			using var scope = maps.Use(map);
			foreach (var choice in this.OfMap(field, map.Length > 0))
				choices.TryAdd(choice.Record, choice);
		}

		return choices;
	}

	/// <inheritdoc/>
	public string NameOf(string record)
	{
		if (record.AsSpan().ContainsAny('*', '?'))
			return record;

		foreach (var read in this._read.Values)
		{
			if (read.TryGetValue(record, out var choice))
				return choice.Name;
		}

		foreach (var map in maps.LoadedMapFolders.OrderBy(folder => folder.Length > 0))
		{
			using var scope = maps.Use(map);
			if (database.GetRecordFromFile(record) is not { } found)
				continue;

			string name = this.Translate(found.GetString(SetNameField, 0));
			if (name.Length == 0)
				name = affixes.AllLootRandomizerTranslated.TryGetValue(record, out var affix) ? affix.Translation : this.Translate(new Info(found).DescriptionTag);
			if (name.Length > 0)
				return name;
		}

		return record;
	}

	/// <summary>The records of the map in scope; of a mod, those of its own database.</summary>
	private IEnumerable<RecordChoice> OfMap(AffinityField field, bool isMod) => field switch
	{
		AffinityField.Record => this.Items(isMod, ItemClassPatterns).Select(item => item.Choice),
		AffinityField.Relic => this.Items(isMod, RelicClasses).Select(item => item.Choice),
		AffinityField.Set => this.Sets(isMod),
		AffinityField.Prefix or AffinityField.Suffix or AffinityField.Affix => affixes.AllLootRandomizerTranslated.Values
			.Where(affix => !isMod || affix.FromMod)
			.Where(affix => !affix.Id.IsOld && IsAffix(field, affix.Id.Normalized))
			.Select(affix => new RecordChoice(affix.Id.Raw, affix.Translation)
			{
				Effect = affix.Id.PrettyFileNameExploded.Effect ?? string.Empty,
				Tiers = affix.ItemClass.ToUpperInvariant() switch { "RARE" => ["rare"], "BROKEN" => ["broken"], _ => [] },
				Level = affix.LevelRequirement,
			}),
		_ => [],
	};

	/// <summary>
	/// The game keeps the prefixes (the broken ones among them), the suffixes and the completion bonuses in folders of
	/// their own; a mod's affix in none of them may be of any kind.
	/// </summary>
	private static bool IsAffix(AffinityField field, string path)
	{
		bool In(params string[] folders) => IsIn(path, folders);
		if (In("relics", "animalrelics", "charms", "artifacts"))
			return false;

		return field switch
		{
			AffinityField.Prefix => !In("suffix"),
			AffinityField.Suffix => !In("prefix", "broken"),
			_ => true,
		};
	}

	private static bool IsIn(string path, string[] folders)
		=> folders.Any(folder => path.Contains($"\\{folder}\\", StringComparison.OrdinalIgnoreCase));

	private IEnumerable<RecordChoice> Sets(bool isMod)
	{
		var sets = this.Items(isMod, ItemClassPatterns).Select(item => item.Set).Where(set => set.Length > 0).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
		foreach (var set in sets)
		{
			string name = this.Translate(database.GetRecordFromFile(set)?.GetString(SetNameField, 0));
			if (name.Length > 0)
				yield return new(set, name);
		}
	}

	/// <summary>The named items of some classes. The records are read without keeping them: there are thousands.</summary>
	private IEnumerable<(RecordChoice Choice, string Set)> Items(bool isMod, string[] classes)
	{
		foreach (var (_, file) in database.ArzFilesByPriority().Where(db => !isMod || db.Priority == 0))
		{
			foreach (var (id, entry) in file.RecordInfo)
			{
				if (id.IsOld || IsIn(id.Normalized, OutOfPlayFolders) || !classes.Any(pattern => IsClass(pattern, entry.Class)))
					continue;

				var info = new Info(records.GetRecordNotCached(file, id));
				string name = this.Translate(info.DescriptionTag);
				if (name.Length == 0)
					continue;

				string set = info.GetString(SetRecordField);
				yield return (new(id.Raw, name)
				{
					ItemClass = info.ItemClass,
					Tiers = TiersOf(info, set),
					Level = info.GetInt32("itemLevel"),
				}, set);
			}
		}
	}

	private static bool IsClass(string pattern, string itemClass)
		=> pattern.EndsWith('*') ? itemClass.StartsWith(pattern[..^1], StringComparison.OrdinalIgnoreCase) : itemClass.Equals(pattern, StringComparison.OrdinalIgnoreCase);

	/// <summary>The qualities a weapon or armor has by its base record; none for the other items.</summary>
	private static string[] TiersOf(Info info, string set)
	{
		if (!info.ItemClass.StartsWith("Weapon", StringComparison.OrdinalIgnoreCase) && !info.ItemClass.StartsWith("Armor", StringComparison.OrdinalIgnoreCase))
			return [];

		string[] tiers = info.ItemClassification.ToUpperInvariant() switch
		{
			"RARE" when set.Length == 0 => ["rare", "mi"],
			"RARE" => ["rare"],
			"EPIC" => ["epic"],
			"LEGENDARY" => ["legendary"],
			"BROKEN" => ["broken"],
			"COMMON" => ["common"],
			_ => [],
		};
		return set.Length > 0 ? [.. tiers, "set"] : tiers;
	}

	/// <summary>The records of <paramref name="field"/> an item has, as the condition compares them.</summary>
	private static IEnumerable<string> Carried(AffinityField field, AffinityItem item)
	{
		if (item.Facts is not { } facts)
			return [];

		IEnumerable<string> carried = field switch
		{
			AffinityField.Record => [facts.Record],
			AffinityField.Prefix => [facts.Prefix],
			AffinityField.Suffix => [facts.Suffix],
			AffinityField.Affix => [facts.Prefix, facts.Suffix],
			AffinityField.Relic => facts.Relics,
			AffinityField.Set => [facts.Set],
			_ => [],
		};
		return carried.Where(record => record.Length > 0).Distinct(StringComparer.OrdinalIgnoreCase);
	}

	/// <summary>The text of a name tag, without color tags; empty when it has none.</summary>
	private string Translate(string? tag)
		=> !string.IsNullOrWhiteSpace(tag) && translation.TryTranslateXTag(tag, out var text, removeAllTQTags: true) ? text.Trim() : string.Empty;
}
