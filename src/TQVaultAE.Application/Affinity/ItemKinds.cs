using System.Collections.Frozen;
using TQVaultAE.Domain.Entities;

namespace TQVaultAE.Application.Affinity;

/// <summary>
/// The names a <see cref="AffinityField.Kind"/> condition may use in place of a record class, each with the class
/// patterns it stands for.
/// </summary>
public static class ItemKinds
{
	public static readonly FrozenDictionary<string, string[]> Aliases = new Dictionary<string, string[]>
	{
		["weapon"] = [Item.ICLASS_PREFIX_MELEE + "*", Item.ICLASS_PREFIX_HUNTING + "*", "WeaponMagical_*"],
		["sword"] = [Item.ICLASS_SWORD],
		["axe"] = [Item.ICLASS_AXE],
		["mace"] = [Item.ICLASS_MACE],
		["spear"] = [Item.ICLASS_SPEAR],
		["bow"] = [Item.ICLASS_BOW],
		["thrown"] = [Item.ICLASS_RANGEDONEHAND],
		["staff"] = [Item.ICLASS_STAFF],
		["shield"] = [Item.ICLASS_SHIELD],
		["armor"] = [Item.ICLASS_PREFIX_ARMORPROTECTIVE + "_*"],
		["head"] = [Item.ICLASS_HEAD],
		["chest"] = [Item.ICLASS_UPPERBODY],
		["arms"] = [Item.ICLASS_FOREARM],
		["legs"] = [Item.ICLASS_LOWERBODY],
		["jewelry"] = [Item.ICLASS_PREFIX_ARMORJEWELRY + "_*"],
		["ring"] = [Item.ICLASS_RING],
		["amulet"] = [Item.ICLASS_AMULET],
		["relic"] = [Item.ICLASS_RELIC],
		["charm"] = [Item.ICLASS_CHARM],
		["artifact"] = [Item.ICLASS_ARTIFACT],
		["formula"] = [Item.ICLASS_FORMULA],
		["potion"] = [Item.ICLASS_POTIONHEALTH, Item.ICLASS_POTIONMANA],
		["mysticalpotion"] = [Item.ICLASS_SCROLL_ETERNAL],
		["scroll"] = [Item.ICLASS_SCROLL],
		["dye"] = [Item.ICLASS_DYE],
		["quest"] = [Item.ICLASS_QUESTITEM],
	}.ToFrozenDictionary(StringComparer.OrdinalIgnoreCase);

	/// <summary>The names of <see cref="Aliases"/>, in display order.</summary>
	public static readonly IReadOnlyList<string> All =
	[
		"weapon", "sword", "axe", "mace", "spear", "bow", "thrown", "staff", "shield",
		"armor", "head", "chest", "arms", "legs",
		"jewelry", "ring", "amulet",
		"relic", "charm", "artifact", "formula", "scroll", "mysticalpotion", "potion", "dye", "quest",
	];

	/// <summary>The name of <see cref="All"/> that stands for one class alone; the class itself when none does.</summary>
	public static string NameOf(string itemClass)
		=> All.FirstOrDefault(name => Aliases[name].Contains(itemClass, StringComparer.OrdinalIgnoreCase)) ?? itemClass;

	/// <summary>The class patterns of a condition's value: its alias's, else the value itself.</summary>
	public static IReadOnlyList<string> Patterns(string value)
		=> Aliases.TryGetValue(value, out var patterns) ? patterns : [value];
}
