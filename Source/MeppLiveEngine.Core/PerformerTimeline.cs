using System;

namespace MeppLiveEngine.Core
{
    /// <summary>
    /// 演者再生に必要な位置・回転トラックを保持する、不変のデータ文書です。
    /// </summary>
    public sealed class PerformerTimeline
    {
        private readonly PositionTrack[] positionTracks;
        private readonly RotationTrack[] rotationTracks;

        public PerformerTimeline(PositionTrack[]? positionTracks, RotationTrack[]? rotationTracks)
        {
            int positionCount = positionTracks == null ? 0 : positionTracks.Length;
            int rotationCount = rotationTracks == null ? 0 : rotationTracks.Length;

            if (positionCount + rotationCount == 0)
            {
                throw new ArgumentException("At least one position or rotation track is required.");
            }

            ValidatePositionTracks(positionTracks);
            ValidateRotationTracks(rotationTracks);

            this.positionTracks = CopyPositionTracks(positionTracks);
            this.rotationTracks = CopyRotationTracks(rotationTracks);
        }

        public float Duration
        {
            get
            {
                float duration = 0.0f;

                for (int index = 0; index < positionTracks.Length; index++)
                {
                    if (positionTracks[index].EndTime > duration)
                    {
                        duration = positionTracks[index].EndTime;
                    }
                }

                for (int index = 0; index < rotationTracks.Length; index++)
                {
                    if (rotationTracks[index].EndTime > duration)
                    {
                        duration = rotationTracks[index].EndTime;
                    }
                }

                return duration;
            }
        }

        public PositionTrack[] GetPositionTracks()
        {
            return CopyPositionTracks(positionTracks);
        }

        public RotationTrack[] GetRotationTracks()
        {
            return CopyRotationTracks(rotationTracks);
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

                for (int otherIndex = 0; otherIndex < index; otherIndex++)
                {
                    if (tracks[otherIndex].TargetId == tracks[index].TargetId)
                    {
                        throw new ArgumentException("Position track target IDs must be unique.", nameof(tracks));
                    }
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

                for (int otherIndex = 0; otherIndex < index; otherIndex++)
                {
                    if (tracks[otherIndex].TargetId == tracks[index].TargetId)
                    {
                        throw new ArgumentException("Rotation track target IDs must be unique.", nameof(tracks));
                    }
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
