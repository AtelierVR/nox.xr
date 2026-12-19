using System;
using Nox.Camera;
using Nox.CCK.Camera;
using Nox.CCK.Language;
using Nox.CCK.Sources;
using UnityEngine;
using UnityEngine.Events;

namespace Nox.XR.Menu {
	public partial class PersonalMenu : ICameraMenu, ICameraDetails, ICameraLens {
		[SerializeField, Tooltip("Camera the camera page renders through.")]
		private UnityEngine.Camera _cameraView;

		[SerializeField, Tooltip("Anchors the camera view can be placed on, by key.")]
		private CameraAnchor[] _cameras = {
			new CameraAnchor { key = "behind", minNearClipPlane = 0.01f },
			new CameraAnchor { key = "front", minNearClipPlane = 0.01f }
		};

		[SerializeField, Tooltip("Key of the anchor the camera view starts on.")]
		private string _cameraKey = "behind";

		[SerializeField, Tooltip("Width of the texture the camera view renders into.")]
		private int _cameraWidth = 1280;

		[SerializeField, Tooltip("Height of the texture the camera view renders into.")]
		private int _cameraHeight = 720;

		private readonly CameraTexture _cameraTexture = new();

		private readonly UnityEvent<bool> _enabledChanged = new();

		private readonly UnityEvent<ICameraDetails> _detailsChanged = new();

		private bool _cameraEnabled;

		/// <summary>Whether the preview camera was already taken out of the XR eyes.</summary>
		private bool _eyeMaskApplied;

		private float? _nearClipPlane;

		string ICamera.Id
			=> CameraIds.Menu;

		Language ICameraDetails.Name
			=> Language.Literal("Menu");

		ResourceTextureSource ICameraDetails.Icon
			=> "ui:icons/camera_menu.png";

		UnityEngine.Camera ICamera.Camera
			=> _cameraView;

		RenderTexture ICamera.Texture
			=> _cameraTexture.Texture;

		bool ICamera.Enabled {
			get => _cameraEnabled;
			set {
				if (_cameraEnabled == value)
					return;

				_cameraEnabled = value;
				_enabledChanged.Invoke(value);
			}
		}

		UnityEvent<RenderTexture> ICamera.TextureChanged
			=> _cameraTexture.Changed;

		UnityEvent<RenderTexture> ICamera.TextureRendered
			=> _cameraTexture.Rendered;

		UnityEvent<bool> ICamera.EnabledChanged
			=> _enabledChanged;

		UnityEvent<ICameraDetails> ICameraDetails.OnDetailsChanged
			=> _detailsChanged;

		string[] ICameraProfile.Profiles {
			get {
				var keys = new string[_cameras?.Length ?? 0];

				for (var index = 0; index < keys.Length; index++)
					keys[index] = _cameras[index].key;

				return keys;
			}
		}

		string ICameraProfile.CurrentProfile {
			get => _cameraKey;
			set => _cameraKey = value;
		}

		Transform ICameraMenu.Frame
			=> transform;

		float ICameraLens.FieldOfView {
			get => CameraLens.FieldOfView(_cameraView);
			set => CameraLens.SetFieldOfView(_cameraView, value);
		}

		bool ICameraLens.Physical {
			get => CameraLens.Physical(_cameraView);
			set => CameraLens.SetPhysical(_cameraView, value);
		}

		float ICameraLens.Iso {
			get => CameraLens.Iso(_cameraView);
			set => CameraLens.SetIso(_cameraView, value);
		}

		float ICameraLens.Aperture {
			get => CameraLens.Aperture(_cameraView);
			set => CameraLens.SetAperture(_cameraView, value);
		}

		float ICameraLens.Shutter {
			get => CameraLens.Shutter(_cameraView);
			set => CameraLens.SetShutter(_cameraView, value);
		}

		float ICameraLens.Focus {
			get => CameraLens.Focus(_cameraView);
			set => CameraLens.SetFocus(_cameraView, value);
		}

		float ICameraLens.Focal {
			get => CameraLens.Focal(_cameraView);
			set => CameraLens.SetFocal(_cameraView, value);
		}

		float ICameraLens.Near {
			get => CameraLens.Near(_cameraView);
			set {
				_nearClipPlane = value;
				CameraLens.SetNear(_cameraView, value);
			}
		}

		float ICameraLens.Far {
			get => CameraLens.Far(_cameraView);
			set => CameraLens.SetFar(_cameraView, value);
		}

		float ICameraLens.SensorWidth {
			get => CameraLens.SensorWidth(_cameraView);
			set => CameraLens.SetSensorWidth(_cameraView, value);
		}

		float ICameraLens.SensorHeight {
			get => CameraLens.SensorHeight(_cameraView);
			set => CameraLens.SetSensorHeight(_cameraView, value);
		}

		private CameraAnchor ActiveAnchor {
			get {
				if (_cameras == null || _cameras.Length == 0)
					return default;

				foreach (var anchor in _cameras)
					if (string.Equals(anchor.key, _cameraKey, StringComparison.OrdinalIgnoreCase))
						return anchor;

				return _cameras[0];
			}
		}

		private void UpdateCamera() {
			var path = Menu != null && Menu.Active && Menu.Tabs != null && Menu.Tabs.Length > 0
				? Menu.Tabs[0]?.Context?.Path
				: null;

			((ICamera)this).Enabled = string.Equals(path, CameraPages.Camera, StringComparison.OrdinalIgnoreCase);
		}

		/// <summary>
		/// Draws the preview from the frame itself: the rig places the head anchor after <c>LateUpdate</c>, so
		/// rendering there showed the pose of the previous frame. <see cref="Application.onBeforeRender"/> runs once
		/// the transforms of the frame are final, right before the cameras draw it.
		/// </summary>
		private void RenderCamera() {
			if (!_cameraEnabled || _cameraView == null)
				return;

			ApplyEyeMask();

			var anchor = ActiveAnchor;
			var frame  = anchor.frame != null
				? anchor.frame
				: transform;

			_cameraView.transform.SetPositionAndRotation(frame.position, frame.rotation);
			_cameraView.nearClipPlane = _nearClipPlane ?? anchor.minNearClipPlane;

			_cameraTexture.Ensure(_cameraWidth, _cameraHeight);
			_cameraTexture.Render(_cameraView);
		}

		/// <summary>
		/// Takes the preview camera out of the XR eyes, once, and only when it is still a stereo camera: it renders
		/// into its own texture, so it must never render into an eye texture (which submits an extra XR frame and
		/// makes the view shake while the menu is open).
		/// </summary>
		private void ApplyEyeMask() {
			if (_eyeMaskApplied || !_cameraView.stereoEnabled)
				return;

			_eyeMaskApplied = true;
			_cameraView.stereoTargetEye = StereoTargetEyeMask.None;
		}

		private void ReleaseCamera()
			=> _cameraTexture.Release();
	}
}
