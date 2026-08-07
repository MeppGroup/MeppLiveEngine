using System;

namespace MeppLiveEngine.Core
{
    /// <summary>
    /// Udonの同期配列へ写しやすい、固定レイアウトのモーションチャンクです。
    /// 各フレームは同じTarget ID順で位置・回転を持ちます。
    /// </summary>
    public sealed class CompactMotionChunk
    {
        private readonly float[] frameTimes;
        private readonly int[] targetIds;
        private readonly PositionValue[] positions;
        private readonly RotationValue[] rotations;

        public CompactMotionChunk(
            int sequence,
            float[] frameTimes,
            int[] targetIds,
            PositionValue[] positions,
            RotationValue[] rotations)
        {
            if (sequence < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(sequence));
            }

            ValidateFrameTimes(frameTimes);
            ValidateTargetIds(targetIds);
            ValidateSamples(frameTimes, targetIds, positions, rotations);

            Sequence = sequence;
            this.frameTimes = CopyFloats(frameTimes);
            this.targetIds = CopyIntegers(targetIds);
            this.positions = CopyPositions(positions);
            this.rotations = CopyRotations(rotations);
        }

        public int Sequence { get; }

        public int FrameCount
        {
            get { return frameTimes.Length; }
        }

        public int TargetCount
        {
            get { return targetIds.Length; }
        }

        public float StartTime
        {
            get { return frameTimes[0]; }
        }

        public float EndTime
        {
            get { return frameTimes[frameTimes.Length - 1]; }
        }

        /// <summary>
        /// ネットワークの実際の送信サイズではなく、値本体だけの概算バイト数です。
        /// ネットワーク上のオーバーヘッドは別途実測が必要です。
        /// </summary>
        public int EstimatedValueBytes
        {
            get
            {
                const int sequenceBytes = 4;
                const int frameTimeBytes = 4;
                const int targetIdBytes = 4;
                const int positionBytes = 12;
                const int rotationBytes = 16;

                return sequenceBytes
                    + (FrameCount * frameTimeBytes)
                    + (TargetCount * targetIdBytes)
                    + (FrameCount * TargetCount * (positionBytes + rotationBytes));
            }
        }

        public float GetFrameTime(int frameIndex)
        {
            ValidateFrameIndex(frameIndex);
            return frameTimes[frameIndex];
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

        private static void ValidateFrameTimes(float[] frameTimes)
        {
            if (frameTimes == null || frameTimes.Length == 0)
            {
                throw new ArgumentException("At least one frame time is required.", nameof(frameTimes));
            }

            for (int index = 0; index < frameTimes.Length; index++)
            {
                if (frameTimes[index] < 0.0f)
                {
                    throw new ArgumentOutOfRangeException(nameof(frameTimes));
                }

                if (index > 0 && frameTimes[index - 1] >= frameTimes[index])
                {
                    throw new ArgumentException("Frame times must be strictly increasing.", nameof(frameTimes));
                }
            }
        }

        private static void ValidateTargetIds(int[] targetIds)
        {
            if (targetIds == null || targetIds.Length == 0)
            {
                throw new ArgumentException("At least one target ID is required.", nameof(targetIds));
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
            float[] frameTimes,
            int[] targetIds,
            PositionValue[] positions,
            RotationValue[] rotations)
        {
            int sampleCount = frameTimes.Length * targetIds.Length;
            if (positions == null || positions.Length != sampleCount)
            {
                throw new ArgumentException("Position sample count must match frame and target counts.", nameof(positions));
            }

            if (rotations == null || rotations.Length != sampleCount)
            {
                throw new ArgumentException("Rotation sample count must match frame and target counts.", nameof(rotations));
            }
        }

        private static float[] CopyFloats(float[] values)
        {
            float[] copy = new float[values.Length];
            Array.Copy(values, copy, values.Length);
            return copy;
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
