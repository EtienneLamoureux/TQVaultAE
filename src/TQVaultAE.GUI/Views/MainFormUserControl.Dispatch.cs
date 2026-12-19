using TQVaultAE.Application.Results;
using TQVaultAE.Domain.Entities;
using TQVaultAE.GUI.Components.Panels;
using TQVaultAE.GUI.Components.Scaling;
using TQVaultAE.GUI.Infrastructure;
using TQVaultAE.GUI.Tooltips;
using TQVaultAE.Presentation;

namespace TQVaultAE.GUI.Views;

/// <summary>
/// The dispatch of items to the vaults by affinity, asked by a dispatch button, the menu of a vault or of its bag, or the click shortcut.
/// </summary>
public partial class MainFormUserControl : IVaultDispatchHost
{
	/// <summary>The dispatches made since the start, to undo them one by one, the last first.</summary>
	private readonly Stack<IReadOnlyList<ResultsMoveBatch>> dispatchHistory = [];

	/// <summary>What the last dispatch did, for the automation.</summary>
	internal VaultDispatchOutcome? LastDispatch { get; private set; }

	/// <summary>The report of the last dispatch or undo, for the automation.</summary>
	internal string LastDispatchReport { get; private set; } = string.Empty;

	/// <inheritdoc/>
	public bool CanUndoDispatch => this.dispatchHistory.Count > 0;

	/// <inheritdoc/>
	public void DispatchToVaults(IReadOnlyList<Item> items)
	{
		if (!this.ReadyForResultsMove())
			return;

		VaultDispatchOutcome outcome;
		using (new WaitCursor(this)) // The vaults with an affinity are read now, those not read yet.
			outcome = this.Services.VaultDispatch.Dispatch(items, this.Services.Settings.DispatchUnclaimedToShownVault ? this.vaultPanel.Player : null);

		this.LastDispatch = outcome;
		if (outcome.Batches.Count > 0)
			this.dispatchHistory.Push(outcome.Batches);

		this.AfterDispatch(outcome.Moves, ResultsMoveText.DispatchReport(outcome), warn: outcome.Moves.Skipped.Any(s => s.Reason == ResultsMoveSkip.NoRoom));
	}

	/// <summary>Dispatches the items of every bag of the vault shown, as one dispatch to undo.</summary>
	private void DispatchVaultShown()
	{
		if (this.vaultPanel.Vault is { } vault)
			this.DispatchToVaults([.. vault.SelectMany(this.Services.VaultDispatch.ToDispatch)]);
	}

	/// <inheritdoc/>
	public void UndoDispatch()
	{
		if (!this.CanUndoDispatch || !this.ReadyForResultsMove())
			return;

		var outcome = this.Services.VaultDispatch.Undo(this.dispatchHistory.Pop());
		this.AfterDispatch(outcome, ResultsMoveText.UndoReport(outcome), warn: outcome.Skipped.Count > 0);
	}

	/// <inheritdoc/>
	void IVaultDispatchHost.EditVaultAffinities() => this.EditVaultAffinities();

	private void AfterDispatch(ResultsMoveOutcome outcome, string report, bool warn)
	{
		// The selection and the tool tip may be those of items that left.
		foreach (var panel in this.AllSackPanels)
			panel.ClearSelectedItems();
		ItemTooltip.HideTooltip();

		this.ResultsMoved(outcome);

		this.LastDispatchReport = report;
		this.Services.UIService.NotifyUser(report, warn ? TQColor.Yellow : TQColor.Turquoise);
	}
}
