#if UNITY_EDITOR
using System.IO;
using GitAR;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.Management;
using UnityEditor.XR.Management;

namespace GitAR.Editor
{
    public static class GitARProjectSetup
    {
        const string Root = "Assets/GitAR";
        const string ScenePath = "Assets/Scenes/GitARLearning.unity";
        const string RigPath = "Assets/Samples/XR Interaction Toolkit/3.5.1/AR Starter Assets/Prefabs/XR Origin (AR Rig).prefab";
        const string CatalogPath = Root + "/GitLessonCatalog.asset";

        [MenuItem("Git AR/Build Learning Scene")]
        public static void BuildLearningScene()
        {
            Directory.CreateDirectory(Root + "/Editor");
            Directory.CreateDirectory(Root + "/Scripts");
            Directory.CreateDirectory("Assets/Scenes");
            AssetDatabase.Refresh();

            var catalog = AssetDatabase.LoadAssetAtPath<GitLessonCatalog>(CatalogPath);
            if (!catalog)
            {
                catalog = GitLessonCatalog.CreateDefault();
                AssetDatabase.CreateAsset(catalog, CatalogPath);
            }

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var rigPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(RigPath);
            if (!rigPrefab) throw new FileNotFoundException("AR Starter Assets XR Origin prefab was not found.", RigPath);
            var rig = (GameObject)PrefabUtility.InstantiatePrefab(rigPrefab, scene);
            rig.name = "XR Origin (AR Rig)";

            var camera = rig.GetComponentInChildren<Camera>(true);
            var raycast = rig.GetComponentInChildren<ARRaycastManager>(true);
            if (!camera || !raycast) throw new System.InvalidOperationException("The selected XR Origin prefab needs a Main Camera and ARRaycastManager.");

            var session = new GameObject("AR Session");
            session.AddComponent<ARSession>();
            var app = new GameObject("Git AR App");
            var controller = app.AddComponent<GitARAppController>();
            var serialized = new SerializedObject(controller);
            serialized.FindProperty("catalog").objectReferenceValue = catalog;
            serialized.FindProperty("raycastManager").objectReferenceValue = raycast;
            serialized.FindProperty("arCamera").objectReferenceValue = camera;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Android, "edu.gitfieldguide.ar");
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.accelerometerFrequency = 60;
            PlayerSettings.colorSpace = ColorSpace.Linear;
            var xrSettings = XRGeneralSettingsPerBuildTarget.XRGeneralSettingsForBuildTarget(BuildTargetGroup.Android);
            if (xrSettings && xrSettings.Manager)
            {
                xrSettings.InitManagerOnStart = true;
                xrSettings.Manager.automaticLoading = true;
                xrSettings.Manager.automaticRunning = true;
                EditorUtility.SetDirty(xrSettings);
                EditorUtility.SetDirty(xrSettings.Manager);
            }
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("Git AR Learning scene is ready. Build with File > Build Profiles > Android.");
        }
    }
}
#endif
