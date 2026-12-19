using Cysharp.Threading.Tasks;
using Nox.CCK.Utils;
using Nox.Controllers;
using UnityEngine;
using Cursor = Nox.KeyBindings.Cursor;
using Logger = Nox.CCK.Utils.Logger;

namespace Nox.XR.Runtime {
	/// <summary>
	/// Creates and removes the XR proxy: the player rig (the <c>Nox.XR.Player</c> controller).
	/// <para>
	/// The asset API is only reachable from this assembly, and this assembly cannot reference the
	/// controller assembly (which already depends on this one), so the rig is created from its prefab and
	/// used through the <see cref="IController"/> contract only.
	/// </para>
	/// </summary>
	public static class XRProxySpawner {
		/// <summary>Player proxy prefab.</summary>
		public const string Prefab = "controller.prefab";

		/// <summary>Controller id of the proxy.</summary>
		public const string ProxyId = "xr2";

		/// <summary>Whether the current controller is an XR proxy.</summary>
		public static bool IsProxyCurrent() {
			var current = CurrentController();
			return current != null && current.GetId() == ProxyId;
		}

		/// <summary>
		/// Gives the OS cursor back. The desktop controller locks it, and the editor can lock it again when the
		/// Game view regains focus, which leaves no pointer at all while the headset drives the view. XR never
		/// locks the cursor, it only releases what the desktop left behind.
		/// </summary>
		internal static void ReleaseCursor()
			=> Cursor.Unlock();

		/// <summary>Creates the proxy: the rig prefab when it carries an <see cref="IController"/>.</summary>
		public static async UniTask<bool> MakeProxy() {
			if (Client.Instance == null) {
				Logger.LogError("The XR client is not running: cannot create the XR proxy.", tag: nameof(XRProxySpawner));
				return false;
			}

			var instance = Client.Instance.InstantiateAsset(Prefab);
			if (!instance) {
				Logger.LogError($"The '{Prefab}' prefab could not be instantiated.", tag: nameof(XRProxySpawner));
				return false;
			}

			var proxy = instance.GetComponent<IController>();
			if (proxy == null) {
				Logger.LogError($"'{Prefab}' has no {nameof(IController)}.", instance, tag: nameof(XRProxySpawner));
				instance.Destroy();
				return false;
			}

			if (await Client.ControllerAPI.SetCurrent(proxy))
				return true;

			Logger.LogWarning($"Failed to set the proxy ({proxy.GetId()}) as current.", tag: nameof(XRProxySpawner));
			instance.Destroy();
			return false;
		}

		/// <summary>Removes the current XR proxy, if it is one.</summary>
		public static async UniTask<bool> RemoveProxy() {
			if (!IsProxyCurrent())
				return false;

			await Client.ControllerAPI.SetCurrent(null);
			return true;
		}

		/// <summary>Instantiates a proxy prefab by its asset name.</summary>
		/// <param name="prefabName">Asset name, see <see cref="Prefab"/>.</param>
		/// <param name="parent">Optional parent.</param>
		/// <returns>The instance, or <c>null</c> when the asset is missing.</returns>
		public static GameObject Instantiate(string prefabName, Transform parent = null) {
			var client = Client.Instance;
			if (client == null) {
				Logger.LogError($"The XR client is not running: cannot instantiate '{prefabName}'.", tag: nameof(XRProxySpawner));
				return null;
			}

			return client.InstantiateAsset(prefabName, parent);
		}

		/// <summary>Instantiates the proxy prefab (the <c>Nox.XR.Player</c> rig).</summary>
		public static GameObject InstantiateProxy(Transform parent = null)
			=> Instantiate(Prefab, parent);

		private static IController CurrentController()
			=> Client.Instance == null ? null : Client.ControllerAPI?.Current;
	}
}
