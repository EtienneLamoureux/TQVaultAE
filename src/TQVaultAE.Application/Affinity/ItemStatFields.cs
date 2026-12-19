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

	/// <summary>Each attribute's record fields.</summary>
	private static readonly Dictionary<string, string[]> Attributes = new()
	{
		["strength"] = ["characterStrength", "characterStrengthModifier"],
		["intelligence"] = ["characterIntelligence", "characterIntelligenceModifier"],
		["dexterity"] = ["characterDexterity", "characterDexterityModifier"],
		["health"] = ["characterLife", "characterLifeModifier"],
		["energy"] = ["characterMana", "characterManaModifier"],
	};

	private static readonly Dictionary<string, string[]> Regenerations = new()
	{
		["regenhealth"] = ["characterLifeRegen", "characterLifeRegenModifier"],
		["regenenergy"] = ["characterManaRegen", "characterManaRegenModifier"],
	};

	/// <summary>Each speed's record fields. A bonus to the total speed is one to the three.</summary>
	private static readonly Dictionary<string, string[]> Speeds = new()
	{
		["speedattack"] = ["characterAttackSpeedModifier", "characterTotalSpeedModifier"],
		["speedcast"] = ["characterSpellCastSpeedModifier", "characterTotalSpeedModifier"],
		["speedrun"] = ["characterRunSpeedModifier", "characterTotalSpeedModifier"],
	};

	/// <summary>Each resistance's record fields. An elemental resistance is one to fire, cold and lightning.</summary>
	private static readonly Dictionary<string, string[]> Resistances = new()
	{
		["resistphysical"] = ["defensivePhysical"],
		["resistpierce"] = ["defensivePierce"],
		["resistfire"] = ["defensiveFire", "defensiveElementalResistance"],
		["resistcold"] = ["defensiveCold", "defensiveElementalResistance"],
		["resistlightning"] = ["defensiveLightning", "defensiveElementalResistance"],
		["resistelemental"] = ["defensiveElementalResistance"],
		["resistpoison"] = ["defensivePoison"],
		["resistvitality"] = ["defensiveLife"],
		["resistbleeding"] = ["defensiveBleeding"],
		["resistleech"] = ["defensiveSlowLifeLeach", "defensiveSlowManaLeach"],
		["resiststun"] = ["defensiveStun"],
		["resistsleep"] = ["defensiveSleep"],
		["resistfreeze"] = ["defensiveFreeze"],
		["resistpetrify"] = ["defensivePetrify"],
		["resisttrap"] = ["defensiveTrap"],
		["resistslow"] = ["defensiveTotalSpeedResistance"],
		["resistdisruption"] = ["defensiveDisruption"],
	};

	/// <summary>The resistances too few items have for a stat of their own.</summary>
	private static readonly string[] RareResistances = ["defensiveConvert", "defensiveConfusion", "defensiveFear", "defensiveManaBurnRatio"];

	/// <summary>The stat of a bonus to any mastery, or to all skills.</summary>
	private const string AnyMastery = "mastery";

	/// <summary>Each mastery's stat: a bonus to the mastery or to one of its skills (<see cref="Of"/>).</summary>
	private static readonly FrozenDictionary<string, Masteries> MasteryBonuses =
		Enum.GetValues<Masteries>().ToFrozenDictionary(mastery => AnyMastery + mastery.ToString().ToLowerInvariant(), StringComparer.OrdinalIgnoreCase);

	/// <summary>The character stats, in display order: an attribute, a regeneration, a speed, a resistance or a mastery of any kind, then each kind.</summary>
	public static readonly IReadOnlyList<string> Character =
	[
		"attributes", .. Attributes.Keys, "regeneration", .. Regenerations.Keys, "speed", .. Speeds.Keys, "recharge", "offense", "defense",
		"resist", .. Resistances.Keys, "retaliation",
		AnyMastery, .. Enum.GetValues<Masteries>().Select(mastery => MasteryBonuses.First(bonus => bonus.Value == mastery).Key),
	];

	/// <summary>Every stat a condition can name.</summary>
	public static readonly IReadOnlyList<string> All = [.. Damage, .. Character];

	/// <summary>The mastery a stat is about; null for another stat.</summary>
	public static Masteries? MasteryOf(string stat) => MasteryBonuses.TryGetValue(stat, out var mastery) ? mastery : null;

	/// <summary>Each stat's record fields: one with a value gives the stat.</summary>
	public static readonly FrozenDictionary<string, string[]> Fields = new Dictionary<string, string[]>([.. Attributes, .. Regenerations, .. Speeds, .. Resistances])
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
		["attributes"] = [.. Attributes.Values.SelectMany(fields => fields)],
		["regeneration"] = [.. Regenerations.Values.SelectMany(fields => fields)],
		["speed"] = [.. Speeds.Values.SelectMany(fields => fields).Distinct()],
		["recharge"] = ["skillCooldownReduction", "skillCooldownReductionModifier"],
		["offense"] = ["characterOffensiveAbility", "characterOffensiveAbilityModifier"],
		["defense"] = ["characterDefensiveAbility", "characterDefensiveAbilityModifier"],
		["resist"] = [.. Resistances.Values.SelectMany(fields => fields).Distinct(), .. RareResistances],
		["retaliation"] = ["retaliationPhysicalMin", "retaliationPierceMin", "retaliationFireMin", "retaliationColdMin", "retaliationLightningMin", "retaliationPoisonMin", "retaliationLifeMin", "retaliationElementalMin", "retaliationSlowBleedingMin", "retaliationSlowPoisonMin", "retaliationSlowLifeLeachMin", "retaliationSlowManaLeachMin", "retaliationStunMin", "retaliationPercentCurrentLifeMin"],
	}.ToFrozenDictionary(StringComparer.OrdinalIgnoreCase);

	/// <summary>
	/// The fields that do not count in a base item's record: a weapon's own damage and piercing would give every weapon
	/// the stat.
	/// </summary>
	private static readonly FrozenSet<string> NotFromBaseItem =
		new[] { "offensivePhysicalMin", "offensivePierceRatioMin" }.ToFrozenSet(StringComparer.OrdinalIgnoreCase);

	/// <summary>
	/// The stats an item has: those of its base record, its affixes and its socketed relics or charms, and the masteries it
	/// improves.
	/// </summary>
	/// <param name="item">The item, with its records read.</param>
	/// <param name="masteries">The masteries its skill bonuses name (<see cref="MasteryTree.NamedBy"/>).</param>
	/// <param name="allSkills">It has a bonus to all skills.</param>
	public static IReadOnlySet<string> Of(Item item, Masteries masteries = default, bool allSkills = false)
	{
		Info?[] added = [item.prefixInfo, item.suffixInfo, item.RelicInfo, item.Relic2Info];
		return Fields
			.Where(stat => stat.Value.Any(field =>
				(!NotFromBaseItem.Contains(field) && HasValue(item.baseItemInfo, field)) || added.Any(info => HasValue(info, field))))
			.Select(stat => stat.Key)
			.Concat(MasteryBonuses.Where(bonus => masteries.HasFlag(bonus.Value)).Select(bonus => bonus.Key))
			.Concat(allSkills || masteries != default ? [AnyMastery] : [])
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
