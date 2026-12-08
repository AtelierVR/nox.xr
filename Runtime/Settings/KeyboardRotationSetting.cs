using Nox.CCK.Settings;
using UnityEngine;

namespace Nox.XR.Runtime.Settings {
	/// <summary>
	/// How much the on-screen keyboard leans back toward the hands, away from vertical. The value is stored and
	/// read through <see cref="KeyboardSettings"/>.
	/// </summary>
	public sealed class KeyboardRotationSetting : RangeHandler {
		public override string[] Path
			=> new[] { "xr", "keyboard", "rotation" };

		public override int Order
			=> 60014;

		public override bool IsActive
			=> true;

		public KeyboardRotationSetting() {
			SetRange(KeyboardSettings.MinRotation, KeyboardSettings.MaxRotation);
			SetStep(5f);
			SetValue(KeyboardSettings.Rotation);
			SetLabelKey("settings.entry.xr.keyboard.rotation.label");
			SetValueKey("settings.range.value.degrees");
		}

		protected override GameObject GetPrefab()
			=> Main.CoreAPI.AssetAPI.GetAsset<GameObject>("settings:prefabs/range.prefab");

		protected override void OnValueChanged(float value)
			=> KeyboardSettings.Rotation = value;
	}
}
