using AwesomeAssertions;
using Moq;
using TQVaultAE.Application.Affinity;
using TQVaultAE.Application.Contracts.Services;
using TQVaultAE.Presentation;

namespace TQVaultAE.Tests.Presentation;

/// <summary><see cref="RecordChoiceRow"/>: what the record picker shows and searches.</summary>
public class RecordChoiceRowTests
{
	private static RecordChoiceRow Row(string record)
		=> new(new(record, "Abyssal Bracers") { Effect = "Cold Damage" }, new Mock<ITranslationService>().Object);

	[Theory]
	[InlineData("", true)]
	[InlineData("bracers ABYSSAL", true)]
	[InlineData("abyssal cold", true)]
	[InlineData("us_l_ bracers", true)]
	[InlineData("abyssal helm", false)]
	public void Matches_EveryWordInAnyText(string search, bool expected)
		=> Row("""records\item\equipmentarmband\us_l_abyssal.dbr""").Matches(search).Should().Be(expected);

	[Theory]
	[InlineData("""records\item\affixes\prefix\default\rare_01.dbr""", """default\rare_01.dbr""")]
	[InlineData("""records\xpack2\item\affixes\prefix\default\rare_01.dbr""", """xpack2\…\default\rare_01.dbr""")]
	[InlineData("""records/xpack/item/default/rare_01.dbr""", """xpack\…\default\rare_01.dbr""")]
	[InlineData("*rare*", "*rare*")]
	public void ShortPath_KeepsWhatTellsTwoRecordsApart(string record, string expected)
		=> Row(record).ShortPath.Should().Be(expected);
}
