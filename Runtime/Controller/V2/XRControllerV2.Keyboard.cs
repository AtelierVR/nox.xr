using Nox.XR.Runtime;
using UnityEngine;

namespace Nox.XR.Controller.V2 {
	/// <summary>
	/// Keyboard of the rig: the panel a text field raises to be typed into, and the controller it is placed
	/// from. Same shape as <c>XRControllerV2.Menu</c>: the component lives on the rig prefab and only receives
	/// the space it travels with and the view it opens in front of.
	/// </summary>
	public partial class XRControllerV2 {
		[Header("Keyboard")]
		[SerializeField, Tooltip("Component showing and placing the on-screen keyboard. Found on the rig when empty.")]
		private PersonalKeyboard keyboard;

		/// <summary>Keyboard of this rig, or <c>null</c> when the rig carries none.</summary>
		public PersonalKeyboard Keyboard
			=> keyboard;

		/// <summary>
		/// Binds the keyboard to this rig: it is placed in front of the same view as the menu, at finger
		/// distance and anchored on the player, and it can attach itself to the socket an input offers.
		/// Called once the player is known (see <c>Awake</c>).
		/// </summary>
		private void SetupKeyboard() {
			if (!keyboard)
				return;

			keyboard.Origin = PlayerBasis;
			keyboard.View   = player.headCamera;
		}
	}
}
