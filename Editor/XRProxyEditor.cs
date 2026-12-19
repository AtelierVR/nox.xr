#if UNITY_EDITOR
using Cysharp.Threading.Tasks;
using UnityEditor;
using UnityEngine;
using Nox.XR.Runtime;
using Nox.XR.Runtime.Settings;
using Nox.XR.Runtime.Tracking;
using Logger = Nox.CCK.Utils.Logger;

namespace Nox.XR.Editor {
	public static class XRProxyEditor {

		// La position d'un sous-menu dans "Nox/" est dérivée des priorités de ses enfants.
		// Pour rester collé aux autres sous-menus Nox (priorité par défaut 1000), TOUTES
		// les priorités de "Nox/XR" doivent tenir dans [990, 1010] - y compris celles de
		// XROpenXRDebugTools, fourni par nox.xr.openxr. Les infos/diagnostics occupent
		// 991-996, l'écart de 11 (> 10) avec les actions (1007-1009) crée le séparateur.
		private const int XRSettingsPriority = 991;  // Open XR Settings
		private const int XRActionPriority   = 1007; // Enable XR, Enter XR, Leave XR

		[MenuItem("Nox/XR/Open XR Settings", false, XRSettingsPriority)]
		public static void OpenXRSettings()
			=> SettingsService.OpenProjectSettings("Project/XR Plug-in Management");

		private const string XRMenuPath      = "Nox/XR/Enable XR";
		private const string EnterXRMenuPath = "Nox/XR/Enter XR";
		private const string LeaveXRMenuPath = "Nox/XR/Leave XR";

		/// <summary>
		/// Toggle persisté : détermine si la XR est armée au démarrage.
		/// </summary>
		[MenuItem(XRMenuPath, false, XRActionPriority)]
		public static void ToggleVR()
			=> EnableXRSetting.Value = !EnableXRSetting.Value;


		[MenuItem(XRMenuPath, true)]
		private static bool ToggleVRValidate() {
			Menu.SetChecked(XRMenuPath, EnableXRSetting.Value);
			return true;
		}

		/// <summary>
		/// Entrer en XR. En Play mode, démarre réellement le loader ; hors Play mode, arme
		/// simplement le démarrage automatique (le loader ne peut pas être piloté hors jeu).
		/// </summary>
		[MenuItem(EnterXRMenuPath, false, XRActionPriority + 1)]
		public static void EnterXR()
			=> SetXRRunning(true);

		/// <summary>
		/// Quitter la XR. En Play mode, arrête le loader ET retire le proxy XR pour retomber
		/// sur un autre contrôleur ; hors Play mode, désarme le démarrage automatique.
		/// </summary>
		[MenuItem(LeaveXRMenuPath, false, XRActionPriority + 2)]
		public static void LeaveXR()
			=> SetXRRunning(false);

		[MenuItem(EnterXRMenuPath, true)]
		private static bool EnterXRValidate() {
			// En jeu : seulement si on n'y est pas. Hors jeu : seulement si ce n'est pas déjà armé.
			return Application.isPlaying
				? !IsXRRunning()
				: !EnableXRSetting.Value;
		}

		[MenuItem(LeaveXRMenuPath, true)]
		private static bool LeaveXRValidate() {
			// En jeu : seulement si on y est. Hors jeu : seulement si c'est armé.
			return Application.isPlaying
				? IsXRRunning()
				: EnableXRSetting.Value;
		}

		private static bool IsXRRunning() {
			var client = Client.Instance;
			return Application.isPlaying && client != null && client.IsRunning;
		}

		private const string StartCalibrationMenuPath = "Nox/XR/Start Full-Body Calibration";
		private const string ResetCalibrationMenuPath = "Nox/XR/Reset Full-Body Calibration";

		[MenuItem(StartCalibrationMenuPath, false, XRActionPriority - 2)]
		public static void StartFullBodyCalibration() {
			var calibration = CalibrationManager.Instance;
			if (calibration == null)
				return;

			if (calibration.IsCalibrating)
				calibration.ConfirmCalibration();
			else
				calibration.StartCalibration();
		}

		[MenuItem(StartCalibrationMenuPath, true)]
		private static bool StartFullBodyCalibrationValidate()
			=> CalibrationManager.Instance != null;

		[MenuItem(ResetCalibrationMenuPath, false, XRActionPriority - 1)]
		public static void ResetFullBodyCalibration()
			=> CalibrationManager.Instance?.ClearCalibration();

		[MenuItem(ResetCalibrationMenuPath, true)]
		private static bool ResetFullBodyCalibrationValidate()
			=> CalibrationManager.Instance != null;

		private static void SetXRRunning(bool running) {
			if (!Application.isPlaying) {
				// Hors Play mode le loader ne peut pas être piloté : on arme/désarme le
				// démarrage automatique pour le prochain lancement.
				EnableXRSetting.Value = running;
				Logger.Log(running
					? "XR will start on the next Play (startup flag armed)."
					: "XR will not start on the next Play (startup flag cleared).");
				return;
			}

			var client = Client.Instance;
			if (client == null) {
				Logger.LogWarning("XR client is not available (is the nox.xr mod loaded?).");
				return;
			}

			if (running)
				client.Enter().Forget();
			else
				client.Quit().Forget();
		}

	}
}
#endif
