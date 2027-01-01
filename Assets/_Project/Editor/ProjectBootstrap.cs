using System.Collections.Generic;
using System.IO;
using Dissociation.Core;
using Dissociation.Mirror;
using Dissociation.Platform;
using Dissociation.UI;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Dissociation.Editor
{
    /// <summary>
    /// 一次性工程地基配置：PlayerSettings、横屏、场景与 Build Settings。
    /// 通过 Unity -batchmode -executeMethod 调用。
    /// </summary>
    public static class ProjectBootstrap
    {
        private const string ProjectFolder = "Assets/_Project";
        private const string ScenesFolder = "Assets/_Project/Scenes";

        [MenuItem("Dissociation/Setup Project Foundation")]
        public static void Setup()
        {
            EnsureFolders();
            ConfigurePlayer();
            CreateBootScene();
            CreateTitleScene();
            CreateMirrorChapterScene();
            ConfigureBuildSettings();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Font uiFont = Resources.Load<Font>("Fonts/LXGWWenKai-Regular");
            if (uiFont == null)
            {
                uiFont = Resources.Load<Font>("Fonts/NotoSansCJKsc-Regular");
            }
            Debug.Log(uiFont != null ? $"Dissociation UI font loaded: {uiFont.name}" : "Dissociation UI font missing.");
            Debug.Log("Dissociation project foundation configured.");
        }

        private static void EnsureFolders()
        {
            if (!AssetDatabase.IsValidFolder(ProjectFolder))
            {
                AssetDatabase.CreateFolder("Assets", "_Project");
            }

            if (!AssetDatabase.IsValidFolder(ScenesFolder))
            {
                AssetDatabase.CreateFolder(ProjectFolder, "Scenes");
            }

            Directory.CreateDirectory(ScenesFolder);
        }

        private static void ConfigurePlayer()
        {
            PlayerSettings.companyName = "开心果工作室";
            PlayerSettings.productName = "解离症";
            PlayerSettings.bundleVersion = "1.0.0";
            PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android, "com.pistachio.dissociation");
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;
            PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
            PlayerSettings.resizableWindow = false;
            PlayerSettings.Android.bundleVersionCode = 1;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
        }

        private static void CreateBootScene()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            AddCamera();
            AddAppRoot();
            AddEventSystem();
            new GameObject("BootGate", typeof(TapTapBootstrap));
            SaveScene(scene, "Boot");
        }

        private static void CreateTitleScene()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            AddCamera();
            AddAppRoot();
            AddEventSystem();
            Canvas canvas = CreateCanvas("TitleCanvas");

            GameObject titleScreenObject = new GameObject("TitleScreen", typeof(RectTransform), typeof(TitleScreen));
            titleScreenObject.transform.SetParent(canvas.transform, false);
            StretchRect(titleScreenObject.GetComponent<RectTransform>());

            SaveScene(scene, "Title");
        }

        private static void CreateMirrorChapterScene()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            AddCamera(6.75f);
            AddAppRoot();
            AddEventSystem();
            new GameObject("MirrorChapter", typeof(MirrorChapter));
            SaveScene(scene, "MirrorChapter");
        }

        /// <summary>
        /// 只创建镜像章节场景并注册 Build Settings，不改动既有场景。
        /// </summary>
        [MenuItem("Dissociation/Create Mirror Chapter Scene")]
        public static void SetupMirrorChapter()
        {
            EnsureFolders();
            CreateMirrorChapterScene();
            EnsureBuildScene($"{ScenesFolder}/MirrorChapter.unity");
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("MirrorChapter scene created.");
        }

        private static void EnsureBuildScene(string path)
        {
            List<EditorBuildSettingsScene> scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            if (scenes.Exists(scene => scene.path == path))
            {
                return;
            }

            scenes.Add(new EditorBuildSettingsScene(path, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }

        private static void ConfigureBuildSettings()
        {
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene($"{ScenesFolder}/Boot.unity", true),
                new EditorBuildSettingsScene($"{ScenesFolder}/Title.unity", true),
                new EditorBuildSettingsScene($"{ScenesFolder}/MirrorChapter.unity", true)
            };
        }

        private static void AddCamera(float orthographicSize = 5f)
        {
            GameObject cameraObject = new GameObject("Main Camera");
            cameraObject.tag = "MainCamera";

            Camera camera = cameraObject.AddComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = orthographicSize;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.96f, 0.965f, 0.973f, 1f);

            cameraObject.AddComponent<AudioListener>();
        }

        private static void AddAppRoot()
        {
            GameObject root = new GameObject("AppRoot");
            root.AddComponent<AppRoot>();
            root.AddComponent<GameFlow>();
            root.AddComponent<SaveService>();
            root.AddComponent<LandscapeBootstrap>();
        }

        private static void AddEventSystem()
        {
            new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
        }

        private static Canvas CreateCanvas(string name)
        {
            GameObject canvasObject = new GameObject(
                name,
                typeof(Canvas),
                typeof(CanvasScaler),
                typeof(GraphicRaycaster),
                typeof(SafeAreaFitter));

            Canvas canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;

            CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            return canvas;
        }

        private static void StretchRect(RectTransform rectTransform)
        {
            rectTransform.anchorMin = Vector2.zero;
            rectTransform.anchorMax = Vector2.one;
            rectTransform.offsetMin = Vector2.zero;
            rectTransform.offsetMax = Vector2.zero;
        }

        private static void SaveScene(Scene scene, string sceneName)
        {
            EditorSceneManager.SaveScene(scene, $"{ScenesFolder}/{sceneName}.unity");
        }
    }
}
