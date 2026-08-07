using UdonSharp;
using UdonSharp.Compiler;
using UdonSharpEditor;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using VRC.Udon;

/// <summary>
/// 外部編集で追加したMLE UdonSharpスクリプトに、対応するProgram Assetを自動作成します。
/// </summary>
[InitializeOnLoad]
public static class MleUdonProgramAssetBootstrap
{
    private const string ReceiverScriptPath =
        "Assets/MeppLiveEngine/Runtime/MleUdonPresentationChunkReceiver.cs";
    private const string ReceiverAssetPath =
        "Assets/MeppLiveEngine/Runtime/MleUdonPresentationChunkReceiver.asset";
    private const string GateOneScenePath =
        "Assets/Scenes/VRCDefaultWorldScene.unity";
    private const string LegacyGateFixture =
        "{\"version\":1,\"streamId\":\"mle-local-test\",\"showStartMs\":0,\"delayMs\":3000,\"sequence\":0,\"frameTimes\":[0,1],\"targetIds\":[1,2],\"positions\":[0,0,0,0,0,0,0,0,0,0,0,0],\"rotations\":[0,0,0,1,0,0,0,1,0,0,0,1,0,0,0,1]}";
    private const string GateOneDirectFixture =
        "{\"version\":2,\"streamId\":\"mle-gate1-local\",\"generation\":1,\"sequence\":0,\"presentationStartUnixMs\":0,\"frameTimesMs\":[0,1000,2000],\"targetIds\":[1,2],\"positions\":[0,0,0,0,0,0,2,0,0,0,1,0,0,0,0,0,0,2],\"rotations\":[0,0,0,1,0,0,0,1,0,0.7071068,0,0.7071068,0,0,0.7071068,0.7071068,0,0,0,1,0,0,0,1],\"isFinal\":true}";

    static MleUdonProgramAssetBootstrap()
    {
        EditorApplication.delayCall += EnsurePresentationReceiverProgramAsset;
    }

