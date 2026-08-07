using System;

namespace MeppLiveEngine.Core
{
    /// <summary>
    /// 1つの対象に対する位置キーフレーム列を評価します。
    /// </summary>
    public sealed class PositionTrack
    {
        private readonly PositionKeyframe[] keyframes;

        public PositionTrack(int targetId, PositionKeyframe[] keyframes)
        {
            if (targetId < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(targetId), "対象IDは0以上である必要があります。");
            }

            if (keyframes == null || keyframes.Length == 0)
            {
                throw new ArgumentException("少なくとも1つのキーフレームが必要です。", nameof(keyframes));
            }

            ValidateKeyframes(keyframes);

            TargetId = targetId;
            this.keyframes = new PositionKeyframe[keyframes.Length];
            Array.Copy(keyframes, this.keyframes, keyframes.Length);
        }

        public int TargetId { get; }

        public float EndTime
        {
            get { return keyframes[keyframes.Length - 1].Time; }
        }

        public PositionKeyframe[] GetKeyframes()
        {
            PositionKeyframe[] copy = new PositionKeyframe[keyframes.Length];
            Array.Copy(keyframes, copy, keyframes.Length);
            return copy;
        }

        /// <summary>
        /// 指定時刻の位置を評価します。
        /// 範囲外の時刻は先頭または末尾の値に固定します。
        /// </summary>
        public PositionValue Evaluate(float time)
        {
            if (time <= keyframes[0].Time)
            {
                return keyframes[0].Value;
            }

            int lastIndex = keyframes.Length - 1;
            if (time >= keyframes[lastIndex].Time)
            {
                return keyframes[lastIndex].Value;
            }

            for (int index = 0; index < lastIndex; index++)
            {
                PositionKeyframe from = keyframes[index];
                PositionKeyframe to = keyframes[index + 1];

                if (time <= to.Time)
                {
                    float duration = to.Time - from.Time;
                    float ratio = (time - from.Time) / duration;
                    return PositionValue.Lerp(from.Value, to.Value, ratio);
                }
            }

            return keyframes[lastIndex].Value;
        }

        private static void ValidateKeyframes(PositionKeyframe[] keyframes)
        {
            for (int index = 0; index < keyframes.Length; index++)
            {
                if (keyframes[index] == null)
                {
                    throw new ArgumentException("キーフレームにnullは使えません。", nameof(keyframes));
                }

                if (index > 0 && keyframes[index - 1].Time >= keyframes[index].Time)
                {
                    throw new ArgumentException("キーフレーム時刻は昇順かつ重複なしである必要があります。", nameof(keyframes));
                }
            }
        }
    }
}
