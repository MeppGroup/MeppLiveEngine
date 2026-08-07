using System;
using UdonSharp;
using UnityEngine;
using VRC.SDK3.Data;
using VRC.SDK3.StringLoading;
using VRC.SDKBase;
using VRC.Udon;
using VRC.Udon.Common.Interfaces;

/// <summary>
/// MLE の表示Window JSONを検証し、Protocol v2では姿勢を直接再生します。
/// Protocol v1はローカル回帰試験用として互換動作を残します。
/// </summary>
[UdonBehaviourSyncMode(BehaviourSyncMode.NoVariableSync)]
public class MleUdonPresentationChunkReceiver : UdonSharpBehaviour
{
    private const int LegacyVersion = 1;
    private const int DirectPlaybackVersion = 2;
    private const int MaximumFrameCount = 800;
    private const int RequiredTargetCount = 2;
    private const int MaximumStreamIdLength = 128;
    private const double MaximumSafeJsonInteger = 9007199254740991.0;
    private const float MinimumQuaternionSquaredMagnitude = 0.000001f;
    private const string LegacyRegressionJson =
        "{\"version\":1,\"streamId\":\"mle-v1-regression\",\"showStartMs\":0,\"delayMs\":3000,\"sequence\":0,\"frameTimes\":[0,1],\"targetIds\":[1,2],\"positions\":[0,0,0,0,0,0,0,0,0,0,0,0],\"rotations\":[0,0,0,1,0,0,0,1,0,0,0,1,0,0,0,1]}";

    [SerializeField]
    private MleUdonPositionPlaybackController playbackController;

    [SerializeField]
    private MleUdonPositionTarget[] binderTargets;

    [SerializeField]
    private bool parseOnStart = true;

    [SerializeField]
    private bool loadRemoteOnStart;

    [SerializeField]
    private VRCUrl remotePresentationUrl;

    [SerializeField]
    private bool runLegacyRegressionBeforeInitialJson;

    [SerializeField]
    private bool useCurrentNetworkTimeForLocalTest = true;

    [SerializeField]
    [Min(0.0f)]
    private float localTestLeadSeconds = 1.0f;

    [SerializeField]
    [TextArea(6, 16)]
    private string initialJson = "{\"version\":2,\"streamId\":\"mle-gate1-local\",\"generation\":1,\"sequence\":0,\"presentationStartUnixMs\":0,\"frameTimesMs\":[0,1000,2000],\"targetIds\":[1,2],\"positions\":[0,0,0,0,0,0,2,0,0,0,1,0,0,0,0,0,0,2],\"rotations\":[0,0,0,1,0,0,0,1,0,0.7071068,0,0.7071068,0,0,0.7071068,0.7071068,0,0,0,1,0,0,0,1],\"isFinal\":true}";

    private int loadedVersion;
    private string streamId;
    private int generation;
    private int sequence;
    private double presentationStartUnixMilliseconds;
    private bool isFinalWindow;
    private int[] frameTimesMilliseconds;
    private int[] targetIds;
    private Vector3[] positions;
    private Quaternion[] rotations;
    private MleUdonPositionTarget[] resolvedTargets;
    private bool hasValidChunk;
    private bool directPlaybackActive;
    private bool activeWindowUsesSharedUtcClock;
    private bool loadingRemoteCandidate;
    private bool remoteFetchAttempted;
    private bool presentationStartLogged;
    private float localPresentationStartTime;
    private int currentFrameIndex;

    private void Start()
    {
        if (parseOnStart)
        {
            SendCustomEventDelayedFrames(
                loadRemoteOnStart
                    ? nameof(LoadRemotePresentation)
                    : nameof(LoadInitialJson),
                1);
        }
    }

