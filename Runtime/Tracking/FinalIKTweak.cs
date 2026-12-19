#if HAS_FINALIK
using System.Collections.Generic;
using Nox.Avatars;
using Nox.CCK.Utils;
using Nox.XR.Runtime.Settings;
using RootMotion.FinalIK;
using UnityEngine;

namespace Nox.XR.Runtime.Tracking {
	[DefaultExecutionOrder(10001)]
	public class FinalIKTweak : MonoBehaviour {
		private const int SPINE_RELAX_ITERATIONS = 10;
		private const int MIN_ITERATIONS         = 5;
		private const int MAX_ITERATIONS         = 25;
		private const int MAX_SOLVER_LOD         = 1;

		private const float MAX_SPINE_ANGLE_FORWARD  = 30f;
		private const float MAX_SPINE_ANGLE_BACKWARD = 30f;
		private const float MAX_NECK_ANGLE_FORWARD   = 30f;
		private const float MAX_NECK_ANGLE_BACKWARD  = 15f;
		private const float NECK_PRIORITY            = 2f;
		private const float STRAIGHT_SPINE_ANGLE     = 15f;
		private const float STRAIGHT_SPINE_POWER     = 2f;
		private const float LOCK_BOTH_MAX_ANGLE      = 70f;
		private const float FULL_PELVIS_WEIGHT       = 1f;
		private const float ZERO_LENGTH              = 0.000001f;

		private VRIK         _vrik;
		private Transform[]  _chain;
		private Vector3[]    _shadowPositions;
		private Quaternion[] _shadowRotations;
		private int          _neckIndex = -1;
		private int          _headIndex;

		public static FinalIKTweak Attach(IRuntimeAvatar avatar) {
			var anchor = avatar?.Descriptor?.Anchor;
			return anchor
				? anchor.GetOrAddComponent<FinalIKTweak>()
				: null;
		}

		private void LateUpdate() {
			if (!FullBodyTrackingSetting.Value)
				return;

			if (_vrik == null) {
				_vrik  = gameObject.GetComponent<VRIK>();
				_chain = null;
			}

			if (_vrik == null || !_vrik.enabled || !_vrik.solver.initiated)
				return;

			var solver = _vrik.solver;
			if (solver.IKPositionWeight <= 0f || solver.LOD > MAX_SOLVER_LOD)
				return;

			var spine = solver.spine;
			if (spine.pelvisPositionWeight <= 0f)
				return;

			if (!EnsureChain(spine))
				return;

			Solve(spine);
			WriteChain(spine);
		}

		private bool EnsureChain(IKSolverVR.Spine spine) {
			if (_chain != null)
				return true;

			var references = _vrik.references;
			var bones      = spine.bones;
			if (references == null || bones == null || bones.Length < 3)
				return false;

			if (references.pelvis == null || references.spine == null || references.head == null)
				return false;

			var solver = _vrik.solver;
			if (solver.leftLeg.bones == null || solver.leftLeg.bones.Length == 0
				|| solver.rightLeg.bones == null || solver.rightLeg.bones.Length == 0)
				return false;

			var chain = new List<Transform>(bones.Length) {
				references.pelvis,
				references.spine
			};
			if (references.chest != null)
				chain.Add(references.chest);
			if (references.neck != null)
				chain.Add(references.neck);
			chain.Add(references.head);

			if (chain.Count != bones.Length)
				return false;

			_chain           = chain.ToArray();
			_shadowPositions = new Vector3[bones.Length];
			_shadowRotations = new Quaternion[bones.Length];
			_headIndex       = bones.Length - 1;
			_neckIndex       = references.neck != null
				? _headIndex - 1
				: -1;
			return true;
		}

