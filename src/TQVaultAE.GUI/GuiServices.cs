using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using TQVaultAE.Application.Contracts.Providers;
using TQVaultAE.Application.Contracts.Services;
using TQVaultAE.Application.KeyBinds;
using TQVaultAE.Application.Session;
using TQVaultAE.Config;
using TQVaultAE.GUI.Dialogs;
using TQVaultAE.GUI.Forms;
using TQVaultAE.Presentation.Win32.Contracts;

namespace TQVaultAE.GUI;

/// <summary>
/// Services shared by the forms, panels, bag buttons and tooltips of the GUI.
/// </summary>
/// <remarks>
/// Windows Forms controls are created by hand (<c>new SackPanel(...)</c>), so they cannot get their services by
/// constructor injection one by one. This bundle is injected once into each form and passed down to the controls
/// it creates, so every dependency of the GUI is listed here instead of being fetched from the container.
/// </remarks>
public sealed class GuiServices
{
	private readonly ILoggerFactory _loggerFactory;

	public GuiServices(
		ILoggerFactory loggerFactory
		, FormFactory forms
		, UserSettings settings
		, SessionContext session
		, IFontService fontService
		, IUIService uiService
		, ITranslationService translationService
		, IBitmapService bitmapService
		, ISoundService soundService
		, IItemProvider itemProvider
		, IItemTextFormatter itemText
		, IGamePathService gamePathService
		, IGameFileService gameFileService
		, IHighlightService highlightService
		, IItemDatabaseService itemDatabaseService
		, IItemExchangeService itemExchangeService
		, IItemMovementService itemMovementService
		, IAffixCatalogService affixCatalogService
		, IIconService iconService
		, IPathIO pathIO
		, IFileIO fileIO
		, IDirectoryIO directoryIO
		, IMessageBoxService messageBoxes
		, IVaultService vaultService
		, IStashService stashService
		, IPlayerService playerService
		, IForgeService forgeService
		, IItemEditService itemEditService
		, IItemStackingService itemStackingService
		, IItemSortService itemSortService
		, IItemDropService itemDropService
		, ISearchCategoryService searchCategoryService
		, ISearchQueryService searchQueryService
		, ICharacterEditService characterEditService
		, ICharacterStatsService characterStatsService
		, ISettingsPersistenceService settingsPersistence
		, IItemModService itemModService
		, IGameMapService gameMapService
		, ICharacterReadOnlyService characterReadOnlyService
		, KeyBindMap keyBinds
		, ILoadoutService loadouts
		, IClassSetService classSets
		, IGameProcessService gameProcess
		, IResultsMoveService resultsMove
		, IVaultAffinityService vaultAffinities
		, IVaultDispatchService vaultDispatch
		, IRecordChoiceService recordChoices
	)
	{
		this.CharacterReadOnlyService = characterReadOnlyService;
		this.ItemModService = itemModService;
		this.GameMapService = gameMapService;
		this._loggerFactory = loggerFactory;
		this.Forms = forms;
		this.Settings = settings;
		this.Session = session;
		this.FontService = fontService;
		this.UIService = uiService;
		this.TranslationService = translationService;
		this.BitmapService = bitmapService;
		this.SoundService = soundService;
		this.ItemProvider = itemProvider;
		this.ItemText = itemText;
		this.GamePathService = gamePathService;
		this.GameFileService = gameFileService;
		this.HighlightService = highlightService;
		this.ItemDatabaseService = itemDatabaseService;
		this.ItemExchangeService = itemExchangeService;
		this.ItemMovementService = itemMovementService;
		this.AffixCatalogService = affixCatalogService;
		this.IconService = iconService;
		this.PathIO = pathIO;
		this.FileIO = fileIO;
		this.DirectoryIO = directoryIO;
		this.MessageBoxes = messageBoxes;
		this.VaultService = vaultService;
		this.StashService = stashService;
		this.PlayerService = playerService;
		this.ForgeService = forgeService;
		this.ItemEditService = itemEditService;
		this.ItemStackingService = itemStackingService;
		this.ItemSortService = itemSortService;
		this.ItemDropService = itemDropService;
		this.SearchCategoryService = searchCategoryService;
		this.SearchQueryService = searchQueryService;
		this.CharacterEditService = characterEditService;
		this.CharacterStatsService = characterStatsService;
		this.SettingsPersistence = settingsPersistence;
		this.KeyBinds = keyBinds;
		this.Loadouts = loadouts;
		this.ClassSets = classSets;
		this.GameProcess = gameProcess;
		this.ResultsMove = resultsMove;
		this.VaultAffinities = vaultAffinities;
		this.VaultDispatch = vaultDispatch;
		this.RecordChoices = recordChoices;
	}

