using System;
using UnityEngine;

namespace Nox.XR.Menu {
	[Serializable]
	public struct CameraAnchor {
		public string key;

		public float minNearClipPlane;

		public Transform frame;
	}
}
