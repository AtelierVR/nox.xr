#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

namespace Nox.XR.Editor {
	/// <summary>
	/// Editor helpers for the XR controller.
	/// <para>
	/// The proxy lives in its own prefab (<c>Packages/nox.xr/Assets/xr/controller.prefab</c>) which
	/// contains nothing but <c>XRController</c> and a <c>Player</c> prefab instance: every reference is
	/// resolved at runtime, so the prefab can be dropped anywhere.
	/// </para>
	/// </summary>
	public static class XRControllerSpawnEditor {
		private const string PrefabPath = "Packages/nox.xr/Assets/xr/controller.prefab";

		// Action range of the "Nox/XR" submenu, see XRProxyEditor (actions: 1007-1009).
		private const int SpawnPriority = 1008;

		[MenuItem("Nox/XR/Spawn Controller", false, SpawnPriority)]
		public static void Spawn() {
			var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
			if (!prefab) {
				Debug.LogError($"[XRController] Prefab not found: {PrefabPath}");
				return;
			}

			var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
			Undo.RegisterCreatedObjectUndo(instance, "Spawn XR Controller");
			Selection.activeGameObject = instance;
		}

		[MenuItem("Nox/XR/Spawn Controller", true)]
		private static bool SpawnValidate()
			=> AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);

		[MenuItem("Nox/XR/Select Controller Prefab", false, SpawnPriority + 1)]
		public static void SelectPrefab() {
			var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
			if (!prefab)
				return;

			Selection.activeObject = prefab;
			EditorGUIUtility.PingObject(prefab);
		}
	}
}
#endif
