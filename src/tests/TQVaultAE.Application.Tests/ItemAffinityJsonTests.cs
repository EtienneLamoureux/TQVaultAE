using System.Text.Json;
using AwesomeAssertions;
using TQVaultAE.Application.Affinity;

namespace TQVaultAE.Tests.Application;

/// <summary><see cref="ItemAffinityJson"/>: an affinity read back is the one written, or none.</summary>
public class ItemAffinityJsonTests
{
	private static ItemAffinity? Read(string json)
	{
		using var document = JsonDocument.Parse(json);
		return ItemAffinityJson.Read(document.RootElement);
	}

	private static string Rule(string condition) => $$"""{ "rules": [ { "conditions": [ {{condition}} ] } ] }""";

	[Fact]
	public void WriteThenRead_GivesTheSameAffinity_WithReadableNames()
	{
		var affinity = new ItemAffinity([
			new([new(AffinityField.Kind, AffinityOperator.Equal, ["ring", "amulet"]), new(AffinityField.Level, AffinityOperator.GreaterOrEqual, [], 40)]),
			new([new(AffinityField.Tier, AffinityOperator.NotEqual, ["broken"])]),
		]);

		var json = ItemAffinityJson.Write(affinity);

		json.GetRawText().Should().Contain("\"GreaterOrEqual\"").And.Contain("\"number\":40").And.NotContain("null");
		ItemAffinityJson.Read(json).Should().BeEquivalentTo(affinity, options => options.WithStrictOrdering());
	}

	[Theory]
	[InlineData("""{ "field": "Color", "operator": "Equal", "values": ["red"] }""")]
	[InlineData("""{ "field": "Kind", "operator": "Like", "values": ["ring"] }""")]
	[InlineData("""{ "field": 2, "operator": "Equal", "values": ["ring"] }""")]
	[InlineData("""{ "field": "Kind", "values": ["ring"] }""")]
	[InlineData("""{ "field": "Kind", "operator": "Equal", "values": null }""")]
	[InlineData("""{ "field": "Kind", "operator": "Equal", "values": [null] }""")]
	[InlineData("""{ "field": "Kind", "operator": "Equal", "values": ["ring"], "unless": "rare" }""")]
	[InlineData("null")]
	public void Read_APartNotUnderstood_RefusesTheWholeAffinity(string condition)
		=> Read(Rule("""{ "field": "Tier", "operator": "Equal", "values": ["epic"] }, """ + condition)).Should().BeNull();

	[Theory]
	[InlineData("null")]
	[InlineData("{}")]
	[InlineData("\"ring\"")]
	[InlineData("""{ "rules": [null] }""")]
	public void Read_NotAnAffinity_GivesNone(string json) => Read(json).Should().BeNull();
}