    [MenuItem("Tools/MLE/Repair Presentation Receiver Program Asset")]
    public static void EnsurePresentationReceiverProgramAsset()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            return;
        }

        MonoScript receiverScript = AssetDatabase.LoadAssetAtPath<MonoScript>(ReceiverScriptPath);
        if (receiverScript == null)
        {
            return;
        }

        UdonSharpProgramAsset programAsset =
            AssetDatabase.LoadAssetAtPath<UdonSharpProgramAsset>(ReceiverAssetPath);
        bool programAssetChanged = false;
        if (programAsset == null)
        {
            programAsset = ScriptableObject.CreateInstance<UdonSharpProgramAsset>();
            programAsset.sourceCsScript = receiverScript;
            AssetDatabase.CreateAsset(programAsset, ReceiverAssetPath);
            programAssetChanged = true;
        }
        else if (programAsset.sourceCsScript != receiverScript)
        {
            programAsset.sourceCsScript = receiverScript;
            EditorUtility.SetDirty(programAsset);
            programAssetChanged = true;
        }

        if (programAssetChanged)
        {
            AssetDatabase.SaveAssets();
            AssetDatabase.ImportAsset(
                ReceiverAssetPath,
                ImportAssetOptions.ForceSynchronousImport | ImportAssetOptions.ForceUpdate);
        }

        if (programAsset.SerializedProgramAsset == null
            || programAsset.CompiledVersion != UdonSharpProgramVersion.CurrentVersion)
        {
            UdonSharpCompilerV1.CompileSync(
                new UdonSharpCompileOptions { IsEditorBuild = true });
        }

        if (programAsset.SerializedProgramAsset == null)
        {
            Debug.LogError("MLE presentation receiver Udon program could not be compiled.");
            return;
        }

        ReconnectSceneReceivers(programAsset);
        AssetDatabase.SaveAssets();
    }

    /// <summary>
    /// クリップボードのHTTPS URLをGate 2受信機へ設定し、外部取得モードにします。
    /// </summary>
    [MenuItem("Tools/MLE/Configure Gate 2 URL From Clipboard")]
    public static void ConfigureGateTwoUrlFromClipboard()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Debug.LogError("Stop Play mode before configuring the Gate 2 URL.");
            return;
        }

        string url = EditorGUIUtility.systemCopyBuffer.Trim();
        if (!url.StartsWith("https://"))
        {
            Debug.LogError("Copy the Gate 2 HTTPS URL before running this menu command.");
            return;
        }

        MleUdonPresentationChunkReceiver[] receivers =
            Resources.FindObjectsOfTypeAll<MleUdonPresentationChunkReceiver>();
        MleUdonPresentationChunkReceiver sceneReceiver = null;
        int sceneReceiverCount = 0;
        for (int index = 0; index < receivers.Length; index++)
        {
            MleUdonPresentationChunkReceiver receiver = receivers[index];
            if (EditorUtility.IsPersistent(receiver)
                || !receiver.gameObject.scene.IsValid())
            {
                continue;
            }

            sceneReceiver = receiver;
            sceneReceiverCount++;
        }

        if (sceneReceiverCount != 1)
        {
            Debug.LogError(
                "Gate 2 configuration requires exactly one presentation receiver in the open scene.");
            return;
        }

        SerializedObject serializedReceiver = new SerializedObject(sceneReceiver);
        serializedReceiver.FindProperty("parseOnStart").boolValue = true;
        serializedReceiver.FindProperty("loadRemoteOnStart").boolValue = true;

        SerializedProperty remoteUrl =
            serializedReceiver.FindProperty("remotePresentationUrl");
        SerializedProperty remoteUrlValue = remoteUrl == null
            ? null
            : remoteUrl.FindPropertyRelative("url");
        if (remoteUrlValue == null)
        {
            Debug.LogError("The serialized VRCUrl value could not be located.");
            return;
        }

        remoteUrlValue.stringValue = url;
        serializedReceiver.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(sceneReceiver);
        UdonSharpEditorUtility.CopyProxyToUdon(sceneReceiver);
        EditorSceneManager.MarkSceneDirty(sceneReceiver.gameObject.scene);
        EditorSceneManager.SaveOpenScenes();
        AssetDatabase.SaveAssets();

        Debug.Log("MLE Gate 2 URL configured: " + url);
    }

    /// <summary>
    /// 無人検証用にGate 1シーンを開き、UdonSharpを強制コンパイルして保存します。
    /// 通常のEditor起動では使用しません。
    /// </summary>
    public static void PrepareGateOneForBatch()
    {
        if (!Application.isBatchMode)
        {
            Debug.LogError("PrepareGateOneForBatch is available only in batch mode.");
            return;
        }

        EditorSceneManager.OpenScene(GateOneScenePath, OpenSceneMode.Single);
        UdonSharpCompilerV1.CompileSync(
            new UdonSharpCompileOptions { IsEditorBuild = true });
        EnsurePresentationReceiverProgramAsset();
        EditorSceneManager.SaveOpenScenes();
        AssetDatabase.SaveAssets();
    }

    private static void ReconnectSceneReceivers(UdonSharpProgramAsset programAsset)
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            return;
        }

        MleUdonPresentationChunkReceiver[] receivers =
            Resources.FindObjectsOfTypeAll<MleUdonPresentationChunkReceiver>();

        for (int index = 0; index < receivers.Length; index++)
        {
            MleUdonPresentationChunkReceiver receiver = receivers[index];
            if (EditorUtility.IsPersistent(receiver))
            {
                continue;
            }

            UdonBehaviour backingBehaviour =
                UdonSharpEditorUtility.GetBackingUdonBehaviour(receiver);
            if (backingBehaviour == null)
            {
                Debug.LogWarning(
                    "MLE presentation receiver has no backing UdonBehaviour.",
                    receiver);
                continue;
            }

            SerializedObject serializedBehaviour = new SerializedObject(backingBehaviour);
            SerializedProperty serializedProgramAsset =
                serializedBehaviour.FindProperty("serializedProgramAsset");
            bool receiverChanged = false;

            if (backingBehaviour.programSource != programAsset)
            {
                backingBehaviour.programSource = programAsset;
                receiverChanged = true;
            }

            if (serializedProgramAsset.objectReferenceValue != programAsset.SerializedProgramAsset)
            {
                serializedProgramAsset.objectReferenceValue = programAsset.SerializedProgramAsset;
                serializedBehaviour.ApplyModifiedPropertiesWithoutUndo();
                receiverChanged = true;
            }

            receiverChanged |= AssignPlaybackControllerIfUnique(receiver);
            receiverChanged |= AssignBinderTargetsIfMissing(receiver);
            receiverChanged |= UpgradeLegacyGateFixture(receiver);
            if (!receiverChanged)
            {
                continue;
            }

            EditorUtility.SetDirty(backingBehaviour);
            EditorUtility.SetDirty(receiver);
            UdonSharpEditorUtility.CopyProxyToUdon(receiver);
            EditorSceneManager.MarkSceneDirty(receiver.gameObject.scene);
        }
    }

    private static bool AssignPlaybackControllerIfUnique(
        MleUdonPresentationChunkReceiver receiver)
    {
        MleUdonPositionPlaybackController[] controllers =
            Resources.FindObjectsOfTypeAll<MleUdonPositionPlaybackController>();
        MleUdonPositionPlaybackController sceneController = null;
        int sceneControllerCount = 0;

        for (int index = 0; index < controllers.Length; index++)
        {
            MleUdonPositionPlaybackController controller = controllers[index];
            if (EditorUtility.IsPersistent(controller)
                || !controller.gameObject.scene.IsValid())
            {
                continue;
            }

            sceneController = controller;
            sceneControllerCount++;
        }

        if (sceneControllerCount != 1)
        {
            return false;
        }

        SerializedObject serializedReceiver = new SerializedObject(receiver);
        SerializedProperty playbackController =
            serializedReceiver.FindProperty("playbackController");
        if (playbackController.objectReferenceValue != null)
        {
            return false;
        }

        playbackController.objectReferenceValue = sceneController;
        serializedReceiver.ApplyModifiedPropertiesWithoutUndo();
        return true;
    }

    private static bool AssignBinderTargetsIfMissing(
        MleUdonPresentationChunkReceiver receiver)
    {
        SerializedObject serializedReceiver = new SerializedObject(receiver);
        SerializedProperty binderTargets = serializedReceiver.FindProperty("binderTargets");
        bool hasCompleteBinding = binderTargets != null && binderTargets.arraySize > 0;
        if (hasCompleteBinding)
        {
            for (int index = 0; index < binderTargets.arraySize; index++)
            {
                if (binderTargets.GetArrayElementAtIndex(index).objectReferenceValue == null)
                {
                    hasCompleteBinding = false;
                    break;
                }
            }
        }

        if (hasCompleteBinding || binderTargets == null)
        {
            return false;
        }

        MleUdonPositionTarget[] allTargets =
            Resources.FindObjectsOfTypeAll<MleUdonPositionTarget>();
        int sceneTargetCount = 0;
        for (int index = 0; index < allTargets.Length; index++)
        {
            MleUdonPositionTarget target = allTargets[index];
            if (!EditorUtility.IsPersistent(target)
                && target.gameObject.scene == receiver.gameObject.scene)
            {
                sceneTargetCount++;
            }
        }

        if (sceneTargetCount == 0)
        {
            return false;
        }

        MleUdonPositionTarget[] sceneTargets =
            new MleUdonPositionTarget[sceneTargetCount];
        int writeIndex = 0;
        for (int index = 0; index < allTargets.Length; index++)
        {
            MleUdonPositionTarget target = allTargets[index];
            if (!EditorUtility.IsPersistent(target)
                && target.gameObject.scene == receiver.gameObject.scene)
            {
                sceneTargets[writeIndex] = target;
                writeIndex++;
            }
        }

        for (int index = 0; index < sceneTargets.Length - 1; index++)
        {
            for (int otherIndex = index + 1; otherIndex < sceneTargets.Length; otherIndex++)
            {
                if (sceneTargets[otherIndex].GetTargetId() < sceneTargets[index].GetTargetId())
                {
                    MleUdonPositionTarget temporary = sceneTargets[index];
                    sceneTargets[index] = sceneTargets[otherIndex];
                    sceneTargets[otherIndex] = temporary;
                }
            }
        }

        binderTargets.arraySize = sceneTargets.Length;
        for (int index = 0; index < sceneTargets.Length; index++)
        {
            binderTargets.GetArrayElementAtIndex(index).objectReferenceValue = sceneTargets[index];
        }

        serializedReceiver.ApplyModifiedPropertiesWithoutUndo();
        return true;
    }

    /// <summary>
    /// リポジトリ同梱の旧Gate試験値だけをv2へ更新します。
    /// 利用者が編集したJSONは上書きしません。
    /// </summary>
    private static bool UpgradeLegacyGateFixture(
        MleUdonPresentationChunkReceiver receiver)
    {
        SerializedObject serializedReceiver = new SerializedObject(receiver);
        SerializedProperty initialJson = serializedReceiver.FindProperty("initialJson");
        if (initialJson == null)
        {
            return false;
        }

        bool changed = false;
        if (initialJson.stringValue == LegacyGateFixture)
        {
            initialJson.stringValue = GateOneDirectFixture;
            changed = true;
        }

        if (initialJson.stringValue != GateOneDirectFixture)
        {
            if (changed)
            {
                serializedReceiver.ApplyModifiedPropertiesWithoutUndo();
            }

            return changed;
        }

        SerializedProperty localTestLeadSeconds =
            serializedReceiver.FindProperty("localTestLeadSeconds");
        if (localTestLeadSeconds != null && localTestLeadSeconds.floatValue != 1.0f)
        {
            localTestLeadSeconds.floatValue = 1.0f;
            changed = true;
        }

        SerializedProperty runLegacyRegression =
            serializedReceiver.FindProperty("runLegacyRegressionBeforeInitialJson");
        if (runLegacyRegression != null && !runLegacyRegression.boolValue)
        {
            runLegacyRegression.boolValue = true;
            changed = true;
        }

        if (changed)
        {
            serializedReceiver.ApplyModifiedPropertiesWithoutUndo();
        }

        return changed;
    }
}
