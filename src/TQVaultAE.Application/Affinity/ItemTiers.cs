namespace TQVaultAE.Application.Affinity;

/// <summary>The tier names of <see cref="ItemFacts.GameTier"/> and <see cref="ItemFacts.Tier"/>, in display order.</summary>
public static class ItemTiers
{
	/// <summary>The item's own quality, or what it is when it has none.</summary>
	public static readonly IReadOnlyList<string> Game =
	[
		"broken", "common", "magical", "rare", "epic", "legendary",
		"relic", "artifact", "formula", "scroll", "parchment", "potion", "quest", "oneshot",
	];

	/// <summary><see cref="Game"/>, with the Monster Infrequents and the set items apart.</summary>
	public static readonly IReadOnlyList<string> All = [.. Game, "mi", "set"];
}
