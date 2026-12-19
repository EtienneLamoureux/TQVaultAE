using AwesomeAssertions;
using Microsoft.Extensions.Logging;
using Moq;
using System.Drawing;
using System.Text.Json;
using TQVaultAE.Application.Contracts.Services;
using TQVaultAE.Application.DTOs;
using TQVaultAE.Application.Session;
using TQVaultAE.Config.Tags;
using TQVaultAE.Services;

namespace TQVaultAE.Tests.Services;

/// <summary>
/// Unit tests for TagService class
/// </summary>
public class TagServiceTests
{
	private readonly Mock<ILogger<TagService>> _mockLogger;
	private readonly Mock<IGamePathService> _mockGamePathService;
	private readonly Mock<IFileIO> _mockFileIO;
	private readonly Mock<IPathIO> _mockPathIO;
	private readonly Mock<ITranslationService> _mockTranslationService;
	private readonly JsonSerializerOptions _jsonOptions;
	private readonly TagService _tagService;
	private readonly string _testConfigPath = """C:\Test\TagConfig.json""";

	public TagServiceTests()
	{
		_mockLogger = new Mock<ILogger<TagService>>();
		_mockGamePathService = new Mock<IGamePathService>();
		_mockFileIO = new Mock<IFileIO>();
		_mockPathIO = new Mock<IPathIO>();
		_mockTranslationService = new Mock<ITranslationService>();
		_jsonOptions = new JsonSerializerOptions { IncludeFields = true, PropertyNameCaseInsensitive = true };

		_mockGamePathService.Setup(x => x.TQVaultConfigFolder).Returns("""C:\Test""");
		_mockPathIO.Setup(x => x.Combine(It.IsAny<string>(), It.IsAny<string>())).Returns(_testConfigPath);
		_mockPathIO.Setup(x => x.GetFileName(It.IsAny<string>())).Returns("_TestPlayer");

		_tagService = new TagService(
			_mockLogger.Object,
			_mockGamePathService.Object,
			_mockFileIO.Object,
			_mockPathIO.Object,
			_jsonOptions
		);
	}

	private PlayerSave CreateTestPlayerSave()
	{
		return new PlayerSave("""C:\Test\_TestPlayer""", false, false, false, "", _mockTranslationService.Object, _mockPathIO.Object);
	}

	[Fact]
	public void Tags_WithEmptyConfig_ReturnsEmptyDictionary()
	{
		// Arrange
		_mockFileIO.Setup(x => x.Exists(_testConfigPath)).Returns(false);

		// Act
		var tags = _tagService.Tags;

		// Assert
		tags.Should().BeEmpty();
	}

	[Fact]
	public void Tags_WithExistingConfig_ReturnsOrderedDictionary()
	{
		// Arrange
		var config = new TagConfig
		{
			tags =
			[
			new TagInfo { name = "ZTag", color = new TagInfoColor { R = 255, G = 0, B = 0 } },
				new TagInfo { name = "ATag", color = new TagInfoColor { R = 0, G = 255, B = 0 } }
			]
		};
		var configJson = JsonSerializer.Serialize(config, _jsonOptions);
		_mockFileIO.Setup(x => x.Exists(_testConfigPath)).Returns(true);
		_mockFileIO.Setup(x => x.ReadAllText(_testConfigPath)).Returns(configJson);

		var service = new TagService(
			_mockLogger.Object,
			_mockGamePathService.Object,
			_mockFileIO.Object,
			_mockPathIO.Object,
			_jsonOptions
		);

		// Act
		var tags = service.Tags;

		// Assert
		tags.Should().HaveCount(2);
		tags.Keys.Should().ContainInOrder("ATag", "ZTag");
		tags["ATag"].Should().Be(Color.FromArgb(0, 255, 0));
		tags["ZTag"].Should().Be(Color.FromArgb(255, 0, 0));
	}

	[Fact]
	public void AddTag_WithNewTagName_ReturnsTrue()
	{
		// Arrange
		var tagName = "TestTag";

		// Act
		var result = _tagService.AddTag(tagName);

		// Assert
		result.Should().BeTrue();
		_mockFileIO.Verify(x => x.WriteAllText(_testConfigPath, It.IsAny<string>()), Times.Once);
	}

