namespace TQVaultAE.Application.Contracts.Services;

/// <summary>
/// The order in which the vaults' affinities are tried: the first one that takes an item gets it. Kept in one file of the
/// settings, since it spans the vaults; each affinity is in its vault's file.
/// </summary>
public interface IVaultAffinityOrderService
{
	/// <summary>The vaults that have a place, in the user's order.</summary>
	IReadOnlyList<string> Order { get; }

	/// <summary>The vaults in the user's order; those without a place come last, in the order given.</summary>
	IReadOnlyList<string> Sort(IEnumerable<string> vaultNames);

	/// <summary>Saves the user's order.</summary>
	/// <returns>False when it could not be saved (logged).</returns>
	bool SetOrder(IEnumerable<string> vaultNames);

	/// <summary>A renamed vault keeps its place.</summary>
	void Rename(string oldName, string newName);
}
