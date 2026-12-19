using System.Diagnostics;
using System.Globalization;
using Microsoft.Extensions.Logging;
using TQVaultAE.Application.Affinity;
using TQVaultAE.Application.Contracts.Services;
using TQVaultAE.Application.Results;
using TQVaultAE.Domain.Entities;
using TQVaultAE.GUI.Components.Rendering;
using TQVaultAE.GUI.Components.Scaling;
using TQVaultAE.GUI.Forms;
using TQVaultAE.GUI.Infrastructure;
using TQVaultAE.Presentation;

namespace TQVaultAE.GUI.Dialogs;

/// <summary>
/// Edits which items each vault attracts and the order the vaults are tried in. On the left the vaults, those with an
/// affinity first and numbered; on the right the affinity of the selected one, as ticks or as rules, with the number of
/// loaded items it would take. OK and Apply give the affinities to the vaults, which are saved with them. It floats over the main
/// window, which stays usable: the vaults and the items are read again when the user comes back to it. Laid out in code at
/// the user's zoom, following it and the DPI.
/// </summary>
internal sealed partial class VaultAffinitiesDialog : VaultForm
{
	/// <summary>Sizes at zoom 1: the vault list, the columns of ticks, and the height of the ticks.</summary>
	private const int VaultsWidth = 200, KindsWidth = 224, ColumnWidth = 164, ColumnHeight = 300;

	private readonly VaultAffinitiesEdit edit;

	private readonly TableLayoutPanel layout;
	private readonly ListBox listVaults;
	private readonly ScalingButton buttonUp;
	private readonly ScalingButton buttonDown;
	private readonly ScalingLabel labelVault;
	private readonly ScalingRadioButton radioSimple;
	private readonly ScalingRadioButton radioAdvanced;
	private readonly ScalingLabel labelHint;
	private readonly TableLayoutPanel simplePanel;
	private readonly ScalingCheckedListBox listKinds;
	private readonly ScalingCheckedListBox listQualities;
	private readonly ScalingCheckedListBox listDamage;
	private readonly ScalingCheckedListBox listCharacter;
	private readonly ScalingTextBox textMinLevel;
	private readonly ScalingTextBox textMaxLevel;
	private readonly Panel rulesPanel;
	private readonly ScalingLabel labelCount;
	private readonly ScalingButton buttonSee;
	private readonly ScalingButton buttonClear;
	private readonly ScalingButton buttonCopy;
	private readonly ScalingButton buttonOk;
	private readonly ScalingButton buttonCancel;
	private readonly ScalingButton buttonApply;
	private readonly ToolTip toolTip = new();
	private readonly ContextMenuStrip copyMenu = new() { ShowImageMargin = false };

	/// <summary>The vaults of <see cref="listVaults"/>, in its order.</summary>
	private IReadOnlyList<string> names = [];

	/// <summary>Set while the controls are filled: their events are not the user's.</summary>
	private bool filling;

	/// <summary>The loaded items, read in the background; null until then.</summary>
	private IReadOnlyList<AffinityItem>? items;

	/// <summary>The items the affinity shown would take.</summary>
	private IReadOnlyList<SearchResult> taken = [];

	/// <summary>The mod whose masteries <see cref="listCharacter"/> names; null for the base game.</summary>
	private string? masteriesMod;

	/// <summary>Set while the items are read in the background, and when they may have changed since that read started.</summary>
	private bool reading, readAgain;

	/// <summary>The vault whose affinity is shown; set before showing the dialog, then <see cref="Select(string?)"/>.</summary>
	public string? SelectedVault { get; set; }

	/// <summary>The user edited something not applied yet.</summary>
	public bool HasChanges => this.edit.IsTouched;

	/// <summary>The order could not be saved.</summary>
	public event EventHandler? OrderNotSaved;

	/// <summary>Shows items in a results window, with its title; set by the main content.</summary>
	public Action<IReadOnlyList<SearchResult>, string>? ShowItems { get; set; }

	private AffinityDraft? Draft => this.SelectedVault is { } vault && this.edit.Contains(vault) ? this.edit[vault] : null;

