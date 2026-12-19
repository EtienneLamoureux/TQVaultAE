namespace TQVaultAE.Application.Affinity;

/// <summary>The affinities of every vault and the order they are tried in, while the user edits them.</summary>
public sealed class VaultAffinitiesEdit
{
	private readonly List<string> _names;
	private readonly Dictionary<string, AffinityDraft> _drafts;
	private bool _moved;

	/// <param name="vaults">The vaults in the user's order, those without a place last.</param>
	public VaultAffinitiesEdit(IEnumerable<(string Name, AffinityDraft Draft)> vaults)
	{
		var list = vaults.ToList();
		this._names = [.. list.Select(vault => vault.Name)];
		this._drafts = list.ToDictionary(vault => vault.Name, vault => vault.Draft, StringComparer.OrdinalIgnoreCase);
		this.Arrange();
	}

	public AffinityDraft this[string vault] => this._drafts[vault];

	public bool Contains(string vault) => this._drafts.ContainsKey(vault);

	/// <summary>The vault has an affinity: it has a place in the order.</summary>
	public bool HasPlace(string vault) => this._drafts[vault] is var draft && (draft.IsUnread || !draft.IsEmpty);

	/// <summary>The vaults with an affinity in the order they are tried, then the others.</summary>
	public IReadOnlyList<string> Names
	{
		get
		{
			this.Arrange();
			return [.. this._names];
		}
	}

	/// <summary>Puts the vaults without an affinity last; one given its first affinity then comes after those that have one.</summary>
	private void Arrange()
	{
		string[] arranged = [.. this._names.Where(this.HasPlace), .. this._names.Where(name => !this.HasPlace(name))];
		this._names.Clear();
		this._names.AddRange(arranged);
	}

	/// <summary>The vaults with an affinity, in the order they are tried.</summary>
	public IReadOnlyList<string> Order => [.. this.Names.Where(this.HasPlace)];

	/// <summary>The vaults whose file must change.</summary>
	public IReadOnlyList<string> Changed => [.. this._names.Where(name => this._drafts[name].IsChanged)];

	/// <summary>The order or an affinity changed.</summary>
	public bool IsChanged => this._moved || this.Changed.Count > 0;

	/// <summary>The vaults have their affinities: what is edited from now on is a change.</summary>
	/// <param name="orderSaved">False keeps the order to save.</param>
	public void Applied(bool orderSaved)
	{
		foreach (var draft in this._drafts.Values)
			draft.Applied();
		this._moved = !orderSaved;
	}

	/// <summary>The vaults the user left with a condition without its value (<see cref="AffinityDraft.IsToComplete"/>).</summary>
	public IReadOnlyList<string> Incomplete => [.. this._names.Where(name => this._drafts[name].IsToComplete)];

	/// <summary>The user is editing the order or an affinity, if only a condition without its value yet.</summary>
	public bool IsTouched => this._moved || this._drafts.Values.Any(draft => draft.IsTouched);

	/// <summary>
	/// Takes the vaults as they are now: the new ones come last, those gone leave with what the user edited of them, and an
	/// affinity changed elsewhere is taken unless the user is editing it.
	/// </summary>
	/// <param name="vaults">Every vault, as in the constructor.</param>
	/// <returns>False when nothing changed.</returns>
	public bool Refresh(IEnumerable<(string Name, AffinityDraft Draft)> vaults)
	{
		var now = vaults.ToDictionary(vault => vault.Name, vault => vault.Draft, StringComparer.OrdinalIgnoreCase);
		bool changed = false;
		foreach (var gone in this._names.Where(name => !now.ContainsKey(name)).ToList())
		{
			this._names.Remove(gone);
			this._drafts.Remove(gone);
			changed = true;
		}

		foreach (var (name, draft) in now)
		{
			if (!this._drafts.TryGetValue(name, out var known))
				this._names.Add(name);
			else if (known.IsTouched || known.ComesFromTheSameAs(draft))
				continue;

			this._drafts[name] = draft;
			changed = true;
		}

		return changed;
	}

	/// <summary>A vault was renamed: it keeps its place and what the user edited of it.</summary>
	public void Rename(string oldName, string newName)
	{
		if (!this._drafts.Remove(oldName, out var draft))
			return;

		// The new name may still be that of a vault deleted since
		if (this._drafts.Remove(newName))
			this._names.RemoveAll(name => string.Equals(name, newName, StringComparison.OrdinalIgnoreCase));
		this._drafts[newName] = draft;
		this._names[this._names.FindIndex(name => string.Equals(name, oldName, StringComparison.OrdinalIgnoreCase))] = newName;
	}

	/// <summary>The vault can be tried earlier (-1) or later (1).</summary>
	public bool CanMove(string vault, int step)
	{
		var order = this.Order;
		int index = order.ToList().IndexOf(vault);
		return index >= 0 && index + step >= 0 && index + step < order.Count;
	}

	/// <summary>Tries a vault earlier (-1) or later (1).</summary>
	public void Move(string vault, int step)
	{
		if (!this.CanMove(vault, step))
			return;

		// The vaults with a place come first (Names): the neighbour is the next one in the list
		int index = this._names.IndexOf(vault);
		(this._names[index], this._names[index + step]) = (this._names[index + step], this._names[index]);
		this._moved = true;
	}
}
