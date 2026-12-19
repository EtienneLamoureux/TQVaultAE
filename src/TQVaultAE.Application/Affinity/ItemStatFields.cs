using System.Collections.Frozen;
using System.Globalization;
using TQVaultAE.Domain.Entities;

namespace TQVaultAE.Application.Affinity;

/// <summary>
/// The stats a <see cref="AffinityField.Stat"/> condition names, and the record fields that give each of them to an item.
/// </summary>
public static class ItemStatFields
{
	/// <summary>The damage stats, in display order.</summary>
	public static readonly IReadOnlyList<string> Damage =
		["physical", "pierce", "fire", "cold", "lightning", "poison", "vitality", "elemental", "bleeding", "leech", "pet"];

	/// <summary>The character stats, in display order.</summary>
	public static readonly IReadOnlyList<string> Character =
		["attributes", "health", "speed", "recharge", "offense", "defense", "resist", "retaliation"];

	/// <summary>Each stat's record fields: one with a value gives the stat.</summary>
	public static readonly FrozenDictionary<string, string[]> Fields = new Dictionary<string, string[]>
	{
		["physical"] = ["offensivePhysicalMin", "offensivePhysicalModifier", "offensiveBonusPhysicalMin", "offensiveSlowPhysicalMin"],
		["pierce"] = ["offensivePierceMin", "offensivePierceModifier", "offensivePierceRatioMin", "offensivePierceRatioModifier"],
		["fire"] = ["offensiveFireMin", "offensiveFireModifier", "offensiveSlowFireMin", "offensiveSlowFireModifier", "offensiveBaseFireMin"],
		["cold"] = ["offensiveColdMin", "offensiveColdModifier", "offensiveSlowColdMin", "offensiveSlowColdModifier", "offensiveBaseColdMin"],
		["lightning"] = ["offensiveLightningMin", "offensiveLightningModifier", "offensiveSlowLightningMin", "offensiveSlowLightningModifier", "offensiveBaseLightningMin"],
		["poison"] = ["offensivePoisonMin", "offensivePoisonModifier", "offensiveSlowPoisonMin", "offensiveSlowPoisonModifier", "offensiveBasePoisonMin"],
		["vitality"] = ["offensiveLifeMin", "offensiveLifeModifier", "offensiveSlowLifeMin", "offensiveSlowLifeModifier", "offensiveBaseLifeMin", "offensivePercentCurrentLifeMin"],
		["elemental"] = ["offensiveElementalMin", "offensiveElementalModifier"],
		["bleeding"] = ["offensiveSlowBleedingMin", "offensiveSlowBleedingModifier"],
		["leech"] = ["offensiveLifeLeechMin", "offensiveSlowLifeLeachMin", "offensiveSlowLifeLeachModifier", "offensiveSlowManaLeachMin", "offensiveManaBurnDrainMin"],
		["pet"] = ["petBonusName"],
		["attributes"] = ["characterStrength", "characterStrengthModifier", "characterDexterity", "characterDexterityModifier", "characterIntelligence", "characterIntelligenceModifier"],
		["health"] = ["characterLife", "characterLifeModifier", "characterLifeRegen", "characterLifeRegenModifier", "characterMana", "characterManaModifier", "characterManaRegen", "characterManaRegenModifier"],
		["speed"] = ["characterAttackSpeedModifier", "characterSpellCastSpeedModifier", "characterRunSpeedModifier", "characterTotalSpeedModifier"],
		["recharge"] = ["skillCooldownReduction", "skillCooldownReductionModifier"],
		["offense"] = ["characterOffensiveAbility", "characterOffensiveAbilityModifier"],
		["defense"] = ["characterDefensiveAbility", "characterDefensiveAbilityModifier"],
		["resist"] = ["defensivePhysical", "defensivePierce", "defensiveFire", "defensiveCold", "defensiveLightning", "defensivePoison", "defensiveLife", "defensiveBleeding", "defensiveElementalResistance", "defensiveDisruption"],
		["retaliation"] = ["retaliationPhysicalMin", "retaliationPierceMin", "retaliationFireMin", "retaliationColdMin", "retaliationLightningMin", "retaliationPoisonMin", "retaliationLifeMin", "retaliationElementalMin", "retaliationSlowBleedingMin", "retaliationSlowPoisonMin", "retaliationSlowLifeLeachMin", "retaliationSlowManaLeachMin", "retaliationStunMin", "retaliationPercentCurrentLifeMin"],
	}.ToFrozenDictionary(StringComparer.OrdinalIgnoreCase);

	/// <summary>
	/// The fields that do not count in a base item's record: a weapon's own damage and piercing would give every weapon
	/// the stat.
	/// </summary>
	private static readonly FrozenSet<string> NotFromBaseItem =
		new[] { "offensivePhysicalMin", "offensivePierceRatioMin" }.ToFrozenSet(StringComparer.OrdinalIgnoreCase);

	/// <summary>The stats an item has: those of its base record, its affixes and its socketed relics or charms.</summary>
	public static IReadOnlySet<string> Of(Item item)
	{
		Info?[] added = [item.prefixInfo, item.suffixInfo, item.RelicInfo, item.Relic2Info];
		return Fields
			.Where(stat => stat.Value.Any(field =>
				(!NotFromBaseItem.Contains(field) && HasValue(item.baseItemInfo, field)) || added.Any(info => HasValue(info, field))))
			.Select(stat => stat.Key)
			.ToHashSet(StringComparer.OrdinalIgnoreCase);
	}

	/// <summary>The record gives the field a value: a text, or a number other than 0.</summary>
	private static bool HasValue(Info? info, string field)
	{
		string value = info?.GetString(field) ?? string.Empty;
		return !string.IsNullOrWhiteSpace(value)
			&& !(double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out double number) && number == 0);
	}
}