	public VaultAffinitiesDialog(GuiServices services) : base(services)
	{
		this.edit = this.Services.VaultAffinities.Edit();

		// Sizes at zoom 1 and 96 dpi: the zoom is applied here, the DPI by Windows Forms (AutoScaleMode.Dpi).
		float zoom = this.UserZoomForLayout();
		int Zoomed(int value) => (int)Math.Round(value * zoom);
		var font = this.FontService.GetFontLight(CaravanLook.TextSize, zoom);

		ScalingLabel NewLabel(string name, string text) => CaravanDialog.Label(name, text, font, new Padding(0, 0, 0, Zoomed(2)));

		ScalingButton NewButton(string name, string text, int width, EventHandler? click)
		{
			var button = CaravanDialog.Button(this.FontService, zoom, name, text);
			button.Width = Zoomed(width);
			if (click is not null)
				button.Click += click;
			return button;
		}

		// The vaults
		this.listVaults = new ListBox()
		{
			Name = nameof(this.listVaults),
			BackColor = Color.Black,
			BorderStyle = BorderStyle.None,
			ForeColor = TQColor.Silver.Color(),
			Font = font,
			IntegralHeight = false,
			Size = new Size(Zoomed(VaultsWidth), Zoomed(ColumnHeight + 62)),
		};
		this.listVaults.SelectedIndexChanged += (_, _) => this.VaultSelected();
		this.buttonUp = NewButton(nameof(this.buttonUp), Resources.VaultAffinitiesUp, 100, (_, _) => this.MoveVault(-1));
		this.buttonDown = NewButton(nameof(this.buttonDown), Resources.VaultAffinitiesDown, 100, (_, _) => this.MoveVault(1));
		var labelOrder = NewLabel("labelOrder", Resources.VaultAffinitiesOrder);
		this.toolTip.SetToolTip(labelOrder, Resources.VaultAffinitiesOrderTT);
		var moves = CaravanDialog.Row(Zoomed(4), this.buttonUp, this.buttonDown);
		var left = CaravanDialog.Table(labelOrder, this.listVaults, moves);
		left.Margin = new Padding(0, 0, Zoomed(12), 0);

		// The head of the affinity: the vault and the two ways to edit it
		ScalingRadioButton NewMode(string name, string text, bool advanced)
		{
			var radio = new ScalingRadioButton()
			{
				Name = name,
				Text = text,
				AutoSize = true,
				Font = font,
				ForeColor = Color.White,
				BackColor = Color.Transparent,
				Margin = new Padding(Zoomed(16), 0, 0, 0),
			};
			radio.CheckedChanged += (_, _) =>
			{
				if (radio.Checked)
					this.ChangeMode(advanced);
			};
			return radio;
		}

		this.labelVault = NewLabel(nameof(this.labelVault), string.Empty);
		this.labelVault.Font = this.FontService.GetFontLight(13F, FontStyle.Bold, zoom);
		// A long name must not widen the window, nor push the modes out
		this.labelVault.AutoSize = false;
		this.labelVault.AutoEllipsis = true;
		this.labelVault.Size = new Size(Zoomed(380), Zoomed(26));
		this.radioSimple = NewMode(nameof(this.radioSimple), Resources.VaultAffinitiesSimple, false);
		this.radioAdvanced = NewMode(nameof(this.radioAdvanced), Resources.VaultAffinitiesAdvanced, true);
		var head = CaravanDialog.Row(0, this.labelVault, this.radioSimple, this.radioAdvanced);
		head.Anchor = AnchorStyles.Left;
		this.labelHint = NewLabel(nameof(this.labelHint), string.Empty);
		this.labelHint.Margin = new Padding(0, Zoomed(2), 0, Zoomed(8));

		// The ticks
		ScalingCheckedListBox NewColumn(string name, int width, IReadOnlyList<string> values, Action<IReadOnlyList<string>> ticked)
		{
			var list = new ScalingCheckedListBox()
			{
				Name = name,
				BackColor = Color.Black,
				BorderStyle = BorderStyle.None,
				CheckOnClick = true,
				Font = font,
				ForeColor = Color.White,
				IntegralHeight = false,
				Size = new Size(Zoomed(width), Zoomed(ColumnHeight)),
				Tag = values,
			};
			foreach (var value in values)
				list.Items.Add(this.TextOf(value));
			list.ItemCheck += (_, e) =>
			{
				if (this.filling)
					return;

				// Raised before the tick changes
				ticked([.. values.Where((_, i) => i == e.Index ? e.NewValue == CheckState.Checked : list.GetItemChecked(i))]);
				this.AffinityChanged();
			};
			list.MouseMove += (_, e) => this.ShowCutText(list, list.IndexFromPoint(e.Location));
			return list;
		}

		this.listKinds = NewColumn(nameof(this.listKinds), KindsWidth, ItemKinds.All, ticks => this.ChangeTicks(simple => simple with { Kinds = ticks }));
		this.listQualities = NewColumn(nameof(this.listQualities), ColumnWidth, SimpleAffinity.Qualities, ticks => this.ChangeTicks(simple => simple with { Tiers = ticks }));
		this.listDamage = NewColumn(nameof(this.listDamage), ColumnWidth - 18, ItemStatFields.Damage, ticks => this.ChangeTicks(simple => simple with { Damage = ticks }));
		this.listCharacter = NewColumn(nameof(this.listCharacter), ColumnWidth + 18, ItemStatFields.Character, ticks => this.ChangeTicks(simple => simple with { Character = ticks }));
		var labelQuality = NewLabel("labelQuality", Resources.VaultAffinitiesQuality);
		this.toolTip.SetToolTip(labelQuality, Resources.VaultAffinitiesQualityTT);

		ScalingTextBox NewLevel(string name, Func<SimpleAffinity, int?, SimpleAffinity> change)
		{
			var box = NewNumberBox(name, Zoomed(46));
			box.Font = font;
			box.TextChanged += (_, _) =>
			{
				if (this.filling)
					return;

				this.ChangeTicks(simple => change(simple, NumberOf(box)));
				this.AffinityChanged();
			};
			return box;
		}

		this.textMinLevel = NewLevel(nameof(this.textMinLevel), (simple, level) => simple with { MinLevel = level });
		this.textMaxLevel = NewLevel(nameof(this.textMaxLevel), (simple, level) => simple with { MaxLevel = level });
		var labelFrom = NewLabel("labelLevelFrom", Resources.VaultAffinitiesLevelFrom);
		var labelTo = NewLabel("labelLevelTo", Resources.VaultAffinitiesLevelTo);
		var levels = CaravanDialog.Row(Zoomed(4), labelFrom, this.textMinLevel, labelTo, this.textMaxLevel);
		levels.Anchor = AnchorStyles.Left;
		foreach (Control control in levels.Controls)
		{
			control.Anchor = AnchorStyles.Left;
			control.Margin = new Padding(0, 0, Zoomed(6), 0);
		}

		this.simplePanel = NewGrid(4);
		this.simplePanel.Controls.AddRange([
			NewLabel("labelKinds", Resources.GlobalType), labelQuality,
			NewLabel("labelDamage", Resources.VaultAffinitiesDamage), NewLabel("labelCharacter", Resources.VaultAffinitiesCharacter),
			this.listKinds, this.listQualities, this.listDamage, this.listCharacter,
			levels,
		]);
		this.simplePanel.SetColumnSpan(levels, 4);

		// The rules, as large as the ticks (FitRules)
		this.rulesPanel = new Panel()
		{
			Name = nameof(this.rulesPanel),
			AutoScroll = true,
			BackColor = Color.Black,
			Visible = false,
		};

		this.labelCount = NewLabel(nameof(this.labelCount), string.Empty);
		this.labelCount.Anchor = AnchorStyles.Left;
		this.labelCount.Margin = Padding.Empty;
		this.buttonSee = NewButton(nameof(this.buttonSee), Resources.VaultAffinitiesSee, 110, (_, _) => this.SeeItems());
		this.buttonSee.Margin = new Padding(Zoomed(12), 0, 0, 0);
		var count = CaravanDialog.Row(Zoomed(6), this.labelCount, this.buttonSee);
		count.Anchor = AnchorStyles.Left;

		var right = CaravanDialog.Table(head, this.labelHint, this.simplePanel, this.rulesPanel, count);
		var content = NewGrid(2);
		content.Controls.AddRange([left, right]);

		this.buttonClear = NewButton(nameof(this.buttonClear), Resources.VaultAffinitiesClear, 132, (_, _) =>
		{
			this.Draft?.Clear();
			this.ShowAffinity();
		});
		this.buttonCopy = NewButton(nameof(this.buttonCopy), Resources.VaultAffinitiesCopy, 190, (_, _) => this.OpenCopyMenu());
		this.buttonOk = NewButton(nameof(this.buttonOk), Resources.GlobalOK, 132, null);
		this.buttonOk.Click += (_, _) =>
		{
			this.Apply();
			this.Close();
		};
		this.buttonCancel = CaravanDialog.CancelButton(this, zoom, nameof(this.buttonCancel), Resources.GlobalCancel);
		this.buttonApply = NewButton(nameof(this.buttonApply), Resources.VaultAffinitiesApply, 132, (_, _) => this.Apply());
		this.toolTip.SetToolTip(this.buttonApply, Resources.VaultAffinitiesApplyTT);
		var buttons = CaravanDialog.Row(Zoomed(8), this.buttonClear, this.buttonCopy, this.buttonOk, this.buttonCancel, this.buttonApply);

		this.layout = CaravanDialog.Table(content, buttons);
		foreach (var framed in new Control[] { this.listVaults, this.listKinds, this.listQualities, this.listDamage, this.listCharacter, this.rulesPanel })
			CaravanFrame.FrameAround(framed);

		// The user ticks several values in a row
		this.valuesMenu.Closing += (_, e) => e.Cancel = e.CloseReason == ToolStripDropDownCloseReason.ItemClicked;
		Components.Menus.MenuStyle.Apply(this.copyMenu, this.FontService, this.UIService.FontZoom);

		CaravanDialog.Lay(this, nameof(VaultAffinitiesDialog), Resources.VaultAffinitiesTitle, this.layout, font, zoom, null, this.buttonCancel
			, [content, left, right, moves, head, levels, count, buttons, this.simplePanel], () =>
			{
				foreach (var label in new[] { labelOrder, this.labelVault })
					label.ForeColor = Color.Gold;
				CaravanLook.OutlineText(this);
			});
		this.FitAround(this.layout);
		this.ActiveControl = this.listVaults;
	}

