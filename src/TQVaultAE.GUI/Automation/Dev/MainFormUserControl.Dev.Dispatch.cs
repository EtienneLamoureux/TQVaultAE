using TQVaultAE.GUI.Automation;

namespace TQVaultAE.GUI.Views;

/// <summary>Debug access to the dispatch entry of the vault tools menu.</summary>
public partial class MainFormUserControl
{
	/// <summary>Clicks the entry at once, where the menu's own click runs after the call returns.</summary>
	internal void AutomationDispatchVault()
	{
		this.PrepareVaultMenu();
		if (this.vaultDispatchItem?.Enabled != true)
			throw new AutomationRefusedException("The vault shown is empty.");
		this.vaultDispatchItem.PerformClick();
	}
}
