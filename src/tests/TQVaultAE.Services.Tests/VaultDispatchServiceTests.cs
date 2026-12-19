using System.Drawing;
using AwesomeAssertions;
using Microsoft.Extensions.Logging;
using Moq;
using TQVaultAE.Application.Affinity;
using TQVaultAE.Application.Contracts.Providers;
using TQVaultAE.Application.Contracts.Services;
using TQVaultAE.Application.Results;
using TQVaultAE.Application.Session;
using TQVaultAE.Config;
using TQVaultAE.Domain.Actions;
using TQVaultAE.Domain.Entities;
using TQVaultAE.Services;

namespace TQVaultAE.Tests.Services;

/// <summary><see cref="VaultDispatchService"/>, on the real <see cref="ResultsMoveService"/>.</summary>
public class VaultDispatchServiceTests
{
	private readonly SessionContext _session = new();
	private readonly Mock<IVaultAffinityService> _affinities = new();
	private readonly List<PlayerCollection> _attracting = [];
	private readonly HashSet<Item> _unknown = new(ReferenceEqualityComparer.Instance);
	private readonly PlayerCollection _source;
	private readonly VaultDispatchService _service;

	public VaultDispatchServiceTests()
	{
		var itemEdit = new Mock<IItemEditService>();
		itemEdit.Setup(e => e.SettleAll(It.IsAny<SackCollection>(), It.IsAny<Size>(), It.IsAny<IEnumerable<Item>>(), It.IsAny<string?>(), It.IsAny<Func<SackCollection, Item, bool>?>()))
			.Returns(new SettleResult([], []));
		_affinities.Setup(a => a.AttractingVaults()).Returns(() => _attracting);
		_affinities.Setup(a => a.FactsOf(It.IsAny<Item>())).Returns<Item>(item => _unknown.Contains(item) ? null : new ItemFacts { Record = item.BaseItemId.Raw });
		var moves = new ResultsMoveService(new Mock<ILogger<ResultsMoveService>>().Object, _session
			, new ItemMovementService(new Mock<ILogger<ItemMovementService>>().Object), itemEdit.Object, new Mock<ILoadoutService>().Object
			, new Mock<ICharacterReadOnlyService>().Object, new Mock<IItemProvider>().Object, new Mock<IGameMapService>().Object, new PathIO(), new UserSettings());
		_service = new(_affinities.Object, moves);
		_source = Vault("Source");
	}

	/// <summary>A vault of the session; with a pattern, it attracts the records that match.</summary>
	private PlayerCollection Vault(string name, string? attracts = null, int bags = 2, string? mod = null)
	{
		var vault = new PlayerCollection(name, $"{name}.vault.json") { IsVault = true, Mod = mod };
		vault.CreateEmptySacks(bags);
		_session.Vaults.GetOrAddAtomic(vault.PlayerFile, _ => vault);
		if (attracts is not null)
		{
			vault.ChangeAffinity(new([new([new(AffinityField.Record, AffinityOperator.Equal, [attracts])])]));
			_attracting.Add(vault);
		}

		return vault;
	}

	private static Item Put(PlayerCollection vault, string record, int x = 0, int width = 1, int height = 1, int bag = 0)
	{
		var item = new Item
		{
			BaseItemId = RecordId.Create(record),
			Width = width,
			Height = height,
			Location = new Point(x, 0),
			Place = new ContainerPlace { Path = vault.PlayerFile, Name = vault.PlayerName, SackNumber = bag, SackType = SackType.Vault },
		};
		vault.GetSack(bag)!.AddItem(item);
		return item;
	}

	/// <summary>Leaves no room in a bag.</summary>
	private static void Fill(PlayerCollection vault, int bag)
		=> Put(vault, "filler", 0, SackLayout.VaultBagSize.Width, SackLayout.VaultBagSize.Height, bag);

	[Fact]
	public void Dispatch_TheFirstVaultOfTheOrderWins()
	{
		var rings = Vault("Rings", "ring*");
		var all = Vault("All", "*");
		var ring = Put(_source, "ring");
		var sword = Put(_source, "sword", 1);

		var outcome = _service.Dispatch([ring, sword]);

		rings.GetSack(0)!.Should().Equal(ring);
		all.GetSack(0)!.Should().Equal(sword);
		outcome.Taken.Select(t => (t.Vault, t.Items.Count)).Should().Equal(("Rings", 1), ("All", 1));
		outcome.Moves.Skipped.Should().BeEmpty();
	}

	[Fact]
	public void Dispatch_BagFull_TakesTheNextBag_ThenTheNextVault_ElseTheItemStays()
	{
		var first = Vault("First", "ring*");
		Fill(first, 0);
		var ring = Put(_source, "ring");
		_service.Dispatch([ring]);
		first.GetSack(1)!.Should().Equal(ring);

		first.GetSack(1)!.EmptySack();
		Fill(first, 1);
		var second = Vault("Second", "ring*", bags: 1);
		var other = Put(_source, "ring2");
		_service.Dispatch([other]);
		second.GetSack(0)!.Should().Equal(other);

		second.GetSack(0)!.EmptySack();
		Fill(second, 0);
		var last = Put(_source, "ring3");
		var current = Vault("Current");
		_service.Dispatch([last], current).Moves.Skipped.Should().Equal(new ResultsMoveSkipped(last, ResultsMoveSkip.NoRoom));
		_source.GetSack(0)!.Should().Equal(last);
		current.GetSack(0)!.Should().BeEmpty("an item an affinity takes does not fall into the current vault");
	}

