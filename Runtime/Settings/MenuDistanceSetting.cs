using Nox.CCK.Settings;
using UnityEngine;

namespace Nox.XR.Runtime.Settings {
	/// <summary>
	/// How far in front of the view the player menu opens. The value is stored and read through
	/// <see cref="MenuSettings"/>.
	/// </summary>
	public sealed class MenuDistanceSetting : RangeHandler {
		public override string[] Path
			=> new[] { "xr", "menu", "distance" };

		public override int Order
			=> 60007;

		public override bool IsActive
			=> true;

		public MenuDistanceSetting() {
			SetRange(MenuSettings.MinDistance, MenuSettings.MaxDistanceValue);
			SetStep(0.05f);
			SetValue(MenuSettings.Distance);
			SetLabelKey("settings.entry.xr.menu.distance.label");
			SetValueKey("settings.range.value.meters");
		}

		protected override GameObject GetPrefab()
			=> Main.CoreAPI.AssetAPI.GetAsset<GameObject>("settings:prefabs/range.prefab");

		protected override void OnValueChanged(float value)
			=> MenuSettings.Distance = value;
	}
}
