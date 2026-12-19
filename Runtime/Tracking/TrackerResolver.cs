using System.Collections.Generic;
using Nox.XR.Runtime.Loaders;
using Nox.XR.Trackers;
using UnityEngine;


namespace Nox.XR.Runtime.Tracking {
	/// <summary>
	/// Tracker resolution. Loaders expose their trackers (HMD, controllers, hardware trackers)
	/// through <see cref="ITrackerProvider"/>; without any available provider there are no trackers,
	/// hence no calibration. Poses are cached once per frame and deduplicated by serial.
	/// </summary>
	public static partial class TrackerResolver {
		private static readonly List<TrackerPose> _trackers = new();
		private static readonly List<ITrackerProvider> _providerCache = new();
		private static int _trackersFrame = -1;
		private static int _providersFrame = -1;
		private static int _providersPolledFrame = -1;

		/// <summary>Poll state-transition events at most once per Unity frame.</summary>
		public static void PollProviders() {
			var frame = Time.frameCount;
			if (_providersPolledFrame == frame)
				return;

			_providersPolledFrame = frame;
			foreach (var provider in Providers()) {
				if (provider != null && provider.IsAvailable)
					provider.Poll();
			}
		}

		/// <summary>
		/// Providers exposed by the loaded XR loaders, in loader order.
		/// <para>
		/// The list is resolved once per frame and shared: it is read by every part of the rig, several times per
		/// frame, and building it on each read allocated a list plus the closures of the duplicate check.
		/// </para>
		/// </summary>
		public static List<ITrackerProvider> Providers() {
			if (_providersFrame == Time.frameCount && _providerCache.Count > 0)
				return _providerCache;

			_providerCache.Clear();

			foreach (var loader in XRLoaderManager.Providers) {
				ITrackerProvider trackers;
				try {
					trackers = loader?.Features?.Trackers;
				} catch (System.Exception) {
					// A third-party mod must not break tracker reads from the other loaders.
					continue;
				}

				if (trackers == null)
					continue;

				var known = false;

				for (var i = 0; i < _providerCache.Count; i++) {
					if (_providerCache[i].Id != trackers.Id)
						continue;

					known = true;
					break;
				}

				if (!known)
					_providerCache.Add(trackers);
			}

			if (_providerCache.Count > 0)
				_providersFrame = Time.frameCount;

			return _providerCache;
		}
	}
}
