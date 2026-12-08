using Nox.CCK.Events;
using Nox.CCK.Utils;
using UnityEngine;

namespace Nox.XR.Runtime.Settings {
	/// <summary>
	/// Placement of the on-screen keyboard, persisted in the config: how far in front of the player it opens
	/// and how much it is tilted back. It is always dropped by <see cref="Drop"/> under the eye level, which is
	/// what puts it at finger height. The values, the persistence and the events live here;
	/// <see cref="KeyboardDistanceSetting"/> and <see cref="KeyboardRotationSetting"/> are UI adapters only.
	/// </summary>
	public static class KeyboardSettings {
		private const string DistanceKey = "settings.xr.keyboard.distance";
		private const string RotationKey = "settings.xr.keyboard.rotation";

		/// <summary>Distance in front of the player where the keyboard opens, in metres.</summary>
		public const float DefaultDistance = 0.22f;

		public const float MinDistance = 0.2f;

		public const float MaxDistance = 1.5f;

		/// <summary>Tilt of the keyboard away from the look-at, in degrees.</summary>
		public const float DefaultRotation = 0f;

		public const float MinRotation = 0f;

		public const float MaxRotation = 80f;

		/// <summary>Height under the eye level the keyboard is dropped to, in metres.</summary>
		public const float Drop = 0.37f;

		public static readonly NoxEvent<float> DistanceChanged = new();
		public static readonly NoxEvent<float> RotationChanged = new();

		/// <summary>Distance in front of the player, in metres, scaled by the player when placed.</summary>
		public static float Distance {
			get => NormalizeDistance(Config.Load().Get(DistanceKey, DefaultDistance));
			set {
				var config   = Config.Load();
				var oldValue = NormalizeDistance(config.Get(DistanceKey, DefaultDistance));
				var newValue = NormalizeDistance(value);
				if (Mathf.Approximately(oldValue, newValue))
					return;
				config.Set(DistanceKey, newValue);
				config.Save();
				DistanceChanged.Invoke(newValue);
			}
		}

		/// <summary>Tilt away from vertical, in degrees.</summary>
		public static float Rotation {
			get => NormalizeRotation(Config.Load().Get(RotationKey, DefaultRotation));
			set {
				var config   = Config.Load();
				var oldValue = NormalizeRotation(config.Get(RotationKey, DefaultRotation));
				var newValue = NormalizeRotation(value);
				if (Mathf.Approximately(oldValue, newValue))
					return;
				config.Set(RotationKey, newValue);
				config.Save();
				RotationChanged.Invoke(newValue);
			}
		}

		public static float NormalizeDistance(float value)
			=> Mathf.Clamp(value, MinDistance, MaxDistance);

		public static float NormalizeRotation(float value)
			=> Mathf.Clamp(value, MinRotation, MaxRotation);
	}
}
