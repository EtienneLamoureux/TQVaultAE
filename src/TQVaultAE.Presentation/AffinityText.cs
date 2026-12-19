using TQVaultAE.Application.Affinity;
using TQVaultAE.Application.Contracts.Services;
using TQVaultAE.Domain.Entities;

namespace TQVaultAE.Presentation;

/// <summary>The texts of the vault affinities: fields, tests and values by name.</summary>
public static class AffinityText
{
	/// <summary>The name of a field.</summary>
	public static string Field(AffinityField field) => Find($"AffinityField{field}") ?? field.ToString();

	/// <summary>A test as read between the field and its value: a sign for a number, words for a text.</summary>
	public static string Test(AffinityField field, AffinityTest test) => test switch
	{
		AffinityTest.Is when AffinityConditionEdit.IsNumber(field) => "=",
		AffinityTest.IsNot when AffinityConditionEdit.IsNumber(field) => "≠",
		AffinityTest.Less => "<",
		AffinityTest.LessOrEqual => "≤",
		AffinityTest.Greater => ">",
		AffinityTest.GreaterOrEqual => "≥",
		_ => Find($"AffinityTest{test}") ?? test.ToString(),
	};

	/// <summary>The name of a value to pick (<see cref="AffinityConditionEdit.Choices"/>); the value itself when it has none (a pattern).</summary>
	/// <param name="value">The value.</param>
	/// <param name="translation">For the names of the game and its expansions.</param>
	public static string Value(string value, ITranslationService translation)
	{
		foreach (var dlc in Enum.GetValues<GameDlc>())
		{
			if (dlc.GetCode().Equals(value, StringComparison.OrdinalIgnoreCase))
				return translation.TranslateOr(dlc.GetTranslationTag(), dlc.GetCode());
		}

		return Find($"AffinityValue{value.ToLowerInvariant()}") ?? value;
	}

	private static string? Find(string name) => Resources.ResourceManager.GetString(name, Resources.Culture);
}
