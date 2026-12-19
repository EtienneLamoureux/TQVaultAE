using TQVaultAE.Application.Affinity;
using TQVaultAE.Application.Contracts.Services;

namespace TQVaultAE.Presentation;

/// <summary>A record to pick, as listed: its texts in the user's language.</summary>
public sealed class RecordChoiceRow
{
	public RecordChoiceRow(RecordChoice choice, ITranslationService translation)
	{
		ArgumentNullException.ThrowIfNull(choice);
		this.Choice = choice;
		this.Type = choice.ItemClass.Length > 0 ? AffinityText.Value(ItemKinds.NameOf(choice.ItemClass), translation) : choice.Effect;
		this.ShortPath = Shorten(choice.Record);
		this.Quality = string.Join(", ", choice.Tiers.Select(tier => AffinityText.Value(tier, translation)));
	}

	public RecordChoice Choice { get; }

	/// <summary>The type of an item, the effect of an affix.</summary>
	public string Type { get; }

	public string Quality { get; }

	/// <summary>The expansion's folder, the last folder and the file: what tells the records of one name apart.</summary>
	public string ShortPath { get; }

	private static string Shorten(string record)
	{
		const int Records = 0, Expansion = 1;
		var parts = record.Split('\\', '/');
		if (parts.Length < 4 || !parts[Records].Equals("records", StringComparison.OrdinalIgnoreCase))
			return record;

		string end = $"{parts[^2]}\\{parts[^1]}";
		return parts[Expansion].StartsWith("xpack", StringComparison.OrdinalIgnoreCase) ? $"{parts[Expansion]}\\…\\{end}" : end;
	}

	/// <summary>Every word of <paramref name="search"/> is in the name, the type, the quality or the path, whatever the case.</summary>
	public bool Matches(string search)
	{
		ArgumentNullException.ThrowIfNull(search);
		return search.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).All(word =>
			this.Choice.Name.Contains(word, StringComparison.CurrentCultureIgnoreCase)
			|| this.Type.Contains(word, StringComparison.CurrentCultureIgnoreCase)
			|| this.Quality.Contains(word, StringComparison.CurrentCultureIgnoreCase)
			|| this.Choice.Record.Contains(word, StringComparison.OrdinalIgnoreCase));
	}
}
