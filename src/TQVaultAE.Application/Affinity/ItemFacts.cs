using TQVaultAE.Domain.Entities;

namespace TQVaultAE.Application.Affinity;

/// <summary>
/// What a vault affinity sees of an item, independent of the language: its records, class, tier, stats and numbers. An
/// empty text means the item has none; a null number means it does not apply to this item.
/// </summary>
public sealed record ItemFacts
{
	/// <summary>The base record's path.</summary>
	public string Record { get; init; } = string.Empty;

	/// <summary>The base record's class (<see cref="ItemKinds"/>).</summary>
	public string ItemClass { get; init; } = string.Empty;

	/// <summary>
	/// The item's own quality: <c>broken</c>, <c>common</c> (no affix), <c>magical</c> (an affix), <c>rare</c>,
	/// <c>epic</c>, <c>legendary</c>; else <c>relic</c>, <c>artifact</c>, <c>formula</c>, <c>scroll</c>, <c>parchment</c>,
	/// <c>potion</c>, <c>quest</c> or <c>oneshot</c> (a dye). See <see cref="ItemTiers"/>.
	/// </summary>
	public string GameTier { get; init; } = string.Empty;

	/// <summary>
	/// <see cref="GameTier"/>, but <c>set</c> for a set's item and <c>mi</c> for an item rare by its base record (a
	/// Monster Infrequent).
	/// </summary>
	public string Tier { get; init; } = string.Empty;

	public string Prefix { get; init; } = string.Empty;

	public string Suffix { get; init; } = string.Empty;

	/// <summary>The relics or charms in the item's sockets (records).</summary>
	public IReadOnlyList<string> Relics { get; init; } = [];

	/// <summary>The record of the item's set.</summary>
	public string Set { get; init; } = string.Empty;

	/// <summary>The mod the item comes from (<see cref="Item.Mod"/>).</summary>
	public string Mod { get; init; } = string.Empty;

	/// <summary>The code of the game or expansion the item comes from (<see cref="GameDlcExtension.GetCode"/>).</summary>
	public string Origin { get; init; } = string.Empty;

	/// <summary>The item's stats (<see cref="ItemStatFields"/>).</summary>
	public IReadOnlySet<string> Stats { get; init; } = new HashSet<string>();

	/// <summary>The number of affixes.</summary>
	public int Affixes { get; init; }

	/// <summary>The number of rare affixes.</summary>
	public int Rares { get; init; }

	/// <summary>The level required, 0 for none.</summary>
	public int Level { get; init; }

	/// <summary>The shards of a relic or charm, null for another item.</summary>
	public int? Shards { get; init; }

	/// <summary>A relic or charm is complete, null for another item.</summary>
	public bool? Complete { get; init; }

	/// <summary>
	/// Reads the facts of an item.
	/// </summary>
	/// <param name="item">The item, with its records read.</param>
	/// <param name="requirements">The item's requirements.</param>
	/// <param name="masteries">The masteries the item's skill bonuses name (<see cref="MasteryTree.NamedBy"/>).</param>
	/// <param name="allSkills">The item has a bonus to all skills.</param>
	/// <returns>Null when one of the item's records is not in the loaded game data (<see cref="Item.IsIncomplete"/>): its
	/// tier and stats cannot be trusted, so no affinity may take it.</returns>
	public static ItemFacts? From(Item item, RequirementInfo requirements, Masteries masteries = default, bool allSkills = false)
	{
		if (item.baseItemInfo is not { } info || item.IsIncomplete)
			return null;

		string gameTier = GameTierOf(item, info);
		string set = info.GetString("itemSetName");
		return new()
		{
			Record = item.BaseItemId.Raw,
			ItemClass = info.ItemClass,
			GameTier = gameTier,
			Tier = set.Length > 0 ? "set" : gameTier == "rare" && IsRare(info) ? "mi" : gameTier,
			Prefix = RecordId.RawOf(item.prefixID),
			Suffix = RecordId.RawOf(item.suffixID),
			Relics = SocketedRelics(item),
			Set = set,
			Mod = item.Mod ?? string.Empty,
			Origin = item.GameDlc.GetCode(),
			Stats = ItemStatFields.Of(item, masteries, allSkills),
			Affixes = (item.HasPrefix ? 1 : 0) + (item.HasSuffix ? 1 : 0),
			Rares = (IsRare(item.prefixInfo) ? 1 : 0) + (IsRare(item.suffixInfo) ? 1 : 0),
			Level = requirements.Lvl ?? 0,
			Shards = item.IsRelicOrCharm ? item.Number : null,
			Complete = item.IsRelicOrCharm ? item.IsRelicComplete : null,
		};
	}

	private static List<string> SocketedRelics(Item item)
	{
		var relics = new List<string>();
		if (item.HasSocketedSlot1)
			relics.Add(item.relicID.Raw);
		if (item.HasSocketedSlot2)
			relics.Add(item.relic2ID.Raw);
		return relics;
	}

	private static bool IsRare(Info? info)
		=> info is not null && info.ItemClassification.Equals("Rare", StringComparison.OrdinalIgnoreCase);

	private static string GameTierOf(Item item, Info info) => item.ItemStyle switch
	{
		ItemStyle.Broken => "broken",
		ItemStyle.Mundane when info.ItemClass.StartsWith("OneShot_", StringComparison.OrdinalIgnoreCase) => "oneshot",
		ItemStyle.Mundane => "common",
		ItemStyle.Common => "magical",
		ItemStyle.Rare => "rare",
		ItemStyle.Epic => "epic",
		ItemStyle.Legendary => "legendary",
		ItemStyle.Relic => "relic",
		ItemStyle.Artifact => "artifact",
		ItemStyle.Formulae => "formula",
		ItemStyle.Scroll => "scroll",
		ItemStyle.Parchment => "parchment",
		ItemStyle.Potion => "potion",
		ItemStyle.Quest => "quest",
		_ => string.Empty,
	};
}
