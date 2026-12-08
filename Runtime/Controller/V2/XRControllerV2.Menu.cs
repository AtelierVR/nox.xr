using Nox.Controllers;
using Nox.UI;
using Nox.XR.Menu;
using UnityEngine;

namespace Nox.XR.Controller.V2 {
	/// <summary>
	/// Menu of the rig: the panel the player opens to reach the widgets, and the controller contract that lets
	/// a caller holding only an <see cref="IController"/> toggle it.
	/// </summary>
	public partial class XRControllerV2 : IControllerMenu {
		[Header("Menu")]
		[SerializeField, Tooltip("Component building and showing the main menu. Found on the player when empty.")]
		private PersonalMenu menu;

		/// <summary>Menu connector of this rig, or <c>null</c> when it could not be created.</summary>
		public PersonalMenu Menu
			=> menu;

		/// <summary>
		/// Menu of this rig through the controller contract: what a caller holding only an
		/// <see cref="IController"/> uses (explicit, because the public <see cref="Menu"/> exposes the
		/// component that also places the panel).
		/// </summary>
		IMenu IControllerMenu.Menu
			=> menu
			? menu.Menu
			: null;

		bool IControllerMenu.IsOpen {
			get => menu && menu.IsOpen;
			set {
				if (!menu)
					return;

				if (value)
					menu.Open();
				else
					menu.Close();
			}
		}

		/// <summary>
		/// Binds the panel to this rig: it travels with the player and is placed in front of its view.
		/// Called once the player is known (see <c>Awake</c>).
		/// </summary>
		private void SetupMenu() {
			if (!menu)
				return;

			menu.Origin = PlayerBasis;
			menu.View   = player.headCamera;
		}

		/// <summary>			/// Keeps the two panels of the rig out of each other: both carry a collider so a hand can take them,
			/// and a keyboard opened under the menu would otherwise push it away or be pushed out of the hand.
			/// </summary>
			private void SetupPanels() {
				if (!menu || !keyboard)
					return;

				var panels = menu.GetComponentsInChildren<Collider>(true);
				var boards = keyboard.GetComponentsInChildren<Collider>(true);

				for (var i = 0; i < panels.Length; i++) {
					for (var j = 0; j < boards.Length; j++) {
						if (panels[i] && boards[j])
							Physics.IgnoreCollision(panels[i], boards[j], true);
					}
				}
			}

			/// <summary>		/// Space the panels of the rig are placed from: the base part of the player (its body), not the rig root,
		/// so a panel is put in front of the body and only takes the height of the eye from the camera.
		/// </summary>
		private Transform PlayerBasis
			=> player.body
				? player.body.transform
				: player.transform;
	}
}
