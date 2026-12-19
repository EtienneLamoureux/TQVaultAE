namespace TQVaultAE.Application.Affinity;

/// <summary>A game record offered as the value of a condition on records.</summary>
/// <param name="Record">The record's path, as compared by the condition.</param>
/// <param name="Name">Its name in the game's language; the path itself when it has none.</param>
public sealed record RecordChoice(string Record, string Name)
{
	/// <summary>The class of an item's record (<see cref="ItemKinds"/>); empty for an affix or a set.</summary>
	public string ItemClass { get; init; } = string.Empty;

	/// <summary>The effect of an affix, from its file name; empty otherwise.</summary>
	public string Effect { get; init; } = string.Empty;

	/// <summary>Names of <see cref="ItemTiers.All"/>, as a condition on the quality takes them; none when the record tells none.</summary>
	public IReadOnlyList<string> Tiers { get; init; } = [];

	/// <summary>The level of an item, the level an affix requires; 0 when the record tells none.</summary>
	public int Level { get; init; }

	/// <summary>The loaded items that carry the record.</summary>
	public int Owned { get; init; }
}
