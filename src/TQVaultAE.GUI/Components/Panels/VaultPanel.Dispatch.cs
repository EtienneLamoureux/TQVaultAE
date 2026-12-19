using TQVaultAE.GUI.Components.Buttons;
using TQVaultAE.GUI.Components.Menus;
using TQVaultAE.Presentation;

namespace TQVaultAE.GUI.Components.Panels;

/// <summary>
/// The dispatch of a bag's items to the vaults by affinity: the buttons beside the sort buttons of the character and
/// stash panels with their menu, and the entries of a vault bag's menu.
/// </summary>
public partial class VaultPanel
{
	/// <summary>What dispatches the items; null for a panel outside the main content, which dispatches nothing.</summary>
	internal IVaultDispatchHost? DispatchHost { get; set; }

	/// <summary>The dispatch buttons, each beside the sort button of the same number; none on a vault panel.</summary>
	internal IReadOnlyList<DispatchButton> DispatchButtons => this.dispatchButtons;

	private readonly List<DispatchButton> dispatchButtons = [];

	private ToolTip? dispatchToolTip;

	/// <summary>
	/// Adds a dispatch button, of the shape of the sort button of the same number (see <see cref="NewSortButton"/>),
	/// shown and hidden with it (<see cref="ShowSortButton"/>); the panel places it.
	/// </summary>
	protected void AddDispatchButton(int buttonNumber, bool rotated, bool mirrored = false)
	{
		var button = new DispatchButton(buttonNumber, rotated, this.Services, mirrored) { Visible = false };
		button.MouseDown += this.DispatchButtonClick;
		this.dispatchToolTip ??= new ToolTip(this.components);
		this.dispatchToolTip.SetToolTip(button, Resources.VaultDispatchButtonToolTip);
		this.dispatchButtons.Add(button);
		this.Controls.Add(button);
	}

	/// <summary>Shows or hides a sort button with its dispatch button.</summary>
	protected void ShowSortButton(int buttonNumber, bool visible)
	{
		this.AutoSortButtons[buttonNumber].Visible = visible;
		foreach (var button in this.dispatchButtons.Where(b => b.ButtonNumber == buttonNumber))
			button.Visible = visible;
	}

	/// <summary>A left click dispatches the bag the sort button beside sorts, a right click opens the menu.</summary>
	private void DispatchButtonClick(object? sender, MouseEventArgs e)
	{
		if (sender is not DispatchButton button)
			return;

		if (e.Button == MouseButtons.Left)
			this.DispatchBag(this.SortTarget(button));
		else if (e.Button == MouseButtons.Right)
			this.ShowDispatchMenu(button, e.Location);
	}

	/// <summary>Dispatches the items of the bag shown by <paramref name="panel"/>, without those a character keeps.</summary>
	private void DispatchBag(SackPanel panel)
	{
		if (panel.Sack is { } sack)
			this.DispatchHost?.DispatchToVaults(this.Services.VaultDispatch.ToDispatch(sack));
	}

	/// <summary>The menu of a dispatch button: undo, where the items no affinity takes go, the affinities.</summary>
	private void ShowDispatchMenu(DispatchButton button, Point location)
	{
		this.contextMenu.Items.Clear();
		this.contextMenu.ShowCheckMargin = true;
		this.contextMenu.Items.Add(new ToolStripMenuItem(Resources.VaultDispatchUndo, null, (_, _) => this.DispatchHost?.UndoDispatch())
		{
			Enabled = this.DispatchHost?.CanUndoDispatch == true,
		});
		this.contextMenu.Items.Add("-");
		this.contextMenu.Items.Add(new ToolStripMenuItem(Resources.VaultDispatchUnclaimed, null, (_, _) => this.ToggleDispatchUnclaimed())
		{
			Checked = this.USettings.DispatchUnclaimedToShownVault,
		});
		this.contextMenu.Items.Add(new ToolStripMenuItem(Resources.VaultAffinitiesMenu, null, (_, _) => this.DispatchHost?.EditVaultAffinities()));
		this.contextMenu.Show(button, location);
	}

	/// <summary>Changes where the items no affinity takes go, for every dispatch, and saves it.</summary>
	private void ToggleDispatchUnclaimed()
	{
		this.USettings.DispatchUnclaimedToShownVault = !this.USettings.DispatchUnclaimedToShownVault;
		this.USettings.Save();
	}

	/// <summary>The dispatch entries of a vault bag's menu: the bag shown, when it holds items, and the undo, when there is one.</summary>
	private void AddDispatchMenuItems()
	{
		bool dispatches = !this.BagSackPanel.ShownSack.IsEmpty;
		if (this.DispatchHost is not { } host || (!dispatches && !host.CanUndoDispatch))
			return;

		this.contextMenu.Items.Add("-");
		if (dispatches)
			this.AddMenuItem(Resources.VaultDispatchBag, (_, _) => this.DispatchBag(this.BagSackPanel));
		if (host.CanUndoDispatch)
			this.AddMenuItem(Resources.VaultDispatchUndo, (_, _) => host.UndoDispatch());
	}
}
