using System;

namespace MeppLiveEngine.Core
{
    /// <summary>
    /// 回転トラックのTarget IDと、回転を受け取る対象を対応付けます。
    /// </summary>
    public sealed class RotationTargetBinder
    {
        private readonly IRotationTarget[] targets;

        public RotationTargetBinder(IRotationTarget[] targets)
        {
            if (targets == null || targets.Length == 0)
            {
                throw new ArgumentException("At least one rotation target is required.", nameof(targets));
            }

            ValidateTargets(targets);

            this.targets = new IRotationTarget[targets.Length];
            Array.Copy(targets, this.targets, targets.Length);
        }

        public bool TryApply(RotationTrack track, float time)
        {
            if (track == null)
            {
                throw new ArgumentNullException(nameof(track));
            }

            for (int index = 0; index < targets.Length; index++)
            {
                IRotationTarget target = targets[index];
                if (target.TargetId == track.TargetId)
                {
                    target.ApplyRotation(track.Evaluate(time));
                    return true;
                }
            }

            return false;
        }

        private static void ValidateTargets(IRotationTarget[] targets)
        {
            for (int index = 0; index < targets.Length; index++)
            {
                if (targets[index] == null)
                {
                    throw new ArgumentException("Rotation targets cannot contain null.", nameof(targets));
                }

                for (int otherIndex = 0; otherIndex < index; otherIndex++)
                {
                    if (targets[otherIndex].TargetId == targets[index].TargetId)
                    {
                        throw new ArgumentException("Rotation target IDs must be unique.", nameof(targets));
                    }
                }
            }
        }
    }
}
