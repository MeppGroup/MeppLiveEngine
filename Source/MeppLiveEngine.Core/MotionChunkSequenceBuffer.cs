using System;

namespace MeppLiveEngine.Core
{
    /// <summary>
    /// 連続したモーションチャンクを固定容量で保持し、再生可能な時間範囲を管理します。
    /// </summary>
    public sealed class MotionChunkSequenceBuffer
    {
        private readonly CompactMotionChunk[] chunks;
        private int chunkCount;
        private int nextExpectedSequence;
        private float bufferedStartTime;
        private float bufferedEndTime;

        public MotionChunkSequenceBuffer(int capacity, int firstExpectedSequence)
        {
            if (capacity <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(capacity));
            }

            if (firstExpectedSequence < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(firstExpectedSequence));
            }

            chunks = new CompactMotionChunk[capacity];
            nextExpectedSequence = firstExpectedSequence;
        }

        public int Count
        {
            get { return chunkCount; }
        }

        public int NextExpectedSequence
        {
            get { return nextExpectedSequence; }
        }

        public float BufferedStartTime
        {
            get { return bufferedStartTime; }
        }

        public float BufferedEndTime
        {
            get { return bufferedEndTime; }
        }

        /// <summary>
        /// 期待する連番かつ時間的に連続するチャンクだけを追加します。
        /// 境界フレームは前後チャンクで重複して構いません。
        /// </summary>
        public bool TryAppend(CompactMotionChunk chunk)
        {
            if (chunk == null || chunkCount >= chunks.Length)
            {
                return false;
            }

            if (chunk.Sequence != nextExpectedSequence)
            {
                return false;
            }

            if (chunkCount > 0)
            {
                if (chunk.StartTime > bufferedEndTime || chunk.EndTime <= bufferedEndTime)
                {
                    return false;
                }
            }

            chunks[chunkCount] = chunk;
            chunkCount++;
            nextExpectedSequence++;

            if (chunkCount == 1)
            {
                bufferedStartTime = chunk.StartTime;
            }

            bufferedEndTime = chunk.EndTime;
            return true;
        }

        /// <summary>
        /// 指定したタイムライン時刻まで欠落なく受信済みかを返します。
        /// </summary>
        public bool HasCoverage(float timelineTime)
        {
            return chunkCount > 0
                && timelineTime >= bufferedStartTime
                && timelineTime <= bufferedEndTime;
        }
    }
}
