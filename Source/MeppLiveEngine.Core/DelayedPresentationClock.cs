using System;

namespace MeppLiveEngine.Core
{
    /// <summary>
    /// 共通の同期時刻を基準に、指定した遅延後の演出再生時刻を計算します。
    /// このクラスは通信やUnity APIに依存しません。
    /// </summary>
    public sealed class DelayedPresentationClock
    {
        private readonly long showStartMilliseconds;
        private readonly long presentationDelayMilliseconds;

        /// <summary>
        /// 遅延再生時計を作成します。
        /// </summary>
        /// <param name="showStartMilliseconds">全インスタンスで共有するショー開始基準時刻です。</param>
        /// <param name="presentationDelayMilliseconds">開始前に確保する遅延時間です。</param>
        public DelayedPresentationClock(long showStartMilliseconds, long presentationDelayMilliseconds)
        {
            if (presentationDelayMilliseconds < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(presentationDelayMilliseconds));
            }

            this.showStartMilliseconds = showStartMilliseconds;
            this.presentationDelayMilliseconds = presentationDelayMilliseconds;
        }

        /// <summary>
        /// 全インスタンスで共有するショー開始基準時刻を取得します。
        /// </summary>
        public long ShowStartMilliseconds
        {
            get { return showStartMilliseconds; }
        }

        /// <summary>
        /// 表示を遅らせる時間を取得します。
        /// </summary>
        public long PresentationDelayMilliseconds
        {
            get { return presentationDelayMilliseconds; }
        }

        /// <summary>
        /// 現在の同期時刻から、表示すべきタイムライン時刻を求めます。
        /// 遅延時間がまだ経過していない場合はfalseを返します。
        /// </summary>
        /// <param name="synchronizedNowMilliseconds">単調増加に正規化された同期時刻です。</param>
        /// <param name="playbackMilliseconds">再生すべきタイムライン時刻です。</param>
        /// <returns>演出再生を開始できる場合はtrueです。</returns>
        public bool TryGetPlaybackMilliseconds(long synchronizedNowMilliseconds, out long playbackMilliseconds)
        {
            playbackMilliseconds = 0;

            if (synchronizedNowMilliseconds < showStartMilliseconds)
            {
                return false;
            }

            long elapsedMilliseconds = synchronizedNowMilliseconds - showStartMilliseconds;
            if (elapsedMilliseconds < presentationDelayMilliseconds)
            {
                return false;
            }

            playbackMilliseconds = elapsedMilliseconds - presentationDelayMilliseconds;
            return true;
        }
    }
}
