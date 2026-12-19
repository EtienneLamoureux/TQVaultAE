using System.Globalization;
using Microsoft.Extensions.Logging;
using TQVaultAE.Application.Affinity;
using TQVaultAE.Application.Contracts.Services;
using TQVaultAE.Domain.Entities;
using TQVaultAE.GUI.Components.Rendering;
using TQVaultAE.GUI.Components.Scaling;
using TQVaultAE.GUI.Forms;
using TQVaultAE.Presentation;

namespace TQVaultAE.GUI.Dialogs;

/// <summary>
/// Picks the game records a condition of an affinity compares with: the records its field can have, by name, ticked by a
/// click. Set <see cref="Field"/>, <see cref="Values"/> and <see cref="LoadedItems"/> before showing it, read
/// <see cref="Values"/> after OK. A TQ window like the other dialogs, laid out in code at the user's zoom, following the DPI.
/// </summary>
internal sealed class RecordPickerDialog : VaultForm
{
	/// <summary>Sizes at zoom 1.</summary>
	private const int GridWidth = 900, GridHeight = 420, TickWidth = 34;

	private readonly ILogger log;
	private readonly TableLayoutPanel layout;
	private readonly ScalingTextBox textSearch;
	private readonly ScalingCheckBox checkOwned;
	private readonly DataGridView grid;
	private readonly DataGridViewCheckBoxColumn columnTick = new() { Name = "columnTick", HeaderText = string.Empty, AutoSizeMode = DataGridViewAutoSizeColumnMode.None, Resizable = DataGridViewTriState.False };
	private readonly DataGridViewTextBoxColumn columnName = NewColumn("columnName", Resources.RecordPickerName, 26);
	private readonly DataGridViewTextBoxColumn columnType = NewColumn("columnType", Resources.GlobalType, 26);
	private readonly DataGridViewTextBoxColumn columnQuality = NewColumn("columnQuality", Resources.VaultAffinitiesQuality, 15);
	private readonly DataGridViewTextBoxColumn columnLevel = NewColumn("columnLevel", Resources.ResultsLevel, 12);
	private readonly DataGridViewTextBoxColumn columnOwned = NewColumn("columnOwned", Resources.RecordPickerOwned, 10);
	private readonly DataGridViewTextBoxColumn columnPath = NewColumn("columnPath", Resources.RecordPickerPath, 36);
	private readonly ScalingLabel labelCount;
	private readonly ScalingButton buttonTickShown;
	private readonly ScalingButton buttonOk;
	private readonly ToolTip toolTip = new();

	private readonly HashSet<string> ticked = new(StringComparer.OrdinalIgnoreCase);

	/// <summary>Every record of the field; null until they are read.</summary>
	private List<RecordChoiceRow>? rows;

	/// <summary>The rows listed, filtered and sorted.</summary>
	private List<RecordChoiceRow> shown = [];

	/// <summary>The column the rows are sorted by; null for the ticked ones first, then by name.</summary>
	private DataGridViewColumn? sortedBy;

	private bool descending;

	/// <summary>The field compared with the records.</summary>
	public AffinityField Field { get; set; } = AffinityField.Record;

	/// <summary>The loaded items, to count those carrying each record; null when they are not read yet.</summary>
	public IReadOnlyList<AffinityItem>? LoadedItems { get; set; }

	/// <summary>The records ticked.</summary>
	public IReadOnlyList<string> Values
	{
		get => [.. this.ticked];
		set
		{
			this.ticked.Clear();
			this.ticked.UnionWith(value);
		}
	}

