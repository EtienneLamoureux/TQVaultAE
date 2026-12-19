using AwesomeAssertions;
using TQVaultAE.Application.Affinity;
using TQVaultAE.Domain.Entities;
using Op = TQVaultAE.Application.Affinity.AffinityOperator;

namespace TQVaultAE.Tests.Application;

/// <summary>
/// <see cref="ItemAffinity"/>: which items a vault attracts. A wrong match moves an item, so whatever cannot be decided
/// must not match.
/// </summary>
public class ItemAffinityTests
{
	private static readonly ItemFacts Sword = new()
	{
		Record = """records\item\equipmentweapon\sword\mi_l_sword.dbr""",
		ItemClass = "WeaponMelee_Sword",
		GameTier = "rare",
		Tier = "mi",
		Suffix = """records\item\lootmagicalaffixes\suffix\of_test.dbr""",
		Stats = new HashSet<string>(["fire", "health"]),
		Affixes = 1,
		Level = 30,
	};

	private static AffinityCondition Text(AffinityField field, Op op, params string[] values) => new(field, op, values);

	private static AffinityCondition Number(AffinityField field, Op op, int number) => new(field, op, [], number);

	[Theory]
	[InlineData(AffinityField.Tier, "MI", true)]
	[InlineData(AffinityField.Tier, "rare", true)]
	[InlineData(AffinityField.Tier, "epic", false)]
	[InlineData(AffinityField.Kind, "sword", true)]
	[InlineData(AffinityField.Kind, "weapon", true)]
	[InlineData(AffinityField.Kind, "armor", false)]
	[InlineData(AffinityField.Kind, "WeaponMelee_*", true)]
	[InlineData(AffinityField.Record, "*/sword/mi_?_*", true)]
	[InlineData(AffinityField.Record, """*\SWORD\mi_?_*""", true)]
	[InlineData(AffinityField.Record, "sword", false)]
	[InlineData(AffinityField.Affix, "*of_test.dbr", true)]
	[InlineData(AffinityField.Stat, "fire", true)]
	[InlineData(AffinityField.Stat, "cold", false)]
	public void TextCondition_EqualAndNotEqual_AreOpposite(AffinityField field, string value, bool expected)
	{
		Text(field, Op.Equal, value).Matches(Sword).Should().Be(expected);
		Text(field, Op.NotEqual, value).Matches(Sword).Should().Be(!expected);
	}

	[Fact]
	public void SeveralValues_OneIsEnough_AndNotEqualRefusesThemAll()
	{
		Text(AffinityField.Kind, Op.Equal, "ring", "sword").Matches(Sword).Should().BeTrue();
		Text(AffinityField.Kind, Op.NotEqual, "ring", "sword").Matches(Sword).Should().BeFalse();
	}

	[Fact]
	public void AbsentText_IsMatchedByNoPattern_SoAStarAsksForOne()
	{
		Text(AffinityField.Suffix, Op.Equal, "*").Matches(Sword).Should().BeTrue();
		Text(AffinityField.Prefix, Op.Equal, "*").Matches(Sword).Should().BeFalse("the item has no prefix");
		Text(AffinityField.Prefix, Op.NotEqual, "*").Matches(Sword).Should().BeTrue();
		Text(AffinityField.Relic, Op.NotEqual, "*").Matches(Sword).Should().BeTrue("its sockets are empty");
	}

	[Theory]
	[InlineData(Op.Equal, false, true, false)]
	[InlineData(Op.NotEqual, true, false, true)]
	[InlineData(Op.Less, false, false, true)]
	[InlineData(Op.LessOrEqual, false, true, true)]
	[InlineData(Op.Greater, true, false, false)]
	[InlineData(Op.GreaterOrEqual, true, true, false)]
	public void NumberCondition_ComparesTheItemsNumberWithItsOwn(Op op, bool with29, bool with30, bool with31)
	{
		Number(AffinityField.Level, op, 29).Matches(Sword).Should().Be(with29);
		Number(AffinityField.Level, op, 30).Matches(Sword).Should().Be(with30);
		Number(AffinityField.Level, op, 31).Matches(Sword).Should().Be(with31);
	}

	[Theory]
	[InlineData(Op.Equal)]
	[InlineData(Op.NotEqual)]
	[InlineData(Op.Less)]
	public void NumberTheItemDoesNotHave_NeverMatches(Op op)
	{
		Number(AffinityField.Shards, op, 3).Matches(Sword).Should().BeFalse("a sword has no shards");
		Text(AffinityField.Complete, op, "yes").Matches(Sword).Should().BeFalse();
	}