    private void Update()
    {
        if (!directPlaybackActive)
        {
            return;
        }

        double playbackMilliseconds;
        if (activeWindowUsesSharedUtcClock)
        {
            double networkUnixMilliseconds = GetNetworkUnixMilliseconds();
            playbackMilliseconds = networkUnixMilliseconds - presentationStartUnixMilliseconds;
            if (playbackMilliseconds >= 0.0 && !presentationStartLogged)
            {
                presentationStartLogged = true;
                Debug.Log(
                    "MLE presentation started: stream=" + streamId
                    + " generation=" + generation
                    + " sequence=" + sequence
                    + " scheduledUnixMs=" + presentationStartUnixMilliseconds
                    + " actualUnixMs=" + networkUnixMilliseconds
                    + " startOffsetMs=" + playbackMilliseconds);
            }
        }
        else
        {
            if (!useCurrentNetworkTimeForLocalTest)
            {
                return;
            }

            playbackMilliseconds = (Time.time - localPresentationStartTime) * 1000.0;
        }

        if (playbackMilliseconds < 0.0)
        {
            return;
        }

        ApplyDirectPose((float)playbackMilliseconds);
    }

    /// <summary>
    /// Inspectorで設定された固定URLを、Gate 2では1回だけ取得します。
    /// </summary>
    public void LoadRemotePresentation()
    {
        if (remoteFetchAttempted)
        {
            Debug.LogWarning("MLE remote presentation fetch was already attempted.");
            return;
        }

        remoteFetchAttempted = true;
        if (remotePresentationUrl == null
            || string.IsNullOrEmpty(remotePresentationUrl.Get()))
        {
            Debug.LogError("MLE remote presentation URL is not configured.");
            return;
        }

        Debug.Log("MLE remote presentation fetch started: " + remotePresentationUrl.Get());
        VRCStringDownloader.LoadUrl(
            remotePresentationUrl,
            (IUdonEventReceiver)this);
    }

    public override void OnStringLoadSuccess(IVRCStringDownload result)
    {
        loadingRemoteCandidate = true;
        bool loaded = TryLoadPresentationJson(result.Result);
        loadingRemoteCandidate = false;

        if (!loaded)
        {
            Debug.LogError("MLE remote presentation JSON was rejected.");
            return;
        }

        Debug.Log("MLE remote presentation fetch succeeded.");
    }

    public override void OnStringLoadError(IVRCStringDownload result)
    {
        loadingRemoteCandidate = false;
        Debug.LogError(
            "MLE remote presentation fetch failed: code=" + result.ErrorCode
            + " error=" + result.Error);
    }

    public void LoadInitialJson()
    {
        if (runLegacyRegressionBeforeInitialJson)
        {
            bool legacyRegressionPassed = TryLoadPresentationJson(LegacyRegressionJson);
            if (playbackController != null)
            {
                // v2失敗時に旧Timelineが動いて成功に見える偽陽性を防ぎます。
                playbackController.Pause();
            }

            if (!legacyRegressionPassed)
            {
                Debug.LogError("MLE Protocol v1 regression JSON could not be loaded.");
                return;
            }
        }

        if (!TryLoadPresentationJson(initialJson))
        {
            Debug.LogError("MLE presentation JSON could not be loaded.");
        }
    }

    public bool TryLoadPresentationJson(string json)
    {
        if (!VRCJson.TryDeserializeFromJson(json, out DataToken rootToken)
            || rootToken.TokenType != TokenType.DataDictionary)
        {
            return false;
        }

        DataDictionary root = rootToken.DataDictionary;
        if (!TryReadInteger(root, "version", out int version))
        {
            return false;
        }

        if (version == LegacyVersion)
        {
            if (loadingRemoteCandidate)
            {
                // 外部配信は絶対UTC時刻を持つProtocol v2だけを許可します。
                return false;
            }

            return TryLoadLegacyPresentation(root);
        }

        if (version == DirectPlaybackVersion)
        {
            return TryLoadDirectPresentation(root);
        }

        return false;
    }

    public bool HasValidChunk()
    {
        return hasValidChunk;
    }

    public string GetStreamId()
    {
        return streamId;
    }

    public int GetSequence()
    {
        return sequence;
    }

