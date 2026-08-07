using System;

namespace MeppLiveEngine.Core
{
    /// <summary>
    /// 1つの再生時刻で位置・回転トラックを評価する、演者再生の純粋な中核です。
    /// UnityおよびVRChatには依存しません。
    /// </summary>
    public sealed class PerformerPlaybackEngine
    {
        private readonly TimelineClock clock;
        private readonly PositionTrack[] positionTracks;
        private readonly RotationTrack[] rotationTracks;
        private readonly PositionTargetBinder positionBinder;
        private readonly RotationTargetBinder rotationBinder;

        public PerformerPlaybackEngine(
            TimelineClock clock,
            PositionTrack[]? positionTracks,
            RotationTrack[]? rotationTracks,
            PositionTargetBinder positionBinder,
            RotationTargetBinder rotationBinder)
        {
            if (clock == null)
            {
                throw new ArgumentNullException(nameof(clock));
            }

            if (positionBinder == null)
            {
                throw new ArgumentNullException(nameof(positionBinder));
            }

            if (rotationBinder == null)
            {
                throw new ArgumentNullException(nameof(rotationBinder));
            }

            ValidateTracks(positionTracks, rotationTracks);

            this.clock = clock;
            this.positionBinder = positionBinder;
            this.rotationBinder = rotationBinder;
            this.positionTracks = CopyPositionTracks(positionTracks);
            this.rotationTracks = CopyRotationTracks(rotationTracks);
        }

        public float CurrentTime
        {
            get { return clock.CurrentTime; }
        }

        /// <summary>
        /// 現在時刻の位置・回転トラックを評価し、適用できた総数を返します。
        /// </summary>
        public int ApplyCurrentState()
        {
            int appliedCount = 0;

            for (int index = 0; index < positionTracks.Length; index++)
            {
                if (positionBinder.TryApply(positionTracks[index], clock.CurrentTime))
                {
                    appliedCount++;
                }
            }

            for (int index = 0; index < rotationTracks.Length; index++)
            {
                if (rotationBinder.TryApply(rotationTracks[index], clock.CurrentTime))
                {
                    appliedCount++;
                }
            }

            return appliedCount;
        }

        /// <summary>
        /// 再生時刻を進め、位置・回転トラックを適用します。
        /// </summary>
        public int Update(float deltaTime)
        {
            clock.Update(deltaTime);
            return ApplyCurrentState();
        }

        private static void ValidateTracks(PositionTrack[]? positionTracks, RotationTrack[]? rotationTracks)
        {
            int positionCount = positionTracks == null ? 0 : positionTracks.Length;
            int rotationCount = rotationTracks == null ? 0 : rotationTracks.Length;

            if (positionCount + rotationCount == 0)
            {
                throw new ArgumentException("At least one position or rotation track is required.");
            }

            ValidatePositionTracks(positionTracks);
            ValidateRotationTracks(rotationTracks);
        }

        private static void ValidatePositionTracks(PositionTrack[]? tracks)
        {
            if (tracks == null)
            {
                return;
            }

            for (int index = 0; index < tracks.Length; index++)
            {
                if (tracks[index] == null)
                {
                    throw new ArgumentException("Position tracks cannot contain null.", nameof(tracks));
                }
            }
        }

        private static void ValidateRotationTracks(RotationTrack[]? tracks)
        {
            if (tracks == null)
            {
                return;
            }

            for (int index = 0; index < tracks.Length; index++)
            {
                if (tracks[index] == null)
                {
                    throw new ArgumentException("Rotation tracks cannot contain null.", nameof(tracks));
                }
            }
        }

        private static PositionTrack[] CopyPositionTracks(PositionTrack[]? tracks)
        {
            if (tracks == null)
            {
                return new PositionTrack[0];
            }

            PositionTrack[] copy = new PositionTrack[tracks.Length];
            Array.Copy(tracks, copy, tracks.Length);
            return copy;
        }

        private static RotationTrack[] CopyRotationTracks(RotationTrack[]? tracks)
        {
            if (tracks == null)
            {
                return new RotationTrack[0];
            }

            RotationTrack[] copy = new RotationTrack[tracks.Length];
            Array.Copy(tracks, copy, tracks.Length);
            return copy;
        }
    }
}