	[Fact]
	public void Complete_TellsAWholeRelicFromItsShards()
	{
		var shard = new ItemFacts { Shards = 2, Complete = false };

		Text(AffinityField.Complete, Op.Equal, "no").Matches(shard).Should().BeTrue();
		Text(AffinityField.Complete, Op.Equal, "yes").Matches(shard).Should().BeFalse();
		Text(AffinityField.Complete, Op.Equal, "yes").Matches(shard with { Complete = true }).Should().BeTrue();
	}

	[Fact]
	public void ConditionThatCannotBeEvaluated_NeverMatches()
	{
		Text(AffinityField.Tier, Op.NotEqual).Matches(Sword).Should().BeFalse("no value is given");
		Text(AffinityField.Tier, Op.Greater, "common").Matches(Sword).Should().BeFalse("a text has no order");
		Text(AffinityField.Level, Op.NotEqual, "30").Matches(Sword).Should().BeFalse("a number field needs a number");
	}

	[Theory]
	[InlineData(AffinityField.Tier, "lgendary")]
	[InlineData(AffinityField.Stat, "fir")]
	[InlineData(AffinityField.Origin, "XYZ")]
	public void UnknownValue_NeverMatches_EvenWithNotEqual(AffinityField field, string value)
	{
		Text(field, Op.NotEqual, value).Matches(Sword with { Origin = "TQ" }).Should().BeFalse("a typing error must not take every item");
	}

	[Fact]
	public void Mod_IsFoundByItsNameOrItsIdentity()
	{
		string identity = ModIdentity.Compose("TestMod", ModIdentity.CustomMaps)!;
		var modded = Sword with { Mod = identity };

		Text(AffinityField.Mod, Op.Equal, "testmod").Matches(modded).Should().BeTrue();
		Text(AffinityField.Mod, Op.Equal, identity).Matches(modded).Should().BeTrue();
		Text(AffinityField.Mod, Op.NotEqual, "TestMod").Matches(modded).Should().BeFalse();
		Text(AffinityField.Mod, Op.Equal, "*").Matches(Sword).Should().BeFalse("a base game item has no mod");
	}

	[Fact]
	public void Affinity_NeedsEveryConditionOfARule_AndOneRule()
	{
		AffinityCondition sword = Text(AffinityField.Kind, Op.Equal, "sword"), fire = Text(AffinityField.Stat, Op.Equal, "fire"),
			high = Number(AffinityField.Level, Op.Greater, 50);

		new ItemAffinity([new([sword, high])]).Matches(Sword).Should().BeFalse();
		new ItemAffinity([new([sword, high]), new([sword, fire])]).Matches(Sword).Should().BeTrue();
	}

	[Fact]
	public void Affinity_EmptyOrUnknownItem_TakesNothing()
	{
		new ItemAffinity([]).Matches(Sword).Should().BeFalse();
		new ItemAffinity([new([])]).Matches(Sword).Should().BeFalse("a rule left empty must not empty the player's bags");
		new ItemAffinity([new([Text(AffinityField.Prefix, Op.NotEqual, "*")])]).Matches(null).Should().BeFalse();
	}

	[Theory]
	[InlineData("OneShot_PotionHealth", "potion")]
	[InlineData("OneShot_PotionMana", "potion")]
	[InlineData("OneShot_Scroll", "scroll")]
	[InlineData("OneShot_Scroll_Eternal", "mysticalpotion")]
	public void PotionAndScrollKinds_DoNotOverlap(string itemClass, string expected)
	{
		var facts = new ItemFacts { ItemClass = itemClass };

		new[] { "potion", "scroll", "mysticalpotion" }.Where(kind => Text(AffinityField.Kind, Op.Equal, kind).Matches(facts))
			.Should().Equal(expected);
	}

	[Fact]
	public void EveryDisplayedStat_HasItsFields()
		=> ItemStatFields.All.Where(stat => !stat.StartsWith("mastery", StringComparison.Ordinal)).Should().BeEquivalentTo(ItemStatFields.Fields.Keys);

	[Theory]
	[InlineData(Op.Equal, true, false)]
	[InlineData(Op.NotEqual, false, true)]
	public void EpicAndSet_TellTheSetItemsFromTheOtherEpics(Op set, bool takesSet, bool takesPlain)
	{
		var rule = new AffinityRule([Text(AffinityField.Tier, Op.Equal, "epic"), Text(AffinityField.Tier, set, "set")]);

		rule.Matches(new ItemFacts { GameTier = "epic", Tier = "set" }).Should().Be(takesSet);
		rule.Matches(new ItemFacts { GameTier = "epic", Tier = "epic" }).Should().Be(takesPlain);
		rule.Matches(new ItemFacts { GameTier = "legendary", Tier = "set" }).Should().BeFalse();
	}
}
