using AwesomeAssertions;
using TQVaultAE.Application.Affinity;

namespace TQVaultAE.Tests.Application;

/// <summary>The edition of the vaults' affinities: <see cref="AffinityConditionEdit"/>, <see cref="AffinityDraft"/>, <see cref="VaultAffinitiesEdit"/>.</summary>
public class VaultAffinitiesEditTests
{
	private static ItemAffinity Kind(params string[] kinds) => new SimpleAffinity { Kinds = kinds }.ToAffinity()!;

	private static ItemAffinity Prefix(AffinityOperator op, params string[] values) => new([new([new(AffinityField.Prefix, op, values)])]);

	#region Conditions

	[Theory]
	[InlineData(AffinityOperator.Equal, AffinityTest.Contains)]
	[InlineData(AffinityOperator.NotEqual, AffinityTest.DoesNotContain)]
	public void Condition_PatternAroundAText_IsShownAsContains_AndGivenBack(AffinityOperator op, AffinityTest test)
	{
		var condition = new AffinityCondition(AffinityField.Prefix, op, ["*tinkerer*", "*hunt*"]);

		var edit = AffinityConditionEdit.From(condition);

		edit.Test.Should().Be(test);
		edit.Values.Should().Equal("tinkerer", "hunt");
		edit.ToCondition().Should().BeEquivalentTo(condition);
	}

	[Theory]
	[InlineData("*a*b*")]
	[InlineData("records/*")]
	[InlineData("*")]
	[InlineData("**")]
	public void Condition_AnotherPattern_IsShownAsItIs(string pattern)
	{
		var condition = new AffinityCondition(AffinityField.Record, AffinityOperator.Equal, [pattern]);

		var edit = AffinityConditionEdit.From(condition);

		edit.Test.Should().Be(AffinityTest.Is);
		edit.ToCondition().Should().BeEquivalentTo(condition);
	}

	[Fact]
	public void Condition_WithoutItsValue_IsNone()
	{
		var edit = new AffinityConditionEdit { Values = [" ", ""] };
		edit.ToCondition().Should().BeNull();

		edit.ChangeField(AffinityField.Level);
		edit.ToCondition().Should().BeNull();

		edit.Number = 0;
		edit.ToCondition().Should().NotBeNull();
	}

	[Fact]
	public void Condition_OrderAskedOfAText_IsNotTurnedIntoATestThatHolds()
		=> AffinityConditionEdit.From(new(AffinityField.Tier, AffinityOperator.Less, ["epic"])).ToCondition().Should().BeNull();

	[Fact]
	public void ChangeField_DropsTheValue_AndATestTheFieldLacks()
	{
		var edit = AffinityConditionEdit.From(new(AffinityField.Prefix, AffinityOperator.NotEqual, ["*a*"]));

		edit.ChangeField(AffinityField.Kind);

		edit.Test.Should().Be(AffinityTest.Is);
		edit.Values.Should().BeEmpty();
	}

	#endregion

	#region Draft

	[Fact]
	public void Draft_TicksToRulesAndBack_IsNoChange()
	{
		var draft = new AffinityDraft(Kind("ring"));

		draft.SetAdvanced(true).Should().BeTrue();
		draft.Rules.Should().ContainSingle().Which.Should().ContainSingle();
		draft.IsChanged.Should().BeFalse();

		draft.SetAdvanced(false).Should().BeTrue();
		draft.Simple.Kinds.Should().Equal("ring");
		draft.IsChanged.Should().BeFalse();
	}

	[Fact]
	public void Draft_TooRichForTicks_OpensAsRules_AndStaysSo()
	{
		var draft = new AffinityDraft(Prefix(AffinityOperator.Equal, "*hunt*"));

		draft.IsAdvanced.Should().BeTrue();
		draft.SetAdvanced(false).Should().BeFalse();
		draft.IsAdvanced.Should().BeTrue();
	}

	[Fact]
	public void Draft_AnotherSpellingInTheFile_IsNoChange()
		=> new AffinityDraft(Kind("Amulet", "RING")).IsChanged.Should().BeFalse();

	[Fact]
	public void Draft_IncompleteCondition_IsToComplete_AndCannotGoBackToTicks()
	{
		var draft = new AffinityDraft(null);
		draft.SetAdvanced(true);
		draft.IsToComplete.Should().BeFalse("a rule without condition takes nothing");

		draft.Rules[0].Add(new());

		draft.IsToComplete.Should().BeTrue();
		draft.SetAdvanced(false).Should().BeFalse();
		draft.Affinity.Should().BeNull();
	}

	[Fact]
	public void Draft_ConditionTheFileCameWith_IsToCompleteOnlyOnceChanged()
	{
		var draft = new AffinityDraft(new([new([
			new(AffinityField.Tier, AffinityOperator.Less, ["epic"]),
			new(AffinityField.Kind, AffinityOperator.Equal, ["ring"]),
		])]));
		draft.IsToComplete.Should().BeFalse();

		draft.Rules[0][1].Values = ["amulet"];

		draft.IsToComplete.Should().BeTrue();
	}

