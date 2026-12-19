namespace TQVaultAE.Application.Affinity;

/// <summary>The names of an item's quality, in display order.</summary>
public static class ItemTiers
{
	/// <summary>
	/// Those of <see cref="ItemFacts.GameTier"/>, the item's own quality or what it is when it has none, then the Monster
	/// Infrequents and the set items, which have one of the others too (<see cref="ItemFacts.Tier"/>).
	/// </summary>
	public static readonly IReadOnlyList<string> All =
	[
		"broken", "common", "magical", "rare", "epic", "legendary",
		"relic", "artifact", "formula", "scroll", "parchment", "potion", "quest", "oneshot", "mi", "set",
	];
}
