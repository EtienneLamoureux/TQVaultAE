using System.ComponentModel;
using ModelContextProtocol.Server;
using TQVaultAE.GUI.Dialogs;

namespace TQVaultAE.GUI.Automation;

internal static partial class AutomationTools
{
	internal static partial class DevTools
	{
		[McpServerTool(Name = "vault_affinities", Destructive = true)]
		[Description("Reads the open vault affinities dialog (open it with vault_menu(\"Vault Affinities...\")): the vaults as listed, the mode, the rule lines (control names and texts), the affinity of the selected vault, the count of items it would take, the loaded items without facts, the vaults to change, the order. First clicks, when given: link ('addCondition0', 'addRule'), pick (the value button of a condition, 'value0_1', then the entries of its menu, separated by '|', toggled), copy (a vault of 'Copy from a vault'). The other controls take set_control (listVaults, radioSimple, radioAdvanced, textMinLevel, field0_0, test0_0, value0_0 of a text), check_list_items (listKinds, listQualities, listDamage, listCharacter) and click_control (buttonUp, buttonSee, remove0_0, buttonApply, buttonOk); close_form closes it. The clicks are refused on a vault that is not a test vault.")]
		public static string VaultAffinities(
			[Description("A link of the rules to click; empty for none.")] string link = "",
			[Description("The value button of a condition, like value0_0; empty for none.")] string pick = "",
			[Description("With pick: the entries to toggle, separated by '|'.")] string values = "",
			[Description("The vault to copy the affinity of; empty for none.")] string copy = "")
			=> AutomationHost.OnUi(_ =>
			{
				var dialog = OpenDialog<VaultAffinitiesDialog>("vault affinities dialog");
				if (link.Length + pick.Length + copy.Length > 0 && !AutomationTestNames.IsTestFile(dialog.SelectedVault ?? string.Empty))
					throw new AutomationRefusedException($"'{dialog.SelectedVault}' is not a test vault.");

				if (link.Length > 0)
					dialog.AutomationLink(link);
				var menu = pick.Length > 0
					? dialog.AutomationPick(pick, values.Split('|', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
					: null;
				if (copy.Length > 0)
					dialog.AutomationCopy(copy);

				return Serialize(new { state = dialog.AutomationState(), menu });
			});
	}
}
