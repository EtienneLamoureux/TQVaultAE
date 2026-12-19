using System.Text.Json;
using Microsoft.Extensions.Logging;
using TQVaultAE.Application.Contracts.Services;

namespace TQVaultAE.Services;

/// <inheritdoc cref="IVaultAffinityOrderService"/>
public class VaultAffinityOrderService : IVaultAffinityOrderService
{
	private static readonly StringComparer NameComparer = StringComparer.OrdinalIgnoreCase;

	private readonly ILogger _log;
	private readonly IFileIO _fileIO;
	private readonly IGamePathService _gamePathService;
	private readonly IPathIO _pathIO;
	private readonly JsonSerializerOptions _jsonOptions;

	/// <summary>The file read last, its order, and whether it could not be read.</summary>
	private string _file = string.Empty;
	private List<string> _vaults = [];
	private bool _readFailed;

	/// <summary>The file's content.</summary>
	public sealed class OrderFile
	{
		public List<string> vaults { get; set; } = [];
	}

	public VaultAffinityOrderService(ILogger<VaultAffinityOrderService> log, IGamePathService gamePathService, IFileIO fileIO, IPathIO pathIO, JsonSerializerOptions jsonOptions)
	{
		this._log = log;
		this._gamePathService = gamePathService;
		this._fileIO = fileIO;
		this._pathIO = pathIO;
		this._jsonOptions = jsonOptions;
	}

	/// <summary>The order of the vault folder in use: its file is read once, and again when the user changes the folder.</summary>
	private List<string> Vaults()
	{
		string file = this._pathIO.Combine(this._gamePathService.TQVaultConfigFolder, "VaultAffinityOrder.json");
		if (!string.Equals(file, this._file, StringComparison.OrdinalIgnoreCase))
		{
			var (order, failed) = JsonFile.Read<OrderFile>(this._fileIO, file, this._jsonOptions, this._log, "vault affinity order");
			this._file = file;
			this._vaults = order?.vaults ?? [];
			// A file that cannot be read is kept for the user to repair: never written over.
			this._readFailed = failed;
		}

		return this._vaults;
	}

	/// <inheritdoc/>
	public IReadOnlyList<string> Sort(IEnumerable<string> vaultNames)
	{
		var vaults = this.Vaults();
		return [.. vaultNames.OrderBy(name => IndexOf(vaults, name) is var index and >= 0 ? index : int.MaxValue)];
	}

	/// <inheritdoc/>
	public IReadOnlyList<string> Order => this.Vaults();

	/// <inheritdoc/>
	public bool SetOrder(IEnumerable<string> vaultNames)
	{
		// Finds the file of the folder in use first
		this.Vaults();
		this._vaults = [.. vaultNames.Distinct(NameComparer)];
		if (this._readFailed)
			return false;

		try
		{
			JsonFile.Write(this._fileIO, this._file, new OrderFile { vaults = this._vaults }, this._jsonOptions);
			return true;
		}
		catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
		{
			this._log.LogError(ex, "Failed to save the vault affinity order {File}", this._file);
			return false;
		}
	}

	/// <inheritdoc/>
	public void Rename(string oldName, string newName)
	{
		var vaults = this.Vaults();
		int index = IndexOf(vaults, oldName);
		if (index < 0)
			return;

		// The new name may still hold the place of a vault deleted since.
		this.SetOrder(vaults
			.Select((name, i) => i == index ? newName : name)
			.Where((name, i) => i == index || !NameComparer.Equals(name, newName)));
	}

	private static int IndexOf(List<string> vaults, string name) => vaults.FindIndex(vault => NameComparer.Equals(vault, name));
}
