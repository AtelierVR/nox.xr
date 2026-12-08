using Nox.CCK.Mods.Cores;
using Nox.CCK.Mods.Events;
using Nox.CCK.Mods.Initializers;
using Nox.CCK.Utils;
using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using Nox.Audio;
using Nox.Avatars;
using Nox.Controllers;
using Nox.UI;
using Nox.CCK.XR;
using Nox.Nameplate;
using Nox.Sessions;
using Nox.Settings;
using Nox.Users;
using UnityEngine;
using Nox.XR.Runtime.Loaders;
using Nox.XR.Runtime.Widgets;
using UnityEngine.XR;
using Logger = Nox.CCK.Utils.Logger;

namespace Nox.XR.Runtime {
	public class Client : IClientModInitializer {
		public static Client Instance;
		static internal IClientModCoreAPI CoreAPI;

		/// <summary>
		/// API of the UI mod: null when the mod is not loaded.
		/// <para>
		/// Public because the v2 XR player (in its own assembly) builds its menu through it
		/// (see <c>PersonalMenu</c>).
		/// </para>
		/// </summary>
		public static IUiAPI UiAPI
			=> CoreAPI?.ModAPI?.GetMod("ui")
				?.GetInstance<IUiAPI>();

		/// <summary>
		/// API of the avatar mod: null when the mod is not loaded.
		/// <para>
		/// Public because the v2 XR rig (in its own assembly) loads the avatar of the local user through it.
		/// </para>
		/// </summary>
		public static IAvatarAPI AvatarAPI
			=> CoreAPI?.ModAPI?.GetMod("avatar")
				?.GetInstance<IAvatarAPI>();

		/// <summary>
		/// API of the users mod: null when the mod is not loaded.
		/// <para>
		/// Public because the v2 XR rig (in its own assembly) reads the avatar of the current user through it.
		/// </para>
		/// </summary>
		public static IUserAPI UserAPI
			=> CoreAPI?.ModAPI?.GetMod("users")
				?.GetInstance<IUserAPI>();

		static internal ISessionAPI SessionAPI
			=> CoreAPI.ModAPI.GetMod("sessions")
				?.GetInstance<ISessionAPI>();

		static internal IControllerAPI ControllerAPI
			=> CoreAPI.ModAPI.GetMod("controllers")
				?.GetInstance<IControllerAPI>();

		/// <summary>Microphone registry of the audio mod (self-mute state).</summary>
		static internal IMicrophoneAPI MicrophoneAPI
			=> CoreAPI.ModAPI.GetMod("audio")
				?.GetInstance<IMicrophoneAPI>();

		/// <summary>Audio API of the audio mod (channels, deafen state).</summary>
		static internal IAudioAPI AudioAPI
			=> CoreAPI.ModAPI.GetMod("audio")
				?.GetInstance<IAudioAPI>();

		/// <summary>
		/// API of the optional <c>nox.nameplate</c> mod: null when the mod is not loaded.
		/// </summary>
		static internal INameplateAPI NameplateAPI
			=> CoreAPI?.ModAPI?.GetMod("nameplate")
				?.GetInstance<INameplateAPI>();

		private EventSubscription[] _events = Array.Empty<EventSubscription>();
		private static uint[]       _documents = Array.Empty<uint>();

		public bool IsRunning
			=> XRLoaderManager.IsRunning;

		public async UniTask WaitReady(CancellationToken ct = default) {
			if (IsRunning)
				return;
			await UniTask.WaitUntil(() => IsRunning, cancellationToken: ct);
		}

		public bool IsReady()
			=> IsRunning && XRInputs.HasHeadset;

		/// <summary>
		/// Instantiates a prefab shipped with this mod (proxy rigs, widgets...).
		/// <para>
		/// The asset API only exists once the client is initialised, so a call made before
		/// <see cref="OnInitializeClientAsync"/> (or after <see cref="OnDisposeClientAsync"/>) returns
		/// <c>null</c> and logs why instead of throwing.
		/// </para>
		/// </summary>
		/// <param name="prefabName">Asset name, for example <see cref="XRProxySpawner.V2Prefab"/>.</param>
		/// <param name="parent">Optional parent of the instance.</param>
		/// <returns>The instance, or <c>null</c> when the asset cannot be instantiated.</returns>
		public GameObject InstantiateAsset(string prefabName, Transform parent = null) {
			var assetAPI = CoreAPI?.AssetAPI;
			if (assetAPI == null) {
				Logger.LogWarning($"Asset '{prefabName}' requested before the XR client was initialised.", tag: nameof(Client));
				return null;
			}

			var prefab = assetAPI.GetAsset<GameObject>(prefabName);
			if (!prefab) {
				Logger.LogError($"Prefab '{prefabName}' not found in the xr assets.", tag: nameof(Client));
				return null;
			}

			return prefab.Instantiate(parent);
		}

		public async UniTask OnInitializeClientAsync(IClientModCoreAPI api) {
			CoreAPI  = api;
			Instance = this;

			_events = new[] {
				CoreAPI.EventAPI.Subscribe("controller_changed", OnCurrentControllerChanged)
			};

			RegisterWidgets();

			if (!Settings.EnableXRSetting.Value) {
				Logger.LogWarning("VR disabled by setting or --no-vr flag.");
				return;
			}

			await Enter();
		}

