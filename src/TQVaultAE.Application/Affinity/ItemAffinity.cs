using System.Collections.Frozen;
using System.IO.Enumeration;
using TQVaultAE.Domain.Entities;

namespace TQVaultAE.Application.Affinity;

/// <summary>What a condition reads of the item (<see cref="ItemFacts"/>).</summary>
public enum AffinityField
{
	// Texts: compared with AffinityCondition.Values (* and ? are wildcards, case ignored)
	/// <summary>The quality the item has in the game; <c>set</c> and <c>mi</c> also name the set items and the Monster Infrequents.</summary>
	Tier,
	/// <summary>The record class, or one of the names of <see cref="ItemKinds"/>.</summary>
	Kind,
	Record,
	Prefix,
	Suffix,
	/// <summary>The prefix or the suffix.</summary>
	Affix,
	/// <summary>One of the socketed relics or charms.</summary>
	Relic,
	Set,
	/// <summary>The mod's name, or its whole identity (<see cref="ModIdentity"/>).</summary>
	Mod,
	Origin,
	/// <summary>One of the item's stats (<see cref="ItemStatFields"/>).</summary>
	Stat,
	/// <summary>A relic or charm is complete: <c>yes</c> or <c>no</c>.</summary>
	Complete,

	// Numbers: compared with AffinityCondition.Number
	Affixes,
	Rares,
	Level,
	Shards,
}

public enum AffinityOperator
{
	Equal,
	NotEqual,
	Less,
	LessOrEqual,
	Greater,
	GreaterOrEqual,
}

/// <summary>
/// One test on an item. A text field equals the condition when one of its <paramref name="Values"/> matches, differs when
/// none does; it has no order. A test that cannot be made never holds, whatever the operator: no value given, an unknown
/// tier, stat or origin (a typing error would otherwise differ from every item), an order asked of a text, or a number the
/// item does not have (the shards of a sword).
/// </summary>
/// <param name="Field">What is read.</param>
/// <param name="Operator">How it is compared.</param>
/// <param name="Values">The values of a text field.</param>
/// <param name="Number">The value of a number field.</param>
public sealed record AffinityCondition(AffinityField Field, AffinityOperator Operator, IReadOnlyList<string> Values, int? Number = null)
{
	/// <summary>The values to pick from, in display order; empty for a free text or a number.</summary>
	public static IReadOnlyList<string> Choices(AffinityField field) => field switch
	{
		AffinityField.Kind => ItemKinds.All,
		AffinityField.Tier => ItemTiers.All,
		AffinityField.Stat => ItemStatFields.All,
		AffinityField.Origin => [.. Enum.GetValues<GameDlc>().Select(dlc => dlc.GetCode())],
		AffinityField.Complete => ["yes", "no"],
		_ => [],
	};

	/// <summary>The values of the fields that only take known ones; a kind can also be any record class.</summary>
	private static readonly FrozenDictionary<AffinityField, FrozenSet<string>> KnownValues =
		new[] { AffinityField.Tier, AffinityField.Stat, AffinityField.Origin, AffinityField.Complete }
			.ToFrozenDictionary(field => field, field => Choices(field).ToFrozenSet(StringComparer.OrdinalIgnoreCase));

	/// <summary>The item passes the test.</summary>
	public bool Matches(ItemFacts facts) => this.Field switch
	{
		AffinityField.Tier => this.TextMatches(facts.GameTier, facts.Tier),
		AffinityField.Kind => this.TextMatches(facts.ItemClass),
		AffinityField.Record => this.TextMatches(facts.Record),
		AffinityField.Prefix => this.TextMatches(facts.Prefix),
		AffinityField.Suffix => this.TextMatches(facts.Suffix),
		AffinityField.Affix => this.TextMatches(facts.Prefix, facts.Suffix),
		AffinityField.Relic => this.TextMatches([.. facts.Relics]),
		AffinityField.Set => this.TextMatches(facts.Set),
		AffinityField.Mod => this.TextMatches(facts.Mod, ModIdentity.NameOf(facts.Mod) ?? string.Empty),
		AffinityField.Origin => this.TextMatches(facts.Origin),
		AffinityField.Stat => this.TextMatches([.. facts.Stats]),
		AffinityField.Complete => facts.Complete is { } complete && this.TextMatches(complete ? "yes" : "no"),
		AffinityField.Affixes => this.NumberMatches(facts.Affixes),
		AffinityField.Rares => this.NumberMatches(facts.Rares),
		AffinityField.Level => this.NumberMatches(facts.Level),
		AffinityField.Shards => this.NumberMatches(facts.Shards),
		_ => false,
	};

	private bool TextMatches(params string[] texts)
	{
		if (this.Values.Count == 0 || this.Operator is not (AffinityOperator.Equal or AffinityOperator.NotEqual))
			return false;

		if (KnownValues.TryGetValue(this.Field, out var known) && !this.Values.All(value => known.Contains(value) || value.AsSpan().ContainsAny('*', '?')))
			return false;

		var patterns = this.Field == AffinityField.Kind ? this.Values.SelectMany(ItemKinds.Patterns) : this.Values;
		bool found = patterns.Any(pattern => texts.Any(text => IsMatch(pattern, text)));
		return found == (this.Operator == AffinityOperator.Equal);
	}

	/// <summary>The pattern covers the whole text; nothing matches an absent (empty) text, <c>*</c> included.</summary>
	private static bool IsMatch(string pattern, string text)
	{
		// A backslash is the matcher's escape character, and a record path may be written with either separator
		static string Path(string value) => value.Replace('\\', '/');
		return text.Length > 0 && FileSystemName.MatchesSimpleExpression(Path(pattern), Path(text));
	}

	private bool NumberMatches(int? value) => value is { } left && this.Number is { } right && this.Operator switch
	{
		AffinityOperator.Equal => left == right,
		AffinityOperator.NotEqual => left != right,
		AffinityOperator.Less => left < right,
		AffinityOperator.LessOrEqual => left <= right,
		AffinityOperator.Greater => left > right,
		AffinityOperator.GreaterOrEqual => left >= right,
		_ => false,
	};
}

/// <summary>Conditions an item must all pass. Without any condition, a rule takes nothing.</summary>
public sealed record AffinityRule(IReadOnlyList<AffinityCondition> Conditions)
{
	public bool Matches(ItemFacts facts) => this.Conditions.Count > 0 && this.Conditions.All(condition => condition.Matches(facts));
}

/// <summary>The items a vault attracts: those one of its rules takes. Without any rule, none.</summary>
public sealed record ItemAffinity(IReadOnlyList<AffinityRule> Rules)
{
	/// <param name="facts">The item's facts; null when they are unknown (<see cref="ItemFacts.From"/>): never taken.</param>
	public bool Matches(ItemFacts? facts) => facts is not null && this.Rules.Any(rule => rule.Matches(facts));
}
