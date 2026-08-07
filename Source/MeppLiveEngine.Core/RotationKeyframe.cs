using System;

namespace MeppLiveEngine.Core
{
    /// <summary>
    /// 回転トラックにおける一時点の回転値です。
    /// </summary>
    public sealed class RotationKeyframe
    {
        public RotationKeyframe(float time, RotationValue value)
        {
            if (time < 0.0f)
            {
                throw new ArgumentOutOfRangeException(nameof(time), "時刻は0以上である必要があります。");
            }

            Time = time;
            Value = value;
        }

        public float Time { get; }

        public RotationValue Value { get; }
    }
}