    public int GetFrameCount()
    {
        return frameTimesMilliseconds == null ? 0 : frameTimesMilliseconds.Length;
    }

    public int GetTargetCount()
    {
        return targetIds == null ? 0 : targetIds.Length;
    }

    private bool TryLoadLegacyPresentation(DataDictionary root)
    {
        if (!TryReadString(root, "streamId", out string parsedStreamId)
            || !TryReadInteger(root, "showStartMs", out int parsedShowStartMilliseconds)
            || !TryReadInteger(root, "delayMs", out int parsedDelayMilliseconds)
            || parsedDelayMilliseconds < 0
            || !TryReadInteger(root, "sequence", out int parsedSequence)
            || parsedSequence < 0
            || !TryReadList(root, "frameTimes", out DataList frameTimeList)
            || !TryReadList(root, "targetIds", out DataList targetIdList)
            || !TryReadList(root, "positions", out DataList positionList)
            || !TryReadList(root, "rotations", out DataList rotationList))
        {
            return false;
        }

        int frameCount = frameTimeList.Count;
        int targetCount = targetIdList.Count;
        if (frameCount <= 0 || targetCount <= 0)
        {
            return false;
        }

        int sampleCount = frameCount * targetCount;
        if (positionList.Count != sampleCount * 3 || rotationList.Count != sampleCount * 4)
        {
            return false;
        }

        float[] parsedFrameTimes = new float[frameCount];
        int[] parsedTargetIds = new int[targetCount];
        Vector3[] parsedPositions = new Vector3[sampleCount];
        Quaternion[] parsedRotations = new Quaternion[sampleCount];
        if (!TryReadLegacyFrameTimes(frameTimeList, parsedFrameTimes)
            || !TryReadTargetIds(targetIdList, parsedTargetIds)
            || !TryReadPositions(positionList, parsedPositions)
            || !TryReadRotations(rotationList, parsedRotations))
        {
            return false;
        }

        loadedVersion = LegacyVersion;
        streamId = parsedStreamId;
        generation = 0;
        sequence = parsedSequence;
        presentationStartUnixMilliseconds = 0.0;
        isFinalWindow = true;
        frameTimesMilliseconds = ConvertSecondsToMilliseconds(parsedFrameTimes);
        targetIds = parsedTargetIds;
        positions = parsedPositions;
        rotations = parsedRotations;
        resolvedTargets = null;
        directPlaybackActive = false;
        hasValidChunk = true;

        int showStartMilliseconds = useCurrentNetworkTimeForLocalTest
            ? Networking.GetServerTimeInMilliseconds()
            : parsedShowStartMilliseconds;
        if (playbackController != null)
        {
            playbackController.ScheduleDelayedPlaybackFromChunk(
                showStartMilliseconds,
                parsedDelayMilliseconds);
        }

        LogLoadedWindow();
        return true;
    }

