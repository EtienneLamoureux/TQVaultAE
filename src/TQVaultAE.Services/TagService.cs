using Microsoft.Extensions.Logging;
using TQVaultAE.Application.Session;
using TQVaultAE.Config.Tags;
using System.Text.Json;
using System.Drawing;
using TQVaultAE.Application.Contracts.Services;
using TQVaultAE.Application.DTOs;

namespace TQVaultAE.Services;

/// <summary>
/// ITagService implementation
/// </summary>
public class TagService : ITagService
{
	protected readonly ILogger Log;
	protected readonly IGamePathService GamePathService;
	protected readonly IFileIO FileIO;
	protected readonly IPathIO PathIO;
	protected readonly JsonSerializerOptions JsonOptions;

	/// <summary>The file read last, its content, and whether it could not be read.</summary>
	private string _file = string.Empty;
	private TagConfig _config = new();
	private bool _readFailed;

	/// <summary>The tags of the vault folder in use: their file is read again when the user changes the folder.</summary>
	private TagConfig TagConfig
	{
		get
		{
			if (!string.Equals(this.ResolveConfigFilePath(), this._file, StringComparison.OrdinalIgnoreCase))
				this.ReadConfig();

			return this._config;
		}
	}

	public Dictionary<string, Color> Tags => this.TagConfig.tags.OrderBy(t => t.name).ToDictionary(
		t => t.name,
		t => Color.FromArgb(t.color.R, t.color.G, t.color.B)
	);

	public TagService(ILogger<TagService> log, IGamePathService iGamePathService, IFileIO fileIO, IPathIO pathIO, JsonSerializerOptions jsonOptions)
	{
		this.Log = log;
		this.GamePathService = iGamePathService;
		this.FileIO = fileIO;
		this.PathIO = pathIO;
		this.JsonOptions = jsonOptions;
		this.ReadConfig();
	}

	/// <inheritdoc/>
	public TagNameError ValidateTagName(string? newName, string? currentName = null)
	{
		if (string.IsNullOrWhiteSpace(newName))
			return TagNameError.Empty;

		// Before the existing names, which hold the current one too.
		if (currentName is not null && currentName.Equals(newName, StringComparison.OrdinalIgnoreCase))
			return TagNameError.SameAsCurrent;

		if (this.TagConfig.tags.Any(t => t.name.Equals(newName, StringComparison.OrdinalIgnoreCase)))
			return TagNameError.AlreadyExists;

		return TagNameError.None;
	}

	public bool AddTag(string tagName)
	{
		Color color = Color.Gold;// Default color
		return AddTag(tagName, color.R, color.G, color.B);
	}

	public bool AddTag(string tagName, byte r, byte g, byte b)
	{
		var found = this.TagConfig.tags.FirstOrDefault(t => t.name.Equals(tagName, StringComparison.OrdinalIgnoreCase));
		if (found is null)
		{
			this.TagConfig.tags.Add(new TagInfo
			{
				name = tagName,
				color = new TagInfoColor
				{
					B = b,
					G = g,
					R = r,
				}
			});
			SaveConfig();
			return true;
		}
		return false;
	}

	public bool AssignTag(PlayerSave ps, string tagName)
	{
		var foundTag = this.TagConfig.tags.SingleOrDefault(t => t.name == tagName);
		if (foundTag is null)
			return false;

		var foundMapping = this.TagConfig.mapping.SingleOrDefault(m => m.player == ps.Name && m.isTQIT == ps.IsImmortalThrone && m.isMod == ps.IsCustom);
		if (foundMapping is null)
		{
			// Create new entry for this character
			foundMapping = new TagMapItem
			{
				isMod = ps.IsCustom,
				isTQIT = ps.IsImmortalThrone,
				player = ps.Name,
			};
			this.TagConfig.mapping.Add(foundMapping);
		}

		// Already assigned ?
		if (foundMapping.tags.Contains(tagName))
			return false;

		foundMapping.tags.Add(tagName);

		SaveConfig();

		LoadTags(ps); // refresh ps

		return true;
	}

	public bool UnassignTag(PlayerSave ps, string tagName)
	{
		var found = this.TagConfig.mapping.SingleOrDefault(m => m.player == ps.Name && m.isTQIT == ps.IsImmortalThrone && m.isMod == ps.IsCustom && m.tags.Contains(tagName));
		if (found is not null)
		{
			found.tags.Remove(tagName);

			SaveConfig();

			LoadTags(ps); // refresh ps

			return true;
		}

		return false;
	}

	public bool DeleteTag(string tagName)
	{
		var foundTag = this.TagConfig.tags.SingleOrDefault(t => t.name == tagName);
		if (foundTag is null)
			return false;

		// Remove from mapping
		this.TagConfig.mapping.Where(m => m.tags.Contains(tagName)).ToList()
			.ForEach(m => m.tags.Remove(tagName));

		// Delete tag
		this.TagConfig.tags.Remove(foundTag);

		SaveConfig();
		return true;
	}

	public void LoadTags(PlayerSave ps)
	{
		ps.Tags.Clear();

		var foundMapping = this.TagConfig.mapping.SingleOrDefault(m => m.player == ps.Name && m.isTQIT == ps.IsImmortalThrone && m.isMod == ps.IsCustom);
		if (foundMapping is not null)
		{
			(
				from mt in foundMapping.tags
				join t in this.TagConfig.tags on mt equals t.name
				orderby t.name
				select t
			).ToList().ForEach(t =>
				ps.Tags.Add(t.name, Color.FromArgb(t.color.R, t.color.G, t.color.B))
			);
		}
	}

	public void ReadConfig()
	{
		this._file = this.ResolveConfigFilePath();
		var (config, failed) = JsonFile.Read<TagConfig>(this.FileIO, this._file, JsonOptions, this.Log, "tags");
		this._config = config ?? new TagConfig();
		// A file that cannot be read is kept for the user to repair: tags changed meanwhile are not saved over it.
		this._readFailed = failed;
	}

	private string ResolveConfigFilePath() => this.PathIO.Combine(this.GamePathService.TQVaultConfigFolder, @"TagConfig.json");

	public void SaveConfig()
	{
		// Finds the file of the folder in use first
		var config = this.TagConfig;
		if (this._readFailed)
			return;

		// A character left without tags (last tag unassigned or deleted) keeps no entry.
		config.mapping.RemoveAll(m => m.tags is null || m.tags.Count == 0);

		JsonFile.Write(this.FileIO, this._file, config, JsonOptions);
	}


	public bool UpdateTag(string tagNameOld, string tagNameNew, byte r, byte g, byte b)
	{
		var found = this.TagConfig.tags.SingleOrDefault(m => m.name == tagNameOld);
		if (found is not null)
		{
			found.name = tagNameNew;
			found.color = new TagInfoColor
			{
				B = b,
				G = g,
				R = r,
			};

			// update references inside mapping
			foreach (var map in this.TagConfig.mapping)
			{
				if (map.tags.Remove(tagNameOld))
				{
					map.tags.Add(tagNameNew);
				}
			}

			SaveConfig();

			return true;
		}
		return false;
	}
}