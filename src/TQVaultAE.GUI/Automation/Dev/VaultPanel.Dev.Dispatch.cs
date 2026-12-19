using TQVaultAE.GUI.Automation;

namespace TQVaultAE.GUI.Components.Panels;

/// <summary>Debug access to the dispatch buttons and the dispatch entry of a vault bag's menu.</summary>
public partial class VaultPanel
{
	/// <summary>Left-clicks the dispatch button of <paramref name="target"/>; on a vault, clicks the entry of its bag's menu.</summary>
	internal void AutomationDispatchClick(SackPanel target)
	{
		if (this.dispatchButtons.Count > 0)
		{
			var button = this.DispatchButtonOf(target);
			this.DispatchButtonClick(button, AutomationInput.CenterClick(button, MouseButtons.Left));
			return;
		}

		this.contextMenu.Items.Clear();
		var bag = this.BagButtons[this.CurrentBag];
		this.BagButtonClick(bag, AutomationInput.CenterClick(bag, MouseButtons.Right));
		var entry = this.contextMenu.Items.Cast<ToolStripItem>().FirstOrDefault(i => i.Text == Presentation.Resources.VaultDispatchBag);
		this.contextMenu.Close();
		(entry ?? throw new AutomationRefusedException("This bag's menu has no dispatch entry.")).PerformClick();
	}

	/// <summary>Shows the tool tip of the dispatch button of <paramref name="target"/> under it, as when the mouse rests there; returns its text.</summary>
	internal string? AutomationDispatchHover(SackPanel target)
	{
		var button = this.DispatchButtonOf(target);
		string? text = this.dispatchToolTip?.GetToolTip(button);
		this.dispatchToolTip?.Show(text, button, 0, button.Height, 5000);
		return text;
	}

	/// <summary>Right-clicks the dispatch button of <paramref name="target"/>, reads its menu, and clicks <paramref name="path"/> later.</summary>
	internal (IReadOnlyList<AutomationMenuEntry> Entries, string? Clicked) AutomationDispatchMenu(SackPanel target, IReadOnlyList<string>? path)
	{
		var button = this.DispatchButtonOf(target);
		this.DispatchButtonClick(button, AutomationInput.CenterClick(button, MouseButtons.Right));
		try
		{
			var entries = AutomationMenus.Describe(this.contextMenu.Items);
			string? clicked = path is { Count: > 0 } ? AutomationMenus.ClickLater(this, this.contextMenu, path) : null;
			return (entries, clicked);
		}
		finally
		{
			this.contextMenu.Close();
		}
	}
}
