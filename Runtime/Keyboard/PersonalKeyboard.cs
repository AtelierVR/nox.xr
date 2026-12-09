using System;
using Nox.CCK.Interactions;
using Nox.Interactions;
using Nox.UI.Declarative;
using Nox.UI.Declarative.Layouts;
using Nox.UI.Keyboards;
using Nox.XR.Runtime.Settings;
using UnityEngine;
using UnityEngine.Events;

namespace Nox.XR.Runtime {
	/// <summary>
	/// Keyboard of the rig: the panel a text field raises to be typed into.
	/// <para>
	/// Same shape as <c>PersonalMenu</c>: the component lives on the panel, the panel, its collider and its
	/// grab are authored in the prefab, and it only receives the space it travels with and the view it opens
	/// in front of. It shows and hides the keys for a target field and announces the state through
	/// <see cref="Opened"/> and <see cref="Closed"/>.
	/// </para>
	/// <para>
	/// Split in partials, all in <c>Keyboard</c>: this file (lifecycle and creation),
	/// <c>PersonalKeyboard.Menu</c> (hosting and placement) and <c>PersonalKeyboard.Watch</c> (focus watch).
	/// </para>
	/// </summary>
	[AddComponentMenu("Nox/XR/Keyboard/Personal Keyboard")]
	[DefaultExecutionOrder(FollowOrder)]
	public partial class PersonalKeyboard : MonoBehaviour {
		/// <summary>
		/// Execution order of the component: after the tracked parts and the grabbers, so a carried panel
		/// follows the hand of the current frame and never lags it.
		/// </summary>
		public const int FollowOrder = 10010;

		/// <summary>Raised when the keys become visible.</summary>
		public UnityEvent<PersonalKeyboard> Opened = new();

		/// <summary>Raised when the keys become hidden.</summary>
		public UnityEvent<PersonalKeyboard> Closed = new();

		[SerializeField, Tooltip("Rect the keys are built into, toggled with them.")]
		private RectTransform _container;

		[SerializeField, Tooltip("Board of the panel (renderer and collider), toggled with the keys.")]
		private Transform _body;

		[SerializeField, Tooltip("Space the panel travels with. Defaults to the parent of the view.")]
		private Transform _origin;

		[SerializeField, Tooltip("Camera the panel is placed in front of. Defaults to the main camera.")]
		private Camera _view;

		[SerializeField, Tooltip("Anchor of the panel, aligned with the socket the target offers.")]
		private Transform _anchor;

		/// <summary>Style references the layout is sized with, so the keyboard follows the theme.</summary>
		private static readonly string PaddingStyle = "@dimen/edge-body";

		private static readonly string GapStyle = "@dimen/gap-sm";
		private static readonly string FontSizeStyle = "@number/size-title";
		private static readonly string PpuStyle = "@number/ppu-xs";

		private static readonly float TargetDp = 48f;
		private static readonly float Dp = 0.000868f;
		private static readonly float WatchInterval = 0.1f;

		/// <summary>Units the key layout is sized in, taken from the rect authored in the prefab.</summary>
		private float Units
			=> _container ? _container.rect.width : 1080f;

		private float Padding
			=> Style(PaddingStyle, 16f);

		/// <summary>
		/// Inset of the keys inside the board, on every side. The theme token carries an asymmetric edge
		/// (taller at the top than at the bottom) that the panel size cannot account for, so the board was
		/// short by the difference and its keys sat low; the same amount on each side keeps the two in step.
		/// </summary>
		private UiEdge Inset
			=> UiEdge.All(Padding);

		private float Gap
			=> Style(GapStyle, 6f);

		private float FontSize
			=> Style(FontSizeStyle, 22f);

		private static float Style(string reference, float fallback) {
			var value = UiStyles.Resolve(reference);

			return value switch {
				float single => single,
				int integer => integer,
				double number => (float)number,
				string text when float.TryParse(text, out var parsed) => parsed,
				_ => fallback
			};
		}

		private UiApp _app;
		private GrabbableBase _grabbable;
		private IKeyboardTarget _field;
		private GameObject _closedOn;
		private KeyboardLayout _layout;
		private KeyboardInputMode _mode;
		private float _nextWatch;
		private Vector3 _localPosition;
		private bool _hasAnchor;
		private bool _attached;
		private float _depth;
		private float _canvasDepth;

		/// <summary>Space the panel travels with, and the view it is placed in front of.</summary>
		public Transform Origin {
			get => _origin;
			set => _origin = value;
		}

		public Camera View {
			get => _view;
			set => _view = value;
		}

		/// <summary>Grabbable of the panel: what lets a hand carry it (found on this object).</summary>
		private GrabbableBase Grabbable {
			get {
				if (!_grabbable)
					_grabbable = GetComponent<GrabbableBase>();

				return _grabbable;
			}
		}

		/// <summary>Whether a hand is carrying the panel.</summary>
		private bool Held
			=> Grabbable != null && Grabbable.State == GrabState.Held;

		/// <summary>Thickness of the board, taken once from the panel authored in the prefab.</summary>
		private float Depth {
			get {
				if (_depth <= 0f)
					_depth = _body ? _body.localScale.z : 0.02f;

				return _depth;
			}
		}

		/// <summary>
		/// Thickness of the canvas relative to its width, taken once from the canvas authored in the prefab, so
		/// the panel keeps the depth of the one it is copied from (the menu) when it is sized at runtime.
		/// </summary>
		private float CanvasDepth {
			get {
				if (_canvasDepth <= 0f)
					_canvasDepth = _container && _container.localScale.x > 0f
						? _container.localScale.z / _container.localScale.x
						: 1f;

				return _canvasDepth;
			}
		}

		private void Start() {
			if (EnsureApp())
				SetActive(false);
		}

		private void OnDestroy()
			=> Dispose();

		private void OnEnable() {
			MenuSettings.AnchorChanged.AddListener(OnAnchorChanged);

			if (Grabbable != null)
				Grabbable.OnReleasedEvent.AddListener(OnGrabbableReleased);
		}

		private void OnDisable() {
			MenuSettings.AnchorChanged.RemoveListener(OnAnchorChanged);

			if (_grabbable)
				_grabbable.OnReleasedEvent.RemoveListener(OnGrabbableReleased);
		}

		/// <summary>Unmounts the keys built into the container.</summary>
		public void Dispose() {
			_field = null;

			if (_app != null) {
				_app.Unmount();
				_app = null;
			}
		}

		private bool EnsureApp() {
			if (_app != null)
				return true;

			if (!_container)
				return false;

			var active = _container.gameObject.activeSelf;

			if (!active)
				_container.gameObject.SetActive(true);

			_app = UiApp.Mount(_container, true);

			if (!active)
				_container.gameObject.SetActive(false);

			return true;
		}

		private UiNode Build() {
			var options = Options;

			return Ui.Column(
				Ui.Props(
					("style", UiLayout.CARD_STYLE),
					("width", "fill"),
					("height", "fill"),
					("padding", Inset),
					("gap", 0f),
					("raycast", true)
				),
				Ui.Component<UiKeyboard>(
					Ui.Props(
						("layout", _layout),
						("layouts", KeyboardLayouts.Textual()),
						("mode", _mode),
						("text", _field != null ? _field.Text : string.Empty),
						("options", options),
						("field", _field),
						("onClose", (Action)Close),
						("onSubmit", (Action<string>)(_ => Submit()))
					)
				)
			);
		}
	}
}
