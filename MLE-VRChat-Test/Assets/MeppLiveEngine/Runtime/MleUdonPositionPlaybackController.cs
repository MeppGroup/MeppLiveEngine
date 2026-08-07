using UdonSharp;
using UnityEngine;
using VRC.SDKBase;

/// <summary>
/// 再生時刻を進め、位置と任意の回転タイムラインを対象へ適用します。
/// 通信・ネットワーク同期は行いません。
/// </summary>
public class MleUdonPositionPlaybackController : UdonSharpBehaviour
{
    [SerializeField]
    private MleUdonPositionTarget positionTarget;

    [SerializeField]
    private MleUdonPositionTimeline positionTimeline;

    [SerializeField]
    private MleUdonRotationTimeline rotationTimeline;

    [SerializeField]
    private MleUdonPositionTarget[] additionalPositionTargets;

    [SerializeField]
    private MleUdonPositionTimeline[] additionalPositionTimelines;

    [SerializeField]
    private MleUdonRotationTimeline[] additionalRotationTimelines;

    [SerializeField]
    private bool useTargetIdBinding;

    [SerializeField]
    private MleUdonPositionTarget[] binderTargets;

    [SerializeField]
    private MleUdonPositionTimeline[] binderPositionTimelines;

    [SerializeField]
    private MleUdonRotationTimeline[] binderRotationTimelines;

    [SerializeField]
    private bool playOnStart = true;

    [SerializeField]
    private float playbackSpeed = 1.0f;

    [SerializeField]
    private bool loopPlayback;

    [Header("Delayed Presentation")]
    [SerializeField]
    private bool useSynchronizedDelayedPlayback;

    [SerializeField]
    private bool scheduleDelayFromWorldLoad = true;

    [SerializeField]
    [Min(0.0f)]
    private float presentationDelaySeconds = 20.0f;

    [SerializeField]
    private int synchronizedShowStartMilliseconds;

    private float replayTime;
    private bool isPlaying;
    private bool delayedPlaybackArmed;

    private void Start()
    {
        isPlaying = playOnStart;

        if (useSynchronizedDelayedPlayback)
        {
            delayedPlaybackArmed = true;

            if (scheduleDelayFromWorldLoad)
            {
                synchronizedShowStartMilliseconds = Networking.GetServerTimeInMilliseconds();
            }
        }

        ApplyCurrentState();
    }

    private void Update()
    {
        if (!isPlaying || !HasValidPositionPlayback())
        {
            return;
        }

        if (useSynchronizedDelayedPlayback)
        {
            UpdateDelayedPlayback();
            return;
        }

        if (playbackSpeed > 0.0f)
        {
            replayTime += Time.deltaTime * playbackSpeed;
            ApplyPlaybackEndBehavior();
        }

        ApplyCurrentState();
    }

