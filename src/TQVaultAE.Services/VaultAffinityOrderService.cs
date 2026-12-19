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
	private readonly JsonSerializerOptions _jsonOptions;
	private readonly string _file;
	private readonly bool _readFailed;
	private List<string> _vaults;

	/// <summary>The file's content.</summary>
	public sealed class OrderFile
	{
		public List<string> vaults { get; set; } = [];
	}

	public VaultAffinityOrderService(ILogger<VaultAffinityOrderService> log, IGamePathService gamePathService, IFileIO fileIO, IPathIO pathIO, JsonSerializerOptions jsonOptions)
	{
		this._log = log;
		this._fileIO = fileIO;
		this._jsonOptions = jsonOptions;
		this._file = pathIO.Combine(gamePathService.TQVaultConfigFolder, "VaultAffinityOrder.json");

		var (order, failed) = JsonFile.Read<OrderFile>(fileIO, this._file, jsonOptions, log, "vault affinity order");
		this._vaults = order?.vaults ?? [];
		// A file that cannot be read is kept for the user to repair: never written over.
		this._readFailed = failed;
	}

	/// <inheritdoc/>
	public IReadOnlyList<string> Sort(IEnumerable<string> vaultNames)
		=> [.. vaultNames.OrderBy(name => this.IndexOf(name) is var index and >= 0 ? index : int.MaxValue)];

	/// <inheritdoc/>
	public IReadOnlyList<string> Order => this._vaults;

	/// <inheritdoc/>
	public bool SetOrder(IEnumerable<string> vaultNames)
	{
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
		int index = this.IndexOf(oldName);
		if (index < 0)
			return;

		// The new name may still hold the place of a vault deleted since.
		this.SetOrder(this._vaults
			.Select((name, i) => i == index ? newName : name)
			.Where((name, i) => i == index || !NameComparer.Equals(name, newName)));
	}

	private int IndexOf(string name) => this._vaults.FindIndex(vault => NameComparer.Equals(vault, name));
}
