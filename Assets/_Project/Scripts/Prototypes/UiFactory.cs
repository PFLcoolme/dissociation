using System.Collections.Generic;
using Dissociation.UI;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace Dissociation.Prototypes
{
    /// <summary>
    /// 通用 uGUI 工厂：白灰主题、玻璃卡片、圆角按钮与背景渐变。
    /// 只使用 Unity 官方 uGUI / Texture2D / Sprite API，不依赖额外包与美术资源。
    /// </summary>
    public static class UiFactory
    {
        public static readonly Color PageTop = new Color32(250, 251, 252, 255);
        public static readonly Color PageBottom = new Color32(235, 237, 241, 255);
        public static readonly Color Background = new Color32(245, 246, 248, 255);
        public static readonly Color Panel = new Color(1f, 1f, 1f, 0.62f);
        public static readonly Color PanelSoft = new Color(1f, 1f, 1f, 0.46f);
        public static readonly Color TextPrimary = new Color32(17, 18, 20, 255);
        public static readonly Color TextSecondary = new Color32(107, 114, 128, 255);
        public static readonly Color TextTertiary = new Color32(154, 160, 166, 255);
        public static readonly Color Accent = new Color32(22, 24, 27, 255);
        public static readonly Color AccentSoft = new Color(0.07f, 0.08f, 0.09f, 0.08f);
        public static readonly Color Hairline = new Color(0.07f, 0.08f, 0.09f, 0.10f);
        public static readonly Color Danger = new Color32(180, 84, 90, 255);

        private static Font _font;
        private static Sprite _circleSprite;
        private static Sprite _ringSprite;
        private static Sprite _cardSprite;
        private static Sprite _buttonSprite;
        private static Sprite _strokeSprite;
        private static Sprite _buttonStrokeSprite;
        private static Sprite _pillSprite;
        private static Sprite _meteorTrailSprite;
        private static Sprite _gradientSprite;
        private static Material _liquidMaterial;
        private static bool _liquidMaterialChecked;

        public static Font Font
        {
            get
            {
                if (_font == null)
                {
                    _font = Resources.Load<Font>("Fonts/LXGWWenKai-Regular");
                }

                if (_font == null)
                {
                    _font = Resources.Load<Font>("Fonts/NotoSansCJKsc-Regular");
                }

                if (_font == null)
                {
                    _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                }

                return _font;
            }
        }

        public static RectTransform CreateRect(string name, Transform parent)
        {
            GameObject gameObject = new GameObject(name, typeof(RectTransform));
            RectTransform rectTransform = gameObject.GetComponent<RectTransform>();
            rectTransform.SetParent(parent, false);
            return rectTransform;
        }

        public static Image CreateImage(string name, Transform parent, Color color, bool raycast = false)
        {
            RectTransform rectTransform = CreateRect(name, parent);
            Image image = rectTransform.gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = raycast;
            return image;
        }

        public static Text CreateText(
            string name,
            Transform parent,
            string content,
            int fontSize,
            Color color,
            TextAnchor alignment = TextAnchor.MiddleCenter)
        {
            RectTransform rectTransform = CreateRect(name, parent);
            Text text = rectTransform.gameObject.AddComponent<Text>();
            text.font = Font;
            text.text = content;
            text.fontSize = fontSize;
            text.color = color;
            text.alignment = alignment;
            text.raycastTarget = false;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            return text;
        }

        /// <summary>
        /// 旧式方形按钮，保留兼容；已替换为圆角与按下缩放。
        /// </summary>
        public static Button CreateButton(
            string name,
            Transform parent,
            string label,
            int fontSize,
            Color background,
            Color textColor,
            UnityAction onClick)
        {
            Image image = CreateImage(name, parent, background, true);
            image.sprite = RoundedButtonSprite;
            image.type = Image.Type.Sliced;
            Button button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.transition = Selectable.Transition.ColorTint;
            button.colors = BuildColorBlock();

            if (onClick != null)
            {
                button.onClick.AddListener(onClick);
            }

            Text text = CreateText("Label", image.transform, label, fontSize, textColor);
            Stretch(text.rectTransform);

            image.gameObject.AddComponent<UiPressScale>();
            return button;
        }

        /// <summary>
        /// 玻璃主按钮 / 次级按钮。返回的 Button 位于容器根节点，可直接用于定位。
        /// </summary>
        public static Button CreateGlassButton(
            string name,
            Transform parent,
            string label,
            int fontSize,
            bool primary,
            UnityAction onClick,
            TextAnchor alignment = TextAnchor.MiddleCenter)
        {
            RectTransform root = CreateRect(name, parent);

            Image shadow = CreateImage("Shadow", root, new Color(0.06f, 0.07f, 0.09f, primary ? 0.16f : 0.07f));
            shadow.sprite = RoundedButtonSprite;
            shadow.type = Image.Type.Sliced;
            Stretch(shadow.rectTransform, 2f, -5f, 2f, 3f);

            Image fill = CreateImage("Fill", root, primary ? Accent : PanelSoft, false);
            fill.sprite = RoundedButtonSprite;
            fill.type = Image.Type.Sliced;
            Stretch(fill.rectTransform);

            Image stroke = CreateImage("Stroke", root, primary ? new Color(1f, 1f, 1f, 0.16f) : Hairline);
            stroke.sprite = RoundedButtonStrokeSprite;
            stroke.type = Image.Type.Sliced;
            Stretch(stroke.rectTransform);

            Button button = root.gameObject.AddComponent<Button>();
            button.targetGraphic = fill;
            button.transition = Selectable.Transition.ColorTint;
            button.colors = BuildColorBlock();

            Image hitArea = root.gameObject.AddComponent<Image>();
            hitArea.color = new Color(0f, 0f, 0f, 0f);
            hitArea.raycastTarget = true;

            if (onClick != null)
            {
                button.onClick.AddListener(onClick);
            }

            Text text = CreateText(
                "Label",
                root,
                label,
                fontSize,
                primary ? Color.white : TextPrimary,
                alignment);
            Stretch(text.rectTransform, 24f, 0f, 24f, 0f);

            root.gameObject.AddComponent<UiPressScale>();
            return button;
        }

        /// <summary>
        /// 玻璃卡片：半透明白填充 + 细描边，不使用背景投影。
        /// </summary>
        public static RectTransform CreateGlassCard(string name, Transform parent, Vector2 size)
        {
            RectTransform root = CreateRect(name, parent);
            root.sizeDelta = size;

            Image fill = CreateImage("Fill", root, Panel);
            fill.sprite = RoundedCardSprite;
            fill.type = Image.Type.Sliced;
            Stretch(fill.rectTransform);

            Image stroke = CreateImage("Stroke", root, Hairline);
            stroke.sprite = RoundedStrokeSprite;
            stroke.type = Image.Type.Sliced;
            Stretch(stroke.rectTransform);

            return root;
        }

        /// <summary>
        /// 全屏柔和竖向渐变背景。
        /// </summary>
        public static Image CreateGradient(string name, Transform parent)
        {
            Image image = CreateImage(name, parent, Color.white);
            image.sprite = GradientSprite;
            image.type = Image.Type.Simple;
            Stretch(image.rectTransform);
            return image;
        }

        /// <summary>
        /// 液体流动背景：优先使用自定义 Shader，不支持时回退到静态渐变。
        /// </summary>
        public static Image CreateLiquidBackground(string name, Transform parent)
        {
            Image image = CreateImage(name, parent, Color.white);
            ApplyLiquid(image);
            if (image.material == null)
            {
                image.sprite = GradientSprite;
                image.type = Image.Type.Simple;
            }

            Stretch(image.rectTransform);
            return image;
        }

        /// <summary>
        /// 给已有 Image 套用液体 Shader；颜色与透明度仍由 Image.color 控制。
        /// </summary>
        public static void ApplyLiquid(Image image)
        {
            Material material = LiquidMaterial;
            if (material != null)
            {
                image.material = material;
            }
        }

        /// <summary>
        /// 在背景之上叠加流星光束层。
        /// </summary>
        public static void CreateMeteorLayer(string name, Transform parent)
        {
            RectTransform layer = CreateRect(name, parent);
            Stretch(layer);
            layer.gameObject.AddComponent<MeteorField>();
        }

        private static Material LiquidMaterial
        {
            get
            {
                if (!_liquidMaterialChecked)
                {
                    _liquidMaterialChecked = true;
                    Shader shader = Resources.Load<Shader>("Shaders/LiquidBackground");
                    if (shader != null && shader.isSupported)
                    {
                        _liquidMaterial = new Material(shader);
                    }
                }

                return _liquidMaterial;
            }
        }

        public static Image CreateHairline(string name, Transform parent, Color color)
        {
            Image image = CreateImage(name, parent, color);
            image.rectTransform.sizeDelta = new Vector2(120f, 1f);
            return image;
        }

        public static Button CreateFullScreenClickCatcher(string name, Transform parent, UnityAction onClick)
        {
            Image image = CreateImage(name, parent, new Color(1f, 1f, 1f, 0f), true);
            Stretch(image.rectTransform);
            Button button = image.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            button.targetGraphic = image;
            if (onClick != null)
            {
                button.onClick.AddListener(onClick);
            }

            return button;
        }

        public static void Stretch(RectTransform rectTransform, float left = 0f, float bottom = 0f, float right = 0f, float top = 0f)
        {
            rectTransform.anchorMin = Vector2.zero;
            rectTransform.anchorMax = Vector2.one;
            rectTransform.offsetMin = new Vector2(left, bottom);
            rectTransform.offsetMax = new Vector2(-right, -top);
        }

        public static void SetAnchored(
            RectTransform rectTransform,
            Vector2 anchor,
            Vector2 position,
            Vector2 size)
        {
            rectTransform.anchorMin = anchor;
            rectTransform.anchorMax = anchor;
            rectTransform.pivot = new Vector2(0.5f, 0.5f);
            rectTransform.anchoredPosition = position;
            rectTransform.sizeDelta = size;
        }

        public static Image CreateCircle(string name, Transform parent, Color color, float size)
        {
            Image image = CreateImage(name, parent, color);
            image.sprite = CircleSprite;
            image.type = Image.Type.Simple;
            image.preserveAspect = true;
            image.rectTransform.sizeDelta = new Vector2(size, size);
            return image;
        }

        public static Image CreateRing(string name, Transform parent, Color color, float size)
        {
            Image image = CreateImage(name, parent, color);
            image.sprite = RingSprite;
            image.type = Image.Type.Simple;
            image.preserveAspect = true;
            image.rectTransform.sizeDelta = new Vector2(size, size);
            return image;
        }

        public static Sprite CircleSprite
        {
            get
            {
                if (_circleSprite == null)
                {
                    _circleSprite = BuildCircleSprite(128, 1f);
                }

                return _circleSprite;
            }
        }

        public static Sprite RingSprite
        {
            get
            {
                if (_ringSprite == null)
                {
                    _ringSprite = BuildRingSprite(128, 0.78f, 1f);
                }

                return _ringSprite;
            }
        }

        public static Sprite RoundedCardSprite
        {
            get
            {
                if (_cardSprite == null)
                {
                    _cardSprite = BuildRoundedSprite(128, 36f, 0f);
                }

                return _cardSprite;
            }
        }

        public static Sprite RoundedButtonSprite
        {
            get
            {
                if (_buttonSprite == null)
                {
                    _buttonSprite = BuildRoundedSprite(96, 24f, 0f);
                }

                return _buttonSprite;
            }
        }

        public static Sprite RoundedStrokeSprite
        {
            get
            {
                if (_strokeSprite == null)
                {
                    _strokeSprite = BuildRoundedSprite(128, 36f, 1.5f);
                }

                return _strokeSprite;
            }
        }

        public static Sprite RoundedButtonStrokeSprite
        {
            get
            {
                if (_buttonStrokeSprite == null)
                {
                    _buttonStrokeSprite = BuildRoundedSprite(96, 24f, 1.5f);
                }

                return _buttonStrokeSprite;
            }
        }

        public static Sprite PillSprite
        {
            get
            {
                if (_pillSprite == null)
                {
                    _pillSprite = BuildRoundedSprite(16, 4f, 0f);
                }

                return _pillSprite;
            }
        }

        /// <summary>
        /// 流星拖尾：底部为亮头，向上渐隐，横向中间亮、边缘透明。
        /// </summary>
        public static Sprite MeteorTrailSprite
        {
            get
            {
                if (_meteorTrailSprite == null)
                {
                    const int width = 4;
                    const int height = 128;
                    Texture2D texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
                    texture.wrapMode = TextureWrapMode.Clamp;
                    texture.filterMode = FilterMode.Bilinear;

                    Color32[] pixels = new Color32[width * height];
                    float center = (width - 1) * 0.5f;
                    for (int y = 0; y < height; y++)
                    {
                        float along = Mathf.Pow(1f - y / (float)(height - 1), 1.7f);
                        for (int x = 0; x < width; x++)
                        {
                            float across = 1f - Mathf.Abs(x - center) / (center + 0.5f);
                            float alpha = Mathf.Clamp01(along * Mathf.Pow(across, 1.4f));
                            pixels[y * width + x] = new Color32(255, 255, 255, (byte)(alpha * 255f));
                        }
                    }

                    texture.SetPixels32(pixels);
                    texture.Apply();
                    _meteorTrailSprite = Sprite.Create(
                        texture,
                        new Rect(0f, 0f, width, height),
                        new Vector2(0.5f, 0.5f),
                        100f);
                }

                return _meteorTrailSprite;
            }
        }

        private static Sprite GradientSprite
        {
            get
            {
                if (_gradientSprite == null)
                {
                    const int height = 256;
                    Texture2D texture = new Texture2D(4, height, TextureFormat.RGBA32, false);
                    texture.wrapMode = TextureWrapMode.Clamp;
                    texture.filterMode = FilterMode.Bilinear;

                    Color32[] pixels = new Color32[4 * height];
                    for (int y = 0; y < height; y++)
                    {
                        Color color = Color.Lerp(PageBottom, PageTop, y / (height - 1f));
                        for (int x = 0; x < 4; x++)
                        {
                            pixels[y * 4 + x] = color;
                        }
                    }

                    texture.SetPixels32(pixels);
                    texture.Apply();
                    _gradientSprite = Sprite.Create(
                        texture,
                        new Rect(0f, 0f, 4f, height),
                        new Vector2(0.5f, 0.5f),
                        100f);
                }

                return _gradientSprite;
            }
        }

        public static void DestroyChildren(Transform parent)
        {
            List<GameObject> children = new List<GameObject>();
            for (int index = 0; index < parent.childCount; index++)
            {
                children.Add(parent.GetChild(index).gameObject);
            }

            foreach (GameObject child in children)
            {
                Object.Destroy(child);
            }
        }

        private static ColorBlock BuildColorBlock()
        {
            ColorBlock colors = ColorBlock.defaultColorBlock;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.06f, 1.06f, 1.06f, 1f);
            colors.pressedColor = new Color(0.88f, 0.88f, 0.88f, 1f);
            colors.selectedColor = Color.white;
            colors.disabledColor = new Color(0.72f, 0.72f, 0.72f, 0.45f);
            colors.colorMultiplier = 1f;
            colors.fadeDuration = 0.08f;
            return colors;
        }

        private static Sprite BuildRoundedSprite(int size, float radius, float strokeWidth)
        {
            Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.filterMode = FilterMode.Bilinear;

            Color32[] pixels = new Color32[size * size];
            float half = size * 0.5f;
            float inner = half - radius;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float px = Mathf.Abs(x + 0.5f - half) - inner;
                    float py = Mathf.Abs(y + 0.5f - half) - inner;
                    float outside = Mathf.Sqrt(Mathf.Max(px, 0f) * Mathf.Max(px, 0f) + Mathf.Max(py, 0f) * Mathf.Max(py, 0f));
                    float inside = Mathf.Min(Mathf.Max(px, py), 0f);
                    float distance = outside + inside - radius;

                    float alpha;
                    if (strokeWidth <= 0f)
                    {
                        alpha = Mathf.Clamp01(0.5f - distance);
                    }
                    else
                    {
                        float outerAlpha = Mathf.Clamp01(0.5f - distance);
                        float innerAlpha = Mathf.Clamp01(-(distance + strokeWidth) + 0.5f);
                        alpha = Mathf.Min(outerAlpha, innerAlpha);
                    }

                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)(alpha * 255f));
                }
            }

            texture.SetPixels32(pixels);
            texture.Apply();

            Vector4 border = new Vector4(radius + 2f, radius + 2f, radius + 2f, radius + 2f);
            return Sprite.Create(
                texture,
                new Rect(0f, 0f, size, size),
                new Vector2(0.5f, 0.5f),
                100f,
                0,
                SpriteMeshType.FullRect,
                border);
        }

        private static Sprite BuildCircleSprite(int size, float radiusNormalized)
        {
            Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.filterMode = FilterMode.Bilinear;

            Color32[] pixels = new Color32[size * size];
            Vector2 center = new Vector2((size - 1) * 0.5f, (size - 1) * 0.5f);
            float radius = (size - 1) * 0.5f * radiusNormalized;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float distance = Vector2.Distance(new Vector2(x, y), center);
                    float alpha = Mathf.Clamp01(radius - distance + 0.5f);
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)(alpha * 255f));
                }
            }

            texture.SetPixels32(pixels);
            texture.Apply();
            return Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        private static Sprite BuildRingSprite(int size, float innerNormalized, float outerNormalized)
        {
            Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.filterMode = FilterMode.Bilinear;

            Color32[] pixels = new Color32[size * size];
            Vector2 center = new Vector2((size - 1) * 0.5f, (size - 1) * 0.5f);
            float outer = (size - 1) * 0.5f * outerNormalized;
            float inner = (size - 1) * 0.5f * innerNormalized;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float distance = Vector2.Distance(new Vector2(x, y), center);
                    float outerAlpha = Mathf.Clamp01(outer - distance + 0.5f);
                    float innerAlpha = Mathf.Clamp01(distance - inner + 0.5f);
                    float alpha = Mathf.Min(outerAlpha, innerAlpha);
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)(alpha * 255f));
                }
            }

            texture.SetPixels32(pixels);
            texture.Apply();
            return Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 100f);
        }
    }
}
