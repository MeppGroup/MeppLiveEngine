using System;

namespace MeppLiveEngine.Core
{
    /// <summary>
    /// 再生時刻、位置トラック、対象Binderをまとめて評価する最小の再生エンジンです。
    /// </summary>
    public sealed class PositionPlaybackEngine
    {
        private readonly TimelineClock clock;
        private readonly PositionTrack track;
        private readonly PositionTargetBinder binder;

        public PositionPlaybackEngine(
            TimelineClock clock,
            PositionTrack track,
            PositionTargetBinder binder)
        {
            if (clock == null)
            {
                throw new ArgumentNullException(nameof(clock));
            }

            if (track == null)
            {
                throw new ArgumentNullException(nameof(track));
            }

            if (binder == null)
            {
                throw new ArgumentNullException(nameof(binder));
            }

            this.clock = clock;
            this.track = track;
            this.binder = binder;
        }

        public float CurrentTime
        {
            get { return clock.CurrentTime; }
        }

        /// <summary>
        /// 現在の再生時刻を対象へ適用します。
        /// </summary>
        public bool ApplyCurrentPosition()
        {
            return binder.TryApply(track, clock.CurrentTime);
        }

        /// <summary>
        /// 再生時刻を進めた後、対象へ位置を適用します。
        /// </summary>
        public bool Update(float deltaTime)
        {
            clock.Update(deltaTime);
            return ApplyCurrentPosition();
        }
    }
}
