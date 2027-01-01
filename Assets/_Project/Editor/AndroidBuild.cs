using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Android;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace Dissociation.Editor
{
    /// <summary>
    /// Android 空包构建入口，用于验证 IL2CPP / ARM64 / SDK 工具链。
    /// </summary>
    public static class AndroidBuild
    {
        private const string OutputPath = "Builds/Android/Dissociation-debug.apk";
        private const string ReleaseOutputPath = "Builds/Android/Dissociation-release.apk";
        private const string PackageName = "com.pistachio.dissociation";
        // 版本规则：每次发布补丁版，最后一位 +1（0.3.0 → 0.3.1 → 0.3.2），
        // versionCode 同步 +1，保证 Android 可覆盖安装。
        private const string VersionName = "0.8.0";
        private const int VersionCode = 29;
        private const string IconPath = "Assets/_Project/Art/AppIconPadded.png";
        private const string IconBackgroundPath = "Assets/_Project/Art/AppIconBackground.png";

        [MenuItem("Dissociation/Build Android Debug APK")]
        public static void BuildDebugApk()
        {
            PlayerSettings.bundleVersion = VersionName;
            PlayerSettings.Android.bundleVersionCode = VersionCode;
            ApplyIcon();
            BuildPrivacyGatePlugin();
            Directory.CreateDirectory(Path.GetDirectoryName(OutputPath) ?? "Builds/Android");

            BuildPlayerOptions options = new BuildPlayerOptions
            {
                scenes = EditorBuildSettings.scenes
                    .Where(scene => scene.enabled)
                    .Select(scene => scene.path)
                    .ToArray(),
                locationPathName = OutputPath,
                target = BuildTarget.Android,
                options = BuildOptions.Development
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            if (report.summary.result != BuildResult.Succeeded)
            {
                Debug.LogError($"Android build failed: {report.summary.result}");
                EditorApplication.Exit(1);
            }

            Debug.Log($"Android build succeeded: {OutputPath}");
        }

        [MenuItem("Dissociation/Build Android Release APK")]
        public static void BuildReleaseApk()
        {
            PlayerSettings.companyName = "开心果工作室";
            PlayerSettings.productName = "解离症";
            PlayerSettings.bundleVersion = VersionName;
            PlayerSettings.Android.bundleVersionCode = VersionCode;
            PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android, PackageName);

            ApplyIcon();
            BuildPrivacyGatePlugin();
            ConfigureReleaseSettings();
            ApplyReleaseSigning();

            Directory.CreateDirectory(Path.GetDirectoryName(ReleaseOutputPath) ?? "Builds/Android");

            BuildPlayerOptions options = new BuildPlayerOptions
            {
                scenes = EditorBuildSettings.scenes
                    .Where(scene => scene.enabled)
                    .Select(scene => scene.path)
                    .ToArray(),
                locationPathName = ReleaseOutputPath,
                target = BuildTarget.Android,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            if (report.summary.result != BuildResult.Succeeded)
            {
                Debug.LogError($"Android release build failed: {report.summary.result}");
                EditorApplication.Exit(1);
            }

            Debug.Log($"Android release build succeeded: {ReleaseOutputPath}");
        }

        private static void ConfigureReleaseSettings()
        {
            NamedBuildTarget target = NamedBuildTarget.Android;
            PlayerSettings.SetScriptingBackend(target, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;

            // 稳定优先：使用 Unity 官方的 IL2CPP Release + Medium 裁剪，
            // 不引入会破坏 TapTap SDK 反射的第三方混淆器。
            PlayerSettings.SetManagedStrippingLevel(target, ManagedStrippingLevel.Medium);
            PlayerSettings.SetIl2CppCompilerConfiguration(target, Il2CppCompilerConfiguration.Release);
            PlayerSettings.SetIl2CppCodeGeneration(target, Il2CppCodeGeneration.OptimizeSpeed);
            PlayerSettings.stripEngineCode = true;
            EditorUserBuildSettings.buildAppBundle = false;
        }

        private static void ApplyReleaseSigning()
        {
            string root = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            string propsPath = Path.Combine(root, "Keys", "keystore.properties");
            if (!File.Exists(propsPath))
            {
                Debug.LogError($"Signing properties missing: {propsPath}");
                EditorApplication.Exit(1);
                return;
            }

            Dictionary<string, string> props = new Dictionary<string, string>();
            foreach (string line in File.ReadAllLines(propsPath))
            {
                int split = line.IndexOf('=');
                if (split <= 0)
                {
                    continue;
                }

                props[line.Substring(0, split).Trim()] = line.Substring(split + 1).Trim();
            }

            PlayerSettings.Android.useCustomKeystore = true;
            PlayerSettings.Android.keystoreName = Path.GetFullPath(
                Path.Combine(root, ReadRequired(props, "release.storeFile")));
            PlayerSettings.Android.keystorePass = ReadRequired(props, "release.storePassword");
            PlayerSettings.Android.keyaliasName = ReadRequired(props, "release.keyAlias");
            PlayerSettings.Android.keyaliasPass = ReadRequired(props, "release.keyPassword");

            Debug.Log($"Release signing configured: alias={PlayerSettings.Android.keyaliasName}");
        }

        private static string ReadRequired(Dictionary<string, string> props, string key)
        {
            if (props.TryGetValue(key, out string value) && !string.IsNullOrEmpty(value))
            {
                return value;
            }

            Debug.LogError($"Signing property missing: {key}");
            EditorApplication.Exit(1);
            return string.Empty;
        }

        private static void ApplyIcon()
        {
            ConfigureIconImporter(IconPath);
            ConfigureIconImporter(IconBackgroundPath);

            Texture2D icon = AssetDatabase.LoadAssetAtPath<Texture2D>(IconPath);
            if (icon == null)
            {
                Debug.LogWarning($"App icon missing: {IconPath}");
                return;
            }

            Texture2D background = AssetDatabase.LoadAssetAtPath<Texture2D>(IconBackgroundPath);

            NamedBuildTarget target = NamedBuildTarget.Android;

            // SetIcons 只有在数组长度等于 GetIconSizes 返回的槽位数量时才会生效，
            // 之前传单个 Texture 会被 Unity 直接忽略，导致 APK 里仍是默认图标。
            int[] legacySizes = PlayerSettings.GetIconSizes(target, IconKind.Application);
            if (legacySizes.Length > 0)
            {
                Texture2D[] legacyIcons = new Texture2D[legacySizes.Length];
                for (int i = 0; i < legacyIcons.Length; i++)
                {
                    legacyIcons[i] = icon;
                }
                PlayerSettings.SetIcons(target, legacyIcons, IconKind.Application);
            }

            // Android 8+ 启动器读取的是自适应图标，需要单独填充背景/前景图层。
            PlatformIconKind adaptiveKind = AndroidPlatformIconKind.Adaptive;
            PlatformIcon[] slots = PlayerSettings.GetPlatformIcons(target, adaptiveKind);
            foreach (PlatformIcon slot in slots)
            {
                if (slot.maxLayerCount >= 2 && background != null)
                {
                    // 0 = 背景，1 = 前景；前景已缩放到安全区，不会被启动器裁掉。
                    slot.SetTexture(background, 0);
                    slot.SetTexture(icon, 1);
                }
                else
                {
                    for (int layer = 0; layer < Mathf.Max(1, slot.maxLayerCount); layer++)
                    {
                        slot.SetTexture(icon, layer);
                    }
                }
            }
            PlayerSettings.SetPlatformIcons(target, adaptiveKind, slots);

            AssetDatabase.SaveAssets();
            Debug.Log($"App icon applied: {IconPath}, legacySlots={legacySizes.Length}, adaptiveSlots={slots.Length}");
        }

        /// <summary>
        /// 重新编译原生隐私门禁 AAR，并把最新隐私政策文本打进 AAR assets。
        /// Unity 6 已移除 Assets/Plugins/Android/assets，资源必须通过 AAR 提供。
        /// </summary>
        private static void BuildPrivacyGatePlugin()
        {
            string root = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            string script = Path.Combine(root, "Tools", "PrivacyGate", "build.sh");
            if (!File.Exists(script))
            {
                Debug.LogWarning($"Privacy gate build script missing: {script}");
                return;
            }

            ProcessStartInfo info = new ProcessStartInfo
            {
                FileName = "/bin/bash",
                Arguments = $"\"{script}\"",
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true
            };

            using (Process process = Process.Start(info))
            {
                string output = process.StandardOutput.ReadToEnd();
                string error = process.StandardError.ReadToEnd();
                process.WaitForExit();
                if (process.ExitCode != 0)
                {
                    Debug.LogError($"Privacy gate build failed ({process.ExitCode}):\n{output}\n{error}");
                    EditorApplication.Exit(1);
                    return;
                }

                Debug.Log($"Privacy gate built:\n{output}");
            }

            AssetDatabase.Refresh();
        }

        private static void ConfigureIconImporter(string path)
        {
            TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null)
            {
                return;
            }

            importer.textureType = TextureImporterType.Default;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.isReadable = true;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.maxTextureSize = 1024;
            importer.SaveAndReimport();
        }
    }
}
