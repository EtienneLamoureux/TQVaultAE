using TQVaultAE.GUI.Automation;

namespace TQVaultAE.GUI.Dialogs;

/// <summary>Debug access to the vault affinities dialog: its state, its links and its menus.</summary>
internal sealed partial class VaultAffinitiesDialog
{
	/// <summary>The dialog as shown, with the affinities it would save.</summary>
	internal object AutomationState() => new
	{
		vaults = this.listVaults.Items.Cast<string>(),
		selected = this.SelectedVault,
		mode = this.radioAdvanced.Checked ? "advanced" : "simple",
		canBeSimple = this.radioSimple.Enabled,
		listToolTip = this.toolTip.GetToolTip(this.listCharacter),
		hint = this.labelHint.Text,
		rules = this.rulesPanel.Visible
			? this.rulesPanel.Controls.Cast<Control>().SelectMany(table => table.Controls.Cast<Control>()).Select(c => new { c.Name, text = c.Text })
			: null,
		affinity = this.Draft?.Affinity,
		count = this.labelCount.Text,
		items = this.items?.Count,
		itemsWithoutFacts = this.items?.Where(item => item.Facts is null)
			.GroupBy(item => item.Result.Item.BaseItemId?.Raw).OrderByDescending(group => group.Count()).Take(20).Select(group => $"{group.Count()} x {group.Key}"),
		itemsWithoutFactsCount = this.items?.Count(item => item.Facts is null),
		changed = this.edit.Changed,
		order = this.edit.Order,
		okEnabled = this.buttonOk.Enabled,
	};

	/// <summary>Clicks a link of the rules (<c>addCondition0</c>, <c>addRule</c>).</summary>
	internal void AutomationLink(string name)
	{
		if (this.rulesPanel.Controls.Find(name, true).FirstOrDefault() is not LinkLabel link || !this.rulesPanel.Visible)
			throw new AutomationRefusedException($"No link '{name}' in the rules shown.");

		((IButtonControl)link).PerformClick();
	}

	/// <summary>Opens the values of a condition (<c>value0_1</c>) and clicks entries of the menu, which must stay open.</summary>
	/// <returns>The entries after the clicks, the ticked ones starting with <c>+</c>.</returns>
	internal IReadOnlyList<string> AutomationPick(string name, IEnumerable<string> entries)
	{
		if (this.rulesPanel.Controls.Find(name, true).FirstOrDefault() is not Button pick || !this.rulesPanel.Visible)
			throw new AutomationRefusedException($"No condition value '{name}' to pick in the rules shown.");

		pick.PerformClick();
		try
		{
			foreach (var text in entries)
			{
				if (!this.valuesMenu.Visible)
					throw new AutomationRefusedException("The menu closed after a click.");
				Entry(this.valuesMenu, text).PerformClick();
			}
			return [.. this.valuesMenu.Items.OfType<ToolStripMenuItem>().Select(item => (item.Checked ? "+" : "") + item.Text)];
		}
		finally
		{
			this.valuesMenu.Close();
		}
	}

	/// <summary>Opens <i>Copy from a vault</i> and clicks a vault.</summary>
	internal void AutomationCopy(string vault)
	{
		this.buttonCopy.PerformClick();
		Entry(this.copyMenu, vault).PerformClick();
	}

	private static ToolStripItem Entry(ContextMenuStrip menu, string text)
		=> menu.Items.Cast<ToolStripItem>().FirstOrDefault(item => string.Equals(item.Text, text, StringComparison.OrdinalIgnoreCase))
			?? throw new AutomationRefusedException($"No entry '{text}'. Entries: {string.Join(", ", menu.Items.Cast<ToolStripItem>().Select(item => item.Text))}");
}
