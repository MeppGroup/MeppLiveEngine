using UdonSharp;
using UnityEngine;

/// <summary>
/// Inspectorで設定した位置キーフレームを保持し、指定時刻の位置を評価します。
/// 通信・ネットワーク同期は行いません。
/// </summary>
public class MleUdonPositionTimeline : UdonSharpBehaviour
{
    [SerializeField]
    private int targetId;

    [SerializeField]
    private float[] keyframeTimes;

    [SerializeField]
    private Vector3[] keyframePositions;

    public bool HasValidKeyframes()
    {
        return keyframeTimes != null
            && keyframePositions != null
            && keyframeTimes.Length > 0
            && keyframeTimes.Length == keyframePositions.Length;
    }

    public float GetEndTime()
    {
        if (!HasValidKeyframes())
        {
            return 0.0f;
        }

        return keyframeTimes[keyframeTimes.Length - 1];
    }

    public int GetTargetId()
    {
        return targetId;
    }

    public Vector3 EvaluatePosition(float time)
    {
        if (!HasValidKeyframes())
        {
            return Vector3.zero;
        }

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
