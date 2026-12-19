using TQVaultAE.Application.Affinity;
using TQVaultAE.Application.Contracts.Services;
using TQVaultAE.Application.Results;
using TQVaultAE.Application.Session;
using TQVaultAE.Domain.Actions;
using TQVaultAE.Domain.Entities;

namespace TQVaultAE.Services;

/// <inheritdoc cref="IVaultDispatchService"/>
public class VaultDispatchService(IVaultAffinityService affinities, IResultsMoveService moves) : IVaultDispatchService
{
	/// <inheritdoc/>
	public VaultDispatchOutcome Dispatch(IEnumerable<Item> items, PlayerCollection? unclaimed = null)
	{
		var vaults = affinities.AttractingVaults();
		var skipped = new List<ResultsMoveSkipped>();
		var taken = new List<VaultDispatchTaken>();
		var outcomes = new List<ResultsMoveOutcome>();

		// The items still to place, each with its facts and why it has no place so far.
		var waiting = new List<Waiting>();
		foreach (var item in items.Distinct<Item>(ReferenceEqualityComparer.Instance))
		{
			if (item.Place.SackType is SackType.Equipment or SackType.Loadout)
				skipped.Add(new(item, ResultsMoveSkip.Worn));
			else if (affinities.FactsOf(item) is { } facts)
				waiting.Add(new(item, facts));
			else
				skipped.Add(new(item, ResultsMoveSkip.UnknownRecord));
		}

		// The largest first: the small ones fill the holes left.
		waiting = [.. waiting.OrderByDescending(w => w.Item.Width * w.Item.Height)];

		foreach (var vault in vaults)
			Offer(vault, [.. waiting.Where(w => vault.Affinity!.Matches(w.Facts))]);

		if (unclaimed is not null)
			Offer(unclaimed, [.. waiting.Where(w => w.Reason == ResultsMoveSkip.NoAffinity)]);

		skipped.AddRange(waiting.Select(w => new ResultsMoveSkipped(w.Item, w.Reason)));
		return new(taken, Merge(outcomes, skipped), [.. outcomes.Select(o => o.Batch).OfType<ResultsMoveBatch>()]);

		// Places the items in the bags of a vault; those it has no room for wait for the next vault.
		void Offer(PlayerCollection vault, List<Waiting> offered)
		{
			foreach (var other in offered.Where(w => !SameMap(w.Item, vault)).ToList())
			{
				offered.Remove(other);
				if (other.Reason == ResultsMoveSkip.NoAffinity)
					other.Reason = ResultsMoveSkip.OtherMap;
			}

			// Already in the vault that takes it
			foreach (var there in offered.Where(w => w.Item.Place.SackType == SackType.Vault
				&& string.Equals(w.Item.Place.Path, vault.PlayerFile, StringComparison.OrdinalIgnoreCase)).ToList())
			{
				Leave(there, ResultsMoveSkip.AlreadyThere);
				offered.Remove(there);
			}

			var placed = new List<Item>();
			for (int bag = 0; bag < vault.NumberOfSacks && offered.Count > 0; bag++)
			{
				if (moves.VaultTarget(vault, bag, SackLayout.VaultBagSize) is not { } target)
					continue;

				var outcome = moves.Move([.. offered.Select(w => w.Item)], target);
				outcomes.Add(outcome);
				placed.AddRange(outcome.Done);

				var done = new HashSet<Item>(outcome.Done, ReferenceEqualityComparer.Instance);
				waiting.RemoveAll(w => done.Contains(w.Item));
				offered.RemoveAll(w => done.Contains(w.Item));

				// The item itself cannot leave: no other bag will change that.
				var refused = outcome.Skipped.Where(s => s.Reason is not (ResultsMoveSkip.NoRoom or ResultsMoveSkip.TargetReadOnly))
					.ToDictionary(s => s.Item, s => s.Reason, (IEqualityComparer<Item>)ReferenceEqualityComparer.Instance);
				foreach (var stays in offered.Where(w => refused.ContainsKey(w.Item)).ToList())
				{
					Leave(stays, refused[stays.Item]);
					offered.Remove(stays);
				}
			}

			foreach (var left in offered)
				left.Reason = ResultsMoveSkip.NoRoom;

			if (placed.Count > 0)
				taken.Add(new(vault.PlayerName, placed));
		}

		void Leave(Waiting item, ResultsMoveSkip reason)
		{
			waiting.Remove(item);
			skipped.Add(new(item.Item, reason));
		}
	}

	/// <inheritdoc/>
	public IReadOnlyList<Item> ToDispatch(SackCollection bag)
		=> [.. bag.Where(item => !string.IsNullOrEmpty(item.BaseItemId?.Raw)
			&& !(item.Place.SackType == SackType.Player && (item.IsQuestItem || (item.IsPotion && !item.IsMysticalPotion))))];

	/// <inheritdoc/>
	public ResultsMoveOutcome Undo(IReadOnlyList<ResultsMoveBatch> batches)
	{
		// The last move first: each finds the places as it left them.
		var undone = batches.Reverse().Select(moves.Undo).ToList();
		return Merge(undone, undone.SelectMany(o => o.Skipped));
	}

	/// <summary>The vault has the map the item was read with: the item keeps its data there.</summary>
	private static bool SameMap(Item item, PlayerCollection vault)
		=> string.Equals(item.ContainerMod ?? string.Empty, string.IsNullOrWhiteSpace(vault.Mod) ? string.Empty : vault.Mod, StringComparison.OrdinalIgnoreCase);

	private static ResultsMoveOutcome Merge(IReadOnlyList<ResultsMoveOutcome> outcomes, IEnumerable<ResultsMoveSkipped> skipped)
		=> new([.. outcomes.SelectMany(o => o.Done)]
			, [.. skipped]
			, [.. outcomes.SelectMany(o => o.ReadAgain)]
			, [.. outcomes.SelectMany(o => o.NoRoom)]
			, [.. outcomes.SelectMany(o => o.Wearers).Distinct()]
			, [.. outcomes.SelectMany(o => o.LoadoutsChanged).Distinct()]
			, null)
		{
			ChangedSacks = [.. outcomes.SelectMany(o => o.ChangedSacks).Distinct()],
		};

	/// <summary>An item without a place yet, and why.</summary>
	private sealed class Waiting(Item item, ItemFacts facts)
	{
		public Item Item { get; } = item;
		public ItemFacts Facts { get; } = facts;
		public ResultsMoveSkip Reason { get; set; } = ResultsMoveSkip.NoAffinity;
	}
}
