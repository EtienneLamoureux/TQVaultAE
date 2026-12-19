using System.ComponentModel;
using ModelContextProtocol.Server;
using TQVaultAE.Presentation;

namespace TQVaultAE.GUI.Automation;

internal static partial class AutomationTools
{
	internal static partial class DevTools
	{
		[McpServerTool(Name = "vault_dispatch", Destructive = true)]
		[Description("Left-clicks the dispatch button of a panel (player, playerBag, stash), which sends the bag's items to the vaults whose affinity takes them (see vault_affinities); on a vault panel, clicks the bag menu's 'Dispatch by Affinity'. wholeVault clicks the vault tools menu's 'Dispatch Whole Vault by Affinity' instead. With x and y, dispatches that item, or the selection holding it, with the click shortcut. undo undoes the last dispatch. menu right-clicks the button and reads its menu, or clicks the entry given. Returns the report, the count each vault took and the items that stayed with the reason. Test data only: the source and every vault with an affinity must be test files (a shared stash: run on a copy of the saves, TQVAULT_MY_GAMES).")]
		public static string VaultDispatch(
			[Description("Panel id (vault, secondaryVault, player, playerBag, stash); not used by undo.")] string panel = "",
			[Description("Cell column of a single item; -1 for the whole bag.")] int x = -1,
			[Description("Cell row of a single item; -1 for the whole bag.")] int y = -1,
			[Description("Undoes the last dispatch.")] bool undo = false,
			[Description("Entry of the button's menu to click, '?' to only read it; empty to dispatch.")] string menu = "",
			[Description("Shows the button's tool tip for 5 s and returns its text.")] bool hover = false,
			[Description("Dispatches every bag of the vault shown (panel vault).")] bool wholeVault = false)
			=> AutomationHost.OnUi(form =>
			{
				var services = form.Services;
				var main = form.AutomationMainView;
				RequireNoDrag(form, "An item is being dragged: use cancel_drag first.");

				if (undo)
				{
					if (!main.CanUndoDispatch)
						throw new AutomationRefusedException("No dispatch to undo.");
					main.UndoDispatch();
					return Serialize(new { report = main.LastDispatchReport });
				}

				var (target, container) = AutomationPanels.ResolveContainer(form, panel, "dispatch");
				if (hover)
					return Serialize(new { panel, toolTip = container.AutomationDispatchHover(target) });
				if (menu.Length > 0)
				{
					var (entries, clicked) = container.AutomationDispatchMenu(target, menu == "?" ? null : MenuPath(menu));
					return Serialize(new { panel, entries, clicked });
				}

				if (wholeVault && container != main.VaultPanel)
					throw new AutomationRefusedException("wholeVault needs the panel vault.");

				var sack = target.Sack ?? throw new AutomationRefusedException("This panel shows no bag.");
				// The stash panel's tabs lie in the save folder: free to change when it is a copy.
				var sources = panel.Equals("stash", StringComparison.OrdinalIgnoreCase) && AutomationTestNames.SavesAreACopy
					? []
					: sack.Select(i => i.Place.Name);
				var names = sources.Concat(services.VaultAffinities.AttractingVaults().Select(v => v.PlayerName));
				if (form.AutomationSettings.DispatchUnclaimedToShownVault)
					names = names.Append(main.VaultPanel.Player?.PlayerName ?? string.Empty);
				if (names.Where(name => !string.IsNullOrEmpty(name)).FirstOrDefault(name => !AutomationTestNames.IsTestFile(name)) is { } real)
					throw new AutomationRefusedException($"'{real}' is not test data ({AutomationTestNames.Accepted}).");

				if (wholeVault)
				{
					main.AutomationDispatchVault();
				}
				else if (x < 0)
				{
					container.AutomationDispatchClick(target);
				}
				else
				{
					var gesture = services.KeyBinds.Get(Application.KeyBinds.KeyBindAction.DispatchClick);
					if (gesture.Count == 0)
						throw new AutomationRefusedException("The dispatch click has no shortcut.");
					if (target.AutomationFindItem(new Point(x, y)) is null)
						throw new AutomationRefusedException($"No item at {x}, {y}.");
					target.AutomationModifierClick(new Point(x, y), AutomationInput.ModifierKeys(gesture[0].Modifiers));
					ReleaseCursor(target);
				}

				var outcome = main.LastDispatch;
				return Serialize(new
				{
					report = main.LastDispatchReport,
					taken = outcome?.Taken.Select(t => new { vault = t.Vault, count = t.Items.Count }),
					stayed = outcome?.Moves.Skipped.GroupBy(s => s.Reason).ToDictionary(g => g.Key.ToString(), g => g.Count()),
				});
			});
	}
}
