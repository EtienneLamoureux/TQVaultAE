using TQVaultAE.Application.Affinity;

namespace TQVaultAE.Application.Contracts.Services;

/// <summary>The game records to pick as values of an affinity's conditions.</summary>
public interface IRecordChoiceService
{
	/// <summary>
	/// The records a field can have, sorted by name: those of the base game and of the mods loaded, without the nameless
	/// and the outdated ones, and every record of <paramref name="loaded"/>. Reads thousands of records: call it off the
	/// UI thread.
	/// </summary>
	/// <param name="field">A field of <see cref="AffinityConditionEdit.IsRecord"/>.</param>
	/// <param name="loaded">The loaded items, counted by record.</param>
	IReadOnlyList<RecordChoice> Choices(AffinityField field, IReadOnlyList<AffinityItem> loaded);

	/// <summary>The name of a record in the game's language; the text itself when it is no named record (a pattern).</summary>
	string NameOf(string record);
}
