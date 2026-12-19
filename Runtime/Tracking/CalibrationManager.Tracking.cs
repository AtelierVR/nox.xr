using System.Collections.Generic;
using System.Linq;
using Autohand;
using Nox.Avatars.Parameters;
using Nox.Avatars.Rigging;
using Nox.Avatars.Scale;
using Nox.Avatars.StateMachines;
using Nox.CCK.Avatars.Playable;
using Nox.CCK.Avatars.Rigging;
using Nox.CCK.Entities;
using Nox.CCK.Utils;
using Nox.CCK.XR;
using Nox.Settings;
using Nox.XR.Calibration;
using CalibrationService = Nox.XR.Calibration.Calibration;
using Nox.XR.Runtime.Connectors;
using Nox.XR.Runtime.Settings;
using Nox.XR.Trackers;
using UnityEngine;
using UnityEngine.XR;
using Logger = Nox.CCK.Utils.Logger;

namespace Nox.XR.Runtime.Tracking {

	public partial class CalibrationManager : MonoBehaviour {
		/// <summary>
		/// Bones a tracker may be assigned to: the parts the avatar's rig exposes, converted to humanoid bones. The toes
		/// follow the foot and are never a tracker slot: the foot tracker binds to the foot bone.
		/// </summary>
		public static List<HumanBodyBones> GetAssignableBones(IRigging rig) {
			var bones = new List<HumanBodyBones>();
			if (rig == null)
				return bones;

			var parts = rig.GetParts();

			for (var i = 0; i < parts.Length; i++) {
				var bone = parts[i].GetId().ToHumanBodyBones();
				if (bone == HumanBodyBones.LastBone || bones.Contains(bone) || IsToe(bone))
					continue;
				bones.Add(bone);
			}

			return bones;
		}

		/// <summary>Stored calibration (read-only view for the diagnostics).</summary>
		public CalibrationData Data
			=> _data;

		/// <summary>Trackers matched during the current calibration run, per bone (diagnostics).</summary>
		public IReadOnlyDictionary<HumanBodyBones, TrackerPose> Matches
			=> _matches;

		/// <summary>Live capture radius, avatar scale included (diagnostics).</summary>
		public float CurrentRange
			=> EffectiveRange;

		private const float FootPointRatio      = 0.15f;
		private const float KneePointRatio      = 0.12f;
		private const float ElbowPointRatio     = 0.12f;
		private const float HipsPointRatio      = 1.2f;
		private const float ChestPointRatio     = 0.9f;
		private const float ArmPointRatio       = 0.65f;
		private const float ShinLengthFallback  = 0.42f;
		private const float ThighLengthFallback = 0.42f;
		private const float ArmLengthFallback   = 0.28f;
		private const float HipsLengthFallback  = 0.10f;