    private bool TryLoadDirectPresentation(DataDictionary root)
    {
        if (!TryReadString(root, "streamId", out string parsedStreamId)
            || parsedStreamId.Length > MaximumStreamIdLength
            || !TryReadInteger(root, "generation", out int parsedGeneration)
            || parsedGeneration < 0
            || !TryReadInteger(root, "sequence", out int parsedSequence)
            || parsedSequence < 0
            || !TryReadSafeJsonInteger(root, "presentationStartUnixMs", out double parsedStartMilliseconds)
            || parsedStartMilliseconds < 0.0
            || !TryReadList(root, "frameTimesMs", out DataList frameTimeList)
            || !TryReadList(root, "targetIds", out DataList targetIdList)
            || !TryReadList(root, "positions", out DataList positionList)
            || !TryReadList(root, "rotations", out DataList rotationList)
            || !TryReadBoolean(root, "isFinal", out bool parsedIsFinal))
        {
            return false;
        }

        int frameCount = frameTimeList.Count;
        int targetCount = targetIdList.Count;
        if (frameCount <= 0 || frameCount > MaximumFrameCount
            || targetCount != RequiredTargetCount)
        {
            return false;
        }

        int sampleCount = frameCount * targetCount;
        if (positionList.Count != sampleCount * 3 || rotationList.Count != sampleCount * 4)
        {
            return false;
        }

        int[] parsedFrameTimes = new int[frameCount];
        int[] parsedTargetIds = new int[targetCount];
        Vector3[] parsedPositions = new Vector3[sampleCount];
        Quaternion[] parsedRotations = new Quaternion[sampleCount];
        if (!TryReadFrameTimesMilliseconds(frameTimeList, parsedFrameTimes)
            || !TryReadTargetIds(targetIdList, parsedTargetIds)
            || !TryReadPositions(positionList, parsedPositions)
            || !TryReadRotations(rotationList, parsedRotations)
            || !TryResolveTargets(parsedTargetIds, out MleUdonPositionTarget[] parsedTargets))
        {
            return false;
        }

        loadedVersion = DirectPlaybackVersion;
        streamId = parsedStreamId;
        generation = parsedGeneration;
        sequence = parsedSequence;
        presentationStartUnixMilliseconds = parsedStartMilliseconds;
        isFinalWindow = parsedIsFinal;
        frameTimesMilliseconds = parsedFrameTimes;
        targetIds = parsedTargetIds;
        positions = parsedPositions;
        rotations = parsedRotations;
        resolvedTargets = parsedTargets;
        currentFrameIndex = 0;
        hasValidChunk = true;
        activeWindowUsesSharedUtcClock = loadingRemoteCandidate;
        directPlaybackActive = activeWindowUsesSharedUtcClock
            || useCurrentNetworkTimeForLocalTest;
        presentationStartLogged = false;
        localPresentationStartTime = Time.time + Mathf.Max(0.0f, localTestLeadSeconds);

        if (playbackController != null)
        {
            playbackController.Pause();
        }

        if (!activeWindowUsesSharedUtcClock)
        {
            ApplyDirectFrame(0);
        }

        if (!activeWindowUsesSharedUtcClock && !useCurrentNetworkTimeForLocalTest)
        {
            Debug.LogWarning(
                "MLE Protocol v2 was loaded, but the shared UTC clock is intentionally disabled until Gate 2.");
        }

        LogLoadedWindow();
        return true;
    }

    private double GetNetworkUnixMilliseconds()
    {
        return new DateTimeOffset(Networking.GetNetworkDateTime())
            .ToUnixTimeMilliseconds();
    }

    private void ApplyDirectPose(float playbackMilliseconds)
    {
        int lastFrameIndex = frameTimesMilliseconds.Length - 1;
        if (lastFrameIndex <= 0 || playbackMilliseconds >= frameTimesMilliseconds[lastFrameIndex])
        {
            ApplyDirectFrame(lastFrameIndex);
            directPlaybackActive = false;
            return;
        }

        if (playbackMilliseconds <= frameTimesMilliseconds[0])
        {
            ApplyDirectFrame(0);
            return;
        }

        while (currentFrameIndex < lastFrameIndex - 1
            && playbackMilliseconds >= frameTimesMilliseconds[currentFrameIndex + 1])
        {
            currentFrameIndex++;
        }

        int nextFrameIndex = currentFrameIndex + 1;
        float frameStart = frameTimesMilliseconds[currentFrameIndex];
        float frameEnd = frameTimesMilliseconds[nextFrameIndex];
        float interpolation = Mathf.Clamp01(
            (playbackMilliseconds - frameStart) / (frameEnd - frameStart));

        int targetCount = resolvedTargets.Length;
        for (int targetIndex = 0; targetIndex < targetCount; targetIndex++)
        {
            int currentSampleIndex = currentFrameIndex * targetCount + targetIndex;
            int nextSampleIndex = nextFrameIndex * targetCount + targetIndex;
            MleUdonPositionTarget target = resolvedTargets[targetIndex];
            target.ApplyLocalPosition(Vector3.Lerp(
                positions[currentSampleIndex],
                positions[nextSampleIndex],
                interpolation));
            target.ApplyLocalRotation(Quaternion.Slerp(
                rotations[currentSampleIndex],
                rotations[nextSampleIndex],
                interpolation));
        }
    }