	/// <summary>A table of <paramref name="columns"/> columns, sized to its content.</summary>
	private static TableLayoutPanel NewGrid(int columns) => new()
	{
		AutoSize = true,
		AutoSizeMode = AutoSizeMode.GrowAndShrink,
		ColumnCount = columns,
		Margin = Padding.Empty,
	};

	/// <summary>A box for a whole number, empty for none.</summary>
	private static ScalingTextBox NewNumberBox(string name, int width)
	{
		var box = new ScalingTextBox() { Name = name, MaxLength = 4, Width = width };
		box.KeyPress += (_, e) => e.Handled = !char.IsControl(e.KeyChar) && !char.IsAsciiDigit(e.KeyChar);
		return box;
	}

	private static int? NumberOf(TextBox box)
		=> int.TryParse(box.Text, NumberStyles.None, CultureInfo.InvariantCulture, out int number) ? number : null;

	/// <inheritdoc/>
	protected override void OnLoad(EventArgs e)
	{
		base.OnLoad(e);
		this.FitRules();
		this.SelectedVault = this.Listed(this.SelectedVault);
		this.ShowVaults();
		this.ShowAffinity();
		this.ReadItems();
	}

	/// <summary>Back from another window: the vaults and the items may have changed.</summary>
	protected override void OnActivated(EventArgs e)
	{
		base.OnActivated(e);
		this.RefreshVaults();
		if (this.masteriesMod != this.VaultMod)
			this.ShowAffinity();
		this.ReadItems();
	}