    public void Play()
    {
        isPlaying = true;

        if (useSynchronizedDelayedPlayback && !delayedPlaybackArmed)
        {
            ScheduleDelayedPlaybackFromNow();
        }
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

    /// <summary>
    /// 現在のVRChat同期時刻を基準に、設定した遅延後の再生を予約します。
    /// この操作だけでは別インスタンスと開始時刻を共有しません。
    /// </summary>
    public void ScheduleDelayedPlaybackFromNow()
    {
        synchronizedShowStartMilliseconds = Networking.GetServerTimeInMilliseconds();
        delayedPlaybackArmed = true;
        replayTime = 0.0f;
        isPlaying = true;
        ApplyCurrentState();
    }

    /// <summary>
    /// 外部から共有されたVRChat同期時刻を使って遅延再生を予約します。
    /// 全インスタンスへ同じ値を渡すことで、同じタイムライン時刻を評価します。
    /// </summary>
    public void ScheduleDelayedPlaybackAt(int showStartMilliseconds)
    {
        useSynchronizedDelayedPlayback = true;
        scheduleDelayFromWorldLoad = false;
        synchronizedShowStartMilliseconds = showStartMilliseconds;
        delayedPlaybackArmed = true;
        replayTime = 0.0f;
        isPlaying = true;
        ApplyCurrentState();
    }

    /// <summary>
    /// 外部チャンクに含まれる共通開始時刻と遅延時間を使って再生を予約します。
    /// </summary>
    public void ScheduleDelayedPlaybackFromChunk(int showStartMilliseconds, int delayMilliseconds)
    {
        presentationDelaySeconds = Mathf.Max(0, delayMilliseconds) * 0.001f;
        ScheduleDelayedPlaybackAt(showStartMilliseconds);
    }

    private void UpdateDelayedPlayback()
    {
        if (!delayedPlaybackArmed)
        {
            return;
        }

        int elapsedMilliseconds = Networking.GetServerTimeInMilliseconds()
            - synchronizedShowStartMilliseconds;
        int delayMilliseconds = Mathf.RoundToInt(
            Mathf.Max(0.0f, presentationDelaySeconds) * 1000.0f);

        if (elapsedMilliseconds < delayMilliseconds)
        {
            return;
        }

        replayTime = (elapsedMilliseconds - delayMilliseconds) * 0.001f
            * Mathf.Max(0.0f, playbackSpeed);
        ApplyPlaybackEndBehavior();
        ApplyCurrentState();
    }

    private bool HasValidPositionPlayback()
    {
        if (useTargetIdBinding)
        {
            return HasValidTargetIdPlayback();
        }

        return positionTarget != null
            && positionTimeline != null
            && positionTimeline.HasValidKeyframes()
            && HasValidAdditionalPositionPlayback();
    }

    private bool HasValidTargetIdPlayback()
    {
        if (binderTargets == null || binderPositionTimelines == null)
        {
            return false;
        }

        if (binderTargets.Length == 0 || binderPositionTimelines.Length == 0)
        {
            return false;
        }

        if (!HasUniqueTargetIds() || !HasUniquePositionTimelineIds())
        {
            return false;
        }

        if (binderRotationTimelines != null && binderRotationTimelines.Length != 0
            && !HasUniqueRotationTimelineIds())
        {
            return false;
        }

        for (int index = 0; index < binderPositionTimelines.Length; index++)
        {
            MleUdonPositionTimeline currentTimeline = binderPositionTimelines[index];
            if (currentTimeline == null || !currentTimeline.HasValidKeyframes())
            {
                return false;
            }

            if (FindTarget(currentTimeline.GetTargetId()) == null)
            {
                return false;
            }
        }

        if (binderRotationTimelines == null)
        {
            return true;
        }

        for (int index = 0; index < binderRotationTimelines.Length; index++)
        {
            MleUdonRotationTimeline currentTimeline = binderRotationTimelines[index];
            if (currentTimeline == null || !currentTimeline.HasValidKeyframes())
            {
                return false;
            }

            if (FindTarget(currentTimeline.GetTargetId()) == null)
            {
                return false;
            }
        }

        return true;
    }

    private bool HasValidAdditionalPositionPlayback()
    {
        if (additionalPositionTargets == null && additionalPositionTimelines == null)
        {
            return true;
        }

        if (additionalPositionTargets == null || additionalPositionTimelines == null)
        {
            return false;
        }

        if (additionalPositionTargets.Length != additionalPositionTimelines.Length)
        {
            return false;
        }

        if (additionalRotationTimelines != null && additionalRotationTimelines.Length != 0
            && additionalRotationTimelines.Length != additionalPositionTargets.Length)
        {
            return false;
        }

        for (int index = 0; index < additionalPositionTargets.Length; index++)
        {
            if (additionalPositionTargets[index] == null || additionalPositionTimelines[index] == null)
            {
                return false;
            }

            if (!additionalPositionTimelines[index].HasValidKeyframes())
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

        if (useTargetIdBinding)
        {
            ApplyTargetIdState();
            return;
        }

        positionTarget.ApplyLocalPosition(positionTimeline.EvaluatePosition(replayTime));

        if (rotationTimeline != null && rotationTimeline.HasValidKeyframes())
        {
            positionTarget.ApplyLocalRotation(rotationTimeline.EvaluateRotation(replayTime));
        }

        if (additionalPositionTargets == null || additionalPositionTimelines == null)
        {
            return;
        }

        for (int index = 0; index < additionalPositionTargets.Length; index++)
        {
            MleUdonPositionTarget currentTarget = additionalPositionTargets[index];
            MleUdonPositionTimeline currentPositionTimeline = additionalPositionTimelines[index];
            currentTarget.ApplyLocalPosition(currentPositionTimeline.EvaluatePosition(replayTime));

            if (additionalRotationTimelines != null && additionalRotationTimelines.Length != 0)
            {
                MleUdonRotationTimeline currentRotationTimeline = additionalRotationTimelines[index];
                if (currentRotationTimeline != null && currentRotationTimeline.HasValidKeyframes())
                {
                    currentTarget.ApplyLocalRotation(currentRotationTimeline.EvaluateRotation(replayTime));
                }
            }
        }
    }

    private void ApplyPlaybackEndBehavior()
    {
        float playbackDuration = GetPlaybackDuration();
        if (playbackDuration <= 0.0f || replayTime < playbackDuration)
        {
            return;
        }

        if (loopPlayback)
        {
            replayTime = replayTime % playbackDuration;
            return;
        }

        replayTime = playbackDuration;
        isPlaying = false;
    }

    private float GetPlaybackDuration()
    {
        if (useTargetIdBinding)
        {
            return GetTargetIdPlaybackDuration();
        }

        float duration = positionTimeline.GetEndTime();

        if (rotationTimeline != null && rotationTimeline.HasValidKeyframes())
        {
            duration = Mathf.Max(duration, rotationTimeline.GetEndTime());
        }

        if (additionalPositionTimelines == null)
        {
            return duration;
        }

        for (int index = 0; index < additionalPositionTimelines.Length; index++)
        {
            duration = Mathf.Max(duration, additionalPositionTimelines[index].GetEndTime());

            if (additionalRotationTimelines != null && additionalRotationTimelines.Length != 0)
            {
                MleUdonRotationTimeline currentRotationTimeline = additionalRotationTimelines[index];
                if (currentRotationTimeline != null && currentRotationTimeline.HasValidKeyframes())
                {
                    duration = Mathf.Max(duration, currentRotationTimeline.GetEndTime());
                }
            }
        }

        return duration;
    }

    private void ApplyTargetIdState()
    {
        for (int index = 0; index < binderPositionTimelines.Length; index++)
        {
            MleUdonPositionTimeline currentTimeline = binderPositionTimelines[index];
            MleUdonPositionTarget currentTarget = FindTarget(currentTimeline.GetTargetId());
            currentTarget.ApplyLocalPosition(currentTimeline.EvaluatePosition(replayTime));
        }

        if (binderRotationTimelines == null)
        {
            return;
        }

        for (int index = 0; index < binderRotationTimelines.Length; index++)
        {
            MleUdonRotationTimeline currentTimeline = binderRotationTimelines[index];
            MleUdonPositionTarget currentTarget = FindTarget(currentTimeline.GetTargetId());
            currentTarget.ApplyLocalRotation(currentTimeline.EvaluateRotation(replayTime));
        }
    }

    private float GetTargetIdPlaybackDuration()
    {
        float duration = 0.0f;

        for (int index = 0; index < binderPositionTimelines.Length; index++)
        {
            duration = Mathf.Max(duration, binderPositionTimelines[index].GetEndTime());
        }

        if (binderRotationTimelines == null)
        {
            return duration;
        }

        for (int index = 0; index < binderRotationTimelines.Length; index++)
        {
            duration = Mathf.Max(duration, binderRotationTimelines[index].GetEndTime());
        }

        return duration;
    }

    private MleUdonPositionTarget FindTarget(int targetId)
    {
        for (int index = 0; index < binderTargets.Length; index++)
        {
            MleUdonPositionTarget currentTarget = binderTargets[index];
            if (currentTarget != null && currentTarget.GetTargetId() == targetId)
            {
                return currentTarget;
            }
        }

        return null;
    }

    private bool HasUniqueTargetIds()
    {
        for (int index = 0; index < binderTargets.Length; index++)
        {
            if (binderTargets[index] == null)
            {
                return false;
            }

            for (int otherIndex = 0; otherIndex < index; otherIndex++)
            {
                if (binderTargets[otherIndex].GetTargetId() == binderTargets[index].GetTargetId())
                {
                    return false;
                }
            }
        }

        return true;
    }

    private bool HasUniquePositionTimelineIds()
    {
        for (int index = 0; index < binderPositionTimelines.Length; index++)
        {
            if (binderPositionTimelines[index] == null)
            {
                return false;
            }

            for (int otherIndex = 0; otherIndex < index; otherIndex++)
            {
                if (binderPositionTimelines[otherIndex].GetTargetId()
                    == binderPositionTimelines[index].GetTargetId())
                {
                    return false;
                }
            }
        }

        return true;
    }

    private bool HasUniqueRotationTimelineIds()
    {
        for (int index = 0; index < binderRotationTimelines.Length; index++)
        {
            if (binderRotationTimelines[index] == null)
            {
                return false;
            }

            for (int otherIndex = 0; otherIndex < index; otherIndex++)
            {
                if (binderRotationTimelines[otherIndex].GetTargetId()
                    == binderRotationTimelines[index].GetTargetId())
                {
                    return false;
                }
            }
        }

        return true;
    }
}
