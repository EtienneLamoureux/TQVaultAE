using System.Collections.ObjectModel;
using AwesomeAssertions;
using Moq;
using TQVaultAE.Application.Affinity;
using TQVaultAE.Application.Contracts.Providers;
using TQVaultAE.Application.Contracts.Services;
using TQVaultAE.Domain.Entities;
using TQVaultAE.Domain.Helpers;
using TQVaultAE.GameFiles;
using TQVaultAE.Services;

namespace TQVaultAE.Tests.Services;

/// <summary><see cref="RecordChoiceService"/>: the records offered for a field are the ones its condition can meet.</summary>
public class RecordChoiceServiceTests
{
	private const string
		Sword = """records\item\sword\sword.dbr""",
		SetSword = """records\item\sword\setsword.dbr""",
		Nameless = """records\item\sword\nameless.dbr""",
		Old = """records\item\old\sword.dbr""",
		TestSword = """records\sandbox\sword.dbr""",
		Monster = """records\item\monster.dbr""",
		Relic = """records\item\relics\relic.dbr""",
		Set = """records\item\sets\set001.dbr""",
		ModSword = """records\mymod\sword.dbr""",
		Prefix = """records\item\affixes\prefix\default\p_01.dbr""",
		Broken = """records\item\affixes\broken\b_01.dbr""",
		Suffix = """records\item\affixes\suffix\default\s_01.dbr""",
		Bonus = """records\item\affixes\relics\bonus_01.dbr""";

	private readonly Mock<IDatabase> _database = new();
	private readonly Mock<IDatabaseMaps> _maps = new();
	private readonly Mock<IArzFileProvider> _records = new();
	private readonly Mock<ILootTableCollectionProvider> _affixes = new();
	private readonly Mock<ITranslationService> _translation = new();
	private readonly ArzFile _game = new("game.arz"), _mod = new("mod.arz");
	private readonly Dictionary<string, DBRecordCollection> _byId = new(StringComparer.OrdinalIgnoreCase);
	private readonly RecordChoiceService _service;
	private string _scope = string.Empty;

	private delegate bool Translate(string tag, out string text, bool removeTags, bool cleanup, bool keepColor);

	public RecordChoiceServiceTests()
	{
		_maps.Setup(m => m.LoadedMapFolders).Returns([""]);
		_maps.Setup(m => m.Use(It.IsAny<string?>())).Returns<string?>(map =>
		{
			_scope = map ?? string.Empty;
			return Mock.Of<IDisposable>();
		});
		_database.Setup(d => d.ArzFile).Returns(_game);
		_database.Setup(d => d.ArzFileMod).Returns(() => _scope.Length > 0 ? _mod : null);
		_database.Setup(d => d.GetRecordFromFile(It.IsAny<RecordId>())).Returns<RecordId>(id => _byId.GetValueOrDefault(id.Raw));
		_records.Setup(r => r.GetRecordNotCached(It.IsAny<ArzFile>(), It.IsAny<RecordId>())).Returns<ArzFile, RecordId>((_, id) => _byId[id.Raw]);
		_affixes.Setup(a => a.AllLootRandomizerTranslated).Returns(() => new ReadOnlyDictionary<RecordId, LootRandomizerItem>(
			new[] { Prefix, Broken, Suffix, Bonus }.ToDictionary(id => id.ToRecordId(), id => new LootRandomizerItem(id.ToRecordId(), "tag", 0, 12, id == Prefix ? "Rare" : "", "", Path.GetFileNameWithoutExtension(id.Replace('\\', '/'))))));
		_translation.Setup(t => t.TryTranslateXTag(It.IsAny<string>(), out It.Ref<string>.IsAny, It.IsAny<bool>(), It.IsAny<bool>(), It.IsAny<bool>()))
			.Returns(new Translate((string tag, out string text, bool _, bool _, bool _) => (text = tag.Replace("tag", "")).Length > 0));
		_service = new(_database.Object, _maps.Object, _records.Object, _affixes.Object, _translation.Object);

		Add(_game, Sword, "WeaponMelee_Sword", ("itemNameTag", "tagBlade"), ("itemClassification", "Rare"));
		Add(_game, SetSword, "WeaponMelee_Sword", ("itemNameTag", "tagAxe"), ("itemClassification", "Epic"), ("itemSetName", Set));
		Add(_game, Nameless, "WeaponMelee_Sword");
		Add(_game, Old, "WeaponMelee_Sword", ("itemNameTag", "tagOld"));
		Add(_game, TestSword, "WeaponMelee_Sword", ("itemNameTag", "tagTest"));
		Add(_game, Monster, "Monster", ("description", "tagMonster"));
		Add(_game, Relic, Item.ICLASS_RELIC, ("description", "tagRelic"));
		Add(_game, Set, "", ("setName", "tagHeroes"));
		Add(_mod, ModSword, "WeaponMelee_Sword", ("itemNameTag", "tagModded"));
	}

