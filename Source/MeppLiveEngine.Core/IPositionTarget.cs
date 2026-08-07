namespace MeppLiveEngine.Core
{
    /// <summary>
    /// 位置トラックの再生結果を受け取る対象の契約です。
    /// Unity用の実装は後からこの契約に適合させます。
    /// </summary>
    public interface IPositionTarget
    {
        int TargetId { get; }

        void ApplyPosition(PositionValue position);
    }
}
