using System;

namespace MeppLiveEngine.Core
{
    /// <summary>
    /// Protocol Version 2で配信する、自己完結した姿勢Windowです。
    /// </summary>
    public sealed class PresentationMotionWindow
    {
        public const int RequiredTargetCount = 2;
        public const int MaximumFrameCount = 800;
        public const int MaximumStreamIdLength = 128;
        public const long MaximumSafeJsonInteger = 9_007_199_254_740_991L;

        private readonly int[] frameTimesMilliseconds;
        private readonly int[] targetIds;
        private readonly PositionValue[] positions;
        private readonly RotationValue[] rotations;

        public PresentationMotionWindow(
            string streamId,
            int generation,
            int sequence,
            long presentationStartUnixMilliseconds,
            int[] frameTimesMilliseconds,
            int[] targetIds,
            PositionValue[] positions,
            RotationValue[] rotations,
            bool isFinal)
        {
            ValidateIdentity(streamId, generation, sequence, presentationStartUnixMilliseconds);
            ValidateFrameTimes(frameTimesMilliseconds);
            ValidateTargetIds(targetIds);
            ValidateSamples(frameTimesMilliseconds, targetIds, positions, rotations);

            StreamId = streamId;
            Generation = generation;
            Sequence = sequence;
            PresentationStartUnixMilliseconds = presentationStartUnixMilliseconds;
            IsFinal = isFinal;
            this.frameTimesMilliseconds = CopyIntegers(frameTimesMilliseconds);
            this.targetIds = CopyIntegers(targetIds);
            this.positions = CopyPositions(positions);
            this.rotations = CopyRotations(rotations);
        }

        public string StreamId { get; }

        public int Generation { get; }

        public int Sequence { get; }

        public long PresentationStartUnixMilliseconds { get; }

        public bool IsFinal { get; }

        public int FrameCount
        {
            get { return frameTimesMilliseconds.Length; }
        }

        public int TargetCount
        {
            get { return targetIds.Length; }
        }

        public int EndTimeMilliseconds
        {
            get { return frameTimesMilliseconds[FrameCount - 1]; }
        }

        public int GetFrameTimeMilliseconds(int frameIndex)
        {
            ValidateFrameIndex(frameIndex);
            return frameTimesMilliseconds[frameIndex];
        }

        public int GetTargetId(int targetIndex)
        {
            ValidateTargetIndex(targetIndex);
            return targetIds[targetIndex];
        }

        public PositionValue GetPosition(int frameIndex, int targetIndex)
        {
            return positions[GetSampleIndex(frameIndex, targetIndex)];
        }

        public RotationValue GetRotation(int frameIndex, int targetIndex)
        {
            return rotations[GetSampleIndex(frameIndex, targetIndex)];
        }

        /// <summary>
        /// 指定時刻の座標を線形補間します。Window外では端の姿勢を保持します。
        /// </summary>
        public PositionValue EvaluatePosition(int targetIndex, long playbackTimeMilliseconds)
        {
            FindFramePair(playbackTimeMilliseconds, out int fromFrameIndex, out int toFrameIndex, out float ratio);
            return PositionValue.Lerp(
                GetPosition(fromFrameIndex, targetIndex),
                GetPosition(toFrameIndex, targetIndex),
                ratio);
        }

        /// <summary>
        /// 指定時刻の回転を最短経路で球面線形補間します。Window外では端の姿勢を保持します。
        /// </summary>
        public RotationValue EvaluateRotation(int targetIndex, long playbackTimeMilliseconds)
        {
            FindFramePair(playbackTimeMilliseconds, out int fromFrameIndex, out int toFrameIndex, out float ratio);
            return RotationValue.Slerp(
                GetRotation(fromFrameIndex, targetIndex),
                GetRotation(toFrameIndex, targetIndex),
                ratio);
        }

        private void FindFramePair(
            long playbackTimeMilliseconds,
            out int fromFrameIndex,
            out int toFrameIndex,
            out float ratio)
        {
            if (playbackTimeMilliseconds <= frameTimesMilliseconds[0])
            {
                fromFrameIndex = 0;
                toFrameIndex = 0;
                ratio = 0.0f;
                return;
            }

            int finalFrameIndex = FrameCount - 1;
            if (playbackTimeMilliseconds >= frameTimesMilliseconds[finalFrameIndex])
            {
                fromFrameIndex = finalFrameIndex;
                toFrameIndex = finalFrameIndex;
                ratio = 0.0f;
                return;
            }

            int lowerIndex = 0;
            int upperIndex = finalFrameIndex;
            while (lowerIndex + 1 < upperIndex)
            {
                int middleIndex = lowerIndex + ((upperIndex - lowerIndex) / 2);
                if (frameTimesMilliseconds[middleIndex] <= playbackTimeMilliseconds)
                {
                    lowerIndex = middleIndex;
                }
                else
                {
                    upperIndex = middleIndex;
                }
            }

            fromFrameIndex = lowerIndex;
            toFrameIndex = upperIndex;
            long elapsedMilliseconds = playbackTimeMilliseconds - frameTimesMilliseconds[fromFrameIndex];
            int segmentMilliseconds = frameTimesMilliseconds[toFrameIndex] - frameTimesMilliseconds[fromFrameIndex];
            ratio = (float)elapsedMilliseconds / segmentMilliseconds;
        }