	[Fact]
	public void AddTag_WithExistingTagName_ReturnsFalse()
	{
		// Arrange
		var tagName = "TestTag";
		_tagService.AddTag(tagName);

		// Act
		var result = _tagService.AddTag(tagName);

		// Assert
		result.Should().BeFalse();
	}

	[Fact]
	public void AddTag_WithRGB_WithNewTagName_ReturnsTrue()
	{
		// Arrange
		var tagName = "TestTag";

		// Act
		var result = _tagService.AddTag(tagName, 255, 128, 64);

		// Assert
		result.Should().BeTrue();
		_mockFileIO.Verify(x => x.WriteAllText(_testConfigPath, It.IsAny<string>()), Times.Once);
	}

	[Fact]
	public void AssignTag_WithValidPlayerAndTag_ReturnsTrue()
	{
		// Arrange
		var tagName = "TestTag";
		_tagService.AddTag(tagName);
		var playerSave = CreateTestPlayerSave();

		// Act
		var result = _tagService.AssignTag(playerSave, tagName);

		// Assert
		result.Should().BeTrue();
		playerSave.Tags.Should().ContainKey(tagName);
		_mockFileIO.Verify(x => x.WriteAllText(_testConfigPath, It.IsAny<string>()), Times.Exactly(2));
	}

	[Fact]
	public void AssignTag_WithNonExistentTag_ReturnsFalse()
	{
		// Arrange
		var tagName = "NonExistentTag";
		var playerSave = CreateTestPlayerSave();

		// Act
		var result = _tagService.AssignTag(playerSave, tagName);

		// Assert
		result.Should().BeFalse();
		_mockFileIO.Verify(x => x.WriteAllText(_testConfigPath, It.IsAny<string>()), Times.Never);
	}

	[Fact]
	public void AssignTag_WithAlreadyAssignedTag_ReturnsFalse()
	{
		// Arrange
		var tagName = "TestTag";
		_tagService.AddTag(tagName);
		var playerSave = CreateTestPlayerSave();
		_tagService.AssignTag(playerSave, tagName);

		// Act
		var result = _tagService.AssignTag(playerSave, tagName);

		// Assert
		result.Should().BeFalse();
	}

	[Fact]
	public void UnassignTag_WithValidPlayerAndTag_ReturnsTrue()
	{
		// Arrange
		var tagName = "TestTag";
		_tagService.AddTag(tagName);
		var playerSave = CreateTestPlayerSave();
		_tagService.AssignTag(playerSave, tagName);

		// Act
		var result = _tagService.UnassignTag(playerSave, tagName);

		// Assert
		result.Should().BeTrue();
		playerSave.Tags.Should().NotContainKey(tagName);
	}

	[Fact]
	public void UnassignTag_WithNonExistentTag_ReturnsFalse()
	{
		// Arrange
		var tagName = "NonExistentTag";
		var playerSave = CreateTestPlayerSave();

		// Act
		var result = _tagService.UnassignTag(playerSave, tagName);

		// Assert
		result.Should().BeFalse();
	}

	[Fact]
	public void DeleteTag_WithExistingTag_ReturnsTrue()
	{
		// Arrange
		var tagName = "TestTag";
		_tagService.AddTag(tagName);

		// Act
		var result = _tagService.DeleteTag(tagName);

		// Assert
		result.Should().BeTrue();
		_mockFileIO.Verify(x => x.WriteAllText(_testConfigPath, It.IsAny<string>()), Times.Exactly(2));
	}

	[Fact]
	public void DeleteTag_WithNonExistentTag_ReturnsFalse()
	{
		// Arrange
		var tagName = "NonExistentTag";

		// Act
		var result = _tagService.DeleteTag(tagName);

		// Assert
		result.Should().BeFalse();
	}