		/// <summary>
		/// Predicted binding point of a bone: where a body tracker is expected to sit on the avatar, the way VRChat
		/// anchors a foot tracker above the foot bone and a pelvis tracker in front of the hips. The calibration matches
		/// trackers against this point and draws its markers on it; the captured offset still targets the bone itself.
		/// </summary>
		public static Vector3 CalibrationPoint(IRigging rig, HumanBodyBones bone) {
			var transform = rig?.GetBone(bone);
			if (!transform)
				return Vector3.zero;

			var position = transform.position;
			var anchor   = Instance
				? Instance.GetAnchor()
				: null;
			var forward  = anchor
				? anchor.transform.forward
				: Vector3.forward;
			forward.y = 0f;
			forward = forward.sqrMagnitude > 0.0001f
				? forward.normalized
				: Vector3.forward;

			var scale = Instance
				? Instance.AvatarScale
				: 1f;
			var hips  = Segment(
				rig,
				HumanBodyBones.Hips,
				HumanBodyBones.Spine,
				HipsLengthFallback * scale
			);

			return bone switch {
				HumanBodyBones.Hips
					=> position + forward * (hips * HipsPointRatio),
				HumanBodyBones.Spine or HumanBodyBones.Chest or HumanBodyBones.UpperChest
					=> position + forward * (hips * ChestPointRatio),
				HumanBodyBones.LeftFoot
					=> position + Vector3.up * (
						Segment(
							rig,
							HumanBodyBones.LeftLowerLeg,
							HumanBodyBones.LeftFoot,
							ShinLengthFallback * scale
						) * FootPointRatio
					),
				HumanBodyBones.RightFoot
					=> position + Vector3.up * (
						Segment(
							rig,
							HumanBodyBones.RightLowerLeg,
							HumanBodyBones.RightFoot,
							ShinLengthFallback * scale
						) * FootPointRatio
					),
				HumanBodyBones.LeftLowerLeg
					=> position + forward * (
						Segment(
							rig,
							HumanBodyBones.LeftUpperLeg,
							HumanBodyBones.LeftLowerLeg,
							ThighLengthFallback * scale
						) * KneePointRatio
					),
				HumanBodyBones.RightLowerLeg
					=> position + forward * (
						Segment(
							rig,
							HumanBodyBones.RightUpperLeg,
							HumanBodyBones.RightLowerLeg,
							ThighLengthFallback * scale
						) * KneePointRatio
					),
				HumanBodyBones.LeftLowerArm
					=> position - forward * (
						Segment(
							rig,
							HumanBodyBones.LeftUpperArm,
							HumanBodyBones.LeftLowerArm,
							ArmLengthFallback * scale
						) * ElbowPointRatio
					),
				HumanBodyBones.RightLowerArm
					=> position - forward * (
						Segment(
							rig,
							HumanBodyBones.RightUpperArm,
							HumanBodyBones.RightLowerArm,
							ArmLengthFallback * scale
						) * ElbowPointRatio
					),
				HumanBodyBones.LeftUpperArm
					=> Vector3.Lerp(
						position,
						BonePosition(
							rig,
							HumanBodyBones.LeftLowerArm,
							position
						),
						ArmPointRatio
					),
				HumanBodyBones.RightUpperArm
					=> Vector3.Lerp(
						position,
						BonePosition(
							rig,
							HumanBodyBones.RightLowerArm,
							position
						),
						ArmPointRatio
					),
				_ => position
			};
		}

		private static bool IsToe(HumanBodyBones bone)
			=> bone == HumanBodyBones.LeftToes
				|| bone == HumanBodyBones.RightToes;

		private static float Segment(IRigging rig, HumanBodyBones from, HumanBodyBones to, float fallback) {
			var start = rig?.GetBone(from);
			var end   = rig?.GetBone(to);
			return start && end
				? Vector3.Distance(start.position, end.position)
				: fallback;
		}

		private static Vector3 BonePosition(IRigging rig, HumanBodyBones bone, Vector3 fallback) {
			var transform = rig?.GetBone(bone);
			return transform
				? transform.position
				: fallback;
		}


		/// <summary>
		/// Some runtimes flag a Vive tracker as a controller (a role was assigned to it).
		/// Accepting them keeps the tracker usable; the real controllers stay filtered out because
		/// they are also flagged <c>Left</c>/<c>Right</c>.
		/// </summary>
		private static bool AllowControllerFlaggedTrackers
			=> TrackersIncludeControllerSetting.Value;

		/// <summary>
		/// Whether full-body tracking may run at all: the local player must be using the XR proxy,
		/// i.e. the XR controller must be the active controller. This prevents calibration (and the
		/// tracker driving) from being offered or applied outside of XR (desktop mode, other proxies).
		/// </summary>
		public static bool IsXRControllerActive
			=> XRProxySpawner.IsProxyCurrent();

		/// <summary>
		/// Whether full-body calibration can run: the calibration component exists (an XR proxy carrying it was
		/// created) and it is the active controller. The FBT settings stay visible but are shown disabled when
		/// it is false, instead of disappearing from the page.
		/// </summary>
		public static bool IsAvailable
			=> Instance != null && IsXRControllerActive;

		/// <summary>
		/// Usable trackers right now, with the same filters as the calibration: hands and controllers are
		/// excluded, a tracker flagged as a controller counts when <see cref="AllowControllerFlaggedTrackers"/> is on.
		/// 0 outside XR or when full-body tracking is off.
		/// </summary>
		public static int TrackerCount {
			get {
				if (!IsXRControllerActive || !FullBodyTrackingSetting.Value)
					return 0;

				_probeTrackers.Clear();
				TrackerResolver.Get(_probeTrackers, excludeHanded: true, excludeControllers: !AllowControllerFlaggedTrackers);
				return _probeTrackers.Count;
			}
		}

		/// <summary>Shared working list of <see cref="TrackerCount"/>, which only counts.</summary>
		private static readonly List<TrackerPose> _probeTrackers = new();

	}
}
