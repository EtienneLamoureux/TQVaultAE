namespace TQVaultAE.Application.Affinity;

/// <summary>
/// A vault's affinity while the user edits it, as ticks (<see cref="Simple"/>) or as rules (<see cref="Rules"/>).
/// </summary>
public sealed class AffinityDraft
{
	private string _saved;
	private bool _wasComplete;
	private bool _unread;
	private bool _cleared;

	/// <param name="affinity">The vault's affinity, null for none.</param>
	/// <param name="isUnread">The vault's file has one that could not be read: kept until the user gives another or clears it.</param>
	public AffinityDraft(ItemAffinity? affinity, bool isUnread = false)
	{
		this._unread = isUnread;
		this.Load(affinity);
		// As edited: another spelling of the same affinity in the file is not a change
		this._saved = Text(this.Affinity);
		this._wasComplete = this.IsComplete;
	}

	/// <summary>The vault's file has an affinity that could not be read, and nothing replaces it yet.</summary>
	public bool IsUnread => this._unread && !this._cleared && this.IsEmpty;

	/// <summary>Edited as rules.</summary>
	public bool IsAdvanced { get; private set; }

	/// <summary>The ticks, when not <see cref="IsAdvanced"/>.</summary>
	public SimpleAffinity Simple { get; set; } = new();

	/// <summary>The rules, when <see cref="IsAdvanced"/>: each with its conditions.</summary>
	public List<List<AffinityConditionEdit>> Rules { get; } = [];

	/// <summary>Ticks can show it.</summary>
	public bool FitsSimple => !this.IsAdvanced || (this.IsComplete && SimpleAffinity.From(this.Affinity) is not null);

	/// <summary>No condition lacks its value.</summary>
	public bool IsComplete => !this.IsAdvanced || this.Rules.All(rule => rule.All(condition => condition.ToCondition() is not null));

	/// <summary>The user left a condition without its value; not one the vault's file came with, unless the user changes it.</summary>
	public bool IsToComplete => !this.IsComplete && (this._wasComplete || this.IsChanged);

	/// <summary>The user gave no tick nor condition.</summary>
	public bool IsEmpty => this.IsAdvanced ? this.Rules.All(rule => rule.Count == 0) : this.Simple.ToAffinity() is null;

	/// <summary>The affinity edited, without the incomplete conditions and the empty rules; null for none.</summary>
	public ItemAffinity? Affinity
	{
		get
		{
			if (!this.IsAdvanced)
				return this.Simple.ToAffinity();

			AffinityRule[] rules = [.. this.Rules
				.Select(rule => new AffinityRule([.. rule.Select(condition => condition.ToCondition()).OfType<AffinityCondition>()]))
				.Where(rule => rule.Conditions.Count > 0)];
			return rules.Length > 0 ? new(rules) : null;
		}
	}

	/// <summary>The vault's file must change.</summary>
	public bool IsChanged => !this.IsUnread && (this._cleared || Text(this.Affinity) != this._saved);

	/// <summary>The user is editing it, if only a condition without its value yet.</summary>
	public bool IsTouched => this.IsChanged || this.IsToComplete;

	/// <summary>Both were made from the same affinity of the vault's file.</summary>
	public bool ComesFromTheSameAs(AffinityDraft other) => this._saved == other._saved && this._unread == other._unread;

	/// <summary>Goes from ticks to rules, or back when ticks can show the rules.</summary>
	/// <returns>False when they cannot.</returns>
	public bool SetAdvanced(bool advanced)
	{
		if (advanced == this.IsAdvanced)
			return true;
		if (!this.FitsSimple)
			return false;

		var affinity = this.Affinity;
		if (advanced)
			this.LoadRules(affinity);
		else
		{
			this.Simple = SimpleAffinity.From(affinity)!;
			this.IsAdvanced = false;
		}
		return true;
	}

	/// <summary>The vault has the affinity edited: what is edited from now on is a change.</summary>
	public void Applied()
	{
		if (!this.IsChanged)
			return;

		this._saved = Text(this.Affinity);
		this._wasComplete = this.IsComplete;
		this._unread = this._cleared = false;
	}

	/// <summary>Takes everything away, an affinity that could not be read included.</summary>
	public void Clear()
	{
		this.Load(null);
		this._cleared = true;
	}

	/// <summary>Takes another vault's affinity.</summary>
	public void CopyFrom(AffinityDraft other) => this.Load(other.Affinity);

	private void Load(ItemAffinity? affinity)
	{
		if (SimpleAffinity.From(affinity) is { } simple)
		{
			this.IsAdvanced = false;
			this.Simple = simple;
		}
		else
			this.LoadRules(affinity);
	}

	private void LoadRules(ItemAffinity? affinity)
	{
		this.IsAdvanced = true;
		this.Rules.Clear();
		foreach (var rule in affinity?.Rules ?? [])
			this.Rules.Add([.. rule.Conditions.Select(AffinityConditionEdit.From)]);
		// A rule to start from
		if (this.Rules.Count == 0)
			this.Rules.Add([]);
	}

	private static string Text(ItemAffinity? affinity) => affinity is null ? string.Empty : ItemAffinityJson.Write(affinity).GetRawText();
}
