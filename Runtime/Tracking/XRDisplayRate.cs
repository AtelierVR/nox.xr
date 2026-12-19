using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using Nox.CCK.Utils;
using Nox.CCK.XR;
using Nox.XR.Loaders;
using Nox.XR.Runtime.Loaders;
using UnityEngine;
using UnityEngine.XR;
using Logger = Nox.CCK.Utils.Logger;

namespace Nox.XR.Runtime.Tracking {
	/// <summary>
	/// Mirrors the refresh rate of the running XR display into <see cref="Framerate"/>: in VR the frame loop is paced
	/// by the headset and not by the desktop monitor <see cref="Framerate.RefreshRate"/> would otherwise read.
	/// The rate is sampled periodically because the runtime can change it while the session runs.
	/// </summary>
	public static class XRDisplayRate {
		private const float SampleInterval = 1f;

		public static float Rate { get; private set; }

		private static CancellationTokenSource _sampler;

		public static void Initialize()
			=> XRLoaderManager.ProviderChanged.AddListener(OnProviderChanged);

		public static void Shutdown() {
			XRLoaderManager.ProviderChanged.RemoveListener(OnProviderChanged);
			Stop();
		}

		private static void OnProviderChanged(IXRLoaderProvider provider) {
			Stop();

			if (provider == null)
				return;

			_sampler = new CancellationTokenSource();
			SampleLoop(_sampler.Token).Forget();
		}

		private static async UniTaskVoid SampleLoop(CancellationToken token) {
			while (!token.IsCancellationRequested) {
				Sample();
				await UniTask.Delay(
					TimeSpan.FromSeconds(SampleInterval),
					DelayType.UnscaledDeltaTime,
					PlayerLoopTiming.Update,
					token
				).SuppressCancellationThrow();
			}
		}

		private static void Sample() {
			var display = XRManagementLoader.Active?.GetLoadedSubsystem<XRDisplaySubsystem>();
			if (display != null && display.running && display.TryGetDisplayRefreshRate(out var rate) && rate > 0f) {
				Apply(rate);
				return;
			}

			Apply(0f);
		}

		private static void Apply(float rate) {
			if (Mathf.Approximately(Rate, rate))
				return;

			Rate = rate;
			Framerate.SetDisplayRate(rate);

			if (rate > 0f)
				Logger.LogDebug($"XR display refresh rate: {rate:0.##} Hz.", tag: nameof(XRDisplayRate));
		}

		private static void Stop() {
			_sampler?.Cancel();
			_sampler?.Dispose();
			_sampler = null;
			Apply(0f);
		}
	}
}