	[Fact]
	public void Dispatch_ItemNoAffinityTakes_StaysOrGoesToTheVaultGiven()
	{
		Vault("Rings", "ring*");
		var current = Vault("Current");
		var sword = Put(_source, "sword");

		_service.Dispatch([sword]).Moves.Skipped.Should().Equal(new ResultsMoveSkipped(sword, ResultsMoveSkip.NoAffinity));
		_source.GetSack(0)!.Should().Equal(sword);

		_service.Dispatch([sword], current).Taken.Single().Vault.Should().Be("Current");
		current.GetSack(0)!.Should().Equal(sword);
	}

	[Fact]
	public void Dispatch_UnknownRecord_AndWornItem_StayEvenWithAVaultForTheRest()
	{
		Vault("All", "*");
		var unknown = Put(_source, "lost");
		_unknown.Add(unknown);
		var worn = new Item { BaseItemId = RecordId.Create("helm"), Place = new ContainerPlace { SackType = SackType.Equipment } };

		var outcome = _service.Dispatch([unknown, worn], Vault("Current"));

		outcome.Moves.Skipped.Should().BeEquivalentTo([new ResultsMoveSkipped(unknown, ResultsMoveSkip.UnknownRecord), new ResultsMoveSkipped(worn, ResultsMoveSkip.Worn)]);
		outcome.Batches.Should().BeEmpty();
	}

	[Fact]
	public void Dispatch_OnlyToVaultsOfTheItemsMap()
	{
		Vault("Modded", "ring*", mod: "SomeMod|custommaps");
		var ring = Put(_source, "ring");
		ring.SetContainerMod(null);
		_service.Dispatch([ring], Vault("Current")).Moves.Skipped.Should().Equal(new ResultsMoveSkipped(ring, ResultsMoveSkip.OtherMap));

		ring.SetContainerMod("somemod|CUSTOMMAPS");
		_service.Dispatch([ring]).Taken.Single().Vault.Should().Be("Modded");
	}

	[Fact]
	public void Dispatch_FromAVaultThatTakesTheItemItself_LeavesIt_ButABetterVaultTakesIt()
	{
		var first = Vault("First", "ring*");
		var second = Vault("Second", "*");
		var sword = Put(second, "sword");
		var ring = Put(second, "ring", 1);
		Vault("Third", "*");

		var outcome = _service.Dispatch([sword, ring]);

		first.GetSack(0)!.Should().Equal(ring);
		second.GetSack(0)!.Should().Equal(sword);
		outcome.Moves.Skipped.Should().Equal(new ResultsMoveSkipped(sword, ResultsMoveSkip.AlreadyThere));
	}

	[Fact]
	public void Dispatch_ReadOnlyContainer_KeepsItsItem()
	{
		Vault("All", "*");
		var sword = Put(_source, "sword");
		_source.GetSack(0)!.IsReadOnly = true;

		_service.Dispatch([sword]).Moves.Skipped.Should().Equal(new ResultsMoveSkipped(sword, ResultsMoveSkip.ReadOnly));
	}

	[Fact]
	public void Undo_PutsTheItemsOfEveryVaultBack()
	{
		Vault("Rings", "ring*");
		Vault("Swords", "sword*");
		var ring = Put(_source, "ring", 3);
		var sword = Put(_source, "sword", 5, 1, 3);
		var kept = Put(_source, "helm", 7);

		var outcome = _service.Dispatch([ring, sword, kept]);
		outcome.Batches.Should().HaveCount(2);
		var undone = _service.Undo(outcome.Batches);

		undone.Done.Should().HaveCount(2).And.Contain([ring, sword]);
		undone.Skipped.Should().BeEmpty();
		_source.GetSack(0)!.Should().HaveCount(3).And.Contain([ring, sword, kept]);
		(ring.PositionX, sword.PositionX).Should().Be((3, 5));
		ring.Place.Name.Should().Be("Source");
		_attracting.Should().AllSatisfy(vault => vault.GetSack(0)!.Should().BeEmpty());
	}

	[Theory]
	[InlineData(Item.ICLASS_POTIONHEALTH, false)]
	[InlineData(Item.ICLASS_POTIONMANA, false)]
	[InlineData(Item.ICLASS_QUESTITEM, false)]
	[InlineData(Item.ICLASS_SCROLL_ETERNAL, true)]
	[InlineData("OneShot_Scroll", true)]
	[InlineData("WeaponMelee_Sword", true)]
	public void ToDispatch_ACharacterKeepsItsPotionsAndQuestItems_AVaultDoesNot(string itemClass, bool leavesTheCharacter)
	{
		var item = Put(_source, "item");
		item.baseItemInfo = InfoOfClass(itemClass);
		_service.ToDispatch(_source.GetSack(0)!).Should().Equal(item);

		item.Place.SackType = SackType.Player;
		_service.ToDispatch(_source.GetSack(0)!).Should().HaveCount(leavesTheCharacter ? 1 : 0);
	}

	private static Info InfoOfClass(string itemClass)
	{
		var record = new DBRecordCollection(RecordId.Create("records/item.dbr"), string.Empty);
		record.Set(new Variable("Class", VariableDataType.StringVar, 1) { [0] = itemClass });
		return new Info(record);
	}
}
