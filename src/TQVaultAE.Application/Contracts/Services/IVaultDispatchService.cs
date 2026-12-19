using TQVaultAE.Application.Results;
using TQVaultAE.Application.Session;
using TQVaultAE.Domain.Entities;

namespace TQVaultAE.Application.Contracts.Services;

/// <summary>
/// Sends items to the vaults whose affinity takes them, in the user's order: the first with room in one of its bags wins.
/// Every other item stays where it is and is reported. The moves are saved like any user move.
/// </summary>
public interface IVaultDispatchService
{
	/// <summary>
	/// Dispatches the items given, whatever they are; only worn items and loadout pieces always stay. An item goes to
	/// vaults of its own map only, so that it keeps its data, and stays when it already is in the first vault that takes it.
	/// </summary>
	/// <param name="items">The items.</param>
	/// <param name="unclaimed">The vault of the items no affinity takes; null to leave them where they are. An item some
	/// affinity takes never goes there for want of room, nor does one whose facts are unknown.</param>
	VaultDispatchOutcome Dispatch(IEnumerable<Item> items, PlayerCollection? unclaimed = null);

	/// <summary>
	/// The items of a bag to dispatch when the user asks for the whole bag: a character keeps its quest items and its
	/// life and mana potions.
	/// </summary>
	IReadOnlyList<Item> ToDispatch(SackCollection bag);

	/// <summary>Puts the items of a dispatch back where they were (<see cref="IResultsMoveService.Undo"/>).</summary>
	/// <param name="batches">The moves of the dispatch, in the order made.</param>
	ResultsMoveOutcome Undo(IReadOnlyList<ResultsMoveBatch> batches);
}
