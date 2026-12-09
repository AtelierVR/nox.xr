using System.Collections.Generic;
using Nox.CCK.Settings;
using Nox.UI;
using Nox.UI.modals;
using UnityEngine;

namespace Nox.XR.Runtime.Settings {
	/// <summary>
	/// Whether and when the keyboard is attached to the socket of the menu: automatically when it would open
	/// behind the field, always, or never. The value is stored and read through <see cref="KeyboardSettings"/>.
	/// </summary>
	public sealed class KeyboardAnchorSetting : DropdownHandler {
		public override string[] Path
			=> new[] { "xr", "keyboard", "anchor" };

		public override int Order
			=> 60013;

		public override bool IsActive
			=> true;

		public KeyboardAnchorSetting() {
			SetLabel($"settings.entry.{string.Join(".", Path)}.label");
			SetOptions(GetOptions());
			SetValue(KeyboardSettings.Key(KeyboardSettings.Anchor), notify: false);
		}

		private static Dictionary<string, string[]> GetOptions()
			=> new() {
				[KeyboardSettings.Key(XRKeyboardAnchorMode.Auto)] =
					new[] { "settings.entry.xr.keyboard.anchor.option.auto" },
				[KeyboardSettings.Key(XRKeyboardAnchorMode.Teleport)] =
					new[] { "settings.entry.xr.keyboard.anchor.option.teleport" },
				[KeyboardSettings.Key(XRKeyboardAnchorMode.Forward)] =
					new[] { "settings.entry.xr.keyboard.anchor.option.forward" }
			};

		protected override GameObject GetPrefab()
			=> Main.CoreAPI.AssetAPI.GetAsset<GameObject>("settings:prefabs/dropdown.prefab");

		protected override IModalBuilder GetModalBuilder(IMenu menu)
			=> Main.CoreAPI?.ModAPI?.GetMod("ui")?.GetInstance<IUiAPI>()?.MakeModal(menu);

		protected override void OnValueChanged(string value)
			=> KeyboardSettings.Anchor = KeyboardSettings.Parse(value);
	}
}
