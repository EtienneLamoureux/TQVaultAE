using TQVaultAE.Application.Affinity;
using TQVaultAE.Application.Results;
using TQVaultAE.Application.Session;
using TQVaultAE.Domain.Entities;

namespace TQVaultAE.Application.Contracts.Services;

/// <summary>A loaded item and its facts; null facts when one of its records is not in the game data.</summary>
public sealed record AffinityItem(SearchResult Result, ItemFacts? Facts);

/// <summary>The vaults' affinities: their edition, and the items they would take.</summary>
public interface IVaultAffinityService
{
	/// <summary>The affinities of every vault that can be read, to edit.</summary>
	VaultAffinitiesEdit Edit();

	/// <summary>Takes the vaults as they are now into an edition left open (<see cref="VaultAffinitiesEdit.Refresh"/>).</summary>
	/// <returns>False when nothing changed.</returns>
	bool Refresh(VaultAffinitiesEdit edit);

	/// <summary>
	/// Gives the vaults changed their affinity (written when the vaults are saved), and saves the order at once.
	/// A vault deleted since is left out.
	/// </summary>
	/// <returns>False when the order could not be saved (logged).</returns>
	bool Apply(VaultAffinitiesEdit edit);

	/// <summary>The vaults with an affinity that could be read, in the user's order.</summary>
	IReadOnlyList<PlayerCollection> AttractingVaults();

	/// <summary>The facts of an item (<see cref="ItemFacts.From"/>).</summary>
	ItemFacts? FactsOf(Item item);

	/// <summary>The mod of a loaded vault; null for the base game.</summary>
	string? ModOf(string vault);

	/// <summary>The tag of a mastery's name in the game data in use; null without that mastery.</summary>
	string? MasteryNameTag(Masteries mastery);

	/// <summary>The loaded items with their facts, without the empty equipment slots and the copies held by the loadouts.</summary>
	IReadOnlyList<AffinityItem> LoadedItems();
}