	/// <summary>Reads the loaded items again; a few thousand, so the window stays usable meanwhile.</summary>
	private async void ReadItems()
	{
		this.readAgain = true;
		if (this.reading)
			return;

		this.reading = true;
		try
		{
			while (this.readAgain)
			{
				// The window asks several times while it opens or comes back: read once after them
				await Task.Yield();
				this.readAgain = false;
				var watch = Stopwatch.StartNew();
				var read = await Task.Run(this.Services.VaultAffinities.LoadedItems);
				if (this.IsDisposed)
					return;

				this.Services.Logger<VaultAffinitiesDialog>().LogDebug("{Count} items read for the vault affinities in {Elapsed} ms", read.Count, watch.ElapsedMilliseconds);
				this.items = read;
				this.ShowCount();
			}
		}
		catch (Exception ex)
		{
			// An async void handler: nothing may escape it. The count stays that of the last read.
			this.Services.Logger<VaultAffinitiesDialog>().LogError(ex, "The loaded items could not be read for the vault affinities");
		}
		finally
		{
			this.reading = false;
		}
	}

	/// <summary>The vault as listed, the first one when it is not.</summary>
	private string? Listed(string? vault)
	{
		var vaults = this.edit.Names;
		return vaults.FirstOrDefault(name => name.Equals(vault, StringComparison.OrdinalIgnoreCase)) ?? (vaults.Count > 0 ? vaults[0] : null);
	}

