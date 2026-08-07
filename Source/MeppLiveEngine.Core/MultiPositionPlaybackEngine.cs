using System;

namespace MeppLiveEngine.Core
{
    /// <summary>
    /// 1つの再生時刻を使い、複数の位置トラックをTarget ID経由で適用します。
    /// UnityおよびVRChatには依存しません。
    /// </summary>
    public sealed class MultiPositionPlaybackEngine
    {
        private readonly TimelineClock clock;
        private readonly PositionTrack[] tracks;
        private readonly PositionTargetBinder binder;

        public MultiPositionPlaybackEngine(
            TimelineClock clock,
            PositionTrack[] tracks,
            PositionTargetBinder binder)
        {
            if (clock == null)
            {
                throw new ArgumentNullException(nameof(clock));
            }

            if (binder == null)
            {
                throw new ArgumentNullException(nameof(binder));
            }

            ValidateTracks(tracks);

            this.clock = clock;
            this.binder = binder;
            this.tracks = new PositionTrack[tracks.Length];
            Array.Copy(tracks, this.tracks, tracks.Length);
        }

        public float CurrentTime
        {
            get { return clock.CurrentTime; }
        }

        /// <summary>
        /// 現在時刻の全トラックを評価し、解決できた対象数を返します。
        /// </summary>
        public int ApplyCurrentPositions()
        {
            int appliedCount = 0;

            for (int index = 0; index < tracks.Length; index++)
            {
                if (binder.TryApply(tracks[index], clock.CurrentTime))
                {
                    appliedCount++;
                }
            }

            return appliedCount;
        }

        /// <summary>
        /// 再生時刻を進めてから、全トラックを対象へ適用します。
        /// </summary>
        public int Update(float deltaTime)
        {
            clock.Update(deltaTime);
            return ApplyCurrentPositions();
        }

        private static void ValidateTracks(PositionTrack[] tracks)
        {
            if (tracks == null || tracks.Length == 0)
            {
                throw new ArgumentException("At least one position track is required.", nameof(tracks));
            }

            for (int index = 0; index < tracks.Length; index++)
            {
                if (tracks[index] == null)
                {
                    throw new ArgumentException("Position tracks cannot contain null.", nameof(tracks));
                }

                for (int otherIndex = 0; otherIndex < index; otherIndex++)
                {
                    if (tracks[otherIndex].TargetId == tracks[index].TargetId)
                    {
                        throw new ArgumentException("Position tracks must use unique target IDs.", nameof(tracks));
                    }
                }
            }
        }
    }
}
