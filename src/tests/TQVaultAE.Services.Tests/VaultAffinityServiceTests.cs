using System.Collections.Concurrent;
using System.Text.Json;
using AwesomeAssertions;
using Moq;
using TQVaultAE.Application.Affinity;
using TQVaultAE.Application.Contracts.Providers;
using TQVaultAE.Application.Contracts.Services;
using TQVaultAE.Application.DTOs;
using TQVaultAE.Application.Results;
using TQVaultAE.Application.Session;
using TQVaultAE.Domain.Entities;
using TQVaultAE.Domain.Results;
using TQVaultAE.Services;

namespace TQVaultAE.Tests.Services;

/// <summary><see cref="VaultAffinityService"/>: only the vaults the user changed are touched.</summary>
public class VaultAffinityServiceTests
{
	private readonly Mock<IVaultService> _vaults = new();
	private readonly Mock<IVaultAffinityOrderService> _order = new();
	private readonly Mock<IItemDatabaseService> _items = new();
	private readonly Dictionary<string, PlayerCollection> _loaded = [];
	private readonly SessionContext _session = new();
	private readonly Mock<IItemProvider> _itemProvider = new();
	private readonly VaultAffinityService _service;

	public VaultAffinityServiceTests()
	{
		_vaults.Setup(v => v.GetVaultList()).Returns(() => [.. _loaded.Keys.Where(name => name != "New"), "Broken"]);
		_vaults.Setup(v => v.GetLoadedVaults()).Returns(() => [.. _session.Vaults.LoadedEntries().Select(entry => entry.Value).OfType<PlayerCollection>()]);
		_vaults.Setup(v => v.LoadVault(It.IsAny<string>())).Returns<string>(name => _loaded.TryGetValue(name, out var vault)
			? new VaultLoadResult { Vault = vault, VaultLoaded = true }
			: new VaultLoadResult { Error = new IOException("unreadable") });
		_vaults.Setup(v => v.BuildVaultChoices(It.IsAny<IEnumerable<string>>(), null, null, false)).Returns<IEnumerable<string>, string?, string?, bool>((names, _, _, _) => [.. names]);
		_order.Setup(o => o.Sort(It.IsAny<IEnumerable<string>>())).Returns<IEnumerable<string>>(names => [.. names]);
		_order.Setup(o => o.Order).Returns([]);
		_order.Setup(o => o.SetOrder(It.IsAny<IEnumerable<string>>())).Returns(true);
		_itemProvider.Setup(i => i.GetSkillAugments(It.IsAny<Item>())).Returns([]);
		_service = new(_vaults.Object, _order.Object, _items.Object, _itemProvider.Object, new Mock<ISkillTreeProvider>().Object, new Mock<IItemModService>().Object);
	}

	private PlayerCollection Vault(string name, string? affinity = null)
	{
		var vault = new PlayerCollection(name, name) { IsVault = true };
		vault.LoadAffinity(affinity is null ? null : JsonSerializer.Deserialize<JsonElement>(affinity));
		return _loaded[name] = vault;
	}

	[Fact]
	public void Apply_ChangesOnlyTheVaultsEdited()
	{
		var rings = Vault("Rings");
		var kept = Vault("Kept", """{"rules":[{"conditions":[{"field":"Kind","operator":"Equal","values":["relic"]}]}]}""");
		var unread = Vault("Unread", """{"rules":[{"conditions":[{"field":"FromTheFuture"}]}]}""");
		var edit = _service.Edit();
		edit.Names.Should().BeEquivalentTo("Rings", "Kept", "Unread");
		edit["Unread"].IsUnread.Should().BeTrue();

		edit["Rings"].Simple = new() { Kinds = ["ring"] };
		_service.Apply(edit).Should().BeTrue();

		rings.IsModified.Should().BeTrue();
		SimpleAffinity.From(rings.Affinity)!.Kinds.Should().Equal("ring");
		kept.IsModified.Should().BeFalse();
		unread.IsModified.Should().BeFalse();
		unread.UnreadAffinity.Should().NotBeNull();
		_order.Verify(o => o.SetOrder(new[] { "Kept", "Unread", "Rings" }), Times.Once);
	}

