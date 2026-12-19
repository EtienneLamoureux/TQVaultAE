using System.Globalization;
using AwesomeAssertions;
using TQVaultAE.Application.Affinity;
using TQVaultAE.Presentation;

namespace TQVaultAE.Tests.Presentation;

/// <summary><see cref="AffinityText"/> builds the names of its texts: one missing would show the code to the user.</summary>
public class AffinityTextTests
{
	[Theory]
	[InlineData("")]
	[InlineData("fr")]
	public void EveryFieldTestAndValue_HasItsText(string culture)
	{
		var texts = Resources.ResourceManager.GetResourceSet(CultureInfo.GetCultureInfo(culture), createIfNotExists: true, tryParents: false)!;
		var fields = Enum.GetValues<AffinityField>();
		string[] names =
		[
			.. fields.Select(field => $"AffinityField{field}"),
			.. fields.Where(field => !AffinityConditionEdit.IsNumber(field)).SelectMany(AffinityConditionEdit.Tests).Distinct().Select(test => $"AffinityTest{test}"),
			.. fields.Where(field => field != AffinityField.Origin).SelectMany(AffinityConditionEdit.Choices).Distinct()
				// Named by the game
				.Where(value => ItemStatFields.MasteryOf(value) is null).Select(value => $"AffinityValue{value}"),
		];

		names.Where(name => string.IsNullOrEmpty(texts.GetString(name))).Should().BeEmpty();
	}
}