    private void ApplyDirectFrame(int frameIndex)
    {
        int targetCount = resolvedTargets.Length;
        for (int targetIndex = 0; targetIndex < targetCount; targetIndex++)
        {
            int sampleIndex = frameIndex * targetCount + targetIndex;
            resolvedTargets[targetIndex].ApplyLocalPosition(positions[sampleIndex]);
            resolvedTargets[targetIndex].ApplyLocalRotation(rotations[sampleIndex]);
        }
    }

    private bool TryResolveTargets(
        int[] parsedTargetIds,
        out MleUdonPositionTarget[] parsedTargets)
    {
        parsedTargets = null;
        if (binderTargets == null || binderTargets.Length == 0)
        {
            return false;
        }

        MleUdonPositionTarget[] candidates =
            new MleUdonPositionTarget[parsedTargetIds.Length];
        for (int index = 0; index < parsedTargetIds.Length; index++)
        {
            candidates[index] = FindBoundTarget(parsedTargetIds[index]);
            if (candidates[index] == null)
            {
                return false;
            }
        }

        parsedTargets = candidates;
        return true;
    }

    private MleUdonPositionTarget FindBoundTarget(int targetId)
    {
        for (int index = 0; index < binderTargets.Length; index++)
        {
            MleUdonPositionTarget candidate = binderTargets[index];
            if (candidate != null && candidate.GetTargetId() == targetId)
            {
                return candidate;
            }
        }

        return null;
    }

    private int[] ConvertSecondsToMilliseconds(float[] seconds)
    {
        int[] milliseconds = new int[seconds.Length];
        for (int index = 0; index < seconds.Length; index++)
        {
            milliseconds[index] = Mathf.RoundToInt(seconds[index] * 1000.0f);
        }

        return milliseconds;
    }

    private bool TryReadLegacyFrameTimes(DataList values, float[] destination)
    {
        float previousTime = -1.0f;
        for (int index = 0; index < destination.Length; index++)
        {
            if (!TryReadNumber(values, index, out double value)
                || value < 0.0
                || (index > 0 && value <= previousTime))
            {
                return false;
            }

            destination[index] = (float)value;
            previousTime = destination[index];
        }

        return true;
    }

    private bool TryReadFrameTimesMilliseconds(DataList values, int[] destination)
    {
        int previousTime = -1;
        for (int index = 0; index < destination.Length; index++)
        {
            if (!TryReadNumber(values, index, out double value)
                || value < 0.0
                || value > int.MaxValue)
            {
                return false;
            }

            int integerValue = (int)value;
            if (value != integerValue
                || (index == 0 && integerValue != 0)
                || (index > 0 && integerValue <= previousTime))
            {
                return false;
            }

            destination[index] = integerValue;
            previousTime = integerValue;
        }

        return true;
    }

    private bool TryReadTargetIds(DataList values, int[] destination)
    {
        for (int index = 0; index < destination.Length; index++)
        {
            if (!TryReadNumber(values, index, out double value)
                || value < 0.0
                || value > int.MaxValue)
            {
                return false;
            }

            int integerValue = (int)value;
            if (value != integerValue)
            {
                return false;
            }

            destination[index] = integerValue;
            for (int otherIndex = 0; otherIndex < index; otherIndex++)
            {
                if (destination[otherIndex] == destination[index])
                {
                    return false;
                }
            }
        }

        return true;
    }

    private bool TryReadPositions(DataList values, Vector3[] destination)
    {
        for (int sampleIndex = 0; sampleIndex < destination.Length; sampleIndex++)
        {
            int valueIndex = sampleIndex * 3;
            if (!TryReadNumber(values, valueIndex, out double x)
                || !TryReadNumber(values, valueIndex + 1, out double y)
                || !TryReadNumber(values, valueIndex + 2, out double z))
            {
                return false;
            }

            destination[sampleIndex] = new Vector3((float)x, (float)y, (float)z);
        }

        return true;
    }

