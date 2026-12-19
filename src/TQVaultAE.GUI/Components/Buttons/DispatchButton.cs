using TQVaultAE.GUI.Components.Rendering;

namespace TQVaultAE.GUI.Components.Buttons;

/// <summary>
/// The button beside a sort button that dispatches the items of the same bag to the vaults by affinity; it looks and
/// presses like the sort button.
/// </summary>
public class DispatchButton(int buttonNumber, bool rotateGraphic, GuiServices services, bool mirrorGraphic = false)
	: AutoSortButton(buttonNumber, rotateGraphic, services, mirrorGraphic)
{
	/// <inheritdoc/>
	public override void CreateBackgroundGraphics()
	{
		(this.OffBitmap, this.OnBitmap, this.OverBitmap) = UIPictures.Dispatch(this.IsVault, this.IsFlipped);

		this.FollowScale();
	}
}
