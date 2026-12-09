using System;
using Nox.CCK.Events;
using Nox.CCK.Utils;

namespace Nox.XR.Runtime.Settings {
	/// <summary>How the keyboard decides to attach itself to the socket the menu offers for it.</summary>
	public enum XRKeyboardAnchorMode {
		/// <summary>Attaches only when the keyboard would open behind the field it types into.</summary>
		Auto,

		/// <summary>Always attaches to the socket, whatever the distance.</summary>
		Teleport,

		/// <summary>Never attaches: the keyboard stays where it is placed in front of the view.</summary>
		Forward
	}

	/// <summary>
	/// Keyboard options persisted in the config: whether and when the panel is attached to the socket of the
	/// menu. <see cref="KeyboardAnchorSetting"/> is a UI adapter only; the value, the persistence and the
	/// event live here.
	/// </summary>
	public static class KeyboardSettings {
		private const string ANCHOR_KEY = "settings.xr.keyboard.anchor";

		public static readonly NoxEvent<XRKeyboardAnchorMode> AnchorChanged = new();

		/// <summary>Whether and when the keyboard is attached to the socket of the menu when it opens.</summary>
		public static XRKeyboardAnchorMode Anchor {
			get => Parse(Config.Load().Get(ANCHOR_KEY, Key(XRKeyboardAnchorMode.Auto)));
			set {
				var config = Config.Load();
				var oldValue = Parse(config.Get(ANCHOR_KEY, Key(XRKeyboardAnchorMode.Auto)));
				if (oldValue == value)
					return;
				config.Set(ANCHOR_KEY, Key(value));
				config.Save();
				AnchorChanged.Invoke(value);
			}
		}

		/// <summary>String stored in the config (<c>"auto"</c> / <c>"teleport"</c> / <c>"forward"</c>).</summary>
		public static string Key(XRKeyboardAnchorMode mode)
			=> mode switch {
				XRKeyboardAnchorMode.Teleport => "teleport",
				XRKeyboardAnchorMode.Forward => "forward",
				_ => "auto"
			};

		/// <summary>Inverse of <see cref="Key"/>; any unknown value falls back to <see cref="XRKeyboardAnchorMode.Auto"/>.</summary>
		public static XRKeyboardAnchorMode Parse(string value) {
			if (string.Equals(value, "teleport", StringComparison.OrdinalIgnoreCase))
				return XRKeyboardAnchorMode.Teleport;
			if (string.Equals(value, "forward", StringComparison.OrdinalIgnoreCase))
				return XRKeyboardAnchorMode.Forward;
			return XRKeyboardAnchorMode.Auto;
		}
	}
}
