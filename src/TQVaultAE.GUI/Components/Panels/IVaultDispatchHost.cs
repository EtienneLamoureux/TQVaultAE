using TQVaultAE.Domain.Entities;

namespace TQVaultAE.GUI.Components.Panels;

/// <summary>
/// The main content, as the item panels ask it to dispatch items to the vaults by affinity: it knows the vault shown,
/// reports the result, refreshes every panel and keeps the dispatches to undo.
/// </summary>
internal interface IVaultDispatchHost
{
	/// <summary>Sends the items to the vaults whose affinity takes them, and tells the user what moved.</summary>
	void DispatchToVaults(IReadOnlyList<Item> items);

	/// <summary>There is a dispatch to undo.</summary>
	bool CanUndoDispatch { get; }

	/// <summary>Puts the items of the last dispatch back, then those of the one before at the next call.</summary>
	void UndoDispatch();

	/// <summary>Opens the vault affinities dialog.</summary>
	void EditVaultAffinities();
}