		public async UniTask OnDisposeClientAsync() {
			var documents = UiAPI?.Documents;

			if (documents != null)
				foreach (var document in _documents)
					documents.Unregister(document);

			_documents = Array.Empty<uint>();

			foreach (var e in _events)
				CoreAPI?.EventAPI.Unsubscribe(e);
			_events = Array.Empty<EventSubscription>();

			await Quit();
			Instance = null;
			CoreAPI  = null;
		}

		#region Loader Actions

		public async UniTask Enter() {
			await UniTask.NextFrame();

			if (!await XRLoaderManager.Start(CoreAPI?.ModAPI)) {
				CoreAPI.LoggerAPI.LogError("XR loader failed to initialize.");
				return;
			}

			Application.focusChanged -= OnApplicationFocusChanged;
			Application.focusChanged += OnApplicationFocusChanged;

			XRInputs.DeviceConnected.AddListener(OnDeviceConnected);
			XRInputs.DeviceDisconnected.AddListener(OnDeviceDisconnected);
			XRInputs.DeviceConfigChanged.AddListener(OnDeviceConfigChanged);

			ScheduleHeadsetWatch();

			SettingsNotifier.NotifyUpdated(null);
		}

		public async UniTask Quit() {
			Application.focusChanged -= OnApplicationFocusChanged;

			if (!XRLoaderManager.IsRunning) {
				CoreAPI.LoggerAPI.LogWarning("No XR initialized.");
				return;
			}

			XRInputs.DeviceConnected.RemoveListener(OnDeviceConnected);
			XRInputs.DeviceDisconnected.RemoveListener(OnDeviceDisconnected);
			XRInputs.DeviceConfigChanged.RemoveListener(OnDeviceConfigChanged);

			_deviceWatchVersion++;

			await XRProxySpawner.RemoveProxy();
			await XRLoaderManager.Stop();

			SettingsNotifier.NotifyUpdated(null);
		}

		#endregion

		#region Device Events

		/// <summary>Settle delay after a device event, in seconds.</summary>
		private const float DeviceSettleDelay = 0.75f;

		private bool _deviceWatchRunning;
		private int  _deviceWatchVersion;

		private void OnDeviceConnected(InputDevice device)
			=> OnDeviceChanged(device, "connected");

		private void OnDeviceDisconnected(InputDevice device)
			=> OnDeviceChanged(device, "disconnected");

		private void OnDeviceConfigChanged(InputDevice device)
			=> OnDeviceChanged(device, "config changed");

		/// <summary>Logs the change and reschedules the headset watch.</summary>
		private void OnDeviceChanged(InputDevice device, string change) {
			CoreAPI?.LoggerAPI?.LogDebug($"Device {change}: {device.name} {device.characteristics}");
			ScheduleHeadsetWatch();
		}

		private void ScheduleHeadsetWatch() {
			_deviceWatchVersion++;
			if (_deviceWatchRunning)
				return;

			_deviceWatchRunning = true;
			WatchHeadsetAsync(_deviceWatchVersion).Forget();
		}

		/// <summary>
		/// Waits for the burst to settle, then creates or removes the XR proxy to match the headset presence.
		/// </summary>
		private async UniTaskVoid WatchHeadsetAsync(int version) {
			while (version == _deviceWatchVersion)
				await UniTask.Delay(TimeSpan.FromSeconds(DeviceSettleDelay));

			_deviceWatchRunning = false;

			if (CoreAPI == null || !XRLoaderManager.IsRunning)
				return;

			// The usable tracker count may have changed with the burst.
			RegisterWidgets();

			try {
				var hasHeadset = XRInputs.HasHeadset;
				var isCurrent  = XRProxySpawner.IsProxyCurrent();

				if (hasHeadset == isCurrent)
					return;

				if (hasHeadset) {
					if (!await XRProxySpawner.MakeProxy())
						CoreAPI.LoggerAPI.LogWarning("Failed to create the XR proxy.");
				} else if (!await XRProxySpawner.RemoveProxy()) {
					CoreAPI.LoggerAPI.LogWarning("Failed to remove the XR proxy.");
				}
			} catch (Exception e) {
				CoreAPI.LoggerAPI.LogError($"Headset watch failed: {e.Message}");
			}
		}

		#endregion

		#region Widget

		/// <summary>
		/// Registers the widgets of the mod: a registration change makes the menus resolve them again, so the
		/// ones that depend on the current controller appear or disappear.
		/// </summary>
		private static void RegisterWidgets() {
			var documents = UiAPI?.Documents;

			if (documents == null)
				return;

			foreach (var document in _documents)
				documents.Unregister(document);

			_documents = new[] {
				documents.Register(StandUpWidget.Generator()),
				documents.Register(CalibrationWidget.Generator())
			};
		}

		/// <summary>Registers the widgets again when the current controller changes.</summary>
		private static void OnCurrentControllerChanged(EventData context) {
			RegisterWidgets();

			if (XRProxySpawner.IsProxyCurrent())
				XRProxySpawner.ReleaseCursor();
		}

		/// <summary>
		/// Releases the cursor again when the window regains the focus while an XR proxy runs: the desktop
		/// controller, or the editor, can lock it at that moment.
		/// </summary>
		private static void OnApplicationFocusChanged(bool focused) {
			if (focused && XRProxySpawner.IsProxyCurrent())
				XRProxySpawner.ReleaseCursor();
		}

		/// <summary>Registers the widgets again when what makes them available changes.</summary>
		internal static void RefreshWidgets()
			=> RegisterWidgets();

		#endregion
	}
}
