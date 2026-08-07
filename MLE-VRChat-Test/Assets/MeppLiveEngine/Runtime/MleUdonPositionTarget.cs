using UdonSharp;
using UnityEngine;

/// <summary>
/// MLEの位置・回転再生を受け取るワールド内オブジェクトです。
/// </summary>
public class MleUdonPositionTarget : UdonSharpBehaviour
{
    [SerializeField]
    private int targetId;

    [SerializeField]
    private Transform targetTransform;

    public void ApplyLocalPosition(Vector3 localPosition)
    {
        ResolveTarget().localPosition = localPosition;
    }

    public int GetTargetId()
    {
        return targetId;
    }

    public void ApplyLocalRotation(Quaternion localRotation)
    {
        ResolveTarget().localRotation = localRotation;
    }

    private Transform ResolveTarget()
    {
        if (targetTransform == null)
        {
            return transform;
        }

        return targetTransform;
    }
}
