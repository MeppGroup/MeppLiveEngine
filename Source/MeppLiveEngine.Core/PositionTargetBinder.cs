using System;

namespace MeppLiveEngine.Core
{
    /// <summary>
    /// トラックの対象IDと位置を受け取る実オブジェクトを対応付けます。
    /// </summary>
    public sealed class PositionTargetBinder
    {
        private readonly IPositionTarget[] targets;

        public PositionTargetBinder(IPositionTarget[] targets)
        {
            if (targets == null || targets.Length == 0)
            {
                throw new ArgumentException("少なくとも1つの対象が必要です。", nameof(targets));
            }

            ValidateTargets(targets);

            this.targets = new IPositionTarget[targets.Length];
            Array.Copy(targets, this.targets, targets.Length);
        }

        /// <summary>
        /// トラックを指定時刻で評価し、対応する対象へ適用します。
        /// 対象が未登録の場合は何も変更せずfalseを返します。
        /// </summary>
        public bool TryApply(PositionTrack track, float time)
        {
            if (track == null)
            {
                throw new ArgumentNullException(nameof(track));
            }

            for (int index = 0; index < targets.Length; index++)
            {
                IPositionTarget target = targets[index];
                if (target.TargetId == track.TargetId)
                {
                    target.ApplyPosition(track.Evaluate(time));
                    return true;
                }
            }

            return false;
        }

        private static void ValidateTargets(IPositionTarget[] targets)
        {
            for (int index = 0; index < targets.Length; index++)
            {
                if (targets[index] == null)
                {
                    throw new ArgumentException("対象にnullは使えません。", nameof(targets));
                }

                for (int otherIndex = 0; otherIndex < index; otherIndex++)
                {
                    if (targets[otherIndex].TargetId == targets[index].TargetId)
                    {
                        throw new ArgumentException("対象IDは重複できません。", nameof(targets));
                    }
                }
            }
        }
    }
}
