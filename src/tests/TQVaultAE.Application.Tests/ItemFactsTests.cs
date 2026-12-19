using AwesomeAssertions;
using TQVaultAE.Application.Affinity;
using TQVaultAE.Domain.Entities;
using TQVaultAE.Tests.Shared;

namespace TQVaultAE.Tests.Application;

/// <summary><see cref="ItemFacts.From"/>: what the affinities read of an item.</summary>
public class ItemFactsTests
{
	private static readonly RequirementInfo NoRequirement = new();

	private static Info Record(string id, string type, params (string Name, object Value)[] fields)
	{
		var record = new DBRecordCollection(id, type);
		foreach (var (name, value) in fields.Prepend(("Class", type)))
		{
			var dataType = value switch { int => VariableDataType.Integer, float => VariableDataType.Float, _ => VariableDataType.StringVar };
			record.Set(new Variable(name, dataType, 1) { [0] = value });
		}
		return new(record);
	}

	private static Info Affix(params (string Name, object Value)[] fields) => Record("records/test/affix.dbr", "LootRandomizer", fields);

	private static Item Create(string type, params (string Name, object Value)[] fields)
		=> new() { BaseItemId = "records/test/item.dbr", baseItemInfo = Record("records/test/item.dbr", type, fields) };

	private static ItemFacts Facts(Item item) => ItemFacts.From(item, NoRequirement)!;

	[Theory]
	[InlineData(Item.ICLASS_SWORD, "", "common")]
	[InlineData(Item.ICLASS_SWORD, "Epic", "epic")]
	[InlineData(Item.ICLASS_SWORD, "Legendary", "legendary")]
	[InlineData(Item.ICLASS_RELIC, "", "relic")]
	[InlineData(Item.ICLASS_ARTIFACT, "", "artifact")]
	[InlineData(Item.ICLASS_FORMULA, "", "formula")]
	[InlineData(Item.ICLASS_SCROLL, "", "scroll")]
	[InlineData(Item.ICLASS_SCROLL_ETERNAL, "", "potion")]
	[InlineData(Item.ICLASS_POTIONHEALTH, "", "potion")]
	[InlineData(Item.ICLASS_QUESTITEM, "", "quest")]
	[InlineData(Item.ICLASS_DYE, "", "oneshot")]
	public void Tier_FollowsTheClassAndTheClassification(string itemClass, string classification, string expected)
	{
		var facts = Facts(Create(itemClass, ("itemClassification", classification)));

		facts.Tier.Should().Be(expected);
		facts.GameTier.Should().Be(expected);
		ItemTiers.All.Should().Contain(expected, "a condition only accepts the listed tiers");
	}

	[Fact]
	public void Tier_TellsARareAffixFromAMonsterInfrequent()
	{
		var byAffix = Create(Item.ICLASS_SWORD);
		byAffix.prefixID = "records/test/affix.dbr";
		byAffix.prefixInfo = Affix(("itemClassification", "Magical"));
		Facts(byAffix).Tier.Should().Be("magical");

		byAffix.prefixInfo = Affix(("itemClassification", "Rare"));
		Facts(byAffix).Should().Match<ItemFacts>(f => f.Tier == "rare" && f.Rares == 1 && f.Affixes == 1);

		var infrequent = Create(Item.ICLASS_SWORD, ("itemClassification", "Rare"));
		Facts(infrequent).Should().Match<ItemFacts>(f => f.Tier == "mi" && f.GameTier == "rare" && f.Rares == 0);
	}

	[Fact]
	public void Tier_SetItem_IsSetAboveItsQuality()
	{
		var facts = Facts(Create(Item.ICLASS_HEAD, ("itemClassification", "Legendary"), ("itemSetName", "records/test/set.dbr")));

		facts.Should().Match<ItemFacts>(f => f.Tier == "set" && f.GameTier == "legendary" && f.Set == "records/test/set.dbr");
	}

	[Fact]
	public void Stats_LeaveOutAWeaponsOwnDamage_ButCountItOnAnAffix()
	{
		var sword = Create(Item.ICLASS_SWORD,
			("offensivePhysicalMin", 20f), ("offensivePierceRatioMin", 10f), ("offensiveFireMin", 5f), ("characterLife", 0f));
		Facts(sword).Stats.Should().BeEquivalentTo("fire");

		sword.suffixID = "records/test/affix.dbr";
		sword.suffixInfo = Affix(("offensivePhysicalMin", 3f), ("petBonusName", "records/test/pet.dbr"));
		Facts(sword).Stats.Should().BeEquivalentTo("fire", "physical", "pet");
	}

