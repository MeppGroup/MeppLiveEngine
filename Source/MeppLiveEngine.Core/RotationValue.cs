using System;

namespace MeppLiveEngine.Core
{
    /// <summary>
    /// Unityに依存しない四元数回転値です。
    /// </summary>
    public struct RotationValue
    {
        public RotationValue(float x, float y, float z, float w)
        {
            X = x;
            Y = y;
            Z = z;
            W = w;
        }

        public float X { get; }

        public float Y { get; }

        public float Z { get; }

        public float W { get; }

        public static RotationValue Identity
        {
            get { return new RotationValue(0.0f, 0.0f, 0.0f, 1.0f); }
        }

        /// <summary>
        /// 2つの回転を正規化線形補間します。
        /// </summary>
        public static RotationValue LerpNormalized(RotationValue from, RotationValue to, float ratio)
        {
            if (ratio < 0.0f)
            {
                ratio = 0.0f;
            }
            else if (ratio > 1.0f)
            {
                ratio = 1.0f;
            }

            float dot = (from.X * to.X) + (from.Y * to.Y) + (from.Z * to.Z) + (from.W * to.W);
            if (dot < 0.0f)
            {
                to = new RotationValue(-to.X, -to.Y, -to.Z, -to.W);
            }

            return Normalize(new RotationValue(
                from.X + ((to.X - from.X) * ratio),
                from.Y + ((to.Y - from.Y) * ratio),
                from.Z + ((to.Z - from.Z) * ratio),
                from.W + ((to.W - from.W) * ratio)));
        }

        /// <summary>
        /// 2つの回転を最短経路で球面線形補間します。
        /// </summary>
        public static RotationValue Slerp(RotationValue from, RotationValue to, float ratio)
        {
            if (ratio < 0.0f)
            {
                ratio = 0.0f;
            }
            else if (ratio > 1.0f)
            {
                ratio = 1.0f;
            }

            from = Normalize(from);
            to = Normalize(to);

            float dot = (from.X * to.X) + (from.Y * to.Y) + (from.Z * to.Z) + (from.W * to.W);
            if (dot < 0.0f)
            {
                to = new RotationValue(-to.X, -to.Y, -to.Z, -to.W);
                dot = -dot;
            }

            if (dot > 1.0f)
            {
                dot = 1.0f;
            }

            // 角度が極端に小さい場合は、ゼロ除算を避けて正規化線形補間へ退避します。
            if (dot > 0.9995f)
            {
                return LerpNormalized(from, to, ratio);
            }

            float angle = MathF.Acos(dot);
            float sinAngle = MathF.Sin(angle);
            float fromWeight = MathF.Sin((1.0f - ratio) * angle) / sinAngle;
            float toWeight = MathF.Sin(ratio * angle) / sinAngle;

            return Normalize(new RotationValue(
                (from.X * fromWeight) + (to.X * toWeight),
                (from.Y * fromWeight) + (to.Y * toWeight),
                (from.Z * fromWeight) + (to.Z * toWeight),
                (from.W * fromWeight) + (to.W * toWeight)));
        }

        private static RotationValue Normalize(RotationValue value)
        {
            float lengthSquared = (value.X * value.X)
                + (value.Y * value.Y)
                + (value.Z * value.Z)
                + (value.W * value.W);

            if (lengthSquared <= 0.000001f)
            {
                return Identity;
            }

            float inverseLength = 1.0f / MathF.Sqrt(lengthSquared);
            return new RotationValue(
                value.X * inverseLength,
                value.Y * inverseLength,
                value.Z * inverseLength,
                value.W * inverseLength);
        }
    }
}
