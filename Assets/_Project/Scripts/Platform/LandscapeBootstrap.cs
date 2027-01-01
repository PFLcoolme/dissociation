using UnityEngine;

namespace Dissociation.Platform
{
    /// <summary>
    /// 横屏沉浸启动配置。编辑器内不强制全屏，避免打断开发。
    /// </summary>
    public sealed class LandscapeBootstrap : MonoBehaviour
    {
        private void Awake()
        {
            Application.targetFrameRate = 60;

#if UNITY_ANDROID && !UNITY_EDITOR
            Screen.orientation = ScreenOrientation.AutoRotation;
            Screen.autorotateToPortrait = false;
            Screen.autorotateToPortraitUpsideDown = false;
            Screen.autorotateToLandscapeLeft = true;
            Screen.autorotateToLandscapeRight = true;
            Screen.fullScreenMode = FullScreenMode.FullScreenWindow;
            Screen.fullScreen = true;
#endif
        }
    }
}
