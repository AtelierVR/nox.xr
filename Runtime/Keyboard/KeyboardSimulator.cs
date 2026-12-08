using System.Collections.Generic;
using Nox.UI.Keyboards;
using UnityEngine;

namespace Nox.XR.Runtime {
	[AddComponentMenu("Nox/XR/Keyboard Simulator")]
	public sealed class KeyboardSimulator : MonoBehaviour {
		[SerializeField] private PersonalKeyboard target;
		[SerializeField] private KeyboardLayout layout;
		[SerializeField] private KeyboardInputMode mode = KeyboardInputMode.Text;

		public PersonalKeyboard Target {
			get => target;
			set => target = value;
		}

		public KeyboardLayout Layout {
			get => layout;
			set => layout = value;
		}

		public KeyboardInputMode Mode {
			get => mode;
			set => mode = value;
		}

		public KeyboardController Controller
			=> Resolve().Controller;

		public IReadOnlyList<string> Keys
			=> Resolve().KeyIds;

		public string Text
			=> Controller != null ? Controller.Text : string.Empty;

		public string PageId
			=> Controller != null && Controller.Page != null ? Controller.Page.Id : null;

		private PersonalKeyboard Resolve() {
			if (!target) {
				var host = new GameObject("[PersonalKeyboard]");

				if (transform.parent)
					host.transform.SetParent(transform.parent, false);

				target = host.AddComponent<PersonalKeyboard>();
			}

			return target;
		}

		public void Show() {
			var keyboard = Resolve();

			keyboard.Preview(layout, mode);

			if (Application.isPlaying)
				keyboard.Open((IKeyboardTarget)null);
		}

		public void Refresh() {
			var keyboard = Resolve();
			keyboard.Preview(layout, mode);
		}

		public void Hide()
			=> Resolve().Close();

		public bool Press(string key)
			=> Resolve().Press(key);

		public void PressAndRefresh(string key) {
			Press(key);

			if (!Application.isPlaying)
				Refresh();
		}

		public void Clear()
			=> Controller?.SetText(string.Empty);

		public void NextPage()
			=> Press("Page");

		public void NextLayout()
			=> Press("Layout");

		public void SetMode(KeyboardInputMode value) {
			mode = value;
			Controller?.SetMode(value);
		}
	}
}