	[Fact]
	public void Draft_AffinityThatCouldNotBeRead_IsKeptUntilReplacedOrCleared()
	{
		var draft = new AffinityDraft(null, isUnread: true);
		draft.SetAdvanced(true);
		draft.IsUnread.Should().BeTrue();
		draft.IsChanged.Should().BeFalse();

		draft.Rules[0].Add(AffinityConditionEdit.From(Kind("ring").Rules[0].Conditions[0]));
		draft.IsUnread.Should().BeFalse();
		draft.IsChanged.Should().BeTrue();

		var cleared = new AffinityDraft(null, isUnread: true);
		cleared.Clear();
		cleared.IsUnread.Should().BeFalse();
		cleared.IsChanged.Should().BeTrue();
	}

	#endregion

	#region Vaults

	private static VaultAffinitiesEdit Vaults() => new([
		("Alpha", new AffinityDraft(null)),
		("Rings", new AffinityDraft(Kind("ring"))),
		("Beta", new AffinityDraft(null)),
		("Relics", new AffinityDraft(Kind("relic"))),
	]);

	[Fact]
	public void Names_VaultsWithAnAffinityFirst_ANewOneAfterThem()
	{
		var edit = Vaults();
		edit.Names.Should().Equal("Rings", "Relics", "Alpha", "Beta");

		edit["Beta"].Simple = new() { Kinds = ["charm"] };
		edit["Alpha"].Simple = new() { MinLevel = 3 };

		edit.Names.Should().Equal("Rings", "Relics", "Alpha", "Beta");
		edit.Order.Should().Equal("Rings", "Relics", "Alpha", "Beta");
		edit.Changed.Should().BeEquivalentTo("Alpha", "Beta");
	}

	[Fact]
	public void Names_VaultGivenItsFirstAffinity_ThenAnother_KeepThePlaceTheyWereShownAt()
	{
		var edit = Vaults();
		edit["Beta"].Simple = new() { Kinds = ["charm"] };
		edit.Names.Should().Equal("Rings", "Relics", "Beta", "Alpha");

		edit["Alpha"].Simple = new() { Kinds = ["dye"] };

		edit.Names.Should().Equal("Rings", "Relics", "Beta", "Alpha");
	}

	[Fact]
	public void Move_StaysAmongTheVaultsWithAnAffinity()
	{
		var edit = Vaults();

		edit.CanMove("Rings", -1).Should().BeFalse();
		edit.CanMove("Relics", 1).Should().BeFalse();
		edit.CanMove("Alpha", -1).Should().BeFalse();
		edit.IsChanged.Should().BeFalse();

		edit.Move("Relics", -1);

		edit.Order.Should().Equal("Relics", "Rings");
		edit.IsChanged.Should().BeTrue();
		edit.Changed.Should().BeEmpty();
	}

	[Fact]
	public void Refresh_FollowsTheVaults_AndKeepsWhatTheUserEdits()
	{
		var edit = Vaults();
		edit["Rings"].Simple = new() { Kinds = ["ring", "amulet"] };
		edit["Alpha"].SetAdvanced(true);
		edit["Alpha"].Rules[0].Add(new());

		edit.Refresh([
			("New", new(null)),
			("Rings", new(Kind("charm"))),
			("Relics", new(Kind("dye"))),
			("Alpha", new(Kind("dye"))),
		]).Should().BeTrue();

		edit.Names.Should().Equal("Rings", "Relics", "Alpha", "New");
		edit["Rings"].Simple.Kinds.Should().BeEquivalentTo("ring", "amulet");
		edit["Relics"].Simple.Kinds.Should().Equal("dye");
		edit["Alpha"].IsToComplete.Should().BeTrue("a condition just added is being edited");
		edit.Changed.Should().Equal("Rings");
	}

	[Fact]
	public void Refresh_SameVaults_ChangesNothing_AndKeepsTheOrderAndTheMode()
	{
		var edit = Vaults();
		edit.Move("Relics", -1);
		edit["Rings"].SetAdvanced(true);

		edit.Refresh([("Alpha", new(null)), ("Rings", new(Kind("ring"))), ("Beta", new(null)), ("Relics", new(Kind("relic")))]).Should().BeFalse();

		edit.Order.Should().Equal("Relics", "Rings");
		edit["Rings"].IsAdvanced.Should().BeTrue();
	}

	[Theory]
	[InlineData("Gold")]
	[InlineData("RINGS")]
	[InlineData("Beta")]
	public void Rename_KeepsThePlaceAndTheEdition(string newName)
	{
		var edit = Vaults();
		edit["Rings"].Simple = new() { Kinds = ["amulet"] };

		edit.Rename("Rings", newName);

		edit.Order.Should().Equal(newName, "Relics");
		edit[newName].Simple.Kinds.Should().Equal("amulet");
		edit.Names.Should().OnlyHaveUniqueItems();
	}

	#endregion

	[Fact]
	public void ChangeTest_PartOfAPathTyped_IsDroppedWhenRecordsArePicked()
	{
		var edit = AffinityConditionEdit.From(new(AffinityField.Prefix, AffinityOperator.Equal, ["*rare*"]));
		edit.Test.Should().Be(AffinityTest.Contains);

		edit.ChangeTest(AffinityTest.DoesNotContain).Should().BeFalse();
		edit.Values.Should().Equal("rare");
		edit.ChangeTest(AffinityTest.Is).Should().BeTrue();
		edit.Values.Should().BeEmpty();
		edit.PicksRecords.Should().BeTrue();
	}
}