	public RecordPickerDialog(GuiServices services, ILogger<RecordPickerDialog> log) : base(services)
	{
		this.log = log;
		// Sizes at zoom 1 and 96 dpi: the zoom is applied here, the DPI by Windows Forms (AutoScaleMode.Dpi).
		float zoom = this.UserZoomForLayout();
		int Zoomed(int value) => (int)Math.Round(value * zoom);
		var font = this.FontService.GetFontLight(CaravanLook.TextSize, zoom);

		ScalingLabel NewLabel(string name, string text) => new()
		{
			Name = name,
			Text = text,
			Anchor = AnchorStyles.Left,
			AutoSize = true,
			Font = font,
			Margin = new Padding(0, 0, Zoomed(6), 0),
			UseMnemonic = false,
		};

		this.textSearch = new ScalingTextBox() { Name = nameof(this.textSearch), Anchor = AnchorStyles.Left, Font = font, Margin = new Padding(0, 0, Zoomed(16), 0), Width = Zoomed(360) };
		this.textSearch.TextChanged += (_, _) => this.ShowRows();
		this.toolTip.SetToolTip(this.textSearch, Resources.RecordPickerSearchTT);
		this.checkOwned = new ScalingCheckBox()
		{
			Name = nameof(this.checkOwned),
			Anchor = AnchorStyles.Left,
			AutoSize = true,
			BackColor = Color.Transparent,
			Font = font,
			ForeColor = Color.White,
			Margin = Padding.Empty,
			Text = Resources.RecordPickerOwnedOnly,
		};
		this.checkOwned.CheckedChanged += (_, _) => this.ShowRows();
		var search = CaravanDialog.Row(0, NewLabel("labelSearch", Resources.RecordPickerSearch), this.textSearch, this.checkOwned);
		search.Anchor = AnchorStyles.Left;
		search.Margin = new Padding(0, 0, 0, Zoomed(8));

		this.grid = new DataGridView()
		{
			Name = nameof(this.grid),
			AllowUserToAddRows = false,
			AllowUserToDeleteRows = false,
			AllowUserToResizeRows = false,
			AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
			BackgroundColor = Color.Black,
			BorderStyle = BorderStyle.None,
			CellBorderStyle = DataGridViewCellBorderStyle.None,
			ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None,
			ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.AutoSize,
			EnableHeadersVisualStyles = false,
			Font = font,
			MultiSelect = false,
			ReadOnly = true,
			RowHeadersVisible = false,
			ScrollBars = ScrollBars.Vertical,
			SelectionMode = DataGridViewSelectionMode.FullRowSelect,
			Size = new Size(Zoomed(GridWidth), Zoomed(GridHeight)),
			VirtualMode = true,
		};
		this.grid.DefaultCellStyle.BackColor = Color.Black;
		this.grid.DefaultCellStyle.ForeColor = Color.White;
		this.grid.DefaultCellStyle.SelectionBackColor = Color.FromArgb(70, 58, 24);
		this.grid.DefaultCellStyle.SelectionForeColor = Color.White;
		var headers = this.grid.ColumnHeadersDefaultCellStyle;
		headers.BackColor = headers.SelectionBackColor = Color.Black;
		headers.ForeColor = headers.SelectionForeColor = Color.Gold;
		headers.WrapMode = DataGridViewTriState.False;
		foreach (var number in new[] { this.columnLevel, this.columnOwned })
			number.DefaultCellStyle.Alignment = number.HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleRight;
		this.columnPath.DefaultCellStyle.ForeColor = TQColor.Silver.Color();
		this.columnTick.SortMode = DataGridViewColumnSortMode.Programmatic;
		this.grid.Columns.AddRange(this.columnTick, this.columnName, this.columnType, this.columnQuality, this.columnLevel, this.columnOwned, this.columnPath);
		this.grid.CellValueNeeded += (_, e) => e.Value = e.RowIndex < this.shown.Count ? this.CellValue(this.shown[e.RowIndex], this.grid.Columns[e.ColumnIndex]) : null;
		this.grid.CellToolTipTextNeeded += (_, e) =>
		{
			// Only the end of the path is shown
			if (e.RowIndex >= 0 && e.RowIndex < this.shown.Count && this.grid.Columns[e.ColumnIndex] == this.columnPath)
				e.ToolTipText = this.shown[e.RowIndex].Choice.Record;
		};
		this.grid.CellMouseClick += (_, e) =>
		{
			if (e.Button == MouseButtons.Left && e.RowIndex >= 0)
				this.Toggle(e.RowIndex);
		};
		this.grid.ColumnHeaderMouseClick += (_, e) => this.SortBy(this.grid.Columns[e.ColumnIndex]);
		this.grid.KeyDown += (_, e) =>
		{
			if (e.KeyCode == Keys.Space && this.grid.CurrentCell is { } cell)
			{
				this.Toggle(cell.RowIndex);
				e.Handled = true;
			}
		};

		this.labelCount = NewLabel(nameof(this.labelCount), Resources.RecordPickerReading);
		this.labelCount.Margin = new Padding(0, Zoomed(6), 0, 0);

		this.buttonTickShown = CaravanDialog.Button(this.FontService, zoom, nameof(this.buttonTickShown), Resources.RecordPickerTickShown);
		this.buttonTickShown.Width = Zoomed(220);
		this.buttonTickShown.Enabled = false;
		this.buttonTickShown.Click += (_, _) => this.TickShown();
		this.buttonOk = CaravanDialog.Button(this.FontService, zoom, nameof(this.buttonOk), Resources.GlobalOK);
		this.buttonOk.DialogResult = DialogResult.OK;
		var buttonCancel = CaravanDialog.CancelButton(this, zoom, "buttonCancel", Resources.GlobalCancel);
		var buttons = CaravanDialog.Row(Zoomed(8), this.buttonTickShown, this.buttonOk, buttonCancel);

		this.layout = CaravanDialog.Table(search, this.grid, this.labelCount, buttons);
		CaravanFrame.FrameAround(this.grid);
		CaravanDialog.Lay(this, nameof(RecordPickerDialog), null, this.layout, font, zoom, this.buttonOk, buttonCancel, [search, buttons], () => CaravanLook.OutlineText(this));
		this.FitAround(this.layout);
		this.ActiveControl = this.textSearch;
	}

