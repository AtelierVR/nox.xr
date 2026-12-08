using Nox.CCK.Settings;
using UnityEngine;

namespace Nox.XR.Runtime.Settings {
	/// <summary>
	/// How far in front of the player the on-screen keyboard opens. The value is stored and read through
	/// <see cref="KeyboardSettings"/>.
	/// </summary>
	public sealed class KeyboardDistanceSetting : RangeHandler {
		public override string[] Path
			=> new[] { "xr", "keyboard", "distance" };

		public override int Order
			=> 60013;

		public override bool IsActive
			=> true;

		public KeyboardDistanceSetting() {
			SetRange(KeyboardSettings.MinDistance, KeyboardSettings.MaxDistance);
			SetStep(0.05f);
			SetValue(KeyboardSettings.Distance);
			SetLabelKey("settings.entry.xr.keyboard.distance.label");
			SetValueKey("settings.range.value.meters");
		}

		protected override GameObject GetPrefab()
			=> Main.CoreAPI.AssetAPI.GetAsset<GameObject>("settings:prefabs/range.prefab");

		protected override void OnValueChanged(float value)
			=> KeyboardSettings.Distance = value;
	}
}
