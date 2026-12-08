using Nox.UI.Keyboards;
using Nox.XR.Runtime;
using UnityEditor;
using UnityEngine;

namespace Nox.XR.Editor {
	[CustomEditor(typeof(KeyboardSimulator))]
	public sealed class KeyboardSimulatorEditor : UnityEditor.Editor {
		public override void OnInspectorGUI() {
			DrawDefaultInspector();

			var simulator = (KeyboardSimulator)target;

			EditorGUILayout.Space();

			using (new EditorGUILayout.HorizontalScope()) {
				if (GUILayout.Button("Show"))
					simulator.Show();

				if (GUILayout.Button("Hide"))
					simulator.Hide();

				if (GUILayout.Button("Refresh"))
					simulator.Refresh();
			}

			var controller = simulator.Controller;

			if (controller == null) {
				EditorGUILayout.HelpBox("No keyboard yet: press Show.", MessageType.Info);
				return;
			}

			using (new EditorGUILayout.HorizontalScope()) {
				if (GUILayout.Button("Next page"))
					simulator.PressAndRefresh("Page");

				if (GUILayout.Button("Next layout"))
					simulator.PressAndRefresh("Layout");

				if (GUILayout.Button("Clear"))
					simulator.Clear();
			}

			EditorGUILayout.LabelField("Page", simulator.PageId ?? "-");
			EditorGUILayout.LabelField("Text", simulator.Text);
			EditorGUILayout.LabelField("Shift", controller.State.Shift ? "on" : "off");
			EditorGUILayout.LabelField("AltGr", controller.State.AltGr ? "on" : "off");
			EditorGUILayout.LabelField("Caps", controller.State.Caps ? "on" : "off");

			EditorGUILayout.Space();

			var keys = simulator.Keys;
			const int PER_ROW = 6;

			for (var index = 0; index < keys.Count; index += PER_ROW) {
				using (new EditorGUILayout.HorizontalScope()) {
					for (var inner = index; inner < Mathf.Min(index + PER_ROW, keys.Count); inner++) {
						var key = keys[inner];

						if (GUILayout.Button(LabelOf(key), GUILayout.MinWidth(64f)))
							simulator.PressAndRefresh(key);
					}
				}
			}
		}

		private static string LabelOf(string identifier) {
			var separator = identifier.IndexOf(':');

			return separator >= 0 && separator + 1 < identifier.Length
				? identifier.Substring(separator + 1)
				: identifier;
		}

		[MenuItem("GameObject/Nox/Keyboard Simulator", false, 10)]
		private static void CreateSimulator() {
			var host = new GameObject("[KeyboardSimulator]");
			host.AddComponent<KeyboardSimulator>();

			Selection.activeGameObject = host;
			Undo.RegisterCreatedObjectUndo(host, "Create Keyboard Simulator");
		}
	}
}