	[Fact]
	public void DeleteTag_WithAssignedTags_RemovesFromMappings()
	{
		// Arrange
		var tagName = "TestTag";
		_tagService.AddTag(tagName);
		var playerSave = CreateTestPlayerSave();
		_tagService.AssignTag(playerSave, tagName);

		// Act
		var result = _tagService.DeleteTag(tagName);

		// Manually refresh player tags since DeleteTag doesn't call LoadTags
		_tagService.LoadTags(playerSave);

		// Assert
		result.Should().BeTrue();
		playerSave.Tags.Should().NotContainKey(tagName);
	}

	private TagConfig LastWrittenConfig()
	{
		var content = (string)_mockFileIO.Invocations
			.Last(i => i.Method.Name == nameof(IFileIO.WriteAllText))
			.Arguments[1];
		return JsonSerializer.Deserialize<TagConfig>(content, _jsonOptions)!;
	}

	[Fact]
	public void DeleteTag_WhenItWasTheCharactersLastTag_RemovesTheCharactersEntry()
	{
		// Arrange
		_tagService.AddTag("TestTag");
		var playerSave = CreateTestPlayerSave();
		_tagService.AssignTag(playerSave, "TestTag");

		// Act
		_tagService.DeleteTag("TestTag");

		// Assert - no empty "tags": [] entry is written
		LastWrittenConfig().mapping.Should().BeEmpty();
	}

	[Fact]
	public void DeleteTag_WhenTheCharacterHasOtherTags_KeepsTheEntryWithTheOthers()
	{
		// Arrange
		_tagService.AddTag("Farm");
		_tagService.AddTag("Trade");
		var playerSave = CreateTestPlayerSave();
		_tagService.AssignTag(playerSave, "Farm");
		_tagService.AssignTag(playerSave, "Trade");

		// Act
		_tagService.DeleteTag("Farm");

		// Assert
		var mapping = LastWrittenConfig().mapping;
		mapping.Should().ContainSingle();
		mapping[0].tags.Should().Equal("Trade");
	}

	[Fact]
	public void UnassignTag_WhenItWasTheCharactersLastTag_RemovesTheCharactersEntry()
	{
		// Arrange
		_tagService.AddTag("TestTag");
		var playerSave = CreateTestPlayerSave();
		_tagService.AssignTag(playerSave, "TestTag");

		// Act
		_tagService.UnassignTag(playerSave, "TestTag");

		// Assert
		LastWrittenConfig().mapping.Should().BeEmpty();
		_tagService.Tags.Should().ContainKey("TestTag");
	}

	[Fact]
	public void SaveConfig_WithEmptyEntriesFromAnOlderFile_DropsThem()
	{
		// Arrange - a file written by an older version, with a leftover empty entry
		var config = new TagConfig
		{
			tags = [new TagInfo { name = "Farm" }],
			mapping =
			[
				new TagMapItem { player = "Empty", tags = [] },
				new TagMapItem { player = "Tagged", tags = ["Farm"] },
			]
		};
		_mockFileIO.Setup(x => x.Exists(_testConfigPath)).Returns(true);
		_mockFileIO.Setup(x => x.ReadAllText(_testConfigPath)).Returns(JsonSerializer.Serialize(config, _jsonOptions));
		_tagService.ReadConfig();

		// Act
		_tagService.SaveConfig();

		// Assert
		LastWrittenConfig().mapping.Select(m => m.player).Should().Equal("Tagged");
	}

