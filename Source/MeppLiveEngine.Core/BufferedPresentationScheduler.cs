using System;

namespace MeppLiveEngine.Core
{
    /// <summary>
    /// 遅延表示時計と受信バッファを組み合わせ、現在表示できるタイムライン時刻を決定します。
    /// </summary>
    public sealed class BufferedPresentationScheduler
    {
        private readonly DelayedPresentationClock presentationClock;
        private readonly MotionChunkSequenceBuffer motionBuffer;

        public BufferedPresentationScheduler(
            DelayedPresentationClock presentationClock,
            MotionChunkSequenceBuffer motionBuffer)
        {
            this.presentationClock = presentationClock
                ?? throw new ArgumentNullException(nameof(presentationClock));
            this.motionBuffer = motionBuffer
                ?? throw new ArgumentNullException(nameof(motionBuffer));
        }

        /// <summary>
        /// 遅延開始時刻を過ぎ、かつ該当時刻のモーションを受信済みの場合だけ再生時刻を返します。
        /// </summary>
        public bool TryGetPlaybackTimeSeconds(
            long synchronizedNowMilliseconds,
            out float playbackTimeSeconds)
        {
            playbackTimeSeconds = 0.0f;

            if (!presentationClock.TryGetPlaybackMilliseconds(
                    synchronizedNowMilliseconds,
                    out long playbackMilliseconds))
            {
                return false;
            }

            float requestedPlaybackTimeSeconds = playbackMilliseconds * 0.001f;
            if (!motionBuffer.HasCoverage(requestedPlaybackTimeSeconds))
            {
                return false;
            }

            playbackTimeSeconds = requestedPlaybackTimeSeconds;
            return true;
        }
    }
}
