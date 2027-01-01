using System.Collections;
using Dissociation.Prototypes;
using UnityEngine;
using UnityEngine.UI;

namespace Dissociation.UI
{
    /// <summary>
    /// 极简加载动画：圆头三角身体的小人来回跳动 + 「解 离」两字 + 细进度条。
    /// 由 GameFlow 在异步加载前创建，加载完成后淡出销毁。
    /// </summary>
    public sealed class LoadingScreen : MonoBehaviour
    {
        private const float BarWidth = 260f;
        private const float BarHeight = 3f;
        private const float BaseY = 60f;

        private static LoadingScreen _instance;
        private static Sprite _bodyTriangle;

        private CanvasGroup _group;
        private RectTransform _figure;
        private RectTransform _fill;
        private float _target;
        private float _shown;

        public static LoadingScreen Show()
        {
            if (_instance == null)
            {
                GameObject host = new GameObject(
                    "LoadingScreen",
                    typeof(RectTransform),
                    typeof(Canvas),
                    typeof(CanvasScaler),
                    typeof(GraphicRaycaster),
                    typeof(CanvasGroup));
                DontDestroyOnLoad(host);

                Canvas canvas = host.GetComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.sortingOrder = 500;

                CanvasScaler scaler = host.GetComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1920f, 1080f);
                scaler.matchWidthOrHeight = 0.5f;

                _instance = host.AddComponent<LoadingScreen>();
                _instance.Build();
            }

            _instance.Begin();
            return _instance;
        }

        private void Build()
        {
            _group = GetComponent<CanvasGroup>();
            _group.alpha = 0f;
            _group.blocksRaycasts = true;
            _group.interactable = true;

            RectTransform root = (RectTransform)transform;
            UiFactory.Stretch(root);

            Image background = UiFactory.CreateImage("Background", root, UiFactory.Background);
            UiFactory.Stretch(background.rectTransform);

            _figure = UiFactory.CreateRect("Walker", root);
            UiFactory.SetAnchored(_figure, new Vector2(0.5f, 0.5f), new Vector2(0f, BaseY), new Vector2(160f, 150f));

            Image body = UiFactory.CreateImage("Body", _figure, UiFactory.TextPrimary);
            body.sprite = GetBodyTriangleSprite();
            body.type = Image.Type.Simple;
            body.preserveAspect = true;
            UiFactory.SetAnchored(body.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 0f), new Vector2(78f, 78f));

            Image head = UiFactory.CreateCircle("Head", _figure, UiFactory.TextPrimary, 34f);
            UiFactory.SetAnchored(head.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 48f), new Vector2(34f, 34f));

            Text title = UiFactory.CreateText("Title", root, "解 离", 32, UiFactory.TextPrimary);
            UiFactory.SetAnchored(title.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, -50f), new Vector2(300f, 44f));

            RectTransform bar = UiFactory.CreateRect("Bar", root);
            UiFactory.SetAnchored(bar, new Vector2(0.5f, 0.5f), new Vector2(0f, -100f), new Vector2(BarWidth, BarHeight));

            Image track = UiFactory.CreateImage("Track", bar, new Color(0.07f, 0.08f, 0.09f, 0.10f));
            UiFactory.Stretch(track.rectTransform);

            Image fill = UiFactory.CreateImage("Fill", bar, UiFactory.TextPrimary);
            RectTransform fillRect = fill.rectTransform;
            fillRect.anchorMin = new Vector2(0f, 0.5f);
            fillRect.anchorMax = new Vector2(0f, 0.5f);
            fillRect.pivot = new Vector2(0f, 0.5f);
            fillRect.anchoredPosition = new Vector2(-BarWidth * 0.5f, 0f);
            fillRect.sizeDelta = new Vector2(0f, BarHeight);
            _fill = fillRect;
        }

        private static Sprite GetBodyTriangleSprite()
        {
            if (_bodyTriangle != null)
            {
                return _bodyTriangle;
            }

            const int size = 128;
            Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            texture.name = "LoadingBodyTriangle";
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.filterMode = FilterMode.Bilinear;

            Color[] pixels = new Color[size * size];
            float center = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
            {
                float halfWidth = (1f - y / (size - 1f)) * center;
                for (int x = 0; x < size; x++)
                {
                    float distance = halfWidth - Mathf.Abs(x - center);
                    float alpha = Mathf.Clamp01(distance + 0.5f);
                    pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
                }
            }

            texture.SetPixels(pixels);
            texture.Apply(false, true);

            _bodyTriangle = Sprite.Create(
                texture,
                new Rect(0f, 0f, size, size),
                new Vector2(0.5f, 0.5f),
                100f);
            return _bodyTriangle;
        }

        private void Begin()
        {
            gameObject.SetActive(true);
            _group.alpha = 0f;
            _group.blocksRaycasts = true;
            _group.interactable = true;
            _target = 0f;
            _shown = 0f;
            UpdateProgress();
            UiMotion.Run(UiMotion.Fade(_group, 1f, 0.22f));
        }

        public void SetProgress(float value)
        {
            _target = Mathf.Clamp01(value);
        }

        private void Update()
        {
            if (_group == null)
            {
                return;
            }

            _shown = Mathf.MoveTowards(_shown, _target, Time.unscaledDeltaTime * 2.2f);
            UpdateProgress();

            if (_figure != null)
            {
                float phase = Time.unscaledTime * 3.4f;
                float travel = Mathf.Sin(phase);
                float hop = Mathf.Abs(Mathf.Sin(phase * 2f));

                _figure.anchoredPosition = new Vector2(travel * 90f, BaseY + hop * 22f);
                _figure.localRotation = Quaternion.Euler(0f, 0f, -travel * 5f);
            }
        }

        private void UpdateProgress()
        {
            if (_fill != null)
            {
                _fill.sizeDelta = new Vector2(BarWidth * _shown, BarHeight);
            }
        }

        public IEnumerator FadeOut()
        {
            if (_group != null)
            {
                _group.blocksRaycasts = false;
                yield return UiMotion.Fade(_group, 0f, 0.26f);
            }

            Destroy(gameObject);
        }

        private void OnDestroy()
        {
            if (_instance == this)
            {
                _instance = null;
            }
        }
    }
}
