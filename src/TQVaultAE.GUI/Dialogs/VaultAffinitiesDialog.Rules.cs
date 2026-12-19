using System.Globalization;
using TQVaultAE.Application.Affinity;
using TQVaultAE.Application.Contracts.Services;
using TQVaultAE.Domain.Entities;
using TQVaultAE.GUI.Components.Character;
using TQVaultAE.GUI.Components.Menus;
using TQVaultAE.Presentation;

namespace TQVaultAE.GUI.Dialogs;

/// <summary>
/// The rules of an affinity: one line per condition (field, test, value), made again when a line comes, goes or changes
/// its field.
/// </summary>
internal sealed partial class VaultAffinitiesDialog
{
	private static readonly Color RowBack = Color.FromArgb(30, 26, 18);

	/// <summary>The values to pick of a condition, ticked; stays open while the user ticks them.</summary>
	private readonly ContextMenuStrip valuesMenu = new() { ShowCheckMargin = true, ShowImageMargin = false };

	/// <summary>An entry of a drop-down list, shown by its name.</summary>
	private sealed record Choice<T>(T Value, string Text)
	{
		public override string ToString() => this.Text;
	}

	/// <summary>
	/// Makes the lines of the rules. Their sizes are in pixels of the window's DPI: Windows Forms scales the window when it
	/// loads, before any line is made.
	/// </summary>
	private void ShowRules()
	{
		var scroll = this.rulesPanel.AutoScrollPosition;
		this.rulesPanel.SuspendLayout();
		foreach (var old in this.rulesPanel.Controls.Cast<Control>().ToList())
			old.Dispose();

		if (this.Draft is { IsAdvanced: true } draft)
			this.rulesPanel.Controls.Add(this.NewRules(draft));

		this.rulesPanel.ResumeLayout();
		this.rulesPanel.AutoScrollPosition = new Point(-scroll.X, -scroll.Y);
	}

	private int Scaled(int value) => (int)Math.Round(value * this.ScaledZoom * this.DeviceDpi / 96F);

	private TableLayoutPanel NewRules(AffinityDraft draft)
	{
		var table = NewGrid(4);
		table.BackColor = Color.Black;
		table.Padding = new Padding(this.Scaled(4));
		table.SuspendLayout();
		for (int i = 0; i < draft.Rules.Count; i++)
		{
			var rule = draft.Rules[i];
			if (i > 0)
				AddWhole(new Label() { Name = $"labelOr{i}", Text = Resources.VaultAffinitiesOr, AutoSize = true, ForeColor = Color.Gold }, 0);

			for (int j = 0; j < rule.Count; j++)
				this.AddCondition(table, rule, j, $"{i}_{j}");

			AddWhole(this.NewLink($"addCondition{i}", Resources.VaultAffinitiesAddCondition, () => rule.Add(new())), 20);
		}
		AddWhole(this.NewLink("addRule", Resources.VaultAffinitiesAddRule, () => draft.Rules.Add([new()])), 0);
		table.ResumeLayout();
		return table;

		void AddWhole(Control control, int indent)
		{
			control.Margin = new Padding(this.Scaled(indent), this.Scaled(3), 0, this.Scaled(3));
			table.Controls.Add(control);
			table.SetColumnSpan(control, 4);
		}
	}

	private void AddCondition(TableLayoutPanel table, List<AffinityConditionEdit> rule, int index, string suffix)
	{
		var condition = rule[index];

		var field = this.NewDropDown($"field{suffix}", 275, Enum.GetValues<AffinityField>().Select(value => new Choice<AffinityField>(value, AffinityText.Field(value))), condition.Field);
		field.Margin = new Padding(this.Scaled(20), this.Scaled(2), this.Scaled(4), this.Scaled(2));
		field.SelectionChangeCommitted += (_, _) =>
		{
			condition.ChangeField(((Choice<AffinityField>)field.SelectedItem!).Value);
			this.ShowRulesLater();
		};

		var test = this.NewDropDown($"test{suffix}", 140, AffinityConditionEdit.Tests(condition.Field).Select(value => new Choice<AffinityTest>(value, AffinityText.Test(condition.Field, value))), condition.Test);
		var value = this.NewValue(condition, $"value{suffix}");
		test.SelectionChangeCommitted += (_, _) =>
		{
			if (condition.ChangeTest(((Choice<AffinityTest>)test.SelectedItem!).Value))
			{
				this.ShowRulesLater();
				return;
			}
			MarkIncomplete(value, condition);
			this.AffinityChanged();
		};

		var remove = new Button()
		{
			Name = $"remove{suffix}",
			Text = "✕",
			BackColor = RowBack,
			FlatStyle = FlatStyle.Flat,
			ForeColor = TQColor.Silver.Color(),
			Margin = new Padding(this.Scaled(4), this.Scaled(2), 0, this.Scaled(2)),
			Size = new Size(field.Height, field.Height),
			UseVisualStyleBackColor = false,
		};
		remove.FlatAppearance.BorderSize = 0;
		remove.Click += (_, _) =>
		{
			rule.Remove(condition);
			// A rule left without a condition goes too, unless it is the only one
			if (rule.Count == 0 && this.Draft is { Rules.Count: > 1 } draft)
				draft.Rules.Remove(rule);
			this.ShowRulesLater();
		};
		this.toolTip.SetToolTip(remove, Resources.VaultAffinitiesRemoveCondition);

		table.Controls.AddRange([field, test, value, remove]);
	}

