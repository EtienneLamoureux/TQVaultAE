namespace TQVaultAE.GUI.Components.Character;

/// <summary>Debug access to the tag boxes of the character menu.</summary>
public partial class ComboBoxCharacter
{
	/// <summary>Puts <paramref name="text"/> in the new tag box without pressing Enter, as typing a name not yet sent does.</summary>
	internal void AutomationSetNewTagText(string text) => this.toolStripTextBoxAdd.Text = text;
}
