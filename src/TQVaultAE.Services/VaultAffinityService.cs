using TQVaultAE.Application.Affinity;
using TQVaultAE.Application.Contracts.Providers;
using TQVaultAE.Application.Contracts.Services;
using TQVaultAE.Application.Session;
using TQVaultAE.Domain.Entities;

namespace TQVaultAE.Services;

/// <inheritdoc cref="IVaultAffinityService"/>
public class VaultAffinityService(IVaultService vaults, IVaultAffinityOrderService order, IItemDatabaseService items, IItemProvider itemProvider
	, ISkillTreeProvider skillTrees, IItemModService itemMods)
	: IVaultAffinityService
{
	/// <inheritdoc/>
	public VaultAffinitiesEdit Edit() => new(this.Drafts());

	/// <inheritdoc/>
	public bool Refresh(VaultAffinitiesEdit edit) => edit.Refresh(this.Drafts());

	private IEnumerable<(string Name, AffinityDraft Draft)> Drafts()
		=> this.Vaults().Select(vault => (vault.Name, new AffinityDraft(vault.Vault.Affinity, vault.Vault.UnreadAffinity is not null)));

	/// <inheritdoc/>
	public IReadOnlyList<PlayerCollection> AttractingVaults()
		=> [.. this.Vaults().Select(vault => vault.Vault).Where(vault => vault.Affinity is not null)];

	/// <summary>The vaults that can be read, in the user's order.</summary>
	private IEnumerable<(string Name, PlayerCollection Vault)> Vaults()
		=> order.Sort(vaults.BuildVaultChoices(
				// A new vault has no file before it is saved
				vaults.GetVaultList().Union(vaults.GetLoadedVaults().Select(vault => vault.PlayerName), StringComparer.OrdinalIgnoreCase)
				, alwaysIncludeMainVault: false))
			.Select(name => (Name: name, Vault: this.Load(name)))
			.Where(vault => vault.Vault is not null)
			.Select(vault => (vault.Name, vault.Vault!));

	/// <inheritdoc/>
	public bool Apply(VaultAffinitiesEdit edit)
	{
		// Reading a deleted vault would make it again, empty
		this.Refresh(edit);
		if (!edit.IsChanged)
			return true;

		foreach (var name in edit.Changed)
			this.Load(name)?.ChangeAffinity(edit[name].Affinity);

		bool saved = order.SetOrder(this.WithUnlisted(edit));
		edit.Applied(saved);
		return saved;
	}

	/// <summary>The order edited, where a vault left out because its file could not be read stays after the same vault.</summary>
	private List<string> WithUnlisted(VaultAffinitiesEdit edit)
	{
		var names = edit.Order.ToList();
		var files = vaults.GetVaultList();
		int place = 0;
		foreach (var name in order.Order)
		{
			int index = names.FindIndex(other => string.Equals(other, name, StringComparison.OrdinalIgnoreCase));
			if (index >= 0)
				place = index + 1;
			else if (!edit.Names.Contains(name, StringComparer.OrdinalIgnoreCase) && files.Contains(name, StringComparer.OrdinalIgnoreCase))
				names.Insert(place++, name);
		}

		return names;
	}

	/// <inheritdoc/>
	public ItemFacts? FactsOf(Item item)
	{
		var augments = itemProvider.GetSkillAugments(item);
		return ItemFacts.From(item, itemProvider.GetRequirementInfo(item), this.MasteriesNamedBy(augments, item)
			, allSkills: augments.Any(augment => augment is { Kind: SkillAugmentKind.All, Levels: > 0 }));
	}

	private Masteries MasteriesNamedBy(IReadOnlyList<SkillAugment> augments, Item item)
	{
		if (augments.All(augment => augment.Kind == SkillAugmentKind.All))
			return default;

		// A mod can have its own masteries
		using var modScope = itemMods.ScopeOrNone(item);
		return MasteryTree.NamedBy(augments, MasteryTree.AllOf(skillTrees.GetMasteryTree));
	}

	/// <inheritdoc/>
	public string? ModOf(string vault)
		=> vaults.GetLoadedVaults().FirstOrDefault(loaded => string.Equals(loaded.PlayerName, vault, StringComparison.OrdinalIgnoreCase))?.Mod;

	/// <inheritdoc/>
	public string? MasteryNameTag(Masteries mastery) => skillTrees.GetMasteryTree(mastery)?.NameTag;

	/// <inheritdoc/>
	public IReadOnlyList<AffinityItem> LoadedItems()
	{
		var files = vaults.GetLoadedVaults().Select(vault => vault.PlayerFile).ToHashSet(StringComparer.OrdinalIgnoreCase);
		return [.. items.ItemDatabase
			.Where(result => result.SackType != SackType.Loadout && !string.IsNullOrEmpty(result.Item.BaseItemId?.Raw)
				&& (result.SackType != SackType.Vault || files.Contains(result.Container)))
			.Select(result => new AffinityItem(result, this.FactsOf(result.Item)))];
	}

	/// <summary>The vault, null when its file cannot be read.</summary>
	private PlayerCollection? Load(string name)
		=> vaults.LoadVault(name) is { Error: null, ArgumentException: null } loaded ? loaded.Vault : null;
}