	/// <summary>Shows a vault's affinity in the window already open.</summary>
	public void Select(string? vault)
	{
		this.RefreshVaults();
		if (vault is null || this.Listed(vault) is not { } listed || listed == this.SelectedVault)
			return;

		this.SelectedVault = listed;
		this.ShowVaults();
		this.ShowAffinity();
	}

	/// <summary>Follows the vaults made, deleted, renamed or read again since; what the user is editing stays.</summary>
	/// <param name="renamed">The vault renamed, from its old name to the new one.</param>
	public void RefreshVaults((string From, string To)? renamed = null)
	{
		if (renamed is { } rename)
		{
			this.edit.Rename(rename.From, rename.To);
			if (rename.From.Equals(this.SelectedVault, StringComparison.OrdinalIgnoreCase))
				this.SelectedVault = rename.To;
		}

		var shown = this.Draft;
		if (!this.Services.VaultAffinities.Refresh(this.edit) && renamed is null)
			return;

		this.SelectedVault = this.Listed(this.SelectedVault);
		this.ShowVaults();
		// Not made again for nothing: a click on one of its controls may be what activated the window
		if (renamed is not null || this.Draft != shown)
			this.ShowAffinity();
		else
			this.ShowCount();
		this.ReadItems();
	}

	/// <summary>The main window's zoom changed.</summary>
	protected internal override bool FollowsUserZoomChanges => true;

	/// <inheritdoc/>
	protected override void OnUserZoomFollowed()
	{
		base.OnUserZoomFollowed();
		// Not scaled with the window: the list's font, the one the rules take from their panel, and the menus'
		this.listVaults.Font = this.rulesPanel.Font
			= this.FontService.GetFontLight(CaravanLook.TextSize, this.ScaledZoom * this.DpiScale() / this.UIService.SystemDpiScale);
		Components.Menus.MenuStyle.Apply(this.copyMenu, this.FontService, this.UIService.FontZoom);
		this.FitRules();
		this.ShowRules();
	}

	/// <inheritdoc/>
	protected override void OnDpiChanged(DpiChangedEventArgs e)
	{
		base.OnDpiChanged(e);
		this.FitRules();
		this.ShowRules();
	}

	/// <summary>Gives the rules the place of the ticks, so that the window keeps its size from one to the other.</summary>
	private void FitRules()
	{
		var size = this.simplePanel.GetPreferredSize(Size.Empty);
		this.rulesPanel.Size = new Size(size.Width - this.rulesPanel.Margin.Horizontal, size.Height - this.rulesPanel.Margin.Vertical);
	}

