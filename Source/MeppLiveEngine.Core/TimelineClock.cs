namespace MeppLiveEngine.Core
{
    /// <summary>
    /// ライブタイムラインの再生時刻だけを管理するクラスです。
    /// Unity、VRChat、UdonSharpには依存しません。
    /// </summary>
    public sealed class TimelineClock
    {
        private float currentTime;
        private float playbackSpeed;
        private bool isPlaying;

        /// <summary>
        /// 新しいタイムラインクロックを作成します。
        /// </summary>
        public TimelineClock()
        {
            playbackSpeed = 1.0f;
        }

        /// <summary>
        /// 現在の再生位置を秒で取得します。
        /// </summary>
        public float CurrentTime
        {
            get { return currentTime; }
        }

        /// <summary>
        /// 再生速度を取得または設定します。負の値は停止扱いではなく、0に丸めます。
        /// </summary>
        public float PlaybackSpeed
        {
            get { return playbackSpeed; }
            set { playbackSpeed = value < 0.0f ? 0.0f : value; }
        }

        /// <summary>
        /// 再生中かどうかを取得します。
        /// </summary>
        public bool IsPlaying
        {
            get { return isPlaying; }
        }

        /// <summary>
        /// 現在の位置から再生を開始または再開します。
        /// </summary>
        public void Play()
        {
            isPlaying = true;
        }

        /// <summary>
        /// 現在の再生位置を保持したまま停止します。
        /// </summary>
        public void Pause()
        {
            isPlaying = false;
        }

        /// <summary>
        /// 再生を停止します。再生位置は変更しません。
        /// </summary>
        public void Stop()
        {
            isPlaying = false;
        }

        /// <summary>
        /// 再生位置を先頭に戻します。再生状態は変更しません。
        /// </summary>
        public void Reset()
        {
            currentTime = 0.0f;
        }

        /// <summary>
        /// 再生位置を指定した秒数へ移動します。
        /// </summary>
        /// <param name="seconds">移動先の再生位置です。負の値は0として扱います。</param>
        public void Seek(float seconds)
        {
            currentTime = seconds < 0.0f ? 0.0f : seconds;
        }

        /// <summary>
        /// 呼び出し側が供給した経過時間だけ再生位置を進めます。
        /// </summary>
        /// <param name="deltaTime">前回更新からの経過秒数です。</param>
        public void Update(float deltaTime)
        {
            if (!isPlaying || deltaTime <= 0.0f || playbackSpeed <= 0.0f)
            {
                return;
            }

            currentTime += deltaTime * playbackSpeed;
        }
    }
}