	private void Add(ArzFile file, string id, string itemClass, params (string Name, string Value)[] values)
	{
		var record = new DBRecordCollection(id.ToRecordId(), itemClass);
		foreach (var (name, value) in values.Append(("Class", itemClass)))
		{
			var variable = new Variable(name, VariableDataType.StringVar, 1);
			variable[0] = value;
			record.Set(variable);
		}
		_byId[id] = record;
		file.RecordInfo[id.ToRecordId()] = new ArzRecordInfo(0, id, itemClass, 0, 0, default);
	}

	private static AffinityItem Loaded(string record, string prefix = "", string suffix = "")
		=> new(null!, new ItemFacts { Record = record, Prefix = prefix, Suffix = suffix });

	[Fact]
	public void Items_NamedAndInPlay_SortedByName()
	{
		var choices = _service.Choices(AffinityField.Record, []);

		choices.Select(choice => choice.Name).Should().Equal("Axe", "Blade", "Relic");
		choices.Select(choice => string.Join(",", choice.Tiers)).Should().Equal("epic,set", "rare,mi", "");
	}

	[Fact]
	public void Items_OfTheModsLoaded_AreAdded()
	{
		_maps.Setup(m => m.LoadedMapFolders).Returns(["MyMod", ""]);

		_service.Choices(AffinityField.Record, []).Select(choice => choice.Name).Should().Equal("Axe", "Blade", "Modded", "Relic");
	}

	[Theory]
	[InlineData(AffinityField.Relic, "Relic")]
	[InlineData(AffinityField.Set, "Heroes")]
	[InlineData(AffinityField.Prefix, "b_01", "p_01")]
	[InlineData(AffinityField.Suffix, "s_01")]
	[InlineData(AffinityField.Affix, "b_01", "p_01", "s_01")]
	public void EachField_OffersOnlyItsRecords(AffinityField field, params string[] names)
		=> _service.Choices(field, []).Select(choice => choice.Name).Should().Equal(names);

	[Fact]
	public void LoadedItems_AreCounted_AndTheirRecordsAlwaysOffered()
	{
		var choices = _service.Choices(AffinityField.Record, [Loaded(Sword), Loaded(Sword.ToUpperInvariant()), Loaded(Old), new(null!, null)]);

		choices.Single(choice => choice.Record == Sword).Owned.Should().Be(2);
		choices.Single(choice => choice.Record == Old).Should().BeEquivalentTo(new { Name = "Old", Owned = 1 });
		_service.Choices(AffinityField.Affix, [Loaded(Sword, Prefix, Suffix)]).Where(choice => choice.Owned == 1).Select(choice => choice.Record).Should().Equal(Prefix, Suffix);
	}

	[Fact]
	public void EveryRecordOffered_IsMetByItsCondition()
	{
		foreach (var choice in _service.Choices(AffinityField.Record, []))
			new AffinityCondition(AffinityField.Record, AffinityOperator.Equal, [choice.Record]).Matches(new ItemFacts { Record = choice.Record }).Should().BeTrue();
	}

	[Theory]
	[InlineData(Sword, "Blade")]
	[InlineData(Set, "Heroes")]
	[InlineData(Prefix, "p_01")]
	[InlineData("*sword*", "*sword*")]
	[InlineData("records\\unknown.dbr", "records\\unknown.dbr")]
	public void NameOf_TheRecordsName_OrTheTextItself(string record, string name)
	{
		_byId[Prefix] = new DBRecordCollection(Prefix.ToRecordId(), "LootRandomizer");

		_service.NameOf(record).Should().Be(name);
	}
}
