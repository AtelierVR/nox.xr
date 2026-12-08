using Nox.UI.Keyboards;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Nox.XR.Runtime {
	/// <summary>
	/// Focus watch of the keyboard: it raises the keys when a text field gets selected and hides them
	/// when the selection leaves the field, the same way the personal menu toggles from its bindings.
	/// </summary>
	public partial class PersonalKeyboard {
		private void Update() {
			UpdateAnchor();

			if (Time.unscaledTime < _nextWatch)
				return;

			_nextWatch = Time.unscaledTime + WatchInterval;

			var selected = EventSystem.current && EventSystem.current.currentSelectedGameObject
				? EventSystem.current.currentSelectedGameObject
				: null;

			if (_field != null) {
				if (!KeyboardTargets.Alive(_field) || !_field.IsUsable) {
					Close();
					return;
				}

				if (selected && _container && selected.transform.IsChildOf(_container))
					return;

				var focused = KeyboardTargets.From(selected);

				if (focused != null && ReferenceEquals(focused.Host, _field.Host))
					return;

				if (focused != null) {
					Open(focused);
					return;
				}

				if (selected && InFieldCanvas(selected))
					Close();

				return;
			}

			if (selected && selected == _closedOn)
				return;

			var input = KeyboardTargets.From(selected);

			if (input != null)
				Open(input);
		}

		/// <summary>
		/// Whether the selection still belongs to the panel the field lives on: the keyboard stays up while the
		/// player moves inside that panel, and only closes once the selection leaves it.
		/// </summary>
		private bool InFieldCanvas(GameObject gameObject) {
			var host   = _field != null
				? _field.Host
				: null;
			var canvas = host
				? host.GetComponentInParent<Canvas>()
				: null;

			return canvas && gameObject.transform.IsChildOf(canvas.transform);
		}
	}
}
