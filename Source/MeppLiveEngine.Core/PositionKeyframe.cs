using System;

namespace MeppLiveEngine.Core
{
    /// <summary>
    /// 位置トラックにおける一時点の座標値です。
    /// </summary>
    public sealed class PositionKeyframe
    {
        public PositionKeyframe(float time, PositionValue value)
        {
            if (time < 0.0f)
            {
                throw new ArgumentOutOfRangeException(nameof(time), "時刻は0以上である必要があります。");
            }

            Time = time;
            Value = value;
        }

        public float Time { get; }

        public PositionValue Value { get; }
    }
}
