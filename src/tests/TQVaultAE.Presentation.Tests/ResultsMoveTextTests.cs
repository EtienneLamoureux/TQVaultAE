using System.Globalization;
using AwesomeAssertions;
using TQVaultAE.Application.Results;
using TQVaultAE.Domain.Entities;
using TQVaultAE.Presentation;

namespace TQVaultAE.Tests.Presentation;

public class ResultsMoveTextTests
{
	private static T In<T>(string culture, Func<T> text)
	{
		var (ui, current) = (CultureInfo.CurrentUICulture, CultureInfo.CurrentCulture);
		try
		{
			CultureInfo.CurrentUICulture = CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(culture);
			return text();
		}
		finally
		{
			(CultureInfo.CurrentUICulture, CultureInfo.CurrentCulture) = (ui, current);
		}
	}

	private static Item Named(string name) => new() { BaseItemId = RecordId.Create($"records/item/{name}.dbr") };

	private static string NameOf(Item item) => Path.GetFileNameWithoutExtension(item.BaseItemId.Raw);

	private static ResultsMoveOutcome Outcome(IReadOnlyList<Item> done, params ResultsMoveSkipped[] skipped)
		=> new(done, skipped, [], [], [], [], null);

	[Fact]
	public void Report_GroupsTheItemsThatStayedByReason_WithTheirNames()
	{
		var ring = Named("ring");
		var sword = Named("sword");
		var helm = Named("helm");
		var outcome = Outcome([Named("amulet")],
			new(ring, ResultsMoveSkip.NoRoom), new(helm, ResultsMoveSkip.ReadOnly), new(sword, ResultsMoveSkip.NoRoom));

		string report = In("en", () => ResultsMoveText.Report(outcome, "Transfer Stash", NameOf));

		report.Should().Be("1 item(s) moved to Transfer Stash. Not moved (3): no room: ring, sword; read-only character: helm.");
	}

	[Fact]
	public void DispatchReport_CountsWhatEachVaultTook_AndTheItemsThatStayedByReason()
	{
		var rings = new[] { Named("a"), Named("b") };
		var stayed = Enumerable.Range(1, 7).Select(i => new ResultsMoveSkipped(Named($"i{i}"), ResultsMoveSkip.NoAffinity)).ToArray();
		var taken = new VaultDispatchTaken[] { new("Rings", rings), new("Relics", [Named("c")]) };
		string Report(ResultsMoveSkipped[] skipped) => In("en", () => ResultsMoveText.DispatchReport(new(taken, Outcome([.. rings, Named("c")], skipped), [])));

		Report(stayed).Should().Be("3 item(s) moved: Rings (2), Relics (1). Not moved (7): no affinity.");
		Report([new(Named("z"), ResultsMoveSkip.NoRoom), .. stayed]).Should()
			.Be("3 item(s) moved: Rings (2), Relics (1). Not moved (8): no affinity (7); no room (1).");
		In("fr", () => ResultsMoveText.DispatchReport(new([], Outcome([]), []))).Should().Be("Aucun objet déplacé.");
	}

	[Fact]
	public void DispatchReport_ManyVaults_NamesTheFirstOnes()
	{
		var taken = Enumerable.Range(1, 5).Select(i => new VaultDispatchTaken($"V{i}", [Named($"i{i}")])).ToArray();

		In("en", () => ResultsMoveText.DispatchReport(new(taken, Outcome([.. taken.SelectMany(t => t.Items)]), []))).Should()
			.Be("5 item(s) moved: V1 (1), V2 (1), V3 (1) and 2 more.");
	}

	[Fact]
	public void UndoReport_CountsTheItemsLeftByReason()
		=> In("en", () => ResultsMoveText.UndoReport(Outcome([Named("a")], new ResultsMoveSkipped(Named("b"), ResultsMoveSkip.NoRoom)))).Should()
			.Be("1 item(s) put back. Not put back (1): no room.");

	[Fact]
	public void Report_OfAnUndo_CountsTheItemsPutBack()
	{
		var outcome = Outcome([Named("ring"), Named("sword")]);

		In("en", () => ResultsMoveText.Report(outcome, null, NameOf)).Should().Be("2 item(s) put back.");
		In("fr", () => ResultsMoveText.Report(outcome, null, NameOf)).Should().Be("2 objet(s) remis en place.");
	}

	[Theory]
	[InlineData("en")]
	[InlineData("fr")]
	public void Reason_EveryReasonHasItsOwnText(string culture)
	{
		var texts = In(culture, () => Enum.GetValues<ResultsMoveSkip>().Select(ResultsMoveText.Reason).ToList());

		texts.Should().OnlyHaveUniqueItems().And.NotContain(string.Empty);
	}

	[Fact]
	public void VaultBag_ShowsTheBagNumberOfItsButton()
		=> In("en", () => ResultsMoveText.VaultBag("Main Vault", 2)).Should().Be("Main Vault, bag 3");
}
