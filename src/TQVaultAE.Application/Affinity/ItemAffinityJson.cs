using System.Text.Json;
using System.Text.Json.Serialization;

namespace TQVaultAE.Application.Affinity;

/// <summary>An affinity as JSON, as the vault files keep it.</summary>
public static class ItemAffinityJson
{
	public static JsonElement Write(ItemAffinity affinity)
		=> JsonSerializer.SerializeToElement(affinity, ItemAffinityJsonContext.Default.ItemAffinity);

	/// <summary>
	/// Reads an affinity whole or not at all: with a condition left out, a rule would take more items than its author
	/// asked for.
	/// </summary>
	/// <returns>Null when a part is missing or unknown.</returns>
	public static ItemAffinity? Read(JsonElement json)
	{
		try
		{
			var affinity = json.Deserialize(ItemAffinityJsonContext.Default.ItemAffinity);
			return affinity is null || affinity.Rules.Any(rule => rule is null || rule.Conditions.Any(c => c is null || c.Values.Any(value => value is null)))
				? null
				: affinity;
		}
		catch (JsonException)
		{
			return null;
		}
	}
}

/// <summary>Strict: an unknown or missing property, a null or an unknown field or operator name is an error.</summary>
[JsonSourceGenerationOptions(
	PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
	DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
	UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
	RespectNullableAnnotations = true,
	RespectRequiredConstructorParameters = true,
	Converters = [typeof(AffinityFieldConverter), typeof(AffinityOperatorConverter)])]
[JsonSerializable(typeof(ItemAffinity))]
internal sealed partial class ItemAffinityJsonContext : JsonSerializerContext
{
}

internal sealed class AffinityFieldConverter() : JsonStringEnumConverter<AffinityField>(namingPolicy: null, allowIntegerValues: false);

internal sealed class AffinityOperatorConverter() : JsonStringEnumConverter<AffinityOperator>(namingPolicy: null, allowIntegerValues: false);