	private static DataGridViewTextBoxColumn NewColumn(string name, string text, int weight)
		=> new() { Name = name, HeaderText = text, FillWeight = weight, SortMode = DataGridViewColumnSortMode.Programmatic };

	/// <inheritdoc/>
	protected override async void OnLoad(EventArgs e)
	{
		base.OnLoad(e);
		this.Text = AffinityText.Field(this.Field);
		bool isAffix = this.Field is AffinityField.Prefix or AffinityField.Suffix or AffinityField.Affix;
		this.columnType.HeaderText = isAffix ? Resources.RecordPickerEffect : Resources.GlobalType;
		this.columnLevel.HeaderText = isAffix ? Resources.ResultsLevel : Resources.RecordPickerItemLevel;
		// An affix has a long effect and a short quality, an item the other way round ("Rare, Monster Infrequent")
		(this.columnType.FillWeight, this.columnQuality.FillWeight) = isAffix ? (26, 15) : (14, 27);
		this.columnType.Visible = this.Field != AffinityField.Set;
		this.columnQuality.Visible = this.columnLevel.Visible = isAffix || this.Field == AffinityField.Record;
		this.FitRows();

		// Thousands of records to read: the window opens meanwhile
		var (field, loaded, translation, values) = (this.Field, this.LoadedItems ?? [], this.TranslationService, this.Values);
		List<RecordChoiceRow> read;
		try
		{
			read = await Task.Run(() =>
			{
				var choices = this.Services.RecordChoices.Choices(field, loaded);
				// A value of no record of the game (a pattern, a mod not loaded) stays, to untick
				var others = values.Except(choices.Select(choice => choice.Record), StringComparer.OrdinalIgnoreCase)
					.Select(value => new RecordChoice(value, this.Services.RecordChoices.NameOf(value)));
				return others.Concat(choices).Select(choice => new RecordChoiceRow(choice, translation)).ToList();
			});
		}
		catch (Exception ex)
		{
			this.log.LogError(ex, "Reading the records of {Field} failed", field);
			if (!this.IsDisposed)
				this.labelCount.Text = Resources.RecordPickerFailed;
			return;
		}

		if (this.IsDisposed)
			return;

		this.rows = read;
		this.ShowRows();
	}

	/// <inheritdoc/>
	protected override void OnDpiChanged(DpiChangedEventArgs e)
	{
		base.OnDpiChanged(e);
		this.FitRows();
		this.ShowRows();
	}