		private void Solve(IKSolverVR.Spine spine) {
			var bones              = spine.bones;
			var pelvis             = bones[0];
			var head               = bones[_headIndex];
			var headPositionTarget = spine.IKPositionHead;

			var solver            = _vrik.solver;
			var middleLegPosition = (solver.leftLeg.thigh.readPosition + solver.rightLeg.thigh.readPosition) * 0.5f;
			var hipLocalOffset    = Quaternion.Inverse(pelvis.readRotation)
				* (middleLegPosition - pelvis.readPosition);

			pelvis.solverPosition  += pelvis.solverRotation * hipLocalOffset;
			spine.IKPositionPelvis += spine.IKRotationPelvis * hipLocalOffset;

			var hipTargetPos = spine.IKPositionPelvis;

			if (_neckIndex > 0) {
				var neckPosition = bones[_neckIndex].solverPosition;
				var toHead       = bones[_neckIndex + 1].solverPosition - neckPosition;
				var toSpine      = neckPosition - bones[_neckIndex - 1].solverPosition;
				if (toHead.sqrMagnitude > ZERO_LENGTH && toSpine.sqrMagnitude > ZERO_LENGTH)
					IKSolverVR.VirtualBone.RotateBy(
						bones,
						_neckIndex,
						Quaternion.FromToRotation(toHead, toSpine)
					);
			}

			for (var i = 0; i < bones.Length; i++) {
				_shadowPositions[i] = bones[i].solverPosition;
				_shadowRotations[i] = bones[i].solverRotation;
			}

			var lockBoth              = spine.pelvisPositionWeight >= FULL_PELVIS_WEIGHT;
			var maxSpineAngleForward  = lockBoth
				? LOCK_BOTH_MAX_ANGLE
				: MAX_SPINE_ANGLE_FORWARD;
			var maxSpineAngleBackward = lockBoth
				? LOCK_BOTH_MAX_ANGLE
				: MAX_SPINE_ANGLE_BACKWARD;
			var maxNeckAngleForward   = lockBoth
				? LOCK_BOTH_MAX_ANGLE
				: MAX_NECK_ANGLE_FORWARD;
			var maxNeckAngleBackward  = lockBoth
				? LOCK_BOTH_MAX_ANGLE
				: MAX_NECK_ANGLE_BACKWARD;
			var anchorRotation        = _vrik.references.root
				? _vrik.references.root.rotation
				: transform.rotation;

			var targetDistance = (hipTargetPos - headPositionTarget).magnitude;
			var targetToHead   = hipTargetPos == headPositionTarget
				? pelvis.solverRotation * Vector3.up
				: (headPositionTarget - hipTargetPos).normalized;

			var iterations   = Mathf.Clamp(
				SPINE_RELAX_ITERATIONS,
				MIN_ITERATIONS,
				MAX_ITERATIONS
			);
			var minAngle     = 0f;
			var maxAngle     = 1f;
			var currentAngle = 0.5f;

			for (var iteration = 0; iteration < iterations; iteration++) {
				for (var i = 0; i < bones.Length; i++) {
					bones[i].solverPosition = _shadowPositions[i];
					bones[i].solverRotation = _shadowRotations[i];
				}

				var delta = (hipTargetPos + spine.pelvisPositionOffset - pelvis.solverPosition)
					* spine.pelvisPositionWeight;
				for (var i = 0; i < bones.Length; i++)
					bones[i].solverPosition += delta;

				IKSolverVR.VirtualBone.RotateTo(bones, 0, spine.IKRotationPelvis);

				var currentToHead = (pelvis.solverRotation
					* Quaternion.Inverse(pelvis.readRotation)
					* (head.readPosition - pelvis.readPosition)).normalized;
				var rotationNormal  = Vector3.Cross(currentToHead, targetToHead);
				var rotationForward = Vector3.ProjectOnPlane(
					anchorRotation * Vector3.forward,
					currentToHead
				).normalized;
				var bendDirection   = Vector3.ProjectOnPlane(targetToHead, currentToHead).normalized;
				var bendForwardness = (Vector3.Dot(rotationForward, bendDirection) + 1f) * 0.5f;
				var bendAngle       = Mathf.Acos(Mathf.Clamp(Vector3.Dot(currentToHead, targetToHead), -1f, 1f)) * Mathf.Rad2Deg;
				var maxBendTotal    = Mathf.Pow(
					Mathf.Clamp01(bendAngle / STRAIGHT_SPINE_ANGLE),
					STRAIGHT_SPINE_POWER
				);
				var maxSpineAngle   = Mathf.Lerp(
					maxSpineAngleBackward,
					maxSpineAngleForward,
					bendForwardness
				) * maxBendTotal;
				var maxNeckAngle    = Mathf.Lerp(
					maxNeckAngleBackward,
					maxNeckAngleForward,
					bendForwardness
				) * maxBendTotal;

				for (var j = bones.Length - 2; j > 1; j--) {
					var targetAngle = j == _neckIndex
						? Mathf.Clamp01(currentAngle * NECK_PRIORITY)
							* maxNeckAngle
						: currentAngle * maxSpineAngle;
					IKSolverVR.VirtualBone.RotateBy(
						bones,
						j,
						Quaternion.AngleAxis(targetAngle, rotationNormal)
					);
				}

				var spinePosition      = bones[1].solverPosition;
				var pivotOffset        = pelvis.solverPosition - spinePosition;
				var p                  = Vector3.Dot(pivotOffset, targetToHead);
				var q                  = pivotOffset.sqrMagnitude
					- (spinePosition - head.solverPosition).sqrMagnitude;
				var t                  = -p + Mathf.Sqrt(Mathf.Max(p * p - q, 0f));
				var headRotateToTarget = pelvis.solverPosition + targetToHead * t;
				var pinToHead          = head.solverPosition - spinePosition;
				var pinToTarget        = headRotateToTarget - spinePosition;
				if (pinToTarget.sqrMagnitude > ZERO_LENGTH)
					IKSolverVR.VirtualBone.RotateBy(
						bones,
						1,
						Quaternion.FromToRotation(pinToHead, pinToTarget)
					);

				delta = headPositionTarget - head.solverPosition;
				for (var i = 0; i < bones.Length; i++)
					bones[i].solverPosition += delta;

				var currentDistance = (head.solverPosition - pelvis.solverPosition).magnitude;
				if (currentDistance > targetDistance)
					minAngle = currentAngle;
				else
					maxAngle = currentAngle;

				currentAngle = (minAngle + maxAngle) * 0.5f;
			}

			pelvis.solverPosition  -= pelvis.solverRotation * hipLocalOffset;
			spine.IKPositionPelvis -= spine.IKRotationPelvis * hipLocalOffset;

			head.solverRotation    = spine.IKRotationHead;
			spine.IKPositionPelvis = pelvis.solverPosition;
			spine.IKPositionHead   = head.solverPosition;
		}

		private void WriteChain(IKSolverVR.Spine spine) {
			var bones = spine.bones;
			for (var i = 0; i < _chain.Length; i++) {
				var bone = bones[i];
				if (bone == null || _chain[i] == null)
					continue;

				_chain[i].SetPositionAndRotation(
					bone.solverPosition,
					bone.solverRotation
				);
			}
		}
	}
}
#endif
