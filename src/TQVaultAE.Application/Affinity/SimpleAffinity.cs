namespace TQVaultAE.Application.Affinity;

/// <summary>
/// The affinities most vaults need, as ticks in columns: an item passes when it has one of the values ticked in every
/// column used, and a required level in the range. The same thing as an <see cref="ItemAffinity"/> of one rule with one
/// condition per column.
/// </summary>
public sealed record SimpleAffinity
{
	/// <summary>The qualities offered: those of the gear, the others being kinds.</summary>
	public static readonly IReadOnlyList<string> Qualities = ["broken", "common", "magical", "rare", "mi", "epic", "legendary", "set"];

	/// <summary>Ticked among <see cref="ItemKinds.All"/>.</summary>
	public IReadOnlyList<string> Kinds { get; init; } = [];

	/// <summary>Ticked among <see cref="Qualities"/>.</summary>
	public IReadOnlyList<string> Tiers { get; init; } = [];

	/// <summary>Ticked among <see cref="ItemStatFields.Damage"/>.</summary>
	public IReadOnlyList<string> Damage { get; init; } = [];

	/// <summary>Ticked among <see cref="ItemStatFields.Character"/>.</summary>
	public IReadOnlyList<string> Character { get; init; } = [];

	public int? MinLevel { get; init; }

	public int? MaxLevel { get; init; }

	/// <summary>The affinity of the ticks; null when nothing is ticked.</summary>
	public ItemAffinity? ToAffinity()
	{
		var conditions = new List<AffinityCondition>();
		AddColumn(AffinityField.Kind, this.Kinds);
		AddColumn(AffinityField.Tier, this.Tiers);
		AddColumn(AffinityField.Stat, this.Damage);
		AddColumn(AffinityField.Stat, this.Character);
		if (this.MinLevel is { } min)
			conditions.Add(new(AffinityField.Level, AffinityOperator.GreaterOrEqual, [], min));
		if (this.MaxLevel is { } max)
			conditions.Add(new(AffinityField.Level, AffinityOperator.LessOrEqual, [], max));

		return conditions.Count == 0 ? null : new([new(conditions)]);

		void AddColumn(AffinityField field, IReadOnlyList<string> values)
		{
			if (values.Count > 0)
				conditions.Add(new(field, AffinityOperator.Equal, values));
		}
	}

	/// <summary>
	/// The ticks that give <paramref name="affinity"/>; null when ticks cannot: several rules, the same column twice,
	/// another field or operator, a value no column offers. Nothing ticked for no affinity.
	/// </summary>
	public static SimpleAffinity? From(ItemAffinity? affinity)
	{
		if (affinity is null || affinity.Rules.Count == 0)
			return new();
		if (affinity.Rules.Count > 1 || affinity.Rules[0].Conditions.Count == 0)
			return null;

		var simple = new SimpleAffinity();
		foreach (var condition in affinity.Rules[0].Conditions)
		{
			SimpleAffinity? next = (condition.Field, condition.Operator) switch
			{
				(AffinityField.Kind, AffinityOperator.Equal) when simple.Kinds.Count == 0 && Ticks(ItemKinds.All, condition) is { } ticks
					=> simple with { Kinds = ticks },
				(AffinityField.Tier, AffinityOperator.Equal) when simple.Tiers.Count == 0 && Ticks(Qualities, condition) is { } ticks
					=> simple with { Tiers = ticks },
				(AffinityField.Stat, AffinityOperator.Equal) when simple.Damage.Count == 0 && Ticks(ItemStatFields.Damage, condition) is { } ticks
					=> simple with { Damage = ticks },
				(AffinityField.Stat, AffinityOperator.Equal) when simple.Character.Count == 0 && Ticks(ItemStatFields.Character, condition) is { } ticks
					=> simple with { Character = ticks },
				(AffinityField.Level, AffinityOperator.GreaterOrEqual) when simple.MinLevel is null && condition.Number is { } min
					=> simple with { MinLevel = min },
				(AffinityField.Level, AffinityOperator.LessOrEqual) when simple.MaxLevel is null && condition.Number is { } max
					=> simple with { MaxLevel = max },
				_ => null,
			};
			if (next is null)
				return null;
			simple = next;
		}

		return simple;
	}

	/// <summary>The condition's values in the column's order and spelling; null without any, or with one it lacks.</summary>
	private static List<string>? Ticks(IReadOnlyList<string> column, AffinityCondition condition)
	{
		var values = condition.Values.ToHashSet(StringComparer.OrdinalIgnoreCase);
		var ticks = column.Where(values.Contains).ToList();
		return ticks.Count > 0 && ticks.Count == values.Count ? ticks : null;
	}
}
