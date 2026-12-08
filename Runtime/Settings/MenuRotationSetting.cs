using Nox.CCK.Settings;
using UnityEngine;

namespace Nox.XR.Runtime.Settings {
	/// <summary>
	/// How much the player menu leans back toward the hands, away from vertical. The value is stored and read
	/// through <see cref="MenuSettings"/>.
	/// </summary>
	public sealed class MenuRotationSetting : RangeHandler {
		public override string[] Path
			=> new[] { "xr", "menu", "rotation" };

		public override int Order
			=> 60008;

		public override bool IsActive
			=> true;

		public MenuRotationSetting() {
			SetRange(MenuSettings.MinRotation, MenuSettings.MaxRotation);
			SetStep(5f);
			SetValue(MenuSettings.Rotation);
			SetLabelKey("settings.entry.xr.menu.rotation.label");
			SetValueKey("settings.range.value.degrees");
		}

		protected override GameObject GetPrefab()
			=> Main.CoreAPI.AssetAPI.GetAsset<GameObject>("settings:prefabs/range.prefab");

		protected override void OnValueChanged(float value)
			=> MenuSettings.Rotation = value;
	}
}
