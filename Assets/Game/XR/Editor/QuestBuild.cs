using System;
using System.IO;
using System.Linq;
using Meta.XR;
using Meta.XR.MRUtilityKit;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.XR.Management;
using UnityEditor.XR.Management.Metadata;
using UnityEditor.XR.OpenXR.Features;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.XR.Management;

public static class QuestBuild
{
    const string Core = "Packages/com.meta.xr.sdk.core/Prefabs/";
    const string RigPath = "Assets/Game/XR/RoomRig.prefab";
    const string Scene = "Assets/Game/Scenes/Main.unity";

    [MenuItem("Bomb Squad/Prepare XR")]
    public static void Prepare()
    {
        var group = BuildTargetGroup.Android;
        var platform = NamedBuildTarget.Android;
        PlayerSettings.productName = "BOMB SQUAD";
        PlayerSettings.SetApplicationIdentifier(platform, "com.bombsquad.mr");
        PlayerSettings.SetScriptingBackend(platform, ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.applicationEntry = AndroidApplicationEntry.GameActivity;
        PlayerSettings.use32BitDisplayBuffer = true;
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
        PlayerSettings.Android.minSdkVersion = (AndroidSdkVersions)32;
        PlayerSettings.Android.targetSdkVersion = (AndroidSdkVersions)34;
        PlayerSettings.colorSpace = ColorSpace.Linear;
        PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
        PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.Vulkan });
        EditorUserBuildSettings.buildAppBundle = false;

        if (!EditorBuildSettings.TryGetConfigObject(XRGeneralSettings.k_SettingsKey, out XRGeneralSettingsPerBuildTarget settings))
        {
            settings = ScriptableObject.CreateInstance<XRGeneralSettingsPerBuildTarget>();
            AssetDatabase.CreateAsset(settings, "Assets/Game/XR/Loaders.asset");
            EditorBuildSettings.AddConfigObject(XRGeneralSettings.k_SettingsKey, settings, true);
        }
        if (!settings.HasSettingsForBuildTarget(group))
            settings.CreateDefaultSettingsForBuildTarget(group);
        if (!settings.HasManagerSettingsForBuildTarget(group))
            settings.CreateDefaultManagerSettingsForBuildTarget(group);
        var manager = settings.ManagerSettingsForBuildTarget(group);
        if (!XRPackageMetadataStore.AssignLoader(manager, "UnityEngine.XR.OpenXR.OpenXRLoader", group))
            throw new InvalidOperationException("OpenXR loader could not be assigned.");