	#region Vaults

	private void ShowVaults()
	{
		this.filling = true;
		try
		{
			this.names = this.edit.Names;
			int place = 0;
			string[] rows = [.. this.names.Select(name => this.edit.HasPlace(name) ? $"{++place}. {name}" : $"–  {name}")];
			if (!rows.SequenceEqual(this.listVaults.Items.Cast<string>()))
			{
				this.listVaults.BeginUpdate();
				this.listVaults.Items.Clear();
				this.listVaults.Items.AddRange(rows);
				this.listVaults.EndUpdate();
			}
			this.listVaults.SelectedIndex = this.names.ToList().IndexOf(this.SelectedVault ?? string.Empty);
		}
		finally
		{
			this.filling = false;
		}

		this.buttonUp.Enabled = this.SelectedVault is { } up && this.edit.CanMove(up, -1);
		this.buttonDown.Enabled = this.SelectedVault is { } down && this.edit.CanMove(down, 1);
		this.buttonCopy.Enabled = this.CopySources().Any();
		this.ShowCanApply();
	}

	private void ShowCanApply()
	{
		this.buttonOk.Enabled = this.edit.Incomplete.Count == 0;
		this.buttonApply.Enabled = this.buttonOk.Enabled && this.edit.IsChanged;
	}

	private void VaultSelected()
	{
		if (this.filling || this.listVaults.SelectedIndex < 0)
			return;

		this.SelectedVault = this.names[this.listVaults.SelectedIndex];
		this.ShowVaults();
		this.ShowAffinity();
	}

	private void MoveVault(int step)
	{
		if (this.SelectedVault is not { } vault)
			return;

		this.edit.Move(vault, step);
		this.ShowVaults();
	}

	/// <summary>The other vaults whose affinity can be copied.</summary>
	private IEnumerable<string> CopySources()
		=> this.names.Where(name => name != this.SelectedVault && this.edit[name].Affinity is not null);

	private void OpenCopyMenu()
	{
		this.copyMenu.Items.Clear();
		foreach (var name in this.CopySources())
		{
			this.copyMenu.Items.Add(new ToolStripMenuItem(name.Replace("&", "&&"), null, (_, _) =>
			{
				this.Draft?.CopyFrom(this.edit[name]);
				this.ShowAffinity();
			}));
		}
		this.copyMenu.Show(this.buttonCopy, new Point(0, this.buttonCopy.Height));
	}

	#endregion

	#region Affinity

	/// <summary>Fills the right side with the affinity of the vault selected.</summary>
	private void ShowAffinity()
	{
		if (this.Draft is not { } draft)
			return;

		this.filling = true;
		try
		{
			this.labelVault.Text = this.SelectedVault;
			this.NameMasteries();
			this.radioSimple.Checked = !draft.IsAdvanced;
			this.radioAdvanced.Checked = draft.IsAdvanced;
			this.simplePanel.Visible = !draft.IsAdvanced;
			this.rulesPanel.Visible = draft.IsAdvanced;

			var simple = draft.IsAdvanced ? new() : draft.Simple;
			Tick(this.listKinds, simple.Kinds);
			Tick(this.listQualities, simple.Tiers);
			Tick(this.listDamage, simple.Damage);
			Tick(this.listCharacter, simple.Character);
			this.textMinLevel.Text = simple.MinLevel?.ToString(CultureInfo.InvariantCulture);
			this.textMaxLevel.Text = simple.MaxLevel?.ToString(CultureInfo.InvariantCulture);
		}
		finally
		{
			this.filling = false;
		}

		this.ShowRules();
		this.AffinityChanged();

		static void Tick(CheckedListBox list, IReadOnlyList<string> ticks)
		{
			var values = (IReadOnlyList<string>)list.Tag!;
			for (int i = 0; i < values.Count; i++)
				list.SetItemChecked(i, ticks.Contains(values[i]));
		}
	}

