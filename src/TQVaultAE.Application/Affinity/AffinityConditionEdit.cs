using TQVaultAE.Domain.Entities;

namespace TQVaultAE.Application.Affinity;

/// <summary>How a condition is shown to the user: <see cref="AffinityOperator"/>, plus the <c>*text*</c> patterns by name.</summary>
public enum AffinityTest
{
	Is,
	IsNot,
	Contains,
	DoesNotContain,
	Less,
	LessOrEqual,
	Greater,
	GreaterOrEqual,
}

/// <summary>A condition while the user edits it: it may be incomplete (<see cref="ToCondition"/>).</summary>
public sealed class AffinityConditionEdit
{
	private static readonly AffinityTest[] ChoiceTests = [AffinityTest.Is, AffinityTest.IsNot];
	private static readonly AffinityTest[] TextTests = [AffinityTest.Is, AffinityTest.IsNot, AffinityTest.Contains, AffinityTest.DoesNotContain];
	private static readonly AffinityTest[] NumberTests =
		[AffinityTest.Is, AffinityTest.IsNot, AffinityTest.Less, AffinityTest.LessOrEqual, AffinityTest.Greater, AffinityTest.GreaterOrEqual];

	public AffinityField Field { get; private set; } = AffinityField.Kind;

	public AffinityTest Test { get; set; } = AffinityTest.Is;

	/// <summary>The values of a text field, without the wildcards of <see cref="AffinityTest.Contains"/>.</summary>
	public IReadOnlyList<string> Values { get; set; } = [];

	/// <summary>The value of a number field.</summary>
	public int? Number { get; set; }

	/// <summary>The field is compared with <see cref="Number"/>.</summary>
	public static bool IsNumber(AffinityField field)
		=> field is AffinityField.Affixes or AffinityField.Rares or AffinityField.Level or AffinityField.Shards;

	/// <summary>The field is compared with the paths of game records.</summary>
	public static bool IsRecord(AffinityField field)
		=> field is AffinityField.Record or AffinityField.Prefix or AffinityField.Suffix or AffinityField.Affix or AffinityField.Relic or AffinityField.Set;

	/// <summary>The values are whole records, to pick; the other text tests take a part of a path, to type.</summary>
	public bool PicksRecords => IsRecord(this.Field) && this.Test is (AffinityTest.Is or AffinityTest.IsNot);

	/// <summary>The values to pick from, in display order; empty for a free text or a number.</summary>
	public static IReadOnlyList<string> Choices(AffinityField field) => field switch
	{
		AffinityField.Kind => ItemKinds.All,
		AffinityField.Tier => ItemTiers.All,
		AffinityField.Stat => [.. ItemStatFields.Damage, .. ItemStatFields.Character],
		AffinityField.Origin => [.. Enum.GetValues<GameDlc>().Select(dlc => dlc.GetCode())],
		AffinityField.Complete => ["yes", "no"],
		_ => [],
	};

	/// <summary>The tests a field takes.</summary>
	public static IReadOnlyList<AffinityTest> Tests(AffinityField field)
		=> IsNumber(field) ? NumberTests : Choices(field).Count > 0 ? ChoiceTests : TextTests;

	/// <summary>Reads another field: the value of the one before is dropped, and its test when the new one has no such test.</summary>
	public void ChangeField(AffinityField field)
	{
		if (field == this.Field)
			return;

		this.Field = field;
		this.Values = [];
		this.Number = null;
		if (!Tests(field).Contains(this.Test))
			this.Test = AffinityTest.Is;
	}

	/// <summary>Changes the test: a part of a path typed is no record to pick, so it is dropped when the values become records.</summary>
	/// <returns>True when the values are entered another way.</returns>
	public bool ChangeTest(AffinityTest test)
	{
		bool picked = this.PicksRecords;
		this.Test = test;
		if (picked == this.PicksRecords)
			return false;

		if (this.PicksRecords)
			this.Values = [];
		return true;
	}

	public static AffinityConditionEdit From(AffinityCondition condition)
	{
		var edit = new AffinityConditionEdit { Field = condition.Field, Number = condition.Number, Values = condition.Values };
		// Every value within wildcards, and no other: a text to find
		bool contains = Tests(condition.Field).Contains(AffinityTest.Contains) && condition.Values.Count > 0
			&& condition.Values.All(value => value.Length > 2 && value[0] == '*' && value[^1] == '*' && !value.AsSpan(1, value.Length - 2).ContainsAny('*', '?'));
		if (contains)
			edit.Values = [.. condition.Values.Select(value => value[1..^1])];

		edit.Test = condition.Operator switch
		{
			AffinityOperator.Equal => contains ? AffinityTest.Contains : AffinityTest.Is,
			AffinityOperator.NotEqual => contains ? AffinityTest.DoesNotContain : AffinityTest.IsNot,
			AffinityOperator.Less => AffinityTest.Less,
			AffinityOperator.LessOrEqual => AffinityTest.LessOrEqual,
			AffinityOperator.Greater => AffinityTest.Greater,
			_ => AffinityTest.GreaterOrEqual,
		};
		return edit;
	}

	/// <summary>The condition; null while it lacks its value, or has a test its field does not take.</summary>
	public AffinityCondition? ToCondition()
	{
		if (!Tests(this.Field).Contains(this.Test))
			return null;

		var op = this.Test switch
		{
			AffinityTest.Is or AffinityTest.Contains => AffinityOperator.Equal,
			AffinityTest.IsNot or AffinityTest.DoesNotContain => AffinityOperator.NotEqual,
			AffinityTest.Less => AffinityOperator.Less,
			AffinityTest.LessOrEqual => AffinityOperator.LessOrEqual,
			AffinityTest.Greater => AffinityOperator.Greater,
			_ => AffinityOperator.GreaterOrEqual,
		};
		if (IsNumber(this.Field))
			return this.Number is { } number ? new(this.Field, op, [], number) : null;

		bool contains = this.Test is AffinityTest.Contains or AffinityTest.DoesNotContain;
		string[] values = [.. this.Values.Select(value => value.Trim()).Where(value => value.Length > 0).Select(value => contains ? $"*{value}*" : value)];
		return values.Length > 0 ? new(this.Field, op, values) : null;
	}
}
