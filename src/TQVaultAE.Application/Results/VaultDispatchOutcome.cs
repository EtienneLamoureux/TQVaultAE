using TQVaultAE.Domain.Entities;

namespace TQVaultAE.Application.Results;

/// <summary>The items a vault took.</summary>
public sealed record VaultDispatchTaken(string Vault, IReadOnlyList<Item> Items);

/// <summary>What a dispatch of items to the vaults did.</summary>
/// <param name="Taken">The vaults that took items, in the order tried.</param>
/// <param name="Moves">The moves made, as one outcome; its <see cref="ResultsMoveOutcome.Batch"/> is always null.</param>
/// <param name="Batches">The moves in the order made, to undo them all; empty when nothing moved.</param>
public sealed record VaultDispatchOutcome(IReadOnlyList<VaultDispatchTaken> Taken, ResultsMoveOutcome Moves, IReadOnlyList<ResultsMoveBatch> Batches);
