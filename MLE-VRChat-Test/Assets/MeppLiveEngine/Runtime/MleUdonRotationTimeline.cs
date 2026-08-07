using UdonSharp;
using UnityEngine;

/// <summary>
/// Inspectorで設定した回転キーフレームを保持し、指定時刻の回転を評価します。
/// 通信・ネットワーク同期は行いません。
/// </summary>
public class MleUdonRotationTimeline : UdonSharpBehaviour
{
    [SerializeField]
    private int targetId;

    [SerializeField]
    private float[] keyframeTimes;

    [SerializeField]
    private Vector3[] keyframeEulerAngles;

    public bool HasValidKeyframes()
    {
        return keyframeTimes != null
            && keyframeEulerAngles != null
            && keyframeTimes.Length > 0
            && keyframeTimes.Length == keyframeEulerAngles.Length;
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

    public Quaternion EvaluateRotation(float time)
    {
        if (!HasValidKeyframes())
        {
            return Quaternion.identity;
        }

        if (time <= keyframeTimes[0])
        {
            return Quaternion.Euler(keyframeEulerAngles[0]);
        }

        int lastIndex = keyframeTimes.Length - 1;
        if (time >= keyframeTimes[lastIndex])
        {
            return Quaternion.Euler(keyframeEulerAngles[lastIndex]);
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
                    return Quaternion.Euler(keyframeEulerAngles[index + 1]);
                }

                float ratio = (time - fromTime) / duration;
                Quaternion fromRotation = Quaternion.Euler(keyframeEulerAngles[index]);
                Quaternion toRotation = Quaternion.Euler(keyframeEulerAngles[index + 1]);
                return Quaternion.Lerp(fromRotation, toRotation, ratio);
            }
        }

        return Quaternion.Euler(keyframeEulerAngles[lastIndex]);
    }
}