	/// <summary>Gives a list the tool tip of the entry under the mouse: its text when the list cuts it.</summary>
	private void ShowCutText(ListBox list, int index)
	{
		string text = index < 0 ? string.Empty : list.GetItemText(list.Items[index]) ?? string.Empty;
		// The check box is about as wide as the row is high
		bool cut = TextRenderer.MeasureText(text, list.Font).Width + list.ItemHeight > list.ClientSize.Width;
		string shown = cut ? text : string.Empty;
		if (this.toolTip.GetToolTip(list) != shown)
			this.toolTip.SetToolTip(list, shown);
	}

	private void ChangeTicks(Func<SimpleAffinity, SimpleAffinity> change)
	{
		if (this.Draft is { IsAdvanced: false } draft)
			draft.Simple = change(draft.Simple);
	}

	private void ChangeMode(bool advanced)
	{
		if (this.filling || this.Draft is not { } draft)
			return;

		draft.SetAdvanced(advanced);
		this.ShowAffinity();
	}

	/// <summary>Shows what depends on the affinity edited: its place, whether ticks can show it, the items it would take.</summary>
	private void AffinityChanged()
	{
		if (this.Draft is not { } draft)
			return;

		this.ShowVaults();
		this.radioSimple.Enabled = draft.FitsSimple;
		// A disabled control shows no tool tip: the head says it
		this.toolTip.SetToolTip(this.radioSimple.Parent!, draft.FitsSimple ? null : Resources.VaultAffinitiesTooRichTT);
		this.labelHint.Text = draft.IsUnread ? Resources.VaultAffinitiesUnread
			: draft.IsAdvanced ? Resources.VaultAffinitiesAdvancedHint : Resources.VaultAffinitiesSimpleHint;
		this.labelHint.ForeColor = draft.IsUnread ? TQColor.Orange.Color() : Color.White;
		this.buttonClear.Enabled = draft.IsUnread || !draft.IsEmpty;
		this.ShowCount();
	}

	private void ShowCount()
	{
		var incomplete = this.edit.Incomplete;
		this.ShowCanApply();

		this.taken = this.items is { } items && this.Draft?.Affinity is { } affinity
			? [.. items.Where(item => affinity.Matches(item.Facts)).Select(item => item.Result)]
			: [];
		this.buttonSee.Enabled = this.taken.Count > 0;
		this.labelCount.ForeColor = incomplete.Count > 0 ? TQColor.Red.Color() : Color.White;
		this.labelCount.Text = incomplete.Count > 0
			? string.Format(CultureInfo.CurrentCulture, Resources.VaultAffinitiesToComplete, string.Join(", ", incomplete))
			: this.items is null ? Resources.VaultAffinitiesReading
			: string.Format(CultureInfo.CurrentCulture, Resources.VaultAffinitiesCount, this.taken.Count, this.items.Count);
	}

	private void SeeItems()
	{
		using (new WaitCursor(this))
		{
			foreach (var result in this.taken)
				result.LazyLoad();
		}

		// An item without a name is in no list of results
		SearchResult[] shown = [.. this.taken.Where(result => !string.IsNullOrEmpty(result.ItemName))];
		this.ShowItems?.Invoke(shown, string.Format(CultureInfo.CurrentCulture, Resources.VaultAffinitiesSeeTitle, this.SelectedVault, shown.Length));
	}

	/// <summary>Gives the vaults their affinities and saves the order.</summary>
	private void Apply()
	{
		if (!this.Services.VaultAffinities.Apply(this.edit))
			this.OrderNotSaved?.Invoke(this, EventArgs.Empty);
		this.ShowVaults();
	}

	#endregion

	protected override void Dispose(bool disposing)
	{
		// The controls first: on a monitor of another DPI than the system's, Windows Forms makes the handles of the rules'
		// controls again while the window closes, and they call the tool tip.
		base.Dispose(disposing);

		if (disposing)
		{
			this.toolTip.Dispose();
			this.copyMenu.Dispose();
			this.valuesMenu.Dispose();
		}
	}
}