	[Fact]
	public void VaultFolderChanged_UsesTheTagsOfTheNewFolder_AndKeepsTheFileOfTheOldOne()
	{
		// Arrange - two vault folders, each with its tag on the same character
		string Config(string tag) => JsonSerializer.Serialize(new TagConfig
		{
			tags = [new TagInfo { name = tag }],
			mapping = [new TagMapItem { player = "TestPlayer", tags = [tag] }],
		}, _jsonOptions);
		string oldConfig = Config("Old");
		var files = new Dictionary<string, string> { ["old/TagConfig.json"] = oldConfig, ["new/TagConfig.json"] = Config("New") };
		string folder = "old";
		_mockGamePathService.Setup(x => x.TQVaultConfigFolder).Returns(() => folder);
		_mockPathIO.Setup(x => x.Combine(It.IsAny<string[]>())).Returns<string[]>(parts => string.Join('/', parts));
		_mockFileIO.Setup(x => x.Exists(It.IsAny<string>())).Returns<string>(files.ContainsKey);
		_mockFileIO.Setup(x => x.ReadAllText(It.IsAny<string>())).Returns<string>(file => files[file]);
		_mockFileIO.Setup(x => x.WriteAllText(It.IsAny<string>(), It.IsAny<string>())).Callback<string, string>((file, text) => files[file] = text);
		var service = new TagService(_mockLogger.Object, _mockGamePathService.Object, _mockFileIO.Object, _mockPathIO.Object, _jsonOptions);
		var playerSave = CreateTestPlayerSave();
		service.LoadTags(playerSave);
		playerSave.Tags.Keys.Should().Equal("Old");

		// Act
		folder = "new";
		service.LoadTags(playerSave);
		service.AddTag("Added");

		// Assert
		playerSave.Tags.Keys.Should().Equal("New");
		JsonSerializer.Deserialize<TagConfig>(files["new/TagConfig.json"], _jsonOptions)!.tags.Select(t => t.name).Should().Equal("New", "Added");
		files["old/TagConfig.json"].Should().Be(oldConfig);
	}

	[Fact]
	public void LoadTags_WithPlayerHavingTags_LoadsTagsToPlayer()
	{
		// Arrange
		var tagName = "TestTag";
		_tagService.AddTag(tagName, 255, 128, 64);
		var playerSave = CreateTestPlayerSave();
		_tagService.AssignTag(playerSave, tagName);

		// Clear tags to test loading
		playerSave.Tags.Clear();

		// Act
		_tagService.LoadTags(playerSave);

		// Assert
		playerSave.Tags.Should().HaveCount(1);
		playerSave.Tags.Should().ContainKey(tagName);
		playerSave.Tags[tagName].Should().Be(Color.FromArgb(255, 128, 64));
	}

	[Fact]
	public void LoadTags_WithPlayerHavingNoTags_ClearsPlayerTags()
	{
		// Arrange
		var tagName = "TestTag";
		_tagService.AddTag(tagName);
		var playerSave = CreateTestPlayerSave();
		playerSave.Tags.Add(tagName, Color.Red);

		// Act
		_tagService.LoadTags(playerSave);

		// Assert
		playerSave.Tags.Should().BeEmpty();
	}

	[Fact]
	public void ReadConfig_WithExistingFile_LoadsConfig()
	{
		// Arrange
		var config = new TagConfig
		{
			tags =
		[
			new TagInfo { name = "TestTag", color = new TagInfoColor { R = 255, G = 0, B = 0 } }
			]
		};
		var configJson = JsonSerializer.Serialize(config);
		_mockFileIO.Setup(x => x.Exists(_testConfigPath)).Returns(true);
		_mockFileIO.Setup(x => x.ReadAllText(_testConfigPath)).Returns(configJson);

		// Act
		_tagService.ReadConfig();

		// Assert
		_mockFileIO.Verify(x => x.ReadAllText(_testConfigPath), Times.Once);
	}

	[Fact]
	public void ReadConfig_WithNonExistentFile_CreatesEmptyConfig()
	{
		// Arrange
		_mockFileIO.Setup(x => x.Exists(_testConfigPath)).Returns(false);

		// Act
		_tagService.ReadConfig();

		// Assert
		_mockFileIO.Verify(x => x.ReadAllText(_testConfigPath), Times.Never);
	}

	[Fact]
	public void SaveConfig_WithNullConfig_DoesNotSave()
	{
		// Arrange
		_tagService.ReadConfig();

		// Act & Assert
		_mockFileIO.Verify(x => x.WriteAllText(_testConfigPath, It.IsAny<string>()), Times.Never);
	}

	[Fact]
	public void SaveConfig_WithValidConfig_SavesToFile()
	{
		// Arrange
		var service = new TagService(
			_mockLogger.Object,
			_mockGamePathService.Object,
			_mockFileIO.Object,
			_mockPathIO.Object,
			_jsonOptions
		);
		service.AddTag("TestTag");

		// Act
		service.SaveConfig();

		// Assert
		_mockFileIO.Verify(x => x.WriteAllText(_testConfigPath, It.IsAny<string>()), Times.AtLeastOnce);
	}