        FeatureHelpers.RefreshFeatures(group);
        string[] ids = {
            "com.meta.openxr.feature.metaxr",
            "com.unity.openxr.feature.arfoundation-meta-session",
            "com.unity.openxr.feature.compositionlayers",
            "com.unity.openxr.feature.arfoundation-meta-occlusion",
            "com.unity.openxr.feature.metaquest",
            "com.unity.openxr.feature.input.oculustouch",
            "com.unity.openxr.feature.input.metaquestplus"
        };
        foreach (var id in ids)
        {
            var feature = FeatureHelpers.GetFeatureWithIdForBuildTarget(group, id);
            if (!feature)
                throw new InvalidOperationException("Missing OpenXR feature " + id);
            feature.enabled = true;
            EditorUtility.SetDirty(feature);
        }
        var config = OVRProjectConfig.CachedProjectConfig;
        config.sceneSupport = OVRProjectConfig.FeatureSupport.Required;
        config.insightPassthroughSupport = OVRProjectConfig.FeatureSupport.Required;
        config.anchorSupport = OVRProjectConfig.AnchorSupport.Enabled;
        config.systemLoadingScreenBackground = OVRProjectConfig.SystemLoadingScreenBackground.ContextualPassthrough;
        config.targetDeviceTypes.Clear();
        config.targetDeviceTypes.Add(OVRProjectConfig.DeviceType.Quest3);
        OVRProjectConfig.CommitProjectConfig(config);
        EditorUtility.SetDirty(manager);
        EditorUtility.SetDirty(settings);
        MakeRig();
        AssetDatabase.SaveAssets();
    }

    static void MakeRig()
    {
        var root = new GameObject("RoomRig");
        try
        {
            var rig = root.AddComponent<RoomRig>();
            var cameraRig = ChildPrefab(Core + "OVRCameraRig.prefab", root.transform);
            var manager = cameraRig.GetComponent<OVRManager>();
            manager.isInsightPassthroughEnabled = true;
            var props = new SerializedObject(manager);
            props.FindProperty("_trackingOriginType").enumValueIndex = (int)OVRManager.TrackingOrigin.FloorLevel;
            props.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.RecordPrefabInstancePropertyModifications(manager);
            cameraRig.AddComponent<OVRPassthroughLayer>();
            var points = cameraRig.GetComponentsInChildren<Transform>(true);
            rig.Head = points.First(t => t.name == "CenterEyeAnchor");
            rig.Left = points.First(t => t.name == "LeftControllerAnchor");
            rig.Right = points.First(t => t.name == "RightControllerAnchor");
            foreach (var camera in cameraRig.GetComponentsInChildren<Camera>(true))
            {
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = Color.clear;
                camera.nearClipPlane = 0.03f;
                camera.allowHDR = false;
                PrefabUtility.RecordPrefabInstancePropertyModifications(camera);
            }
            Controller(rig.Left, OVRInput.Controller.LTouch);
            Controller(rig.Right, OVRInput.Controller.RTouch);
            rig.roomData = root.AddComponent<MRUK>();
            rig.roomData.SceneSettings = new MRUK.MRUKSettings();
            rig.roomData.SceneSettings.DataSource = MRUK.SceneDataSource.Device;
            rig.roomData.SceneSettings.LoadSceneOnStartup = false;
            rig.depth = root.AddComponent<EnvironmentRaycastManager>();
            PrefabUtility.SaveAsPrefabAsset(root, RigPath);
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(root);
        }
    }

    static GameObject ChildPrefab(string path, Transform parent)
    {
        var source = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (!source)
            throw new FileNotFoundException(path);
        return (GameObject)PrefabUtility.InstantiatePrefab(source, parent);
    }

    static void Controller(Transform parent, OVRInput.Controller side)
    {
        var model = ChildPrefab(Core + "OVRControllerPrefab.prefab", parent);
        var view = model.GetComponent<OVRControllerHelper>();
        view.m_controller = side;
        PrefabUtility.RecordPrefabInstancePropertyModifications(view);
    }

    [MenuItem("Bomb Squad/Build Android")]
    public static void Build()
    {
        if (Application.isBatchMode)
        {
            Run();
            return;
        }

        EditorApplication.update -= Run;
        EditorApplication.update += Run;
    }

    static void Run()
    {
        EditorApplication.update -= Run;
        string output = Path.GetFullPath(Path.Combine(Application.dataPath, "../../Builds/BombSquad.apk"));
        Directory.CreateDirectory(Path.GetDirectoryName(output));
        var options = new BuildPlayerOptions
        {
            scenes = new[] { Scene },
            locationPathName = output,
            target = BuildTarget.Android,
            options = BuildOptions.None
        };
        var report = BuildPipeline.BuildPlayer(options);
        if (report.summary.result != BuildResult.Succeeded)
            throw new BuildFailedException("Android build " + report.summary.result);
        Debug.Log("Android build " + report.summary.result + " at " + output);
    }
}

sealed class ReleaseSettings : IPreprocessBuildWithReport
{
    public int callbackOrder => 100;

    public void OnPreprocessBuild(BuildReport report)
    {
        if ((report.summary.options & BuildOptions.Development) != 0)
            return;

        var asset = AssetDatabase.LoadMainAssetAtPath("Assets/Resources/DevAgentSettings.asset");
        if (!asset)
            return;

        var settings = new SerializedObject(asset);
        settings.FindProperty("enabled").boolValue = false;
        settings.FindProperty("serverAddress").stringValue = "";
        settings.FindProperty("accessToken").stringValue = "";
        settings.ApplyModifiedPropertiesWithoutUndo();
        AssetDatabase.SaveAssetIfDirty(asset);
    }
}