	/// <summary>Creates dialogs and gives access to the main form.</summary>
	public FormFactory Forms { get; }

	public UserSettings Settings { get; }
	public SessionContext Session { get; }
	public IFontService FontService { get; }
	public IUIService UIService { get; }
	public ITranslationService TranslationService { get; }
	public IBitmapService BitmapService { get; }
	public ISoundService SoundService { get; }

	/// <summary>
	/// The mod an item is linked to: its data scope and the installed mods.
	/// </summary>
	public IItemModService ItemModService { get; }

	/// <summary>
	/// The active map, and the map the shown character's items inherit.
	/// </summary>
	public IGameMapService GameMapService { get; }

	/// <summary>
	/// The items of a set, for the item tooltips.
	/// </summary>
	/// <remarks>The last Data provider of the GUI: <see cref="IItemProvider.GetSetItems"/>.</remarks>
	public IItemProvider ItemProvider { get; }

	/// <summary>
	/// Item display texts and their cache, for the tooltips, the item properties dialog and the panels.
	/// </summary>
	public IItemTextFormatter ItemText { get; }

	public IGamePathService GamePathService { get; }
	public IGameFileService GameFileService { get; }
	public IHighlightService HighlightService { get; }
	public IItemDatabaseService ItemDatabaseService { get; }
	public IItemExchangeService ItemExchangeService { get; }
	public IItemMovementService ItemMovementService { get; }
	public IAffixCatalogService AffixCatalogService { get; }
	public IIconService IconService { get; }
	public IPathIO PathIO { get; }
	public IFileIO FileIO { get; }
	public IDirectoryIO DirectoryIO { get; }

	/// <summary>Message boxes: information, confirmations and errors.</summary>
	public IMessageBoxService MessageBoxes { get; }

	/// <summary>Vault files, lists and bag operations.</summary>
	public IVaultService VaultService { get; }

	/// <summary>Stash files and the stash panel bags.</summary>
	public IStashService StashService { get; }

	/// <summary>Players: loading, saving, requirements and stat bonuses.</summary>
	public IPlayerService PlayerService { get; }

	/// <summary>Forge rules, God mode parts and the forge itself.</summary>
	public IForgeService ForgeService { get; }

	/// <summary>Item edits of the sack context menu: affixes, bonuses, relics, seed, copies.</summary>
	public IItemEditService ItemEditService { get; }

	/// <summary>Stacking of potions, scrolls, relics and charms dropped on each other.</summary>
	public IItemStackingService ItemStackingService { get; }

	/// <summary>The bag sort button: the order of each sort algorithm and the merge of relic shards.</summary>
	public IItemSortService ItemSortService { get; }

	/// <summary>Rules of an item dropped on a sack: refused, put back, stacked or placed.</summary>
	public IItemDropService ItemDropService { get; }

	/// <summary>Value lists of the advanced search categories.</summary>
	public ISearchCategoryService SearchCategoryService { get; }

	/// <summary>Search queries saved by the user.</summary>
	public ISearchQueryService SearchQueryService { get; }

	/// <summary>Character edits: level, experience, difficulty, attributes and masteries.</summary>
	public ICharacterEditService CharacterEditService { get; }

