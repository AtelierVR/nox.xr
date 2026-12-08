using System;
using System.Collections.Generic;
using Nox.CCK.Interactions;
using Nox.UI.Keyboards;
using Nox.XR.Runtime.Settings;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Nox.XR.Runtime {
	/// <summary>
	/// Hosting and placement of the keyboard: the rect the keys are built into, the board around it, and the
	/// pose it is put at. Same shape as <c>PersonalMenu.Menu</c>: it shows and hides the panel, raises it for
	/// a target field, and keeps it in front of the view.
	/// </summary>
	public partial class PersonalKeyboard {
		/// <summary>Rect the keys are built into.</summary>
		public RectTransform Container {
			get => _container;
			set => _container = value;
		}

		/// <summary>Root of the panel: the object the player sees and a hand carries.</summary>
		public Transform Panel
			=> transform;

		/// <summary>Whether the keys are currently shown: the container is what the keyboard toggles.</summary>
		public bool IsOpen
			=> _container && _container.gameObject.activeSelf;

		/// <summary>Shown state of the keys.</summary>
		public bool Active {
			get => IsOpen;
			set => SetActive(value);
		}

		/// <summary>Field the keyboard is typing into, or <c>null</c> when it is only previewed.</summary>
		public IKeyboardTarget Target
			=> _field;

		/// <summary>Controller driving the keys, or <c>null</c> while no keyboard is built.</summary>
		public KeyboardController Controller
			=> KeyboardController.Last;

		/// <summary>Presses a key on the live controller.</summary>
		public bool Press(string key)
			=> KeyboardController.Last != null && KeyboardController.Last.Press(key);

		/// <summary>Identifiers of the keys of the current page.</summary>
		public IReadOnlyList<string> KeyIds
			=> KeyboardController.Last != null
				? KeyboardController.Last.KeyIds
				: Array.Empty<string>();

		public void Open(TMP_InputField field)
			=> Open(KeyboardTargets.From(field));

		public void Open(InputField field)
			=> Open(KeyboardTargets.From(field));

		/// <summary>Raises the keys for a target field, at the pose the panel was put at.</summary>
		public void Open(IKeyboardTarget field) {
			if (field == null || !field.IsUsable || !EnsureApp())
				return;

			_field       = field;
			_closedOn    = null;
			_mode        = field.Mode;
			_layout      = _mode.IsNumeric() ? KeyboardLayouts.Numeric : KeyboardLayouts.Qwerty;

			SetActive(true);

			_app.Render(Build());

			Place();
		}

		/// <summary>Hides the keys.</summary>
		public void Close() {
			_field    = null;
			_closedOn = EventSystem.current ? EventSystem.current.currentSelectedGameObject : null;

			SetActive(false);
		}

		/// <summary>
		/// Return key of the keyboard. The target decides what it means: a terminal runs the line and keeps the
		/// keys up, a text field ends its edit - and the keys only close when the target is done with them.
		/// </summary>
		private void Submit() {
			var field = _field;

			if (field != null && !field.Return()) {
				Controller?.SetText(field.Text, field.Caret);
				return;
			}

			Close();
		}

		/// <summary>Shows a layout without a target field (editor preview).</summary>
		public void Preview(KeyboardLayout layout = null, KeyboardInputMode mode = KeyboardInputMode.Text) {
			if (!EnsureApp())
				return;

			_field  = null;
			_mode   = mode;
			_layout = layout ? layout : KeyboardLayouts.Qwerty;

			SetActive(true);

			_app.Render(Build());
			Place();
		}

		/// <summary>
		/// Toggles what the keyboard shows: the rect the keys are built into and the board of the panel. The
		/// panel root itself is left active - it carries this component.
		/// </summary>
		private void SetActive(bool value) {
			if (IsOpen == value)
				return;

			if (_container)
				_container.gameObject.SetActive(value);

			if (_body)
				_body.gameObject.SetActive(value);

			if (value)
				Opened.Invoke(this);
			else
				Closed.Invoke(this);
		}

		/// <summary>
		/// Puts the panel in front of the eyes: <see cref="KeyboardSettings.Distance"/> forward, a look-at towards
		/// the eyes, then <see cref="KeyboardSettings.Drop"/> under the eye level and the tilt of the settings.
		/// </summary>
		public void Place() {
			if (!_container)
				return;

			var view = ViewCamera;
			var eye  = view
				? view.transform.position
				: Vector3.up * 1.6f;
			var unit = PlayerScale;

			var forward = view
				? view.transform.forward
				: Vector3.forward;
			forward.y = 0f;

			var facing = forward.sqrMagnitude < 1e-6f
				? Quaternion.identity
				: Quaternion.LookRotation(forward.normalized, Vector3.up);

			Fit();

			var center = eye + facing * new Vector3(
				0f,
				-KeyboardSettings.Drop * unit,
				KeyboardSettings.Distance * unit
			);

			transform.SetPositionAndRotation(center, FaceView(center, eye));

			Anchor();
		}

		/// <summary>
		/// Sizes the panel to the keys of the current layout and drops the camera of the canvas, without moving
		/// the panel: the height of the grid depends on the rows and the suggestions, the pose does not.
		/// </summary>
		private void Fit() {
			if (!_container)
				return;

			var view = ViewCamera;
			var canvas = _container.GetComponent<Canvas>();

			if (canvas)
				canvas.worldCamera = view;

			var width  = PanelWidth;
			var rows   = Mathf.Max(1, _layout ? _layout.RowCount : 5);
			var height = ContentHeight(rows, Options);
			var scale  = width / Mathf.Max(1f, Units);
			var world  = height * scale;

			_container.sizeDelta     = new Vector2(Units, height);
			_container.localScale    = new Vector3(scale, scale, scale * CanvasDepth);
			_container.localPosition = Vector3.zero;
			_container.localRotation = Quaternion.identity;

			if (_body)
				_body.localScale = new Vector3(width, world, Depth);
		}

		/// <summary>
		/// Takes the pose of the panel as the one it keeps: the pose it has in the prefab, then whatever pose a
		/// hand that takes it leaves it at.
		/// </summary>
		private void Anchor() {
			var origin = PlayerOrigin;

			_localPosition = origin
				? origin.InverseTransformPoint(transform.position)
				: transform.position;

			_hasAnchor = true;
		}

		/// <summary>
		/// Keeps the panel where the anchor mode says, the same way the menu does: in front of the eyes when it
		/// follows the head, carried along when it follows the player, and left alone in the world.
		/// </summary>
		private void UpdateAnchor() {
			if (!_hasAnchor || !IsOpen || Held)
				return;

			switch (MenuSettings.Anchor) {
				case XRMenuAnchor.Head:
					Place();
					break;

				case XRMenuAnchor.Player:
					var origin = PlayerOrigin;

					if (!origin)
						return;

					transform.position = origin.TransformPoint(_localPosition);
					break;
			}
		}

		private void OnGrabbableReleased(GrabbableBase grabbable, GrabberBase grabber) {
			if (!IsOpen)
				return;

			Anchor();
		}

		/// <summary>
		/// Rotation the panel is placed with: it looks away from the eyes, and the tilt of the settings is applied
		/// on top of it, exactly as the menu is placed.
		/// </summary>
		private static Quaternion FaceView(Vector3 position, Vector3 point)
			=> (position - point).sqrMagnitude < 1e-6f
				? Quaternion.identity
				: Quaternion.LookRotation(position - point, Vector3.up)
					* Quaternion.Euler(KeyboardSettings.Rotation, 0f, 0f);

		private void OnAnchorChanged(XRMenuAnchor anchor) {
			if (IsOpen)
				Anchor();
		}

		private Camera ViewCamera
			=> View ? View : Camera.main;

		/// <summary>Space the panel travels with, when no origin is assigned.</summary>
		public Transform PlayerOrigin {
			get {
				if (Origin)
					return Origin;

				var view = ViewCamera;

				return view ? view.transform.parent : null;
			}
		}

		/// <summary>Scale of the player, applied to every distance so the panel keeps the same reach.</summary>
		public float PlayerScale {
			get {
				var origin = PlayerOrigin;

				if (!origin)
					return 1f;

				var scale = origin.lossyScale;
				var unit  = Mathf.Max(Mathf.Abs(scale.x), Mathf.Abs(scale.z));

				return unit < 0.01f ? 1f : unit;
			}
		}

		public float ViewDistance
			=> Mathf.Sqrt(KeyboardSettings.Drop * KeyboardSettings.Drop
				+ KeyboardSettings.Distance * KeyboardSettings.Distance) * PlayerScale;

		public float Columns {
			get {
				var controller = Controller;
				var layout     = controller?.State.Layout;
				var mode       = controller?.State.Mode ?? _mode;

				return layout
					? KeyboardGenerator.UnitsOf(layout, mode)
					: 17f;
			}
		}

		private float CellUnits
			=> (Units - 2f * Padding - Gap * (Columns - 1f)) / Mathf.Max(1f, Columns);

		public float PanelWidth
			=> Units * TargetMeters / Mathf.Max(1f, CellUnits);

		private float TargetMeters
			=> TargetDp * Dp * ViewDistance;

		public float KeyDp
			=> PanelWidth * CellUnits / Mathf.Max(1f, Units) / (Dp * ViewDistance);

		private KeyboardOptions Options => new() {
			Height   = CellUnits,
			Gap      = Gap,
			Ppu      = PpuStyle,
			FontSize = FontSize,
			Width    = Units - 2f * Padding
		};

		private float ContentHeight(int rows, KeyboardOptions options) {
			var controller  = Controller;
			var suggestions = controller != null ? controller.Suggestions(3).Count : 0;
			var height      = KeyboardGenerator.ContentHeight(controller?.State, options, suggestions, rows);

			return height > 1f
				? height + 2f * Padding
				: UnitHeight(rows);
		}

		private float UnitHeight(int rows) {
			var options = Options;
			var header  = options.ShowHeader ? options.HeaderHeight + options.SuggestionHeight + 2f * options.Gap : 0f;

			return rows * (options.Height + options.Gap) + header + 2f * Padding;
		}
	}
}
