//-----------------------------------------------------------------------
// <copyright file="PlayerCollection.cs" company="None">
//     Copyright (c) Brandon Wallace and Jesse Calhoun. All rights reserved.
// </copyright>
//-----------------------------------------------------------------------

using System.Collections;
using System.Diagnostics.CodeAnalysis;
using System.Text.Json;
using TQVaultAE.Application.Affinity;
using TQVaultAE.Domain.Entities;

namespace TQVaultAE.Application.Session;

/// <summary>
/// Loads, decodes, encodes and saves a Titan Quest player file.
/// </summary>
public class PlayerCollection : IEnumerable<SackCollection>
{
	/// <summary>
	/// Tell if the Vault succesfully load
	/// </summary>
	public bool VaultLoaded;

	/// <summary>
	/// Raised exception at loading time.
	/// </summary>
	public ArgumentException? ArgumentException;

	/// <summary>
	/// String holding the player name
	/// </summary>
	private string playerName = string.Empty;

	/// <summary>
	/// Byte array holding the raw data from the file.
	/// </summary>
	public byte[]? rawData;

	/// <summary>
	/// Number of sacks that this file holds
	/// </summary>
	public int numberOfSacks;

	/// <summary>
	/// Holds the currently focused sack
	/// </summary>
	/// <remarks>used to preseve right vault selected tab (Type = Vault only)</remarks>
	public int currentlyFocusedSackNumber;

	/// <summary>
	/// Holds the currently selected sack
	/// </summary>
	/// <remarks>used to preseve left vault selected tab (Type = Vault only)</remarks>
	public int currentlySelectedSackNumber;

	/// <summary>
	/// Holds the equipmentCtrlIOStreamVersion tag in the file.
	/// </summary>
	public int equipmentCtrlIOStreamVersion;

	/// <summary>
	/// Array of the sacks
	/// </summary>
	public SackCollection[]? Sacks;

	/// <summary>
	/// Holds the currently disabled tooltip bagId.
	/// </summary>
	public List<int> DisabledTooltipBagId = [];

	/// <summary>
	/// Initializes a new instance of the PlayerCollection class.
	/// </summary>
	/// <param name="playerName">Name of the player</param>
	/// <param name="playerFile">filename of the player file</param>
	public PlayerCollection(string playerName, string playerFile)
	{

		this.PlayerFile = playerFile;
		this.PlayerName = playerName;
	}

	public bool IsPlayer { get => this.PlayerFile.EndsWith("player.chr", System.StringComparison.OrdinalIgnoreCase); }

	/// <summary>
	/// Gets or sets a value indicating whether this file is a vault
	/// </summary>
	public bool IsVault { get; set; }

	/// <summary>
	/// For a vault, the mod it is linked to (the mod's folder name): its items that have no mod of their own resolve with
	/// that mod's data first, then the base game's. Null for a vault of base game items.
	/// </summary>
	public string? Mod { get; set; }

	/// <summary>For a vault, the items it attracts; null for none. Changed with <see cref="ChangeAffinity"/>.</summary>
	public ItemAffinity? Affinity { get; private set; }

	/// <summary>
	/// The affinity of the vault's file when it could not be read (<see cref="ItemAffinityJson.Read"/>): saved back as it
	/// is until the user sets another. The vault attracts nothing meanwhile.
	/// </summary>
	public JsonElement? UnreadAffinity { get; private set; }

	private bool affinityModified;

	/// <summary>Gives a vault its affinity, to save with its file; null takes it away.</summary>
	public void ChangeAffinity(ItemAffinity? affinity)
	{
		this.Affinity = affinity;
		this.UnreadAffinity = null;
		this.affinityModified = true;
	}

	/// <summary>Takes the affinity read from the vault's file, null when it has none.</summary>
	public void LoadAffinity(JsonElement? json)
	{
		this.Affinity = json is { } element ? ItemAffinityJson.Read(element) : null;
		this.UnreadAffinity = this.Affinity is null ? json : null;
		this.affinityModified = false;
	}

