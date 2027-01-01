using System.IO;
using System.Xml;
using UnityEditor.Android;
using UnityEngine;

namespace Dissociation.Editor
{
    /// <summary>
    /// Gradle 工程生成后修正 AndroidManifest：
    /// 1. 关闭 allowBackup，避免关卡进度等本地数据被系统云备份同步。
    /// 2. 将启动入口切换为原生 PrivacyGateActivity，用户同意隐私政策后才启动 Unity 引擎，
    ///    避免 Unity 在同意前读取传感器列表。
    /// 使用 Unity 官方 IPostGenerateGradleAndroidProject 回调，不整体替换清单，
    /// TapSDK 的 AAR 清单合并与 Unity 默认节点保持原样。
    /// </summary>
    public sealed class AndroidManifestPostProcessor : IPostGenerateGradleAndroidProject
    {
        private const string AndroidNamespace = "http://schemas.android.com/apk/res/android";
        private const string GateActivity = "com.pistachio.dissociation.PrivacyGateActivity";
        private const string UnityActivity = "com.unity3d.player.UnityPlayerGameActivity";

        public int callbackOrder => 0;

        public void OnPostGenerateGradleAndroidProject(string path)
        {
            string manifestPath = Path.Combine(path, "src", "main", "AndroidManifest.xml");
            if (!File.Exists(manifestPath))
            {
                Debug.LogWarning($"[AndroidManifest] 未找到清单：{manifestPath}");
                return;
            }

            XmlDocument document = new XmlDocument();
            document.Load(manifestPath);

            XmlElement application = document.DocumentElement?.SelectSingleNode("application") as XmlElement;
            if (application == null)
            {
                Debug.LogWarning("[AndroidManifest] 未找到 application 节点");
                return;
            }

            application.SetAttribute("allowBackup", AndroidNamespace, "false");

            XmlElement unityActivity = FindActivity(application, UnityActivity);
            if (unityActivity != null)
            {
                RemoveLauncherFilter(unityActivity);
            }
            else
            {
                Debug.LogWarning($"[AndroidManifest] 未找到 Unity Activity：{UnityActivity}");
            }

            if (FindActivity(application, GateActivity) == null)
            {
                application.AppendChild(CreateGateActivity(document));
            }

            document.Save(manifestPath);
            Debug.Log($"[AndroidManifest] allowBackup=false；启动入口={GateActivity}");
        }

        private static XmlElement FindActivity(XmlElement application, string className)
        {
            foreach (XmlNode node in application.ChildNodes)
            {
                if (!(node is XmlElement element) || element.LocalName != "activity")
                {
                    continue;
                }

                if (element.GetAttribute("name", AndroidNamespace) == className)
                {
                    return element;
                }
            }

            return null;
        }

        private static void RemoveLauncherFilter(XmlElement activity)
        {
            foreach (XmlNode node in activity.ChildNodes)
            {
                if (!(node is XmlElement filter) || filter.LocalName != "intent-filter")
                {
                    continue;
                }

                bool hasMain = false;
                bool hasLauncher = false;
                foreach (XmlNode child in filter.ChildNodes)
                {
                    if (!(child is XmlElement element))
                    {
                        continue;
                    }

                    string name = element.GetAttribute("name", AndroidNamespace);
                    if (element.LocalName == "action" && name == "android.intent.action.MAIN")
                    {
                        hasMain = true;
                    }
                    else if (element.LocalName == "category" && name == "android.intent.category.LAUNCHER")
                    {
                        hasLauncher = true;
                    }
                }

                if (hasMain && hasLauncher)
                {
                    activity.RemoveChild(filter);
                    return;
                }
            }
        }

        private static XmlElement CreateGateActivity(XmlDocument document)
        {
            XmlElement activity = document.CreateElement("activity");
            activity.SetAttribute("name", AndroidNamespace, GateActivity);
            activity.SetAttribute("exported", AndroidNamespace, "true");
            activity.SetAttribute("theme", AndroidNamespace, "@android:style/Theme.Material.NoActionBar");
            activity.SetAttribute("screenOrientation", AndroidNamespace, "sensorLandscape");
            activity.SetAttribute("configChanges", AndroidNamespace,
                "orientation|screenSize|smallestScreenSize|screenLayout|keyboardHidden|uiMode|density");

            XmlElement filter = document.CreateElement("intent-filter");
            XmlElement action = document.CreateElement("action");
            action.SetAttribute("name", AndroidNamespace, "android.intent.action.MAIN");
            XmlElement category = document.CreateElement("category");
            category.SetAttribute("name", AndroidNamespace, "android.intent.category.LAUNCHER");
            filter.AppendChild(action);
            filter.AppendChild(category);
            activity.AppendChild(filter);

            return activity;
        }
    }
}