	[Fact]
	public void UpdateTag_WithExistingTag_ReturnsTrue()
	{
		// Arrange
		var tagNameOld = "OldTag";
		var tagNameNew = "NewTag";
		_tagService.AddTag(tagNameOld);

		// Act
		var result = _tagService.UpdateTag(tagNameOld, tagNameNew, 255, 128, 64);

		// Assert
		result.Should().BeTrue();
		_mockFileIO.Verify(x => x.WriteAllText(_testConfigPath, It.IsAny<string>()), Times.Exactly(2));
	}

	[Fact]
	public void UpdateTag_WithNonExistentTag_ReturnsFalse()
	{
		// Arrange
		var tagNameOld = "NonExistentTag";
		var tagNameNew = "NewTag";

		// Act
		var result = _tagService.UpdateTag(tagNameOld, tagNameNew, 255, 128, 64);

		// Assert
		result.Should().BeFalse();
		_mockFileIO.Verify(x => x.WriteAllText(_testConfigPath, It.IsAny<string>()), Times.Never);
	}

	[Fact]
	public void UpdateTag_WithAssignedTags_UpdatesMappings()
	{
		// Arrange
		var tagNameOld = "OldTag";
		var tagNameNew = "NewTag";
		_tagService.AddTag(tagNameOld);
		var playerSave = CreateTestPlayerSave();
		_tagService.AssignTag(playerSave, tagNameOld);

		// Act
		var result = _tagService.UpdateTag(tagNameOld, tagNameNew, 255, 128, 64);

		// Manually refresh player tags since UpdateTag doesn't call LoadTags
		_tagService.LoadTags(playerSave);

		// Assert
		result.Should().BeTrue();
		playerSave.Tags.Should().NotContainKey(tagNameOld);
		playerSave.Tags.Should().ContainKey(tagNameNew);
	}

	[Theory]
	[InlineData(null, TagNameError.Empty)]
	[InlineData("", TagNameError.Empty)]
	[InlineData("   ", TagNameError.Empty)]
	[InlineData("Farm", TagNameError.AlreadyExists)]
	[InlineData("FARM", TagNameError.AlreadyExists)]
	[InlineData("Mules", TagNameError.None)]
	public void ValidateTagName_ForANewTag_RefusesEmptyAndExistingNamesIgnoringCase(string? name, TagNameError expected)
	{
		// Arrange
		_tagService.AddTag("Farm");

		// Act
		var error = _tagService.ValidateTagName(name);

		// Assert
		error.Should().Be(expected);
	}

	[Theory]
	[InlineData("Farm", TagNameError.SameAsCurrent)]
	[InlineData("farm", TagNameError.SameAsCurrent)]
	[InlineData("Trade", TagNameError.AlreadyExists)]
	[InlineData("Mules", TagNameError.None)]
	public void ValidateTagName_ForARename_TellsASameNameApartFromAnotherTagsName(string name, TagNameError expected)
	{
		// Arrange - the current name is also an existing name, so it must be told apart first
		_tagService.AddTag("Farm");
		_tagService.AddTag("Trade");

		// Act
		var error = _tagService.ValidateTagName(name, currentName: "Farm");

		// Assert
		error.Should().Be(expected);
	}

	[Fact]
	public void ReadConfig_CorruptFile_GivesNoTags_AndSavingLeavesTheFileAsItIs()
	{
		_mockFileIO.Setup(x => x.Exists(_testConfigPath)).Returns(true);
		_mockFileIO.Setup(x => x.ReadAllText(_testConfigPath)).Returns("{ \"tags\": [");

		_tagService.ReadConfig();
		_tagService.AddTag("Farm", 1, 2, 3);
		_tagService.SaveConfig();

		_tagService.Tags.Should().ContainKey("Farm");
		_mockFileIO.Verify(x => x.WriteAllText(_testConfigPath, It.IsAny<string>()), Times.Never);
	}
}