	[Theory]
	[InlineData("characterStrength", "attributes", "strength")]
	[InlineData("characterLifeModifier", "attributes", "health")]
	[InlineData("characterMana", "attributes", "energy")]
	[InlineData("characterLifeRegen", "regeneration", "regenhealth")]
	[InlineData("characterManaRegenModifier", "regeneration", "regenenergy")]
	[InlineData("characterRunSpeedModifier", "speed", "speedrun")]
	[InlineData("characterTotalSpeedModifier", "speed", "speedattack", "speedcast", "speedrun")]
	[InlineData("characterAttackSpeed")]
	[InlineData("defensiveElementalResistance", "resist", "resistfire", "resistcold", "resistlightning", "resistelemental")]
	[InlineData("defensiveStun", "resist", "resiststun")]
	[InlineData("defensiveConvert", "resist")]
	public void AttributesAndResistances_GiveTheirKindAndTheWhole(string field, params string[] stats)
		=> Facts(Create(Item.ICLASS_SWORD, (field, 10f))).Stats.Should().BeEquivalentTo(stats);

	[Fact]
	public void SocketedRelic_GivesItsRecordAndStats()
	{
		var sword = Create(Item.ICLASS_SWORD);
		sword.relic2ID = "records/test/relic.dbr";
		sword.Relic2Info = Record("records/test/relic.dbr", Item.ICLASS_RELIC, ("defensiveCold", 10f));

		var facts = Facts(sword);
		facts.Relics.Should().Equal("records/test/relic.dbr");
		facts.Stats.Should().BeEquivalentTo("resist", "resistcold");
		facts.Shards.Should().BeNull("the sword itself has no shards");
		facts.Complete.Should().BeNull();
	}

	[Theory]
	[InlineData(2, false)]
	[InlineData(3, true)]
	public void Relic_CountsItsShards(int shards, bool complete)
	{
		var relic = Create(Item.ICLASS_RELIC, ("completedRelicLevel", 3));
		relic.Var1 = shards;

		Facts(relic).Should().Match<ItemFacts>(f => f.Shards == shards && f.Complete == complete);
	}

	[Fact]
	public void ModAndOrigin_ComeFromTheItemsRecords()
	{
		var item = new Item { BaseItemId = """records\xpack2\item\test.dbr""" }.ReadFrom("TestMod|custommaps");

		Facts(item).Should().Match<ItemFacts>(f => f.Mod == "TestMod|custommaps" && f.Origin == "RAG");
		Facts(Create(Item.ICLASS_SWORD)).Should().Match<ItemFacts>(f => f.Mod == "" && f.Origin == "TQ");
	}

	[Fact]
	public void IncompleteItem_HasNoFacts()
	{
		ItemFacts.From(new Item { BaseItemId = "records/test/item.dbr" }, NoRequirement).Should().BeNull();

		var sword = Create(Item.ICLASS_SWORD);
		sword.prefixID = "records/mod/affix.dbr";
		ItemFacts.From(sword, NoRequirement).Should().BeNull("a mod's affix is not loaded: the tier would be wrong");
	}

	[Fact]
	public void Level_IsTheRequiredLevel_ZeroWithoutOne()
	{
		ItemFacts.From(Create(Item.ICLASS_SWORD), new RequirementInfo { Lvl = 42 })!.Level.Should().Be(42);
		Facts(Create(Item.ICLASS_SWORD)).Level.Should().Be(0);
	}

	[Fact]
	public void Stats_ABonusToAMastery_IsOneToAnyMastery()
	{
		var facts = ItemFacts.From(Create(Item.ICLASS_HEAD), NoRequirement, Masteries.Storm | Masteries.Rune)!;

		facts.Stats.Should().BeEquivalentTo("mastery", "masterystorm", "masteryrune");
		SimpleAffinity.From(new SimpleAffinity { Character = ["masterystorm"] }.ToAffinity())!.Character.Should().Equal("masterystorm");
		new SimpleAffinity { Character = ["masteryearth"] }.ToAffinity()!.Matches(facts).Should().BeFalse();
		new SimpleAffinity { Character = ["masterystorm"] }.ToAffinity()!.Matches(facts).Should().BeTrue();
	}

	[Fact]
	public void Stats_ABonusToAllSkills_CountsForNoMasteryOfItsOwn()
		=> ItemFacts.From(Create(Item.ICLASS_HEAD), NoRequirement, allSkills: true)!.Stats.Should().BeEquivalentTo("mastery");
}
