using System.Text.Json;
using AwesomeAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using TQVaultAE.Application.Contracts.Services;
using TQVaultAE.Services;

namespace TQVaultAE.Tests.Services;

/// <summary><see cref="VaultAffinityOrderService"/>: the order the affinities are tried in, and its file.</summary>
public class VaultAffinityOrderServiceTests
{
	private const string OrderPath = "config/VaultAffinityOrder.json";
	private readonly Mock<IFileIO> _fileIO = new();
	private string? _file;

	private VaultAffinityOrderService Create()
	{
		var paths = new Mock<IGamePathService>();
		paths.Setup(p => p.TQVaultConfigFolder).Returns("config");
		var pathIO = new Mock<IPathIO>();
		pathIO.Setup(p => p.Combine(It.IsAny<string[]>())).Returns<string[]>(parts => string.Join('/', parts));
		_fileIO.Setup(f => f.Exists(OrderPath)).Returns(() => _file is not null);
		_fileIO.Setup(f => f.ReadAllText(OrderPath)).Returns(() => _file!);
		_fileIO.Setup(f => f.WriteAllText(OrderPath, It.IsAny<string>())).Callback<string, string>((_, text) => _file = text);
		return new(NullLogger<VaultAffinityOrderService>.Instance, paths.Object, _fileIO.Object, pathIO.Object, new JsonSerializerOptions());
	}

	[Fact]
	public void Sort_PutsTheVaultsWithoutAPlaceLast_InTheirOwnOrder()
	{
		Create().SetOrder(["Rings", "Relics"]).Should().BeTrue();

		// Read again from the file, whatever the case of the names.
		Create().Sort(["Alpha", "relics", "Beta", "Rings"]).Should().Equal("Rings", "relics", "Alpha", "Beta");
	}

	[Fact]
	public void Rename_KeepsThePlace_AndDropsTheOneADeletedVaultLeft()
	{
		var order = Create();
		order.SetOrder(["Old", "Rings", "Relics"]);

		order.Rename("rings", "Old");

		Create().Sort(["Relics", "Old"]).Should().Equal("Old", "Relics");
		JsonSerializer.Deserialize<VaultAffinityOrderService.OrderFile>(_file!)!.vaults.Should().Equal("Old", "Relics");
	}

	[Fact]
	public void Rename_VaultWithoutAPlace_WritesNothing()
	{
		Create().Rename("Rings", "Jewels");

		_file.Should().BeNull();
	}

	[Fact]
	public void UnreadableFile_IsNeverWrittenOver()
	{
		_file = "{ broken";

		Create().SetOrder(["Rings"]).Should().BeFalse();

		_file.Should().Be("{ broken");
	}

	[Fact]
	public void VaultFolderChanged_ReadsAndWritesTheOrderOfTheNewFolder()
	{
		var files = new Dictionary<string, string>
		{
			["old/VaultAffinityOrder.json"] = """{"vaults":["A","B"]}""",
			["new/VaultAffinityOrder.json"] = """{"vaults":["B","A"]}""",
		};
		string folder = "old";
		var paths = new Mock<IGamePathService>();
		paths.Setup(p => p.TQVaultConfigFolder).Returns(() => folder);
		var pathIO = new Mock<IPathIO>();
		pathIO.Setup(p => p.Combine(It.IsAny<string[]>())).Returns<string[]>(parts => string.Join('/', parts));
		_fileIO.Setup(f => f.Exists(It.IsAny<string>())).Returns<string>(files.ContainsKey);
		_fileIO.Setup(f => f.ReadAllText(It.IsAny<string>())).Returns<string>(file => files[file]);
		_fileIO.Setup(f => f.WriteAllText(It.IsAny<string>(), It.IsAny<string>())).Callback<string, string>((file, text) => files[file] = text);
		var order = new VaultAffinityOrderService(NullLogger<VaultAffinityOrderService>.Instance, paths.Object, _fileIO.Object, pathIO.Object, new JsonSerializerOptions());
		order.Sort(["A", "B"]).Should().Equal("A", "B");

		folder = "new";
		order.Sort(["A", "B"]).Should().Equal("B", "A");
		order.SetOrder(["B"]).Should().BeTrue();

		files["old/VaultAffinityOrder.json"].Should().Be("""{"vaults":["A","B"]}""");
		JsonSerializer.Deserialize<VaultAffinityOrderService.OrderFile>(files["new/VaultAffinityOrder.json"])!.vaults.Should().Equal("B");
	}

	[Fact]
	public void SetOrder_WriteFails_ReportsItAndKeepsTheOrderForTheSession()
	{
		var order = Create();
		_fileIO.Setup(f => f.WriteAllText(OrderPath, It.IsAny<string>())).Throws<IOException>();

		order.SetOrder(["B", "A"]).Should().BeFalse();

		order.Sort(["A", "B"]).Should().Equal("B", "A");
	}
}