	/// <summary>The rows as high as their text and the column of ticks at the window's DPI, which Windows Forms does not scale.</summary>
	private void FitRows()
	{
		float scale = this.ScaledZoom * this.DeviceDpi / 96F;
		this.columnTick.Width = (int)Math.Round(TickWidth * scale);
		this.grid.RowTemplate.Height = TextRenderer.MeasureText("Ag", this.grid.Font).Height + (int)Math.Round(4 * scale);
	}

	private object CellValue(RecordChoiceRow row, DataGridViewColumn column)
		=> column == this.columnTick ? this.ticked.Contains(row.Choice.Record)
			: column == this.columnName ? row.Choice.Name
			: column == this.columnType ? row.Type
			: column == this.columnQuality ? row.Quality
			: column == this.columnLevel ? Number(row.Choice.Level)
			: column == this.columnOwned ? Number(row.Choice.Owned)
			: row.ShortPath;

	private static string Number(int value) => value > 0 ? value.ToString(CultureInfo.CurrentCulture) : string.Empty;

	/// <summary>Lists the rows the search and <i>Owned only</i> keep, sorted.</summary>
	private void ShowRows()
	{
		if (this.rows is null)
			return;

		string search = this.textSearch.Text;
		var kept = this.rows.Where(row => (!this.checkOwned.Checked || row.Choice.Owned > 0) && row.Matches(search));
		// The rows come sorted by name, kept among equals
		this.shown = [.. this.sortedBy is null ? kept.OrderByDescending(row => this.ticked.Contains(row.Choice.Record))
			: this.descending ? kept.OrderByDescending(this.SortKey, Comparer<IComparable>.Default)
			: kept.OrderBy(this.SortKey, Comparer<IComparable>.Default)];
		// Made again: a row keeps the height it was made with
		this.grid.RowCount = 0;
		this.grid.RowCount = this.shown.Count;
		this.grid.ClearSelection();
		this.grid.Invalidate();
		this.ShowCount();
	}

	private IComparable SortKey(RecordChoiceRow row)
		=> this.sortedBy == this.columnTick ? this.ticked.Contains(row.Choice.Record)
			: this.sortedBy == this.columnLevel ? row.Choice.Level
			: this.sortedBy == this.columnOwned ? row.Choice.Owned
			: (string)this.CellValue(row, this.sortedBy!);

	/// <summary>A click on a header sorts by it, the next ones the other way round; the ticks and numbers start with the highest.</summary>
	private void SortBy(DataGridViewColumn column)
	{
		this.descending = this.sortedBy == column ? !this.descending : column == this.columnTick || column == this.columnLevel || column == this.columnOwned;
		if (this.sortedBy is { } before)
			before.HeaderCell.SortGlyphDirection = SortOrder.None;
		this.sortedBy = column;
		column.HeaderCell.SortGlyphDirection = this.descending ? SortOrder.Descending : SortOrder.Ascending;
		this.ShowRows();
	}

	private void Toggle(int index)
	{
		string record = this.shown[index].Choice.Record;
		if (!this.ticked.Remove(record))
			this.ticked.Add(record);
		this.grid.InvalidateRow(index);
		this.ShowCount();
	}

	private bool AllShownTicked => this.shown.Count > 0 && this.shown.All(row => this.ticked.Contains(row.Choice.Record));

	/// <summary>Ticks every row listed, or unticks them when they all are.</summary>
	private void TickShown()
	{
		var records = this.shown.Select(row => row.Choice.Record);
		if (this.AllShownTicked)
			this.ticked.ExceptWith(records);
		else
			this.ticked.UnionWith(records);
		this.grid.Invalidate();
		this.ShowCount();
	}

	private void ShowCount()
	{
		this.labelCount.Text = string.Format(CultureInfo.CurrentCulture, Resources.RecordPickerCount, this.ticked.Count, this.shown.Count, this.rows!.Count);
		this.buttonTickShown.Text = this.AllShownTicked ? Resources.RecordPickerUntickShown : Resources.RecordPickerTickShown;
		// The whole list would be a condition of thousands of values that says nothing
		this.buttonTickShown.Enabled = this.shown.Count > 0 && this.shown.Count < this.rows.Count;
	}

	protected override void Dispose(bool disposing)
	{
		// The controls first: see VaultAffinitiesDialog
		base.Dispose(disposing);

		if (disposing)
			this.toolTip.Dispose();
	}
}
