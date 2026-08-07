using System;

namespace MeppLiveEngine.Core
{
    /// <summary>
    /// 複数インスタンスで共有する表示予約情報と、1個のモーションチャンクをまとめます。
    /// </summary>
    public sealed class PresentationMotionChunk
    {
        public PresentationMotionChunk(
            string streamId,
            int showStartMilliseconds,
            int presentationDelayMilliseconds,
            CompactMotionChunk motionChunk)
        {
            if (string.IsNullOrWhiteSpace(streamId))
            {
                throw new ArgumentException("Stream ID is required.", nameof(streamId));
            }

            if (presentationDelayMilliseconds < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(presentationDelayMilliseconds));
            }

            StreamId = streamId;
            ShowStartMilliseconds = showStartMilliseconds;
            PresentationDelayMilliseconds = presentationDelayMilliseconds;
            MotionChunk = motionChunk ?? throw new ArgumentNullException(nameof(motionChunk));
        }

        public string StreamId { get; }

        public int ShowStartMilliseconds { get; }

        public int PresentationDelayMilliseconds { get; }

        public CompactMotionChunk MotionChunk { get; }
    }
}