	[Fact]
	public void Apply_Twice_WritesOnlyWhatWasEditedSince()
	{
		var rings = Vault("Rings");
		var unread = Vault("Unread", """{"rules":[{"conditions":[{"field":"FromTheFuture"}]}]}""");
		var edit = _service.Edit();
		edit["Rings"].Simple = new() { Kinds = ["ring"] };
		edit["Unread"].Clear();
		_service.Apply(edit);
		edit.IsTouched.Should().BeFalse();
		edit["Unread"].IsUnread.Should().BeFalse();

		_service.Apply(edit);
		_order.Verify(o => o.SetOrder(It.IsAny<IEnumerable<string>>()), Times.Once);

		edit["Rings"].Clear();
		_service.Apply(edit);
		rings.Affinity.Should().BeNull();
		unread.UnreadAffinity.Should().BeNull();
	}

	[Fact]
	public void Apply_OrderNotSaved_IsTriedAgain()
	{
		Vault("Rings");
		var edit = _service.Edit();
		edit["Rings"].Simple = new() { Kinds = ["ring"] };
		_order.Setup(o => o.SetOrder(It.IsAny<IEnumerable<string>>())).Returns(false);

		_service.Apply(edit).Should().BeFalse();

		edit.Changed.Should().BeEmpty();
		edit.IsChanged.Should().BeTrue();
	}

	[Fact]
	public void Apply_NothingEdited_WritesNothing()
	{
		Vault("Rings");

		_service.Apply(_service.Edit()).Should().BeTrue();

		_order.Verify(o => o.SetOrder(It.IsAny<IEnumerable<string>>()), Times.Never);
	}

	[Fact]
	public void Apply_VaultThatCannotBeRead_KeepsItsPlace_ADeletedOneLosesIt()
	{
		Vault("First", """{"rules":[{"conditions":[{"field":"Kind","operator":"Equal","values":["relic"]}]}]}""");
		Vault("Rings");
		_order.Setup(o => o.Order).Returns(["First", "Deleted", "Broken"]);
		var edit = _service.Edit();

		edit["Rings"].Simple = new() { Kinds = ["ring"] };
		_service.Apply(edit);

		_order.Verify(o => o.SetOrder(new[] { "First", "Broken", "Rings" }), Times.Once);
	}

	[Fact]
	public void Apply_VaultDeletedMeanwhile_IsNotReadAgain()
	{
		Vault("Rings");
		Vault("Gone");
		var edit = _service.Edit();
		edit["Gone"].Simple = new() { Kinds = ["ring"] };
		_loaded.Remove("Gone");
		_vaults.Invocations.Clear();

		_service.Apply(edit).Should().BeTrue();

		_vaults.Verify(v => v.LoadVault("Gone"), Times.Never);
		_order.Verify(o => o.SetOrder(It.IsAny<IEnumerable<string>>()), Times.Never);
	}

	[Fact]
	public void Edit_ListsAVaultThatHasNoFileYet()
	{
		Vault("Saved");
		var unsaved = Vault("New");
		_session.Vaults.GetOrAddAtomic("New", _ => unsaved);
		_session.Vaults.GetOrAddAtomic("Saved", _ => _loaded["Saved"]);

		_service.Edit().Names.Should().Equal("Saved", "New");
	}

	[Fact]
	public void AttractingVaults_AreThoseWithAnAffinityThatCouldBeRead_InTheUsersOrder()
	{
		const string Relics = """{"rules":[{"conditions":[{"field":"Kind","operator":"Equal","values":["relic"]}]}]}""";
		Vault("None");
		Vault("Unread", """{"rules":[{"conditions":[{"field":"FromTheFuture"}]}]}""");
		var first = Vault("A", Relics);
		var second = Vault("B", Relics);
		_order.Setup(o => o.Sort(It.IsAny<IEnumerable<string>>())).Returns<IEnumerable<string>>(names => [.. names.OrderDescending()]);

		_service.AttractingVaults().Should().Equal(second, first);
	}

	[Fact]
	public void LoadedItems_LeavesOutLoadoutCopies_EmptySlots_AndOtherFoldersVaults()
	{
		static SearchResult Result(SackType type, string record = "records/item.dbr", string file = "Rings")
			=> new(new Item { BaseItemId = RecordId.Create(record), Place = new ContainerPlace { SackType = type, Path = file } }, new Lazy<ToFriendlyNameResult>(() => throw new InvalidOperationException()));
		_session.Vaults.GetOrAddAtomic("Rings", _ => Vault("Rings"));
		var owned = Result(SackType.Vault);
		_items.Setup(i => i.ItemDatabase).Returns(new ConcurrentBag<SearchResult> { owned, Result(SackType.Loadout), Result(SackType.Equipment, string.Empty), Result(SackType.Vault, file: "Other folder") });

		_service.LoadedItems().Should().ContainSingle().Which.Should().Be(new AffinityItem(owned, null));
	}
}
