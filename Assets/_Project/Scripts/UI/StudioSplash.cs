using System.Collections;
using Dissociation.Prototypes;
using UnityEngine;
using UnityEngine.UI;

namespace Dissociation.UI
{
    /// <summary>
    /// 启动页：全屏实心背景 + 开心果工作室 LOGO，淡入停留后淡出并销毁。
    /// 每次冷启动只显示一次，返回标题时不再出现。
    /// </summary>
    public sealed class StudioSplash : MonoBehaviour
    {
        private static bool _shown;

        private CanvasGroup _group;

        public static void ShowIfNeeded()
        {
            if (_shown)
            {
                return;
            }

            _shown = true;

            GameObject host = new GameObject(
                "StudioSplash",
                typeof(RectTransform),
                typeof(Canvas),
                typeof(CanvasScaler),
                typeof(GraphicRaycaster),
                typeof(CanvasGroup));
            DontDestroyOnLoad(host);

            Canvas canvas = host.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 450;

            CanvasScaler scaler = host.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            StudioSplash splash = host.AddComponent<StudioSplash>();
            splash.Build();
        }

        private void Build()
        {
            _group = GetComponent<CanvasGroup>();
            _group.alpha = 0f;
            _group.blocksRaycasts = true;
            _group.interactable = true;

            RectTransform root = (RectTransform)transform;
            UiFactory.Stretch(root);

            Image background = UiFactory.CreateImage("Background", root, UiFactory.Background, true);
            UiFactory.Stretch(background.rectTransform);

            Sprite logo = LoadLogo();
            if (logo != null)
            {
                Image image = UiFactory.CreateImage("Logo", root, Color.white);
                image.sprite = logo;
                image.preserveAspect = true;
                UiFactory.SetAnchored(
                    image.rectTransform,
                    new Vector2(0.5f, 0.5f),
                    new Vector2(0f, 80f),
                    new Vector2(300f, 300f));
            }

            Text name = UiFactory.CreateText("StudioName", root, "开心果工作室", 30, UiFactory.TextPrimary);
            UiFactory.SetAnchored(name.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, -120f), new Vector2(600f, 42f));

            Text eyebrow = UiFactory.CreateText("StudioEyebrow", root, "P I S T A C H I O   S T U D I O", 16, UiFactory.TextSecondary);
            UiFactory.SetAnchored(eyebrow.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, -164f), new Vector2(600f, 28f));

            UiMotion.Run(Run());
        }

        private IEnumerator Run()
        {
            yield return UiMotion.Fade(_group, 1f, 0.35f);
            yield return new WaitForSecondsRealtime(1.4f);
            yield return UiMotion.Fade(_group, 0f, 0.4f);
            Destroy(gameObject);
        }

        private static Sprite LoadLogo()
        {
            Sprite sprite = Resources.Load<Sprite>("Art/studio_logo");
            if (sprite != null)
            {
                return sprite;
            }

            Texture2D texture = Resources.Load<Texture2D>("Art/studio_logo");
            if (texture == null)
            {
                Debug.LogWarning("Studio logo missing: Resources/Art/studio_logo");
                return null;
            }

            return Sprite.Create(
                texture,
                new Rect(0f, 0f, texture.width, texture.height),
                new Vector2(0.5f, 0.5f),
                100f);
        }
    }
}
