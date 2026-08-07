using UdonSharp;
using UnityEngine;

/// <summary>
/// Inspectorで設定した位置キーフレームをローカル再生する試験用コントローラーです。
/// 通信・ネットワーク同期は行いません。
/// </summary>
public class MlePositionPlaybackController : UdonSharpBehaviour
{
    [SerializeField]
    private MlePositionTarget positionTarget;

    [SerializeField]
    private float[] keyframeTimes;

    [SerializeField]
    private Vector3[] keyframePositions;

    [SerializeField]
    private bool playOnStart = true;

    [SerializeField]
    private float playbackSpeed = 1.0f;

    private float replayTime;
    private bool isPlaying;

    private void Start()
    {
        isPlaying = playOnStart;
        ApplyCurrentPosition();
    }

    private void Update()
    {
        if (!isPlaying || !HasValidKeyframes())
        {
            return;
        }

        if (playbackSpeed > 0.0f)
        {
            replayTime += Time.deltaTime * playbackSpeed;
        }

        ApplyCurrentPosition();
    }

    public void Play()
    {
        isPlaying = true;
    }

    public void Pause()
    {
        isPlaying = false;
    }

    public void ResetPlayback()
    {
        replayTime = 0.0f;
        ApplyCurrentPosition();
    }

    private void ApplyCurrentPosition()
    {
        if (positionTarget == null || !HasValidKeyframes())
        {
            return;
        }

        positionTarget.ApplyLocalPosition(EvaluatePosition(replayTime));
    }

    private bool HasValidKeyframes()
    {
        return keyframeTimes != null
            && keyframePositions != null
            && keyframeTimes.Length > 0
            && keyframeTimes.Length == keyframePositions.Length;
    }

    private Vector3 EvaluatePosition(float time)
    {
        if (time <= keyframeTimes[0])
        {
            return keyframePositions[0];
        }

        int lastIndex = keyframeTimes.Length - 1;
        if (time >= keyframeTimes[lastIndex])
        {
            return keyframePositions[lastIndex];
        }

        for (int index = 0; index < lastIndex; index++)
        {
            float fromTime = keyframeTimes[index];
            float toTime = keyframeTimes[index + 1];

            if (time <= toTime)
            {
                float duration = toTime - fromTime;
                if (duration <= 0.0f)
                {
                    return keyframePositions[index + 1];
                }

                float ratio = (time - fromTime) / duration;
                return Vector3.Lerp(keyframePositions[index], keyframePositions[index + 1], ratio);
            }
        }

        return keyframePositions[lastIndex];
    }
}
