using System;

namespace MeppLiveEngine.Core
{
    /// <summary>
    /// 1つの対象に対する回転キーフレーム列を評価します。
    /// </summary>
    public sealed class RotationTrack
    {
        private readonly RotationKeyframe[] keyframes;

        public RotationTrack(int targetId, RotationKeyframe[] keyframes)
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
            this.keyframes = new RotationKeyframe[keyframes.Length];
            Array.Copy(keyframes, this.keyframes, keyframes.Length);
        }

        public int TargetId { get; }

        public float EndTime
        {
            get { return keyframes[keyframes.Length - 1].Time; }
        }

        public RotationKeyframe[] GetKeyframes()
        {
            RotationKeyframe[] copy = new RotationKeyframe[keyframes.Length];
            Array.Copy(keyframes, copy, keyframes.Length);
            return copy;
        }

        public RotationValue Evaluate(float time)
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
                RotationKeyframe from = keyframes[index];
                RotationKeyframe to = keyframes[index + 1];

                if (time <= to.Time)
                {
                    float ratio = (time - from.Time) / (to.Time - from.Time);
                    return RotationValue.LerpNormalized(from.Value, to.Value, ratio);
                }
            }

            return keyframes[lastIndex].Value;
        }

        private static void ValidateKeyframes(RotationKeyframe[] keyframes)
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