        private int GetSampleIndex(int frameIndex, int targetIndex)
        {
            ValidateFrameIndex(frameIndex);
            ValidateTargetIndex(targetIndex);
            return (frameIndex * TargetCount) + targetIndex;
        }

        private void ValidateFrameIndex(int frameIndex)
        {
            if (frameIndex < 0 || frameIndex >= FrameCount)
            {
                throw new ArgumentOutOfRangeException(nameof(frameIndex));
            }
        }

        private void ValidateTargetIndex(int targetIndex)
        {
            if (targetIndex < 0 || targetIndex >= TargetCount)
            {
                throw new ArgumentOutOfRangeException(nameof(targetIndex));
            }
        }

        private static void ValidateIdentity(
            string streamId,
            int generation,
            int sequence,
            long presentationStartUnixMilliseconds)
        {
            if (string.IsNullOrWhiteSpace(streamId))
            {
                throw new ArgumentException("Stream ID is required.", nameof(streamId));
            }

            if (streamId.Length > MaximumStreamIdLength)
            {
                throw new ArgumentException("Stream ID is too long.", nameof(streamId));
            }

            if (generation < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(generation));
            }

            if (sequence < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(sequence));
            }

            if (presentationStartUnixMilliseconds < 0L
                || presentationStartUnixMilliseconds > MaximumSafeJsonInteger)
            {
                throw new ArgumentOutOfRangeException(nameof(presentationStartUnixMilliseconds));
            }
        }

        private static void ValidateFrameTimes(int[] frameTimesMilliseconds)
        {
            if (frameTimesMilliseconds == null || frameTimesMilliseconds.Length == 0)
            {
                throw new ArgumentException("At least one frame time is required.", nameof(frameTimesMilliseconds));
            }

            if (frameTimesMilliseconds.Length > MaximumFrameCount)
            {
                throw new ArgumentException("Frame count exceeds the PoC profile maximum.", nameof(frameTimesMilliseconds));
            }

            if (frameTimesMilliseconds[0] != 0)
            {
                throw new ArgumentException("The first frame time must be zero.", nameof(frameTimesMilliseconds));
            }

            for (int index = 1; index < frameTimesMilliseconds.Length; index++)
            {
                if (frameTimesMilliseconds[index] <= frameTimesMilliseconds[index - 1])
                {
                    throw new ArgumentException("Frame times must be strictly increasing.", nameof(frameTimesMilliseconds));
                }
            }
        }

        private static void ValidateTargetIds(int[] targetIds)
        {
            if (targetIds == null || targetIds.Length != RequiredTargetCount)
            {
                throw new ArgumentException("The PoC profile requires exactly two target IDs.", nameof(targetIds));
            }

            for (int index = 0; index < targetIds.Length; index++)
            {
                if (targetIds[index] < 0)
                {
                    throw new ArgumentOutOfRangeException(nameof(targetIds));
                }

                for (int otherIndex = 0; otherIndex < index; otherIndex++)
                {
                    if (targetIds[otherIndex] == targetIds[index])
                    {
                        throw new ArgumentException("Target IDs must be unique.", nameof(targetIds));
                    }
                }
            }
        }

        private static void ValidateSamples(
            int[] frameTimesMilliseconds,
            int[] targetIds,
            PositionValue[] positions,
            RotationValue[] rotations)
        {
            int sampleCount = frameTimesMilliseconds.Length * targetIds.Length;
            if (positions == null || positions.Length != sampleCount)
            {
                throw new ArgumentException("Position sample count must match frame and target counts.", nameof(positions));
            }

            if (rotations == null || rotations.Length != sampleCount)
            {
                throw new ArgumentException("Rotation sample count must match frame and target counts.", nameof(rotations));
            }

            for (int index = 0; index < sampleCount; index++)
            {
                PositionValue position = positions[index];
                if (!IsFinite(position.X) || !IsFinite(position.Y) || !IsFinite(position.Z))
                {
                    throw new ArgumentException("Position samples must contain finite values.", nameof(positions));
                }

                RotationValue rotation = rotations[index];
                if (!IsFinite(rotation.X)
                    || !IsFinite(rotation.Y)
                    || !IsFinite(rotation.Z)
                    || !IsFinite(rotation.W))
                {
                    throw new ArgumentException("Rotation samples must contain finite values.", nameof(rotations));
                }

                float lengthSquared = (rotation.X * rotation.X)
                    + (rotation.Y * rotation.Y)
                    + (rotation.Z * rotation.Z)
                    + (rotation.W * rotation.W);
                if (!IsFinite(lengthSquared) || lengthSquared <= 0.000001f)
                {
                    throw new ArgumentException("Rotation sample magnitude must be finite and non-zero.", nameof(rotations));
                }
            }
        }

        private static bool IsFinite(float value)
        {
            return !float.IsNaN(value) && !float.IsInfinity(value);
        }

        private static int[] CopyIntegers(int[] values)
        {
            int[] copy = new int[values.Length];
            Array.Copy(values, copy, values.Length);
            return copy;
        }

        private static PositionValue[] CopyPositions(PositionValue[] values)
        {
            PositionValue[] copy = new PositionValue[values.Length];
            Array.Copy(values, copy, values.Length);
            return copy;
        }

        private static RotationValue[] CopyRotations(RotationValue[] values)
        {
            RotationValue[] copy = new RotationValue[values.Length];
            Array.Copy(values, copy, values.Length);
            return copy;
        }
    }
}
