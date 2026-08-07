namespace MeppLiveEngine.Core
{
    /// <summary>
    /// Unityに依存しない3次元座標値です。
    /// </summary>
    public struct PositionValue
    {
        public PositionValue(float x, float y, float z)
        {
            X = x;
            Y = y;
            Z = z;
        }

        public float X { get; }

        public float Y { get; }

        public float Z { get; }

        /// <summary>
        /// 2つの座標の間を直線補間します。
        /// </summary>
        public static PositionValue Lerp(PositionValue from, PositionValue to, float ratio)
        {
            if (ratio < 0.0f)
            {
                ratio = 0.0f;
            }
            else if (ratio > 1.0f)
            {
                ratio = 1.0f;
            }

            return new PositionValue(
                from.X + ((to.X - from.X) * ratio),
                from.Y + ((to.Y - from.Y) * ratio),
                from.Z + ((to.Z - from.Z) * ratio));
        }
    }
}
