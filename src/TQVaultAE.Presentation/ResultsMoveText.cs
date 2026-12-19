using System.Globalization;
using TQVaultAE.Application.Results;
using TQVaultAE.Domain.Entities;

namespace TQVaultAE.Presentation;

/// <summary>
/// Texts of the results window's <i>Move To</i> and <i>Undo</i>: the bag names and the report of what moved and what
/// stayed.
/// </summary>
public static class ResultsMoveText
{
	/// <summary>The name of a vault bag as a target: the vault and the bag number shown on its button (1-based).</summary>
	/// <param name="vault">The vault's name.</param>
	/// <param name="bag">The bag, 0-based.</param>
	public static string VaultBag(string vault, int bag)
		=> string.Format(CultureInfo.CurrentCulture, Resources.ResultsMoveVaultBag, vault, bag + 1);

	/// <summary>Why an item stayed.</summary>
	public static string Reason(ResultsMoveSkip reason) => reason switch
	{
		ResultsMoveSkip.NoRoom => Resources.ResultsSkipNoRoom,
		ResultsMoveSkip.ReadOnly => Resources.ResultsSkipReadOnly,
		ResultsMoveSkip.EquipmentLocked => string.Format(CultureInfo.CurrentCulture, Resources.ResultsSkipEquipmentLocked, Resources.SettingsPlayerReadonly),
		ResultsMoveSkip.NotAccepted => Resources.ResultsSkipNotAccepted,
		ResultsMoveSkip.NotFound => Resources.ResultsSkipNotFound,
		ResultsMoveSkip.AlreadyThere => Resources.ResultsSkipAlreadyThere,
		ResultsMoveSkip.TargetReadOnly => Resources.ResultsSkipTargetReadOnly,
		ResultsMoveSkip.LoadoutNotWritten => Resources.ResultsSkipLoadoutNotWritten,
		ResultsMoveSkip.NoAffinity => Resources.ResultsSkipNoAffinity,
		ResultsMoveSkip.OtherMap => Resources.ResultsSkipOtherMap,
		ResultsMoveSkip.UnknownRecord => Resources.ResultsSkipUnknownRecord,
		ResultsMoveSkip.Worn => Resources.ResultsSkipWorn,
		_ => throw new ArgumentOutOfRangeException(nameof(reason), reason, null),
	};

	/// <summary>
	/// The report of a move ("3 item(s) moved to Transfer Stash. Not moved (2): no room: Ring, Sword.") or of an undo
	/// ("3 item(s) put back."): the count done, then the items that stayed, grouped by reason.
	/// </summary>
	/// <param name="outcome">What the move or undo did.</param>
	/// <param name="target">The bag moved to; null for an undo.</param>
	/// <param name="nameOf">The name the results show for an item.</param>
	public static string Report(ResultsMoveOutcome outcome, string? target, Func<Item, string> nameOf)
	{
		var culture = CultureInfo.CurrentCulture;
		string done = target is null
			? string.Format(culture, Resources.ResultsUndone, outcome.Done.Count)
			: string.Format(culture, Resources.ResultsMoved, outcome.Done.Count, target);
		return WithStayed(done, outcome.Skipped, target is null ? Resources.ResultsNotPutBack : Resources.ResultsNotMoved, nameOf);
	}

	/// <summary>
	/// The report of a dispatch to the vaults, on one line ("3 item(s) moved: Rings (2), Relics (1). Not moved (7): no
	/// affinity (6); no room (1)."): what each vault took, the first ones only, then how many items stayed and
	/// why. Their names would not fit: they are still in the bag shown.
	/// </summary>
	public static string DispatchReport(VaultDispatchOutcome outcome)
		=> WithCounts(outcome.Taken.Count == 0
			? Resources.VaultDispatchedNone
			: string.Format(CultureInfo.CurrentCulture, Resources.VaultDispatched, outcome.Moves.Done.Count, TakenBy(outcome.Taken))
			, outcome.Moves.Skipped, Resources.ResultsNotMoved);

	/// <summary>The report of the undo of a dispatch, on one line, like <see cref="DispatchReport"/>.</summary>
	public static string UndoReport(ResultsMoveOutcome outcome)
		=> WithCounts(string.Format(CultureInfo.CurrentCulture, Resources.ResultsUndone, outcome.Done.Count), outcome.Skipped, Resources.ResultsNotPutBack);

	/// <summary>The vaults a dispatch report names.</summary>
	private const int DispatchVaults = 3;

	private static string TakenBy(IReadOnlyList<VaultDispatchTaken> taken)
	{
		string names = string.Join(", ", taken.Take(DispatchVaults).Select(t => $"{t.Vault} ({t.Items.Count})"));
		return taken.Count > DispatchVaults ? string.Format(CultureInfo.CurrentCulture, Resources.VaultDispatchMore, names, taken.Count - DispatchVaults) : names;
	}

	private static string WithCounts(string done, IReadOnlyList<ResultsMoveSkipped> skipped, string stayedFormat)
	{
		if (skipped.Count == 0)
			return done;

		var reasons = skipped.GroupBy(s => s.Reason).ToList();
		string texts = reasons.Count == 1
			? Reason(reasons[0].Key)
			: string.Join("; ", reasons.OrderByDescending(g => g.Count()).Select(g => $"{Reason(g.Key)} ({g.Count()})"));
		return $"{done} {string.Format(CultureInfo.CurrentCulture, stayedFormat, skipped.Count, texts)}";
	}

	private static string WithStayed(string done, IReadOnlyList<ResultsMoveSkipped> skipped, string stayedFormat, Func<Item, string> nameOf)
	{
		if (skipped.Count == 0)
			return done;

		var culture = CultureInfo.CurrentCulture;
		string reasons = string.Join("; ", skipped
			.GroupBy(s => s.Reason)
			.Select(g => string.Format(culture, Resources.ResultsSkipReason, Reason(g.Key), string.Join(", ", g.Select(s => nameOf(s.Item))))));
		return $"{done} {string.Format(culture, stayedFormat, skipped.Count, reasons)}";
	}
}
