using UdonSharp;
using UnityEngine;

/// <summary>
/// MLEの位置再生を受け取るワールド内オブジェクトです。
/// </summary>
public class MlePositionTarget : UdonSharpBehaviour
{
    [SerializeField]
    private int targetId = 1;

    [SerializeField]
    private Transform targetTransform;

    /// <summary>
    /// ローカル座標をワールド内オブジェクトへ適用します。
    /// </summary>
    public void ApplyLocalPosition(Vector3 localPosition)
    {
        Transform resolvedTarget = targetTransform;
        if (resolvedTarget == null)
        {
            resolvedTarget = transform;
        }

        resolvedTarget.localPosition = localPosition;
    }
}