	/// <summary>
	/// Gets or sets a value indicating whether this file is an immortal throne file
	/// </summary>
	public bool IsImmortalThrone { get; set; }

	/// <summary>
	/// Gets the equipment sack for this file.
	/// </summary>
	public SackCollection? EquipmentSack { get; set; }

	/// <summary>
	/// Gets or sets whether the second weapon set (rows 2 and 3 of the weapon slots) is the one in hand: the save's
	/// <c>useAlternate</c> (<c>EquipmentCtrl</c>). Loading a loadout sets it; the save writes it only when it changed.
	/// </summary>
	public bool UseAlternate { get; set; }

	/// <summary>
	/// Holds playerInfo
	/// </summary>
	public PlayerInfo? PlayerInfo { get; set; }

	/// <summary>
	/// Gets the player file name
	/// </summary>
	public string PlayerFile { get; set; }

	/// <summary>
	/// Gets a value indicating whether this file has been modified.
	/// </summary>
	public bool IsModified
	{
		get
		{
			// look through each sack and see if the sack has been modified
			if (this.Sacks is not null)
			{
				foreach (SackCollection sack in this.Sacks)
				{
					if (sack.IsModified)
						return true;
				}
			}

			if (this.EquipmentSack is not null && this.EquipmentSack.IsModified)
				return true;

			if (this.PlayerInfo is not null && this.PlayerInfo.Modified)
				return true;

			return this.affinityModified;
		}
	}

	/// <summary>
	/// Indicates whether the collection is a read-only character: nothing in its bags and equipment can change, its
	/// character editor does not apply, and the save skips it. Setting it marks every sack
	/// (<see cref="SackCollection.IsReadOnly"/>), so set it once the file is read.
	/// </summary>
	public bool IsReadOnly
	{
		get => this.isReadOnly;
		set
		{
			this.isReadOnly = value;
			foreach (var sack in this.Sacks ?? [])
				sack.IsReadOnly = value;

			if (this.EquipmentSack is not null)
				this.EquipmentSack.IsReadOnly = value;
		}
	}

	private bool isReadOnly;

	/// <summary>
	/// Adjust internal status when the collection is saved
	/// </summary>
	public void Saved()
	{
		this.affinityModified = false;

		if (this.Sacks is not null)
		{
			foreach (SackCollection sack in this.Sacks)
				sack.IsModified = false;
		}

		if (this.EquipmentSack is not null && this.EquipmentSack.IsModified)
			this.EquipmentSack.IsModified = false;

		if (this.PlayerInfo is not null && this.PlayerInfo.Modified)
			this.PlayerInfo.Modified = false;
	}

	/// <summary>
	/// Gets the player name
	/// </summary>
	public string PlayerName
	{
		//get => (!this.IsVault && this.IsImmortalThrone) ? string.Concat(this.playerName, " - Immortal Throne") : this.playerName;
		get => this.playerName;
		private set => this.playerName = value;
	}

	/// <summary>
	/// Gets the number of sacks in this file
	/// </summary>
	public int NumberOfSacks
	{
		get => (this.Sacks is null) ? 0 : this.Sacks.Length;
	}

	/// <summary>
	/// Enumerator block to iterate all of the sacks in the Player
	/// </summary>
	/// <returns>Each Sack in the sack array.</returns>
	public IEnumerator<SackCollection> GetEnumerator()
	{
		if (this.Sacks is null)
			yield break;

		foreach (SackCollection sack in this.Sacks)
			yield return sack;
	}

	/// <summary>
	/// Non Generic enumerator interface.
	/// </summary>
	/// <returns>Generic interface implementation.</returns>
	IEnumerator IEnumerable.GetEnumerator()
		=> this.GetEnumerator();

	/// <summary>The items of every sack, the equipment left out.</summary>
	public IEnumerable<Item> SackItems()
		=> this.Where(s => s is not null).SelectMany(s => s);