    private bool TryReadRotations(DataList values, Quaternion[] destination)
    {
        for (int sampleIndex = 0; sampleIndex < destination.Length; sampleIndex++)
        {
            int valueIndex = sampleIndex * 4;
            if (!TryReadNumber(values, valueIndex, out double x)
                || !TryReadNumber(values, valueIndex + 1, out double y)
                || !TryReadNumber(values, valueIndex + 2, out double z)
                || !TryReadNumber(values, valueIndex + 3, out double w))
            {
                return false;
            }

            float quaternionX = (float)x;
            float quaternionY = (float)y;
            float quaternionZ = (float)z;
            float quaternionW = (float)w;
            float squaredMagnitude = quaternionX * quaternionX
                + quaternionY * quaternionY
                + quaternionZ * quaternionZ
                + quaternionW * quaternionW;
            if (squaredMagnitude < MinimumQuaternionSquaredMagnitude
                || squaredMagnitude > float.MaxValue)
            {
                return false;
            }

            float inverseMagnitude = 1.0f / Mathf.Sqrt(squaredMagnitude);
            destination[sampleIndex] = new Quaternion(
                quaternionX * inverseMagnitude,
                quaternionY * inverseMagnitude,
                quaternionZ * inverseMagnitude,
                quaternionW * inverseMagnitude);
        }

        return true;
    }

    private bool TryReadInteger(DataDictionary root, string key, out int value)
    {
        value = 0;
        if (!root.TryGetValue(key, TokenType.Double, out DataToken token)
            || token.Double < int.MinValue
            || token.Double > int.MaxValue)
        {
            return false;
        }

        int integerValue = (int)token.Double;
        if (token.Double != integerValue)
        {
            return false;
        }

        value = integerValue;
        return true;
    }

    private bool TryReadSafeJsonInteger(
        DataDictionary root,
        string key,
        out double value)
    {
        value = 0.0;
        if (!root.TryGetValue(key, TokenType.Double, out DataToken token)
            || token.Double < -MaximumSafeJsonInteger
            || token.Double > MaximumSafeJsonInteger
            || token.Double != System.Math.Floor(token.Double))
        {
            return false;
        }

        value = token.Double;
        return true;
    }

    private bool TryReadBoolean(DataDictionary root, string key, out bool value)
    {
        value = false;
        if (!root.TryGetValue(key, TokenType.Boolean, out DataToken token))
        {
            return false;
        }

        value = token.Boolean;
        return true;
    }

    private bool TryReadString(DataDictionary root, string key, out string value)
    {
        value = "";
        if (!root.TryGetValue(key, TokenType.String, out DataToken token)
            || token.String == null
            || token.String.Length == 0)
        {
            return false;
        }

        value = token.String;
        return true;
    }

    private bool TryReadList(DataDictionary root, string key, out DataList value)
    {
        value = null;
        if (!root.TryGetValue(key, TokenType.DataList, out DataToken token))
        {
            return false;
        }

        value = token.DataList;
        return true;
    }

    private bool TryReadNumber(DataList values, int index, out double value)
    {
        value = 0.0;
        if (!values.TryGetValue(index, TokenType.Double, out DataToken token))
        {
            return false;
        }

        value = token.Double;
        return value >= -float.MaxValue && value <= float.MaxValue;
    }

    private void LogLoadedWindow()
    {
        Debug.Log(
            "MLE presentation window loaded: version=" + loadedVersion
            + " stream=" + streamId
            + " generation=" + generation
            + " sequence=" + sequence
            + " frames=" + GetFrameCount()
            + " targets=" + GetTargetCount()
            + " final=" + isFinalWindow
            + " startUnixMs=" + presentationStartUnixMilliseconds);
    }
}