	/// <summary>The read-only state of the characters (file system read-only attribute).</summary>
	public ICharacterReadOnlyService CharacterReadOnlyService { get; }

	/// <summary>The sums and game values behind the character window statistics.</summary>
	public ICharacterStatsService CharacterStatsService { get; }

	/// <summary>Session state saved in the user settings, and the language of the installed game.</summary>
	public ISettingsPersistenceService SettingsPersistence { get; }

	/// <summary>
	/// The key and mouse bindings: the handlers ask it which action a key or a click runs. The settings dialog replaces
	/// its gestures when the user changes them.
	/// </summary>
	public KeyBindMap KeyBinds { get; }

	/// <summary>The characters' loadouts (saved equipment sets).</summary>
	public ILoadoutService Loadouts { get; }

	/// <summary>The characters' class sets (saved builds: masteries, skill and attribute points).</summary>
	public IClassSetService ClassSets { get; }

	/// <summary>Whether the game is running.</summary>
	public IGameProcessService GameProcess { get; }

	/// <summary>Moves the items of search results to a stash or a vault bag, and puts them back.</summary>
	public IResultsMoveService ResultsMove { get; }

	/// <summary>The items each vault attracts.</summary>
	public IVaultAffinityService VaultAffinities { get; }

	/// <summary>Sends items to the vaults whose affinity takes them, and puts them back.</summary>
	public IVaultDispatchService VaultDispatch { get; }

	/// <summary>The game records to pick in an affinity's conditions.</summary>
	public IRecordChoiceService RecordChoices { get; }

	/// <summary>Logger for <typeparamref name="T"/>.</summary>
	public ILogger<T> Logger<T>() => this._loggerFactory.CreateLogger<T>();
}

/// <summary>
/// Creates the forms registered in the container: the only GUI code allowed to resolve from it.
/// </summary>
/// <remarks>
/// Dialogs are transient (a new instance per call), disposed by their caller; <see cref="MainForm"/> is a singleton.
/// <see cref="BagButtonSettings"/> (its icon grids are filled once) is kept here between openings at the same zoom
/// (<see cref="BagButtonSettings()"/>), never disposed by a caller.
/// </remarks>
public sealed class FormFactory
{
	private readonly IServiceProvider _provider;

	public FormFactory(IServiceProvider provider)
		=> this._provider = provider;

	/// <summary>The main window, owner of the item and bag tooltips.</summary>
	public MainForm MainForm => this._provider.GetRequiredService<MainForm>();

	private readonly Infrastructure.KeptDialog<BagButtonSettings> bagButtonSettings = new();

	/// <summary>
	/// The bag icon picker: kept between openings, since filling its icon grids is the slow part, and made again at the
	/// user's new zoom when it changed, as the other kept dialogs. Never disposed by the caller: the main window does.
	/// </summary>
	public BagButtonSettings BagButtonSettings()
	{
		float zoom = this._provider.GetRequiredService<Presentation.Win32.Contracts.IUIService>().Zoom;
		return this.bagButtonSettings.Get(this.MainForm, zoom, this.Create<BagButtonSettings>, out _);
	}

	/// <summary>
	/// Creates (or, for singletons, returns) the form <typeparamref name="TForm"/>. A new dialog designed at zoom 1 is
	/// scaled here to the user's zoom (<see cref="VaultForm.ApplyUserZoom"/>): the one place the dialogs get it.
	/// </summary>
	public TForm Create<TForm>() where TForm : Form
		=> (TForm)this.Create(typeof(TForm));

	/// <summary><see cref="Create{TForm}"/> for a form type known at run time (the automation's open_form).</summary>
	public Form Create(Type formType)
	{
		var form = (Form)this._provider.GetRequiredService(formType);
		if (form is VaultForm { FollowsUserZoom: true } dialog)
			dialog.ApplyUserZoom();
		return form;
	}
}