	/// <summary>
	/// Creates empty sacks within the file.
	/// </summary>
	/// <param name="numberOfSacks">Number of sacks to create</param>
	[MemberNotNull(nameof(Sacks))]
	public void CreateEmptySacks(int numberOfSacks)
	{
		this.Sacks = new SackCollection[numberOfSacks];
		this.numberOfSacks = numberOfSacks;

		for (int i = 0; i < numberOfSacks; ++i)
		{
			this.Sacks[i] = new SackCollection();
			this.Sacks[i].IsModified = false;
		}
	}


	/// <summary>
	/// Gets a sack from the instance
	/// </summary>
	/// <param name="sackNumber">Number of the sack we are retrieving</param>
	/// <returns>Sack instace for the corresponding sack number</returns>
	public SackCollection? GetSack(int sackNumber)
		=> (this.Sacks is null || sackNumber < 0 || this.Sacks.Length <= sackNumber) ? null : this.Sacks[sackNumber];

	/// <summary>
	/// Moves a sack within the instance.  Used for renumbering the sacks.
	/// </summary>
	/// <param name="source">source sack number</param>
	/// <param name="destination">destination sack number</param>
	/// <returns>true if successful</returns>
	public bool MoveSack(int source, int destination)
	{
		if (!this.IsSackTransfer(source, destination))
			return false;

		List<SackCollection> tmp = new List<SackCollection>(this.Sacks.Length);

		// Copy the whole array first.
		foreach (SackCollection sack in this.Sacks)
			tmp.Add(sack);

		// Now we can shuffle things around
		tmp.RemoveAt(source);
		tmp.Insert(destination, this.Sacks[source]);
		this.Sacks[source].IsModified = true;
		this.Sacks[destination].IsModified = true;

		tmp.CopyTo(this.Sacks);

		return true;
	}

	/// <summary>Whether two distinct sack numbers are both in range.</summary>
	[MemberNotNullWhen(true, nameof(Sacks))]
	private bool IsSackTransfer(int source, int destination)
		=> this.Sacks is not null
			&& (uint)source < (uint)this.Sacks.Length
			&& (uint)destination < (uint)this.Sacks.Length
			&& source != destination;

	/// <summary>
	/// Copies a sack within the instance
	/// </summary>
	/// <param name="source">source sack number</param>
	/// <param name="destination">desintation sack number</param>
	/// <returns>true if successful</returns>
	public bool CopySack(int source, int destination)
	{
		if (!this.IsSackTransfer(source, destination))
			return false;

		SackCollection newSack = this.Sacks[source].Duplicate();

		if (newSack is not null)
		{
			this.Sacks[destination] = newSack;
			return true;
		}

		return false;
	}

	/// <summary>Whether the player meets the requirements of an item, reduced as the game reduces them (<see cref="EquipmentRequirements"/>).</summary>
	/// <param name="attributes">The attributes to check against (another build shown); null for the save's.</param>
	/// <param name="itemClass">The item's class, for its type's requirement reductions; null for the global ones only.</param>
	public bool IsPlayerMeetRequierements(SortedList<string, Variable> requirementVariables, RequirementAttributes? attributes = null, string? itemClass = null)
	{
		if (this.IsVault || this.PlayerInfo is null) return true;

		return EquipmentRequirements.Meets(requirementVariables, itemClass, attributes ?? RequirementAttributes.Of(this.PlayerInfo));
	}

	/// <summary>
	/// The requirements of an item once reduced for this player (<see cref="EquipmentRequirements.ReducedValues"/>); null
	/// for a vault or a player without information.
	/// </summary>
	/// <param name="attributes">The attributes and bonuses to reduce with (another build shown); null for the save's.</param>
	/// <param name="itemClass">The item's class, for its type's requirement reductions.</param>
	public IReadOnlyDictionary<string, ReducedRequirement>? ReducedRequirements(SortedList<string, Variable> requirementVariables, RequirementAttributes? attributes = null, string? itemClass = null)
		=> this.IsVault || this.PlayerInfo is null
			? null
			: EquipmentRequirements.ReducedValues(requirementVariables, itemClass, attributes ?? RequirementAttributes.Of(this.PlayerInfo));
}
