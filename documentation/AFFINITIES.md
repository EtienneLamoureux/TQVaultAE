# Vault affinities

Give a vault an affinity, the items it takes, then send the items of a bag to the right vaults in a click.

## Giving a vault an affinity

Vault tools button (right of the vault list) → **Vault Affinities...**

![The vault affinities dialog](affinities/dialog.png)

The window floats over the main one, which you can still use: change vault, move items, then come back. **Apply**
gives the vaults their affinities, which dispatching follows from then on; **OK** does the same and closes the window.
**Cancel** drops what you changed since.

- The list on the left is the **order tried**: the first vault that takes an item gets it. Change it with **Up** and
  **Down**; put the narrow affinities before the wide ones.
- **Simple**: tick what the vault takes. An item is taken when it has a value ticked in every column used, and its
  required level is in the range.
- The quality is the one the item has in the game: **Epic** also takes the epic set items, **Rare** the Monster
  Infrequents. **Set item** and **Monster Infrequent** take only these.
- **Attributes (all)** takes any of strength, intelligence, dexterity, health and energy, **Regeneration (all)** that of
  health or energy, **Speed (all)** attack, casting or movement speed, **Resistances (all)** any resistance. A bonus to
  the total speed counts as the three speeds. An elemental resistance counts as fire, cold and lightning.
- A **mastery** takes the bonuses to all its skills or to one of them, **Bonus to mastery (all)** those of any mastery, and
  the bonuses to all skills, which no single mastery takes. In a vault of a [mod](MODS.md), the masteries have the mod's
  names.
- **Advanced**: rules made of conditions (type, quality, affixes, stats, mod...). An item is taken when it passes every
  condition of one rule.
  To tell the epic set items from the other epics, use two conditions: *Quality is Epic* with *Quality is Set item*, or
  with *Quality is not Set item*.

  An item, an affix, a relic or a set **is** one of the records ticked in a list, searched by name, type, quality or
  path; **Owned only** keeps those of your loaded items. An item or affix often has several records of the same name:
  search for it, then **Tick all shown**. To match a part of the path instead, choose **contains**.

  ![Picking the records of a condition](affinities/records.png)

- The count under the rules says how many of the loaded items the vault would take; **See them** lists them.
- **Copy from a vault** and **Clear** replace the affinity of the vault chosen.

The affinity is kept in the vault's file, the order in the `Config` folder of the vault folder. An exported vault
leaves without its affinity.

## Dispatching items

![The dispatch buttons beside the sort buttons](affinities/buttons.png)

| What | How |
|---|---|
| A bag of the character, or a tab of the stash | The button with the chest, beside the sort button |
| A bag of a vault | Right-click its button → **Dispatch by Affinity** |
| The whole vault shown on the left | Vault tools button → **Dispatch Whole Vault by Affinity** |
| One item, in any panel | <kbd>CTRL</kbd>+<kbd>SHIFT</kbd>+click it; on a selected item, the whole selection goes |

The line at the bottom tells how many items each vault took, and why the others stayed.

Right-click the button with the chest for its menu:

- **Undo Last Dispatch** puts the items back; again for the dispatch before. A vault bag's menu and the vault tools button
  have it too.
- **Items No Affinity Takes: To the Vault Shown**: when ticked, every dispatch sends these items to the vault shown;
  otherwise they stay where they are.
- **Vault Affinities...** opens the window above.

What goes where:

- A full vault passes its items to the next vault that takes them; without one, they stay.
- An item goes only to a vault of the same map or [mod](MODS.md).
- The button leaves the character's quest items and its health and energy potions; scrolls and mystical potions go.
  The click takes them too.
- Worn pieces, [loadout](LOADOUTS.md) pieces and a read-only character's items never move.
- The moves are saved with the other files, like a move by hand.

The click can be changed: see [Changing the shortcuts](SHORTCUTS.md#changing-the-shortcuts).