	private ComboBox NewDropDown<T>(string name, int width, IEnumerable<Choice<T>> choices, T selected)
	{
		var combo = new ComboBox()
		{
			Name = name,
			DropDownStyle = ComboBoxStyle.DropDownList,
			Margin = new Padding(0, this.Scaled(2), this.Scaled(4), this.Scaled(2)),
			MaxDropDownItems = 20,
			Width = this.Scaled(width),
		};
		DarkComboBox.Apply(combo);
		DarkComboBox.FitHeight(combo, this.Scaled(26));
		combo.Items.AddRange([.. choices]);
		combo.SelectedItem = combo.Items.OfType<Choice<T>>().FirstOrDefault(choice => EqualityComparer<T>.Default.Equals(choice.Value, selected));
		return combo;
	}

	/// <summary>The value of a condition: a number, a text, or a button opening the values or the records to pick.</summary>
	private Control NewValue(AffinityConditionEdit condition, string name)
	{
		int width = this.Scaled(255);
		Control control;
		var choices = AffinityConditionEdit.Choices(condition.Field);
		if (choices.Count > 0 || condition.PicksRecords)
		{
			var pick = new Button()
			{
				Name = name,
				AutoEllipsis = true,
				FlatStyle = FlatStyle.Flat,
				Size = new Size(width, this.Scaled(26) + 2),
				TextAlign = ContentAlignment.MiddleLeft,
				UseMnemonic = false,
				UseVisualStyleBackColor = false,
			};
			pick.FlatAppearance.BorderSize = 0;
			pick.Click += (_, _) =>
			{
				if (condition.PicksRecords)
					this.PickRecords(pick, condition);
				else
					this.OpenValues(pick, condition, choices);
			};
			this.ShowPicked(pick, condition);
			control = pick;
		}
		else
		{
			bool isNumber = AffinityConditionEdit.IsNumber(condition.Field);
			TextBox box = isNumber ? NewNumberBox(name, this.Scaled(60)) : new() { Name = name, Width = width };
			box.Font = this.Font;
			box.BorderStyle = BorderStyle.FixedSingle;
			box.Text = isNumber ? condition.Number?.ToString(CultureInfo.InvariantCulture) : string.Join("; ", condition.Values);
			box.TextChanged += (_, _) =>
			{
				if (isNumber)
					condition.Number = NumberOf(box);
				else
					condition.Values = box.Text.Split(';', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
				MarkIncomplete(box, condition);
				this.AffinityChanged();
			};
			if (!isNumber)
				this.toolTip.SetToolTip(box, Resources.VaultAffinitiesValuesTT);
			control = box;
		}

		control.Anchor = AnchorStyles.Left;
		control.ForeColor = Color.White;
		control.Margin = new Padding(0, this.Scaled(2), 0, this.Scaled(2));
		MarkIncomplete(control, condition);
		return control;
	}

	/// <summary>A value missing has a red background.</summary>
	private static void MarkIncomplete(Control value, AffinityConditionEdit condition)
		=> value.BackColor = condition.ToCondition() is null ? Color.FromArgb(90, 20, 20) : DarkComboBox.Back;

	private void ShowPicked(Button pick, AffinityConditionEdit condition)
	{
		var names = this.PickedNames(condition);
		pick.Text = names.Count == 0 ? Resources.VaultAffinitiesChoose : string.Join(", ", names);
		this.toolTip.SetToolTip(pick, names.Count == 0 ? null : ToolTipOf(names));
	}

	/// <summary>The names of the values picked; the records of one name (the strengths of an affix) come once, counted.</summary>
	private IReadOnlyList<string> PickedNames(AffinityConditionEdit condition)
		=> condition.PicksRecords
			? [.. condition.Values.Select(this.Services.RecordChoices.NameOf).GroupBy(name => name).Select(same => same.Count() > 1 ? $"{same.Key} ×{same.Count()}" : same.Key)]
			: [.. condition.Values.Select(value => this.TextOf(value))];

	/// <summary>One name a line, the first ones of a long list.</summary>
	private static string ToolTipOf(IReadOnlyList<string> names)
	{
		const int Lines = 25;
		return string.Join(Environment.NewLine, names.Count > Lines ? [.. names.Take(Lines), $"… (+{names.Count - Lines})"] : names);
	}

	/// <summary>Opens the records the field can have, and takes those ticked.</summary>
	private void PickRecords(Button pick, AffinityConditionEdit condition)
	{
		using var dialog = this.Services.Forms.Create<RecordPickerDialog>();
		dialog.Field = condition.Field;
		dialog.Values = condition.Values;
		dialog.LoadedItems = this.items;
		if (dialog.ShowDialog(this) != DialogResult.OK)
			return;

		condition.Values = dialog.Values;
		this.ShowPicked(pick, condition);
		MarkIncomplete(pick, condition);
		this.AffinityChanged();
	}

	/// <summary>Opens the values to pick under <paramref name="pick"/>; those of the file that are not offered (a pattern) stay, ticked.</summary>
	private void OpenValues(Button pick, AffinityConditionEdit condition, IReadOnlyList<string> choices)
	{
		this.valuesMenu.Items.Clear();
		MenuStyle.Apply(this.valuesMenu, this.FontService, this.UIService.FontZoom);
		string[] others = [.. condition.Values.Except(choices, StringComparer.OrdinalIgnoreCase)];
		foreach (var value in choices.Concat(others))
		{
			var entry = new ToolStripMenuItem(this.TextOf(value).Replace("&", "&&"))
			{
				Checked = condition.Values.Contains(value, StringComparer.OrdinalIgnoreCase),
				CheckOnClick = true,
				Tag = value,
			};
			entry.CheckedChanged += (_, _) =>
			{
				condition.Values = [.. this.valuesMenu.Items.OfType<ToolStripMenuItem>().Where(item => item.Checked).Select(item => (string)item.Tag!)];
				this.ShowPicked(pick, condition);
				MarkIncomplete(pick, condition);
				this.AffinityChanged();
			};
			this.valuesMenu.Items.Add(entry.StyledLike(this.valuesMenu));
		}
		this.valuesMenu.Show(pick, new Point(0, pick.Height));
	}

	/// <summary>A line of text that adds something to the rules.</summary>
	private LinkLabel NewLink(string name, string text, Action add)
	{
		var link = new LinkLabel()
		{
			Name = name,
			ActiveLinkColor = Color.White,
			AutoSize = true,
			LinkBehavior = LinkBehavior.HoverUnderline,
			LinkColor = TQColor.Yellow.Color(),
			Text = text,
		};
		link.LinkClicked += (_, _) =>
		{
			add();
			this.ShowRulesLater();
		};
		return link;
	}

	/// <summary>Makes the lines again once the event of one of them, disposed by it, is over.</summary>
	private void ShowRulesLater()
		=> this.BeginInvoke(() =>
		{
			this.ShowRules();
			this.AffinityChanged();
		});

	/// <summary>The mod of the vault shown, whose items the affinity takes; null for the base game.</summary>
	private string? VaultMod => this.SelectedVault is { } vault ? this.Services.VaultAffinities.ModOf(vault) : null;

	/// <summary>The text of a value to tick: a mastery has its name in the game, or in the mod of the vault shown.</summary>
	private string TextOf(string value)
	{
		if (ItemStatFields.MasteryOf(value) is not { } mastery)
			return AffinityText.Value(value, this.TranslationService);

		using var scope = this.Services.ItemModService.ContainerScope(this.VaultMod);
		return this.TranslationService.TranslateOr(this.Services.VaultAffinities.MasteryNameTag(mastery) ?? string.Empty, mastery.ToString());
	}

	/// <summary>Names the masteries to tick after the mod of the vault shown.</summary>
	private void NameMasteries()
	{
		if (this.masteriesMod == this.VaultMod)
			return;

		this.masteriesMod = this.VaultMod;
		var values = (IReadOnlyList<string>)this.listCharacter.Tag!;
		for (int i = 0; i < values.Count; i++)
		{
			if (ItemStatFields.MasteryOf(values[i]) is not null)
				this.listCharacter.Items[i] = this.TextOf(values[i]);
		}
	}
}
