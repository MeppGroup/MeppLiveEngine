namespace MeppLiveEngine.Core
{
    /// <summary>
    /// 回転トラックの評価結果を受け取る対象の抽象です。
    /// </summary>
    public interface IRotationTarget
    {
        int TargetId { get; }

        void ApplyRotation(RotationValue rotation);
    }
}
