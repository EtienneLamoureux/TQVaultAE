using AwesomeAssertions;
using TQVaultAE.Application.Affinity;

namespace TQVaultAE.Tests.Application;

/// <summary><see cref="SimpleAffinity"/>: the ticks of the editor and the affinity they stand for.</summary>
public class SimpleAffinityTests
{
	private static AffinityCondition Is(AffinityField field, params string[] values) => new(field, AffinityOperator.Equal, values);

	private static ItemAffinity One(params AffinityCondition[] conditions) => new([new(conditions)]);

	[Fact]
	public void Ticks_ComeBackFromTheirAffinity()
	{
		var ticks = new SimpleAffinity
		{
			Kinds = ["ring", "amulet"],
			Tiers = ["epic", "legendary"],
			Damage = ["fire"],
			Character = ["resist"],
			MinLevel = 10,
			MaxLevel = 40,
		};

		SimpleAffinity.From(ticks.ToAffinity()).Should().BeEquivalentTo(ticks);
	}

	[Fact]
	public void Columns_AreAllRequired_TheTicksOfOneAreNot()
	{
		var affinity = new SimpleAffinity { Damage = ["fire", "cold"], Character = ["resist"] }.ToAffinity()!;

		affinity.Matches(new ItemFacts { Stats = new HashSet<string> { "cold", "resist" } }).Should().BeTrue();
		affinity.Matches(new ItemFacts { Stats = new HashSet<string> { "cold", "fire" } }).Should().BeFalse();
	}

	[Fact]
	public void NothingTicked_IsNoAffinity()
	{
		new SimpleAffinity().ToAffinity().Should().BeNull();
		SimpleAffinity.From(null)!.ToAffinity().Should().BeNull();
	}

	[Fact]
	public void From_TakesTheValuesWhateverTheirCaseAndOrder()
		=> SimpleAffinity.From(One(Is(AffinityField.Kind, "Amulet", "RING")))!.Kinds.Should().Equal("ring", "amulet");

	public static TheoryData<string, ItemAffinity> TooRich => new()
	{
		{ "two rules", new([new([Is(AffinityField.Kind, "ring")]), new([Is(AffinityField.Kind, "amulet")])]) },
		{ "a rule without condition", One() },
		{ "the same column twice", One(Is(AffinityField.Stat, "fire"), Is(AffinityField.Stat, "cold")) },
		{ "stats of both columns in one condition", One(Is(AffinityField.Stat, "fire", "resist")) },
		{ "another operator", One(new AffinityCondition(AffinityField.Kind, AffinityOperator.NotEqual, ["ring"])) },
		{ "another field", One(Is(AffinityField.Prefix, "*tinkerer*")) },
		{ "a wildcard", One(Is(AffinityField.Kind, "WeaponMelee_*")) },
		{ "a tier without a tick", One(Is(AffinityField.Tier, "epic", "potion")) },
		{ "an exact level", One(new AffinityCondition(AffinityField.Level, AffinityOperator.Equal, [], 10)) },
	};

	[Theory]
	[MemberData(nameof(TooRich))]
	public void From_WhatTicksCannotSay_IsNull(string what, ItemAffinity affinity)
		=> SimpleAffinity.From(affinity).Should().BeNull(what);

	[Fact]
	public void KindsShown_AreAllTheAliases()
		=> ItemKinds.All.Should().BeEquivalentTo(ItemKinds.Aliases.Keys);

	[Fact]
	public void QualitiesShown_AreTiers()
		=> SimpleAffinity.Qualities.Should().BeSubsetOf(ItemTiers.All);

	[Theory]
	[InlineData("epic", true)]
	[InlineData("set", true)]
	[InlineData("legendary", false)]
	public void Quality_OfASetItem_IsItsOwnAndSet(string ticked, bool taken)
		=> new SimpleAffinity { Tiers = [ticked] }.ToAffinity()!.Matches(new ItemFacts { GameTier = "epic", Tier = "set" }).Should().Be(taken);
}
