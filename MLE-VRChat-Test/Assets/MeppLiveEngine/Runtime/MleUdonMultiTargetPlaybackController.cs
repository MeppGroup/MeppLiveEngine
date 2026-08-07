using UdonSharp;
using UnityEngine;

/// <summary>
/// 同一の再生時刻を使い、複数のワールド内オブジェクトへ
/// 位置と任意の回転タイムラインを適用する検証用コントローラーです。
/// 通信・ネットワーク同期は行いません。
/// </summary>
public class MleUdonMultiTargetPlaybackController : UdonSharpBehaviour
{
    [SerializeField]
    private MleUdonPositionTarget[] positionTargets;

    [SerializeField]
    private MleUdonPositionTimeline[] positionTimelines;

    [SerializeField]
    private MleUdonRotationTimeline[] rotationTimelines;

    [SerializeField]
    private bool playOnStart = true;

    [SerializeField]
    private float playbackSpeed = 1.0f;

    private float replayTime;
    private bool isPlaying;

    private void Start()
    {
        isPlaying = playOnStart;
        ApplyCurrentState();
    }

    private void Update()
    {
        if (!isPlaying || !HasValidPositionPlayback())
        {
            return;
        }

        if (playbackSpeed > 0.0f)
        {
            replayTime += Time.deltaTime * playbackSpeed;
        }

        ApplyCurrentState();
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
        ApplyCurrentState();
    }

    private bool HasValidPositionPlayback()
    {
        if (positionTargets == null || positionTimelines == null)
        {
            return false;
        }

        if (positionTargets.Length == 0 || positionTargets.Length != positionTimelines.Length)
        {
            return false;
        }

        if (rotationTimelines != null && rotationTimelines.Length != 0
            && rotationTimelines.Length != positionTargets.Length)
        {
            return false;
        }

        for (int index = 0; index < positionTargets.Length; index++)
        {
            if (positionTargets[index] == null || positionTimelines[index] == null)
            {
                return false;
            }

            if (!positionTimelines[index].HasValidKeyframes())
            {
                return false;
            }
        }

        return true;
    }

    private void ApplyCurrentState()
    {
        if (!HasValidPositionPlayback())
        {
            return;
        }

        for (int index = 0; index < positionTargets.Length; index++)
        {
            MleUdonPositionTarget currentTarget = positionTargets[index];
            MleUdonPositionTimeline currentPositionTimeline = positionTimelines[index];
            currentTarget.ApplyLocalPosition(currentPositionTimeline.EvaluatePosition(replayTime));

            if (rotationTimelines != null && rotationTimelines.Length != 0)
            {
                MleUdonRotationTimeline currentRotationTimeline = rotationTimelines[index];
                if (currentRotationTimeline != null && currentRotationTimeline.HasValidKeyframes())
                {
                    currentTarget.ApplyLocalRotation(currentRotationTimeline.EvaluateRotation(replayTime));
                }
            }
        }
    }
}
