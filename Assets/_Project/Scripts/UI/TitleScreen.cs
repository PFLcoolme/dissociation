using System;
using System.Collections;
using Dissociation.Core;
using Dissociation.Mirror;
using Dissociation.Prototypes;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Dissociation.UI
{
    /// <summary>
    /// 主界面：四角导航 + 居中字标，白灰玻璃质感与分层入场动画。
    /// 左上关于与设置、左下开发团队与公告、右下开始游戏、右上退出游戏。
    /// </summary>
    public sealed class TitleScreen : MonoBehaviour
    {
        private const string CompletedKey = "dissociation.mirror.completed";
        private const string AchievementKey = "dissociation.mirror.achievement";
        private const string UnlockedKey = "dissociation.mirror.unlocked";
        private const string SkippedKey = "dissociation.mirror.skipped";
        private const string ShardsKey = "dissociation.mirror.shards";
        private const string AssistSlowTideKey = "dissociation.settings.assist.slowtide";
        private const string AssistEchoKey = "dissociation.settings.assist.echofree";
        private const string AssistRetryKey = "dissociation.settings.assist.easyretry";
        private const string ChallengeDateKey = "dissociation.challenge.date";
        private const string ChallengeBestKey = "dissociation.challenge.best";

        /// <summary>
        /// 章节完成后返回标题时，自动打开「回忆」。
        /// </summary>
        public static bool OpenRecollectionOnStart;
        public static int RecollectionStartIndex;

        private bool _starting;
        private bool _dialogBusy;
        private bool _settingsBusy;

        private GameObject _dialogRoot;
        private CanvasGroup _dialogGroup;
        private RectTransform _dialogCard;
        private Text _dialogTitle;
        private Text _dialogBody;
        private Button _dialogPrimary;
        private Text _dialogPrimaryLabel;
        private Button _dialogSecondary;
        private Text _dialogSecondaryLabel;
        private Action _dialogAction;
        private Action _dialogSecondaryAction;
        private Coroutine _dialogHideRoutine;

        private GameObject _settingsRoot;
        private CanvasGroup _settingsGroup;
        private RectTransform _movePreview;
        private RectTransform _jumpPreview;
        private RectTransform _switchPreview;
        private ScrollRect _dialogScroll;
        private Text _musicToggleLabel;
        private Slider _volumeSlider;
        private Text _volumeLabel;
        private Text _settingsStatus;
        private Coroutine _settingsHideRoutine;

        private RectTransform _tapFx;
        private TapClickFx _tapHandler;

        private GameObject _recollectionRoot;
        private GameObject _recollectionEntry;
        private CanvasGroup _recollectionGroup;
        private RectTransform _recollectionFx;
        private RectTransform[] _recollectionCards;
        private CanvasGroup[] _recollectionCardGroups;
        private Text _recollectionTitle;
        private Text _recollectionStory;
        private Text _recollectionScene;
        private Text _recollectionMeaning;
        private Image[] _recollectionFills;
        private Text[] _recollectionLabels;
        private Text[] _recollectionNumbers;
        private Text[] _recollectionShards;
        private Text _assistSlowLabel;
        private Text _assistEchoLabel;
        private Text _assistRetryLabel;
        private Text _challengeLabel;
        private Text _recollectionEnding;
        private int _recollectionIndex;
        private bool _recollectionBusy;
        private Coroutine _recollectionHideRoutine;
        private RectTransform _root;
        private int _teamTapCount;

        private static readonly Vector2[] RecollectionPositions =
        {
            new Vector2(-720f, 220f),
            new Vector2(-430f, 280f),
            new Vector2(-150f, 220f),
            new Vector2(160f, 270f),
            new Vector2(-700f, -10f),
            new Vector2(-400f, 30f),
            new Vector2(-110f, -60f),
            new Vector2(-600f, -240f),
            new Vector2(-270f, -180f)
        };

        private void Start()
        {
            // 从挑战返回标题时清除标记，避免下一次主线误入挑战。
            MirrorChapter.ChallengeMode = false;
            StudioSplash.ShowIfNeeded();

            RectTransform root = (RectTransform)transform;
            _root = root;
            UiFactory.Stretch(root);

            BgmPlayer.Ensure();

            UiFactory.CreateLiquidBackground("Background", root);
            UiFactory.CreateMeteorLayer("Meteors", root);
            BuildTapLayer(root);
            BuildDecorations(root);
            BuildCenter(root);
            BuildCorners(root);

            if (PlayerPrefs.GetInt(CompletedKey, 0) == 1)
            {
                BuildRecollectionEntry(root);
            }

            BuildDialog(root);
            BuildSettings(root);
            BuildRecollection(root);

            _tapFx = UiFactory.CreateRect("TapFx", root);
            UiFactory.Stretch(_tapFx);
            if (_tapHandler != null)
            {
                _tapHandler.EffectLayer = _tapFx;
            }

            if (OpenRecollectionOnStart)
            {
                OpenRecollectionOnStart = false;
                SelectRecollection(Mathf.Clamp(RecollectionStartIndex, 0, MirrorLevelCatalog.Count - 1));
                RecollectionStartIndex = 0;
                ShowRecollection();
            }

            SfxPlayer.AttachToButtons(gameObject);
        }

        private void BuildTapLayer(RectTransform root)
        {
            Image tap = UiFactory.CreateImage("TapLayer", root, new Color(0f, 0f, 0f, 0f), true);
            UiFactory.Stretch(tap.rectTransform);
            _tapHandler = tap.gameObject.AddComponent<TapClickFx>();
        }

        private static void BuildDecorations(Transform root)
        {
            Image glowTop = UiFactory.CreateCircle("GlowTop", root, new Color(1f, 1f, 1f, 0.6f), 920f);
            UiFactory.SetAnchored(glowTop.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(660f, 260f), new Vector2(920f, 920f));

            Image glowBottom = UiFactory.CreateCircle("GlowBottom", root, new Color(1f, 1f, 1f, 0.4f), 720f);
            UiFactory.SetAnchored(glowBottom.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(-700f, -320f), new Vector2(720f, 720f));

            Image ringRight = UiFactory.CreateRing("RingRight", root, new Color(0.07f, 0.08f, 0.09f, 0.05f), 700f);
            UiFactory.SetAnchored(ringRight.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(700f, 80f), new Vector2(700f, 700f));

            Image ringLeft = UiFactory.CreateRing("RingLeft", root, new Color(0.07f, 0.08f, 0.09f, 0.03f), 420f);
            UiFactory.SetAnchored(ringLeft.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(-760f, 250f), new Vector2(420f, 420f));

            Image mirrorGlow = UiFactory.CreateImage("MirrorGlow", root, new Color(0.07f, 0.08f, 0.09f, 0.025f));
            UiFactory.SetAnchored(mirrorGlow.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(26f, 780f));

            Image mirrorLine = UiFactory.CreateImage("MirrorLine", root, new Color(0.07f, 0.08f, 0.09f, 0.09f));
            UiFactory.SetAnchored(mirrorLine.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1f, 760f));

            float[,] shards =
            {
                { -620f, 220f, 44f, 3f, 58f, 0.06f },
                { -520f, -170f, 72f, 2.5f, -32f, 0.05f },
                { 560f, 300f, 62f, 3f, 42f, 0.06f },
                { 630f, -60f, 92f, 2.5f, -58f, 0.05f },
                { -300f, 380f, 52f, 2.5f, 18f, 0.05f },
                { 330f, -362f, 82f, 2f, -14f, 0.04f },
                { 700f, 200f, 34f, 2f, 72f, 0.06f }
            };

            for (int index = 0; index < shards.GetLength(0); index++)
            {
                Image shard = UiFactory.CreateImage(
                    $"Shard{index}",
                    root,
                    new Color(0.07f, 0.08f, 0.09f, shards[index, 5]));
                UiFactory.SetAnchored(
                    shard.rectTransform,
                    new Vector2(0.5f, 0.5f),
                    new Vector2(shards[index, 0], shards[index, 1]),
                    new Vector2(shards[index, 2], shards[index, 3]));
                shard.rectTransform.localRotation = Quaternion.Euler(0f, 0f, shards[index, 4]);

                UiFloat drift = shard.gameObject.AddComponent<UiFloat>();
                drift.amplitude = 4f + index * 1.5f;
                drift.speed = 0.35f + index * 0.06f;
                drift.phase = index * 1.3f;
            }
        }

        private static void BuildCenter(Transform root)
        {
            RectTransform center = UiFactory.CreateRect("Center", root);
            UiFactory.SetAnchored(center, new Vector2(0.5f, 0.5f), new Vector2(0f, 40f), new Vector2(900f, 440f));

            Image logo = CreateTitleLogo(center);
            if (logo == null)
            {
                return;
            }

            CanvasGroup group = logo.gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0f;
            UiMotion.Run(UiMotion.ScaleFade(group, logo.rectTransform, 0.96f, 0.6f, 0.12f));
        }

        private static Image CreateTitleLogo(Transform parent)
        {
            Sprite sprite = Resources.Load<Sprite>("Art/title_logo");
            if (sprite == null)
            {
                Texture2D texture = Resources.Load<Texture2D>("Art/title_logo");
                if (texture == null)
                {
                    Debug.LogWarning("Title logo missing: Resources/Art/title_logo");
                    return null;
                }

                sprite = Sprite.Create(
                    texture,
                    new Rect(0f, 0f, texture.width, texture.height),
                    new Vector2(0.5f, 0.5f),
                    100f);
            }

            Image image = UiFactory.CreateImage("TitleLogo", parent, Color.white);
            image.sprite = sprite;
            image.preserveAspect = true;
            UiFactory.SetAnchored(
                image.rectTransform,
                new Vector2(0.5f, 0.5f),
                new Vector2(0f, 80f),
                new Vector2(600f, 288f));
            return image;
        }

        private void BuildCorners(Transform root)
        {
            CreateTriangleCorner(
                root,
                "AboutCorner",
                true,
                new Vector2(0f, 1f),
                new Vector2(0f, 1f),
                new Vector2(1f, 1f),
                new Vector2(0f, 1f),
                new Vector2(180f, -180f),
                new Vector2(-60f, 60f),
                0.08f,
                0,
                "关于 / 设置",
                "A B O U T",
                ShowAbout);

            CreateTriangleCorner(
                root,
                "ExitCorner",
                false,
                new Vector2(1f, 1f),
                new Vector2(1f, 1f),
                new Vector2(-1f, 1f),
                new Vector2(1f, 1f),
                new Vector2(-180f, -180f),
                new Vector2(60f, 60f),
                0.18f,
                1,
                "退出游戏",
                "E X I T",
                ShowExit);

            CreateTriangleCorner(
                root,
                "NoticeCorner",
                false,
                new Vector2(0f, 0f),
                new Vector2(0f, 0f),
                new Vector2(1f, -1f),
                new Vector2(0f, 0f),
                new Vector2(180f, 180f),
                new Vector2(-60f, -60f),
                0.28f,
                2,
                "公告 / 团队",
                "N O T I C E",
                ShowNotice);

            CreateTriangleCorner(
                root,
                "StartCorner",
                true,
                new Vector2(1f, 0f),
                new Vector2(1f, 0f),
                new Vector2(-1f, -1f),
                new Vector2(1f, 0f),
                new Vector2(-180f, 180f),
                new Vector2(60f, -60f),
                0.38f,
                3,
                "开始游戏",
                "S T A R T",
                StartMirrorChapter);

            Text version = UiFactory.CreateText(
                "Version",
                root,
                "版本 " + Application.version,
                15,
                UiFactory.TextTertiary);
            version.rectTransform.anchorMin = new Vector2(0.5f, 0f);
            version.rectTransform.anchorMax = new Vector2(0.5f, 0f);
            version.rectTransform.pivot = new Vector2(0.5f, 0f);
            version.rectTransform.anchoredPosition = new Vector2(0f, 36f);
            version.rectTransform.sizeDelta = new Vector2(300f, 28f);
            FadeIn(version, 0.4f, 0.6f);

            Button challenge = UiFactory.CreateGlassButton(
                "DailyChallenge", root, string.Empty, 18, false, StartChallenge);
            UiFactory.SetAnchored(
                challenge.GetComponent<RectTransform>(),
                new Vector2(0.5f, 0.5f),
                new Vector2(0f, -150f),
                new Vector2(340f, 52f));
            _challengeLabel = challenge.GetComponentInChildren<Text>();
            RefreshChallengeLabel();
            FadeIn(challenge.gameObject, 0.5f, 0.6f);
        }

        private void RefreshChallengeLabel()
        {
            if (_challengeLabel == null)
            {
                return;
            }

            DateTime today = DateTime.Now.Date;
            int dayKey = today.Year * 10000 + today.Month * 100 + today.Day;
            int doneDate = PlayerPrefs.GetInt(ChallengeDateKey, 0);
            float best = PlayerPrefs.GetFloat(ChallengeBestKey, 0f);
            if (doneDate == dayKey && best > 0f)
            {
                int seconds = Mathf.FloorToInt(best);
                _challengeLabel.text = $"今日挑战 · 最佳 {seconds / 60:00}:{seconds % 60:00}";
            }
            else
            {
                _challengeLabel.text = "今日挑战 · 未完成";
            }
        }

        private void StartChallenge()
        {
            if (_starting)
            {
                return;
            }

            _starting = true;
            DateTime today = DateTime.Now.Date;
            int daySeed = today.Year * 10000 + today.Month * 100 + today.Day;
            MirrorChapter.ChallengeMode = true;
            MirrorChapter.ChallengeSeed = daySeed;
            MirrorChapter.RequestedLevel = -1;
            // 模板限定第 3–9 关，跳过前两关教学。
            MirrorChapter.ChallengeTemplate = 2 + (daySeed / 7) % 7;
            SfxPlayer.PlayStart();

            if (GameFlow.Instance != null)
            {
                GameFlow.Instance.LoadMirrorChapter();
                return;
            }

            SceneManager.LoadScene("MirrorChapter");
        }

        private static void CreateTriangleCorner(
            Transform root,
            string name,
            bool dark,
            Vector2 anchor,
            Vector2 pivot,
            Vector2 mirror,
            Vector2 labelAnchor,
            Vector2 labelPosition,
            Vector2 slideOffset,
            float delay,
            int flowIndex,
            string titleText,
            string captionText,
            Action onClick)
        {
            const float size = 540f;

            RectTransform holder = UiFactory.CreateRect(name, root);
            holder.anchorMin = anchor;
            holder.anchorMax = anchor;
            holder.pivot = pivot;
            holder.anchoredPosition = Vector2.zero;
            holder.sizeDelta = new Vector2(size, size);

            Image triangle = UiFactory.CreateImage("Triangle", holder, Color.white);
            triangle.sprite = GetTriangleSprite(dark);
            triangle.type = Image.Type.Simple;
            triangle.raycastTarget = true;
            triangle.alphaHitTestMinimumThreshold = 0.1f;
            UiFactory.Stretch(triangle.rectTransform);
            triangle.rectTransform.localScale = new Vector3(mirror.x, mirror.y, 1f);

            Material flow = GetTriangleFlowMaterial(flowIndex, dark);
            if (flow != null)
            {
                triangle.material = flow;
            }

            Button button = holder.gameObject.AddComponent<Button>();
            button.targetGraphic = triangle;

            ColorBlock colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(0.92f, 0.92f, 0.94f, 1f);
            colors.pressedColor = new Color(0.42f, 0.43f, 0.46f, 1f);
            colors.selectedColor = Color.white;
            colors.disabledColor = new Color(0.8f, 0.8f, 0.8f, 0.5f);
            colors.fadeDuration = 0.07f;
            button.colors = colors;
            button.onClick.AddListener(() => onClick());

            UiPressScale press = holder.gameObject.AddComponent<UiPressScale>();
            press.hoverScale = 1.012f;
            press.pressScale = 0.986f;

            Color titleColor = dark ? Color.white : UiFactory.TextPrimary;
            Text title = UiFactory.CreateText("Title", holder, titleText, 34, titleColor);
            title.raycastTarget = false;
            title.rectTransform.anchorMin = labelAnchor;
            title.rectTransform.anchorMax = labelAnchor;
            title.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            title.rectTransform.anchoredPosition = labelPosition + new Vector2(0f, 14f);
            title.rectTransform.sizeDelta = new Vector2(380f, 48f);

            Color captionColor = dark
                ? new Color(1f, 1f, 1f, 0.58f)
                : new Color(0.07f, 0.08f, 0.09f, 0.55f);
            Text caption = UiFactory.CreateText("Caption", holder, captionText, 11, captionColor);
            caption.raycastTarget = false;
            caption.rectTransform.anchorMin = labelAnchor;
            caption.rectTransform.anchorMax = labelAnchor;
            caption.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            caption.rectTransform.anchoredPosition = labelPosition + new Vector2(0f, -26f);
            caption.rectTransform.sizeDelta = new Vector2(380f, 20f);

            Entrance(holder, slideOffset, delay);
        }

        private static readonly Material[] _triangleFlowMaterials = new Material[4];
        private static Shader _triangleFlowShader;

        private static Material GetTriangleFlowMaterial(int index, bool dark)
        {
            if (index < 0 || index >= _triangleFlowMaterials.Length)
            {
                return null;
            }

            if (_triangleFlowMaterials[index] != null)
            {
                return _triangleFlowMaterials[index];
            }

            if (_triangleFlowShader == null)
            {
                _triangleFlowShader = Resources.Load<Shader>("Shaders/TriangleFlow");
            }

            if (_triangleFlowShader == null)
            {
                return null;
            }

            Material material = new Material(_triangleFlowShader);
            material.name = dark ? "TriangleFlowDark" + index : "TriangleFlowLight" + index;
            material.SetColor(
                "_ColorA",
                dark
                    ? new Color(0.035f, 0.04f, 0.05f, 1f)
                    : new Color(0.99f, 0.99f, 1f, 1f));
            material.SetColor(
                "_ColorB",
                dark
                    ? new Color(0.22f, 0.23f, 0.27f, 1f)
                    : new Color(0.72f, 0.75f, 0.80f, 1f));
            material.SetFloat("_Speed", 0.32f);
            material.SetFloat("_Phase", index * 1.7f);
            _triangleFlowMaterials[index] = material;
            return material;
        }

        private static Sprite _triangleDark;
        private static Sprite _triangleLight;

        /// <summary>
        /// 运行时生成实心渐变三角形贴图：直角在左上，斜边从右上到左下。
        /// 其余三个角通过 Image.localScale 镜像复用同一张贴图。
        /// </summary>
        private static Sprite GetTriangleSprite(bool dark)
        {
            if (dark && _triangleDark != null)
            {
                return _triangleDark;
            }

            if (!dark && _triangleLight != null)
            {
                return _triangleLight;
            }

            const int size = 512;
            Color corner = dark
                ? new Color(0.035f, 0.04f, 0.05f, 1f)
                : new Color(0.99f, 0.99f, 1f, 1f);
            Color edge = dark
                ? new Color(0.20f, 0.21f, 0.24f, 1f)
                : new Color(0.78f, 0.80f, 0.84f, 1f);

            Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            texture.name = dark ? "TriangleDark" : "TriangleLight";
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.filterMode = FilterMode.Bilinear;

            Color[] pixels = new Color[size * size];
            float denom = size - 1f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float alpha = Mathf.Clamp01((y - x) + 0.5f);
                    float t = Mathf.Clamp01((x + (size - 1 - y)) / denom);
                    Color color = Color.Lerp(corner, edge, Mathf.SmoothStep(0f, 1f, t));
                    color.a = alpha;
                    pixels[y * size + x] = color;
                }
            }

            texture.SetPixels(pixels);
            texture.Apply(false, false);

            Sprite sprite = Sprite.Create(
                texture,
                new Rect(0f, 0f, size, size),
                new Vector2(0.5f, 0.5f),
                100f);

            if (dark)
            {
                _triangleDark = sprite;
            }
            else
            {
                _triangleLight = sprite;
            }

            return sprite;
        }

        private static void Entrance(RectTransform rect, Vector2 offset, float delay)
        {
            CanvasGroup group = rect.gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0f;
            UiMotion.Run(UiMotion.SlideFade(group, rect, offset, 0.45f, delay));
        }

        private void BuildRecollectionEntry(Transform root)
        {
            Button button = CreateDarkPill(
                root,
                "RecollectionEntry",
                "回忆 · RECOLLECTION",
                new Vector2(0f, 86f),
                new Vector2(300f, 56f),
                20,
                ShowRecollection);
            _recollectionEntry = button.gameObject;
            FadeIn(button.gameObject, 0.5f, 0.5f);
        }

        private static Button CreateDarkPill(
            Transform parent,
            string name,
            string label,
            Vector2 position,
            Vector2 size,
            int fontSize,
            Action onClick)
        {
            RectTransform root = UiFactory.CreateRect(name, parent);
            UiFactory.SetAnchored(root, new Vector2(0.5f, 0f), position, size);

            Image fill = UiFactory.CreateImage("Fill", root, new Color(0.06f, 0.07f, 0.09f, 0.94f));
            fill.sprite = UiFactory.RoundedButtonSprite;
            fill.type = Image.Type.Sliced;
            fill.raycastTarget = true;
            UiFactory.Stretch(fill.rectTransform);

            Image stroke = UiFactory.CreateImage("Stroke", root, new Color(1f, 1f, 1f, 0.18f));
            stroke.sprite = UiFactory.RoundedButtonStrokeSprite;
            stroke.type = Image.Type.Sliced;
            UiFactory.Stretch(stroke.rectTransform);

            Text text = UiFactory.CreateText("Label", root, label, fontSize, Color.white);
            UiFactory.Stretch(text.rectTransform);
            text.raycastTarget = false;

            Button button = root.gameObject.AddComponent<Button>();
            button.targetGraphic = fill;

            ColorBlock colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(0.9f, 0.91f, 0.93f, 1f);
            colors.pressedColor = new Color(0.74f, 0.75f, 0.78f, 1f);
            colors.selectedColor = Color.white;
            colors.disabledColor = new Color(1f, 1f, 1f, 0.4f);
            colors.fadeDuration = 0.08f;
            button.colors = colors;

            button.onClick.AddListener(() => onClick());
            root.gameObject.AddComponent<UiPressScale>();
            return button;
        }

        private void BuildRecollection(Transform root)
        {
            RectTransform page = UiFactory.CreateRect("Recollection", root);
            UiFactory.Stretch(page);

            _recollectionGroup = page.gameObject.AddComponent<CanvasGroup>();
            _recollectionGroup.alpha = 0f;
            _recollectionGroup.blocksRaycasts = false;
            _recollectionGroup.interactable = false;

            Image background = UiFactory.CreateImage("Background", page, UiFactory.Background, true);
            UiFactory.Stretch(background.rectTransform);

            Image panel = UiFactory.CreateImage("Panel", page, new Color(0.942f, 0.947f, 0.955f, 1f), true);
            UiFactory.SetAnchored(panel.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(660f, 0f), new Vector2(600f, 1080f));

            Image separator = UiFactory.CreateImage("Separator", page, UiFactory.Hairline, false);
            UiFactory.SetAnchored(separator.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(360f, 0f), new Vector2(1f, 1080f));

            Text eyebrow = UiFactory.CreateText(
                "Eyebrow",
                page,
                "R E C O L L E C T I O N",
                13,
                UiFactory.TextTertiary,
                TextAnchor.MiddleLeft);
            SetLeftAligned(eyebrow.rectTransform, -840f, 500f, 600f, 24f);

            Text title = UiFactory.CreateText("Title", page, "回忆", 46, UiFactory.TextPrimary, TextAnchor.MiddleLeft);
            SetLeftAligned(title.rectTransform, -840f, 448f, 600f, 60f);

            Text subtitle = UiFactory.CreateText(
                "Subtitle",
                page,
                "九段自我 · 重新拼合",
                18,
                UiFactory.TextSecondary,
                TextAnchor.MiddleLeft);
            SetLeftAligned(subtitle.rectTransform, -840f, 398f, 650f, 30f);

            Image headerLine = UiFactory.CreateHairline("Line", page, UiFactory.Hairline);
            UiFactory.SetAnchored(headerLine.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(-690f, 368f), new Vector2(300f, 1f));

            _recollectionFills = new Image[MirrorLevelCatalog.Count];
            _recollectionLabels = new Text[MirrorLevelCatalog.Count];
            _recollectionNumbers = new Text[MirrorLevelCatalog.Count];
            _recollectionShards = new Text[MirrorLevelCatalog.Count];
            _recollectionCards = new RectTransform[MirrorLevelCatalog.Count];
            _recollectionCardGroups = new CanvasGroup[MirrorLevelCatalog.Count];

            RectTransform constellation = UiFactory.CreateRect("Constellation", page);
            UiFactory.Stretch(constellation);

            int[] links =
            {
                0, 1, 1, 2, 2, 3, 0, 4, 4, 5, 5, 6,
                2, 5, 6, 3, 4, 7, 7, 8, 8, 6
            };
            for (int i = 0; i < links.Length; i += 2)
            {
                CreateConnector(constellation, RecollectionPositions[links[i]], RecollectionPositions[links[i + 1]]);
            }

            for (int index = 0; index < MirrorLevelCatalog.Count; index++)
            {
                int memoryIndex = index;
                Vector2 position = RecollectionPositions[index];
                RectTransform entry = UiFactory.CreateRect($"Memory{index + 1}", constellation);
                UiFactory.SetAnchored(entry, new Vector2(0.5f, 0.5f), position, new Vector2(160f, 100f));

                Image fill = UiFactory.CreateImage("Fill", entry, Color.white);
                fill.sprite = UiFactory.RoundedButtonSprite;
                fill.type = Image.Type.Sliced;
                fill.raycastTarget = true;
                UiFactory.Stretch(fill.rectTransform);

                Image stroke = UiFactory.CreateImage("Stroke", entry, UiFactory.Hairline);
                stroke.sprite = UiFactory.RoundedButtonStrokeSprite;
                stroke.type = Image.Type.Sliced;
                UiFactory.Stretch(stroke.rectTransform);

                Text number = UiFactory.CreateText(
                    "Number",
                    entry,
                    (index + 1).ToString("00"),
                    12,
                    UiFactory.TextTertiary,
                    TextAnchor.UpperLeft);
                number.raycastTarget = false;
                UiFactory.SetAnchored(number.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(-52f, 34f), new Vector2(40f, 18f));

                Text label = UiFactory.CreateText(
                    "Label",
                    entry,
                    MirrorLevelCatalog.Levels[index].Title,
                    18,
                    UiFactory.TextPrimary);
                label.raycastTarget = false;
                UiFactory.SetAnchored(label.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, -8f), new Vector2(140f, 30f));

                Text shard = UiFactory.CreateText(
                    "Shard",
                    entry,
                    "◇",
                    12,
                    UiFactory.TextTertiary);
                shard.raycastTarget = false;
                UiFactory.SetAnchored(shard.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(52f, 34f), new Vector2(24f, 16f));

                Button button = entry.gameObject.AddComponent<Button>();
                button.targetGraphic = fill;
                button.onClick.AddListener(() =>
                {
                    SelectRecollection(memoryIndex);
                    SpawnSelectEffect(RecollectionPositions[memoryIndex]);
                });
                entry.gameObject.AddComponent<UiPressScale>();

                _recollectionFills[index] = fill;
                _recollectionLabels[index] = label;
                _recollectionNumbers[index] = number;
                _recollectionShards[index] = shard;
                _recollectionCards[index] = entry;
                _recollectionCardGroups[index] = entry.gameObject.AddComponent<CanvasGroup>();
            }

            _recollectionTitle = UiFactory.CreateText(
                "DetailTitle",
                page,
                string.Empty,
                30,
                UiFactory.TextPrimary,
                TextAnchor.MiddleLeft);
            SetLeftAligned(_recollectionTitle.rectTransform, 400f, 380f, 520f, 44f);

            Image detailLine = UiFactory.CreateHairline("DetailLine", page, UiFactory.Hairline);
            UiFactory.SetAnchored(detailLine.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(660f, 346f), new Vector2(520f, 1f));

            CreateDetailLabel(page, "情 节", 300f);
            _recollectionStory = CreateDetailBody(page, 230f, 100f);

            CreateDetailLabel(page, "背 景", 110f);
            _recollectionScene = CreateDetailBody(page, 40f, 100f);

            CreateDetailLabel(page, "寓 意", -80f);
            _recollectionMeaning = CreateDetailBody(page, -150f, 100f);

            RectTransform replay = UiFactory.CreateRect("Replay", page);
            UiFactory.SetAnchored(replay, new Vector2(0.5f, 0.5f), new Vector2(660f, -330f), new Vector2(280f, 56f));

            Image replayFill = UiFactory.CreateImage("Fill", replay, UiFactory.TextPrimary, true);
            replayFill.sprite = UiFactory.RoundedButtonSprite;
            replayFill.type = Image.Type.Sliced;
            UiFactory.Stretch(replayFill.rectTransform);

            Button replayButton = replay.gameObject.AddComponent<Button>();
            replayButton.targetGraphic = replayFill;
            ColorBlock colors = replayButton.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(0.9f, 0.9f, 0.9f, 1f);
            colors.pressedColor = new Color(0.74f, 0.74f, 0.74f, 1f);
            colors.selectedColor = Color.white;
            colors.fadeDuration = 0.08f;
            replayButton.colors = colors;
            replayButton.onClick.AddListener(ReplaySelected);

            Text replayLabel = UiFactory.CreateText("Label", replay, "重玩这一关", 20, Color.white);
            UiFactory.Stretch(replayLabel.rectTransform);
            replayLabel.raycastTarget = false;
            replay.gameObject.AddComponent<UiPressScale>();

            bool achieved = PlayerPrefs.GetInt(AchievementKey, 0) == 1;
            Image badge = UiFactory.CreateImage(
                "Achievement",
                page,
                achieved ? UiFactory.TextPrimary : new Color(0.9f, 0.91f, 0.92f, 1f));
            badge.sprite = UiFactory.RoundedButtonSprite;
            badge.type = Image.Type.Sliced;
            UiFactory.SetAnchored(badge.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(660f, -420f), new Vector2(500f, 46f));

            Text badgeText = UiFactory.CreateText(
                "AchievementLabel",
                badge.transform,
                achieved ? "成就 · 与自我重逢" : "成就 · 尚未解锁",
                15,
                achieved ? Color.white : UiFactory.TextTertiary);
            UiFactory.Stretch(badgeText.rectTransform, 20f, 0f, 20f, 0f);

            Text footerHint = UiFactory.CreateText(
                "FooterHint",
                page,
                "选择一段记忆，重新走一遍",
                13,
                UiFactory.TextTertiary,
                TextAnchor.MiddleLeft);
            SetLeftAligned(footerHint.rectTransform, 400f, -470f, 520f, 24f);
            _recollectionEnding = footerHint;

            CreateCircleButton(page, "×", new Vector2(860f, 500f), HideRecollection);

            _recollectionFx = UiFactory.CreateRect("Fx", page);
            UiFactory.Stretch(_recollectionFx);

            _recollectionRoot = page.gameObject;
            _recollectionRoot.SetActive(false);

            SelectRecollection(0);
        }

        private static void SetLeftAligned(RectTransform rect, float leftX, float y, float width, float height)
        {
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0f, 0.5f);
            rect.anchoredPosition = new Vector2(leftX, y);
            rect.sizeDelta = new Vector2(width, height);
        }

        private static void CreateConnector(RectTransform parent, Vector2 from, Vector2 to)
        {
            Vector2 delta = to - from;
            Image line = UiFactory.CreateImage("Link", parent, new Color(0.07f, 0.08f, 0.09f, 0.16f), false);
            RectTransform rect = line.rectTransform;
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = (from + to) * 0.5f;
            rect.sizeDelta = new Vector2(delta.magnitude, 1f);
            rect.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg);
        }

        private static void CreateDetailLabel(Transform parent, string text, float y)
        {
            Text label = UiFactory.CreateText("DetailLabel", parent, text, 12, UiFactory.TextTertiary, TextAnchor.MiddleLeft);
            SetLeftAligned(label.rectTransform, 400f, y, 520f, 20f);
        }

        private static Text CreateDetailBody(Transform parent, float y, float height)
        {
            Text body = UiFactory.CreateText(
                "DetailBody",
                parent,
                string.Empty,
                17,
                UiFactory.TextPrimary,
                TextAnchor.UpperLeft);
            body.lineSpacing = 1.4f;
            body.verticalOverflow = VerticalWrapMode.Overflow;
            SetLeftAligned(body.rectTransform, 400f, y, 520f, height);
            return body;
        }

        private void SpawnSelectEffect(Vector2 position)
        {
            UiClickFx.Spawn(_recollectionFx, position, Color.white);
        }

        private void SelectRecollection(int index)
        {
            if (_recollectionFills == null)
            {
                return;
            }

            _recollectionIndex = Mathf.Clamp(index, 0, MirrorLevelCatalog.Count - 1);
            MirrorLevelRecord record = MirrorLevelCatalog.Levels[_recollectionIndex];
            _recollectionTitle.text = $"第 {_recollectionIndex + 1} 关 · {record.Title}";
            _recollectionStory.text = record.Story;
            _recollectionScene.text = record.Scene;
            _recollectionMeaning.text = record.Meaning;

            for (int i = 0; i < _recollectionFills.Length; i++)
            {
                bool selected = i == _recollectionIndex;
                _recollectionFills[i].color = selected ? UiFactory.TextPrimary : Color.white;
                _recollectionLabels[i].color = selected ? Color.white : UiFactory.TextPrimary;
                _recollectionNumbers[i].color = selected
                    ? new Color(1f, 1f, 1f, 0.56f)
                    : UiFactory.TextTertiary;
            }
        }

        private void ShowRecollection()
        {
            if (_recollectionRoot == null)
            {
                return;
            }

            CloseDialogImmediate();
            CloseSettingsImmediate();

            RefreshRecollectionEnding();

            _recollectionRoot.SetActive(true);
            _recollectionRoot.transform.SetAsLastSibling();
            _recollectionGroup.blocksRaycasts = true;
            _recollectionGroup.interactable = true;

            if (_recollectionHideRoutine != null)
            {
                StopCoroutine(_recollectionHideRoutine);
                _recollectionHideRoutine = null;
            }

            _recollectionBusy = false;
            UiMotion.Run(UiMotion.Fade(_recollectionGroup, 1f, 0.22f));

            if (_recollectionCards != null)
            {
                int shardMask = PlayerPrefs.GetInt(ShardsKey, 0);
                for (int i = 0; i < _recollectionCards.Length; i++)
                {
                    RectTransform card = _recollectionCards[i];
                    CanvasGroup cardGroup = _recollectionCardGroups[i];
                    if (card == null || cardGroup == null)
                    {
                        continue;
                    }

                    Text shard = _recollectionShards != null ? _recollectionShards[i] : null;
                    if (shard != null)
                    {
                        bool collected = (shardMask & (1 << i)) != 0;
                        shard.text = collected ? "◆" : "◇";
                        shard.color = collected ? UiFactory.Accent : UiFactory.TextTertiary;
                    }

                    cardGroup.alpha = 0f;
                    card.localScale = Vector3.one * 0.92f;
                    UiMotion.Run(UiMotion.ScaleFade(cardGroup, card, 0.92f, 0.3f, 0.035f * i));
                }
            }
        }

        private void RefreshRecollectionEnding()
        {
            if (_recollectionEnding == null)
            {
                return;
            }

            int mask = PlayerPrefs.GetInt(ShardsKey, 0);
            int count = 0;
            for (int i = 0; i < MirrorLevelCatalog.Count; i++)
            {
                if ((mask & (1 << i)) != 0)
                {
                    count++;
                }
            }

            _recollectionEnding.text =
                $"结局 · {MirrorChapter.ResolveEndingName(count)}　碎片 {count}/{MirrorLevelCatalog.Count}";
        }

        private void HideRecollection()
        {
            if (_recollectionRoot == null || !_recollectionRoot.activeSelf || _recollectionBusy)
            {
                return;
            }

            _recollectionBusy = true;
            _recollectionHideRoutine = StartCoroutine(HideRecollectionRoutine());
        }

        private IEnumerator HideRecollectionRoutine()
        {
            yield return UiMotion.Fade(_recollectionGroup, 0f, 0.18f);

            _recollectionRoot.SetActive(false);
            _recollectionGroup.blocksRaycasts = false;
            _recollectionGroup.interactable = false;
            _recollectionBusy = false;
            _recollectionHideRoutine = null;
        }

        private void ReplaySelected()
        {
            if (_recollectionBusy)
            {
                return;
            }

            _recollectionBusy = true;
            MirrorChapter.RequestedLevel = _recollectionIndex;

            if (GameFlow.Instance != null)
            {
                GameFlow.Instance.LoadMirrorChapter();
                return;
            }

            SceneManager.LoadScene("MirrorChapter");
        }

        private void BuildDialog(Transform root)
        {
            RectTransform dialog = UiFactory.CreateRect("Dialog", root);
            UiFactory.Stretch(dialog);

            _dialogGroup = dialog.gameObject.AddComponent<CanvasGroup>();
            _dialogGroup.alpha = 0f;
            _dialogGroup.blocksRaycasts = false;
            _dialogGroup.interactable = false;

            Image dim = UiFactory.CreateImage("Dim", dialog, new Color(0.04f, 0.05f, 0.06f, 0.2f), true);
            UiFactory.Stretch(dim.rectTransform);

            _dialogCard = UiFactory.CreateGlassCard("DialogCard", dialog, new Vector2(760f, 620f));
            UiFactory.SetAnchored(_dialogCard, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(760f, 620f));

            _dialogTitle = UiFactory.CreateText("Title", _dialogCard, string.Empty, 30, UiFactory.TextPrimary);
            UiFactory.SetAnchored(_dialogTitle.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 244f), new Vector2(600f, 44f));

            // 开发团队弹窗的标题可点击：连续点击 15 次解锁全部关卡与回忆，供调试使用。
            _dialogTitle.raycastTarget = true;
            Button titleButton = _dialogTitle.gameObject.AddComponent<Button>();
            titleButton.transition = Selectable.Transition.None;
            titleButton.targetGraphic = _dialogTitle;
            titleButton.onClick.AddListener(OnDialogTitleClicked);

            Image line = UiFactory.CreateHairline("Line", _dialogCard, UiFactory.Hairline);
            UiFactory.SetAnchored(line.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 208f), new Vector2(72f, 1f));

            // 正文放进滚动视口，公告内容再长也不会溢出卡片。
            RectTransform bodyViewport = UiFactory.CreateRect("BodyViewport", _dialogCard);
            UiFactory.SetAnchored(
                bodyViewport,
                new Vector2(0.5f, 0.5f),
                new Vector2(0f, 16f),
                new Vector2(660f, 372f));
            Image viewportHit = bodyViewport.gameObject.AddComponent<Image>();
            viewportHit.color = new Color(0f, 0f, 0f, 0f);
            viewportHit.raycastTarget = true;
            bodyViewport.gameObject.AddComponent<RectMask2D>();

            _dialogBody = UiFactory.CreateText(
                "Body",
                bodyViewport,
                string.Empty,
                20,
                UiFactory.TextPrimary,
                TextAnchor.UpperLeft);
            _dialogBody.lineSpacing = 1.35f;
            _dialogBody.verticalOverflow = VerticalWrapMode.Overflow;
            _dialogBody.rectTransform.anchorMin = new Vector2(0f, 1f);
            _dialogBody.rectTransform.anchorMax = new Vector2(1f, 1f);
            _dialogBody.rectTransform.pivot = new Vector2(0.5f, 1f);
            _dialogBody.rectTransform.anchoredPosition = Vector2.zero;
            _dialogBody.rectTransform.sizeDelta = new Vector2(0f, 0f);
            ContentSizeFitter bodyFit = _dialogBody.gameObject.AddComponent<ContentSizeFitter>();
            bodyFit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            _dialogScroll = bodyViewport.gameObject.AddComponent<ScrollRect>();
            _dialogScroll.viewport = bodyViewport;
            _dialogScroll.content = _dialogBody.rectTransform;
            _dialogScroll.horizontal = false;
            _dialogScroll.vertical = true;
            _dialogScroll.movementType = ScrollRect.MovementType.Clamped;
            _dialogScroll.scrollSensitivity = 30f;

            _dialogPrimary = UiFactory.CreateGlassButton(
                "Primary", _dialogCard, "知道了", 24, true, OnDialogPrimary);
            UiFactory.SetAnchored(
                _dialogPrimary.GetComponent<RectTransform>(),
                new Vector2(0.5f, 0.5f),
                new Vector2(110f, -252f),
                new Vector2(220f, 56f));
            _dialogPrimaryLabel = _dialogPrimary.GetComponentInChildren<Text>();

            _dialogSecondary = UiFactory.CreateGlassButton(
                "Secondary", _dialogCard, "取消", 22, false, OnDialogSecondary);
            UiFactory.SetAnchored(
                _dialogSecondary.GetComponent<RectTransform>(),
                new Vector2(0.5f, 0.5f),
                new Vector2(-110f, -252f),
                new Vector2(180f, 56f));
            _dialogSecondaryLabel = _dialogSecondary.GetComponentInChildren<Text>();

            CreateCircleButton(_dialogCard, "×", new Vector2(340f, 250f), HideDialog);

            _dialogRoot = dialog.gameObject;
            _dialogRoot.SetActive(false);
        }

        private static Button CreateCircleButton(
            Transform parent,
            string label,
            Vector2 position,
            Action onClick)
        {
            Image circle = UiFactory.CreateCircle("CircleButton", parent, new Color(1f, 1f, 1f, 0.72f), 40f);
            circle.raycastTarget = true;
            UiFactory.SetAnchored(circle.rectTransform, new Vector2(0.5f, 0.5f), position, new Vector2(40f, 40f));

            Button button = circle.gameObject.AddComponent<Button>();
            button.targetGraphic = circle;
            button.onClick.AddListener(() => onClick());

            Text text = UiFactory.CreateText("Label", circle.transform, label, 22, UiFactory.TextPrimary);
            UiFactory.Stretch(text.rectTransform);

            circle.gameObject.AddComponent<UiPressScale>();
            return button;
        }

        private void ShowAbout()
        {
            ShowDialog(
                "关于",
                "《解离症》是一款以解离体验为灵感的横版心理治愈解谜游戏。\n\n" +
                "你与镜中的自己反向同行：你向右，镜像向左；跳跃只属于当前角色，切换键把控制权交给另一个人。两侧地形并不相同，只有找到对两个人都成立的路线，才能一起抵达出口。\n\n" +
                "官方网站：privacy.xn--rhyr4ib67a.top\n\n" +
                "本作不是功能游戏，不能替代专业诊断或治疗。",
                "知道了",
                HideDialog,
                "设置",
                ShowSettings);
        }

        private void ShowTeam()
        {
            _teamTapCount = 0;
            ShowDialog(
                "开发团队",
                "开心果工作室\n\n" +
                "策划 / 程序 / 美术：开心果工作室\n" +
                "引擎：Unity 6 · 2D URP\n\n" +
                "官方主页：taptap.cn/user/805676112\n" +
                "联系邮箱：tuooiwc@foxmail.com\n\n" +
                "感谢每一位愿意理解「自我断裂」的人。",
                "访问 TapTap 主页",
                () => Application.OpenURL("https://www.taptap.cn/user/805676112"),
                "联系邮箱",
                () => Application.OpenURL("mailto:tuooiwc@foxmail.com"));
        }

        private void OnDialogTitleClicked()
        {
            if (_dialogTitle == null || _dialogTitle.text != "开发团队")
            {
                return;
            }

            _teamTapCount++;
            if (_teamTapCount < 15)
            {
                return;
            }

            _teamTapCount = 0;
            UnlockAllForDebug();
        }

        /// <summary>调试入口：解锁全部关卡与回忆，并补齐完成、成就标记。</summary>
        private void UnlockAllForDebug()
        {
            PlayerPrefs.SetInt(UnlockedKey, MirrorLevelCatalog.Count);
            PlayerPrefs.SetInt(CompletedKey, 1);
            PlayerPrefs.SetInt(AchievementKey, 1);
            PlayerPrefs.SetInt(SkippedKey, 0);
            PlayerPrefs.Save();

            if (_recollectionEntry == null && _root != null)
            {
                BuildRecollectionEntry(_root);
            }

            HideDialog();
            ShowRecollection();
        }

        private void ShowNotice()
        {
            ShowDialog(
                "公告",
                "版本 " + Application.version + "\n\n" +
                "· 第 7/9 关新增回响锚点：走进去后影子会延迟重放你的操作 8 秒\n" +
                "· 第 4/6/8/9 关出现潮汐平台：发白闪烁后短暂虚化，看准实体窗口通过\n" +
                "· 第 5 关起出现镜面锚点：走进锚点即可与镜中的自己交换位置\n" +
                "· 左右两侧新增密集流星背景：白底黑流星、黑底白流星\n" +
                "· 平台改为黑白双色磨砂质感，取消每关配色\n" +
                "· 切换角色时只显示当前一侧平台，另一侧保留人物与脚下虚影\n" +
                "· 两个终点常驻显示，考验路线记忆\n" +
                "· 切换与进关加入横滑入场动画\n" +
                "· 腐蚀平台改为绿色裂隙石板，玻璃平台加入渐变与高光\n" +
                "· 升降台横扫销毁物改为棱刃造型\n" +
                "· 人物新增呼吸、眨眼、行走弹跳、落地压缩与转向挤压\n" +
                "· 过关自动进入下一关，不再显示提示文字与按钮\n" +
                "· 失败不再显示「镜面破碎」提示\n" +
                "· 每侧 8 层随机平台，前两关教学，后两关高难\n" +
                "· 新增二段跳、镜像开关、失败 8 次跳过（不计成就）\n" +
                "· 新增玻璃平台（5 秒后破碎）与腐蚀平台（强制换人）\n" +
                "· 启动隐私门禁：同意后才启动 Unity 引擎\n" +
                "· 接入 TapTap 登录与官方实名认证\n" +
                "· 官网：privacy.xn--rhyr4ib67a.top\n\n" +
                "欢迎反馈。",
                "知道了",
                HideDialog,
                "开发团队",
                ShowTeam);
        }

        private void ShowExit()
        {
            ShowDialog(
                "退出游戏",
                "确定要退出《解离症》吗？",
                "退出",
                QuitGame,
                "取消");
        }

        private void ShowDialog(
            string title,
            string body,
            string primaryLabel,
            Action primaryAction,
            string secondaryLabel,
            Action secondaryAction = null)
        {
            CloseSettingsImmediate();

            _dialogTitle.text = title;
            _dialogBody.text = body;
            if (_dialogScroll != null)
            {
                _dialogScroll.verticalNormalizedPosition = 1f;
            }
            _dialogPrimaryLabel.text = primaryLabel;
            _dialogAction = primaryAction;
            _dialogSecondaryAction = secondaryAction ?? HideDialog;

            bool hasSecondary = !string.IsNullOrEmpty(secondaryLabel);
            _dialogSecondary.gameObject.SetActive(hasSecondary);
            if (hasSecondary)
            {
                _dialogSecondaryLabel.text = secondaryLabel;
            }

            _dialogPrimary.GetComponent<RectTransform>().anchoredPosition =
                new Vector2(hasSecondary ? 110f : 0f, -252f);

            _dialogRoot.SetActive(true);
            _dialogRoot.transform.SetAsLastSibling();
            _dialogGroup.blocksRaycasts = true;
            _dialogGroup.interactable = true;

            if (_dialogHideRoutine != null)
            {
                StopCoroutine(_dialogHideRoutine);
                _dialogHideRoutine = null;
            }

            _dialogBusy = false;
            UiMotion.Run(UiMotion.ScaleFade(_dialogGroup, _dialogCard, 0.96f, 0.26f));
        }

        private void OnDialogPrimary()
        {
            Action action = _dialogAction;
            if (action != null)
            {
                action();
                return;
            }

            HideDialog();
        }

        private void OnDialogSecondary()
        {
            Action action = _dialogSecondaryAction;
            if (action != null)
            {
                action();
                return;
            }

            HideDialog();
        }

        private void HideDialog()
        {
            if (_dialogRoot == null || !_dialogRoot.activeSelf || _dialogBusy)
            {
                return;
            }

            _dialogBusy = true;
            _dialogHideRoutine = StartCoroutine(HideDialogRoutine());
        }

        private IEnumerator HideDialogRoutine()
        {
            yield return UiMotion.Fade(_dialogGroup, 0f, 0.18f);

            _dialogRoot.SetActive(false);
            _dialogGroup.blocksRaycasts = false;
            _dialogGroup.interactable = false;
            _dialogBusy = false;
            _dialogHideRoutine = null;
        }

        private void CloseDialogImmediate()
        {
            if (_dialogHideRoutine != null)
            {
                StopCoroutine(_dialogHideRoutine);
                _dialogHideRoutine = null;
            }

            _dialogBusy = false;
            if (_dialogRoot != null)
            {
                _dialogRoot.SetActive(false);
            }

            if (_dialogGroup != null)
            {
                _dialogGroup.blocksRaycasts = false;
                _dialogGroup.interactable = false;
            }
        }

        private void BuildSettings(Transform root)
        {
            RectTransform panel = UiFactory.CreateRect("Settings", root);
            UiFactory.Stretch(panel);

            _settingsGroup = panel.gameObject.AddComponent<CanvasGroup>();
            _settingsGroup.alpha = 0f;
            _settingsGroup.blocksRaycasts = false;
            _settingsGroup.interactable = false;

            Image background = UiFactory.CreateImage("Background", panel, UiFactory.Background, true);
            UiFactory.Stretch(background.rectTransform);

            Text eyebrow = UiFactory.CreateText(
                "Eyebrow", panel, "S E T T I N G S", 15, UiFactory.TextTertiary, TextAnchor.MiddleLeft);
            SetLeftAligned(eyebrow.rectTransform, -840f, 470f, 600f, 24f);

            Text title = UiFactory.CreateText("Title", panel, "设置", 46, UiFactory.TextPrimary, TextAnchor.MiddleLeft);
            SetLeftAligned(title.rectTransform, -840f, 416f, 600f, 60f);

            Image line = UiFactory.CreateHairline("Line", panel, UiFactory.Hairline);
            SetLeftAligned(line.rectTransform, -840f, 374f, 300f, 1f);

            Text musicLabel = UiFactory.CreateText(
                "MusicLabel", panel, "背景音乐", 22, UiFactory.TextPrimary, TextAnchor.MiddleLeft);
            SetLeftAligned(musicLabel.rectTransform, -840f, 300f, 200f, 40f);

            Button musicToggle = UiFactory.CreateGlassButton(
                "MusicToggle", panel, "音乐：开", 20, false, ToggleMusic);
            UiFactory.SetAnchored(
                musicToggle.GetComponent<RectTransform>(),
                new Vector2(0.5f, 0.5f),
                new Vector2(-540f, 300f),
                new Vector2(180f, 52f));
            _musicToggleLabel = musicToggle.GetComponentInChildren<Text>();

            Text assistLabel = UiFactory.CreateText(
                "AssistLabel", panel, "辅助", 22, UiFactory.TextPrimary, TextAnchor.MiddleLeft);
            SetLeftAligned(assistLabel.rectTransform, 60f, 300f, 80f, 40f);

            Button slowTideToggle = UiFactory.CreateGlassButton(
                "AssistSlowTide", panel, "慢速潮汐：关", 18, false, ToggleSlowTide);
            UiFactory.SetAnchored(
                slowTideToggle.GetComponent<RectTransform>(),
                new Vector2(0.5f, 0.5f),
                new Vector2(250f, 300f),
                new Vector2(170f, 44f));
            _assistSlowLabel = slowTideToggle.GetComponentInChildren<Text>();

            Button echoToggle = UiFactory.CreateGlassButton(
                "AssistEcho", panel, "回响常驻：关", 18, false, ToggleEchoFree);
            UiFactory.SetAnchored(
                echoToggle.GetComponent<RectTransform>(),
                new Vector2(0.5f, 0.5f),
                new Vector2(440f, 300f),
                new Vector2(170f, 44f));
            _assistEchoLabel = echoToggle.GetComponentInChildren<Text>();

            Button retryToggle = UiFactory.CreateGlassButton(
                "AssistRetry", panel, "宽容重试：关", 18, false, ToggleEasyRetry);
            UiFactory.SetAnchored(
                retryToggle.GetComponent<RectTransform>(),
                new Vector2(0.5f, 0.5f),
                new Vector2(630f, 300f),
                new Vector2(170f, 44f));
            _assistRetryLabel = retryToggle.GetComponentInChildren<Text>();

            Text assistHint = UiFactory.CreateText(
                "AssistHint",
                panel,
                "辅助只改变节奏，不改变关卡结构，下一关生效。",
                14,
                UiFactory.TextTertiary,
                TextAnchor.MiddleLeft);
            SetLeftAligned(assistHint.rectTransform, 60f, 250f, 700f, 24f);

            Text volumeLabel = UiFactory.CreateText(
                "VolumeLabel", panel, "音量", 22, UiFactory.TextPrimary, TextAnchor.MiddleLeft);
            SetLeftAligned(volumeLabel.rectTransform, -840f, 232f, 200f, 40f);
            BuildVolumeSlider(panel, new Vector2(-450f, 232f));

            _volumeLabel = UiFactory.CreateText(
                "VolumeValue", panel, "55%", 20, UiFactory.TextSecondary);
            UiFactory.SetAnchored(_volumeLabel.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(-230f, 232f), new Vector2(100f, 40f));

            Image divider = UiFactory.CreateHairline("Divider", panel, UiFactory.Hairline);
            UiFactory.SetAnchored(divider.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 170f), new Vector2(1680f, 1f));

            Button resetButton = UiFactory.CreateGlassButton(
                "ResetProgress", panel, "重置关卡进度", 19, false, ResetProgress);
            UiFactory.SetAnchored(
                resetButton.GetComponent<RectTransform>(),
                new Vector2(0.5f, 0.5f),
                new Vector2(-710f, 118f),
                new Vector2(260f, 52f));

            _settingsStatus = UiFactory.CreateText(
                "Status",
                panel,
                "设置会立即写入本机存档。",
                15,
                UiFactory.TextTertiary,
                TextAnchor.MiddleLeft);
            SetLeftAligned(_settingsStatus.rectTransform, -840f, 62f, 760f, 30f);

            Text controlsLabel = UiFactory.CreateText(
                "ControlsLabel", panel, "按键位置", 22, UiFactory.TextPrimary, TextAnchor.MiddleLeft);
            SetLeftAligned(controlsLabel.rectTransform, -840f, -10f, 400f, 40f);

            Text controlsHint = UiFactory.CreateText(
                "ControlsHint",
                panel,
                "按住移动键、跳跃键或切换键拖动到顺手的位置，松手自动保存。",
                16,
                UiFactory.TextSecondary,
                TextAnchor.MiddleLeft);
            SetLeftAligned(controlsHint.rectTransform, -840f, -50f, 900f, 30f);

            Text footer = UiFactory.CreateText(
                "Footer", panel, "位置会同步到游戏内", 14, UiFactory.TextTertiary);
            UiFactory.SetAnchored(footer.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, -500f), new Vector2(600f, 30f));

            CreateCircleButton(panel, "×", new Vector2(860f, 470f), HideSettings);

            _movePreview = BuildMovePreview(panel);
            _jumpPreview = BuildJumpPreview(panel);
            _switchPreview = BuildSwitchPreview(panel);

            _settingsRoot = panel.gameObject;
            _settingsRoot.SetActive(false);
        }

        private RectTransform BuildMovePreview(RectTransform page)
        {
            RectTransform root = UiFactory.CreateRect("MovePreview", page);
            UiFactory.SetAnchored(root, new Vector2(0.5f, 0.5f), ControlLayout.MovePosition, new Vector2(300f, 124f));

            Image hit = root.gameObject.AddComponent<Image>();
            hit.color = new Color(0f, 0f, 0f, 0f);
            hit.raycastTarget = true;

            Image fill = UiFactory.CreateImage("Track", root, Color.white);
            fill.sprite = MirrorChapter.SoftTrackSprite;
            fill.type = Image.Type.Simple;
            UiFactory.Stretch(fill.rectTransform);

            Image knob = UiFactory.CreateCircle("Knob", root, UiFactory.TextPrimary, 50f);
            knob.raycastTarget = false;
            UiFactory.SetAnchored(knob.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(50f, 50f));

            UiDraggable drag = root.gameObject.AddComponent<UiDraggable>();
            drag.Target = root;
            drag.Dropped = SaveMovePosition;
            return root;
        }

        private RectTransform BuildJumpPreview(RectTransform page)
        {
            RectTransform root = UiFactory.CreateRect("JumpPreview", page);
            UiFactory.SetAnchored(root, new Vector2(0.5f, 0.5f), ControlLayout.JumpPosition, new Vector2(136f, 136f));

            Image hit = root.gameObject.AddComponent<Image>();
            hit.color = new Color(0f, 0f, 0f, 0f);
            hit.raycastTarget = true;

            Image shape = UiFactory.CreateImage("Shape", root, Color.white);
            shape.sprite = MirrorChapter.SoftCircleSprite;
            shape.type = Image.Type.Simple;
            UiFactory.Stretch(shape.rectTransform);

            Sprite arrowSprite = LoadArrowSprite();
            if (arrowSprite != null)
            {
                Image arrow = UiFactory.CreateImage("Arrow", root, Color.white);
                arrow.sprite = arrowSprite;
                arrow.preserveAspect = true;
                UiFactory.SetAnchored(arrow.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 2f), new Vector2(48f, 48f));
            }

            UiDraggable drag = root.gameObject.AddComponent<UiDraggable>();
            drag.Target = root;
            drag.Dropped = SaveJumpPosition;
            return root;
        }

        private RectTransform BuildSwitchPreview(RectTransform page)
        {
            RectTransform root = UiFactory.CreateRect("SwitchPreview", page);
            UiFactory.SetAnchored(root, new Vector2(0.5f, 0.5f), ControlLayout.SwitchPosition, new Vector2(136f, 136f));

            Image hit = root.gameObject.AddComponent<Image>();
            hit.color = new Color(0f, 0f, 0f, 0f);
            hit.raycastTarget = true;

            Image shape = UiFactory.CreateImage("Shape", root, Color.white);
            shape.sprite = MirrorChapter.SoftCircleSprite;
            shape.type = Image.Type.Simple;
            UiFactory.Stretch(shape.rectTransform);

            Texture2D texture = Resources.Load<Texture2D>("Art/p2p_line");
            if (texture != null)
            {
                Sprite switchSprite = Sprite.Create(
                    texture,
                    new Rect(0f, 0f, texture.width, texture.height),
                    new Vector2(0.5f, 0.5f),
                    100f);
                Image icon = UiFactory.CreateImage("Icon", root, Color.white);
                icon.sprite = switchSprite;
                icon.preserveAspect = true;
                UiFactory.SetAnchored(icon.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(32f, 32f));
            }

            UiDraggable drag = root.gameObject.AddComponent<UiDraggable>();
            drag.Target = root;
            drag.Dropped = SaveSwitchPosition;
            return root;
        }

        private static Sprite LoadArrowSprite()
        {
            Sprite sprite = Resources.Load<Sprite>("Art/arrow_up");
            if (sprite != null)
            {
                return sprite;
            }

            Texture2D texture = Resources.Load<Texture2D>("Art/arrow_up");
            if (texture == null)
            {
                return null;
            }

            return Sprite.Create(
                texture,
                new Rect(0f, 0f, texture.width, texture.height),
                new Vector2(0.5f, 0.5f),
                100f);
        }

        private void SaveMovePosition(Vector2 position)
        {
            ControlLayout.SaveMove(position);
            if (_settingsStatus != null)
            {
                _settingsStatus.text = "移动键位置已保存。";
            }
        }

        private void SaveJumpPosition(Vector2 position)
        {
            ControlLayout.SaveJump(position);
            if (_settingsStatus != null)
            {
                _settingsStatus.text = "跳跃键位置已保存。";
            }
        }

        private void SaveSwitchPosition(Vector2 position)
        {
            ControlLayout.SaveSwitch(position);
            if (_settingsStatus != null)
            {
                _settingsStatus.text = "切换键位置已保存。";
            }
        }

        private void RefreshPreviewPositions()
        {
            if (_movePreview != null)
            {
                _movePreview.anchoredPosition = ControlLayout.MovePosition;
            }

            if (_jumpPreview != null)
            {
                _jumpPreview.anchoredPosition = ControlLayout.JumpPosition;
            }

            if (_switchPreview != null)
            {
                _switchPreview.anchoredPosition = ControlLayout.SwitchPosition;
            }
        }

        private void BuildVolumeSlider(Transform parent, Vector2 position)
        {
            RectTransform sliderRoot = UiFactory.CreateRect("VolumeSlider", parent);
            UiFactory.SetAnchored(sliderRoot, new Vector2(0.5f, 0.5f), position, new Vector2(340f, 44f));

            Image hit = UiFactory.CreateImage("Hit", sliderRoot, new Color(0f, 0f, 0f, 0f), true);
            UiFactory.Stretch(hit.rectTransform);

            Image track = UiFactory.CreateImage("Track", sliderRoot, new Color(0.07f, 0.08f, 0.09f, 0.12f));
            track.sprite = UiFactory.PillSprite;
            track.type = Image.Type.Sliced;
            UiFactory.SetAnchored(track.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(340f, 12f));

            Image fill = UiFactory.CreateImage("Fill", track.rectTransform, UiFactory.Accent);
            fill.sprite = UiFactory.PillSprite;
            fill.type = Image.Type.Sliced;
            fill.rectTransform.anchorMin = Vector2.zero;
            fill.rectTransform.anchorMax = Vector2.one;
            fill.rectTransform.offsetMin = Vector2.zero;
            fill.rectTransform.offsetMax = Vector2.zero;

            _volumeSlider = sliderRoot.gameObject.AddComponent<Slider>();
            _volumeSlider.fillRect = fill.rectTransform;
            _volumeSlider.targetGraphic = hit;
            _volumeSlider.direction = Slider.Direction.LeftToRight;
            _volumeSlider.minValue = 0f;
            _volumeSlider.maxValue = 1f;
            _volumeSlider.wholeNumbers = false;
            _volumeSlider.transition = Selectable.Transition.None;
            _volumeSlider.onValueChanged.AddListener(OnVolumeChanged);
        }

        private void ShowSettings()
        {
            CloseDialogImmediate();
            UpdateMusicControls();
            UpdateAssistControls();

            if (_settingsStatus != null)
            {
                _settingsStatus.text = "设置会立即写入本机存档。";
            }

            RefreshPreviewPositions();

            _settingsRoot.SetActive(true);
            _settingsRoot.transform.SetAsLastSibling();
            _settingsGroup.blocksRaycasts = true;
            _settingsGroup.interactable = true;

            if (_settingsHideRoutine != null)
            {
                StopCoroutine(_settingsHideRoutine);
                _settingsHideRoutine = null;
            }

            _settingsBusy = false;
            UiMotion.Run(UiMotion.Fade(_settingsGroup, 1f, 0.22f));
        }

        private void HideSettings()
        {
            if (_settingsRoot == null || !_settingsRoot.activeSelf || _settingsBusy)
            {
                return;
            }

            _settingsBusy = true;
            _settingsHideRoutine = StartCoroutine(HideSettingsRoutine());
        }

        private IEnumerator HideSettingsRoutine()
        {
            BgmPlayer.Flush();
            yield return UiMotion.Fade(_settingsGroup, 0f, 0.18f);

            _settingsRoot.SetActive(false);
            _settingsGroup.blocksRaycasts = false;
            _settingsGroup.interactable = false;
            _settingsBusy = false;
            _settingsHideRoutine = null;
        }

        private void CloseSettingsImmediate()
        {
            if (_settingsHideRoutine != null)
            {
                StopCoroutine(_settingsHideRoutine);
                _settingsHideRoutine = null;
            }

            _settingsBusy = false;
            if (_settingsRoot != null)
            {
                _settingsRoot.SetActive(false);
            }

            if (_settingsGroup != null)
            {
                _settingsGroup.blocksRaycasts = false;
                _settingsGroup.interactable = false;
            }
        }

        private void ToggleMusic()
        {
            BgmPlayer.SetEnabled(!BgmPlayer.Enabled);
            UpdateMusicControls();
        }

        private void UpdateMusicControls()
        {
            if (_musicToggleLabel != null)
            {
                _musicToggleLabel.text = BgmPlayer.Enabled ? "音乐：开" : "音乐：关";
            }

            float volume = BgmPlayer.Volume;
            if (_volumeSlider != null)
            {
                _volumeSlider.SetValueWithoutNotify(volume);
            }

            if (_volumeLabel != null)
            {
                _volumeLabel.text = Mathf.RoundToInt(volume * 100f) + "%";
            }
        }

        private void OnVolumeChanged(float value)
        {
            if (_volumeLabel != null)
            {
                _volumeLabel.text = Mathf.RoundToInt(value * 100f) + "%";
            }

            BgmPlayer.SetVolume(value);
        }

        private void ToggleSlowTide()
        {
            ToggleAssist(AssistSlowTideKey);
            UpdateAssistControls();
            SetAssistStatus();
        }

        private void ToggleEchoFree()
        {
            ToggleAssist(AssistEchoKey);
            UpdateAssistControls();
            SetAssistStatus();
        }

        private void ToggleEasyRetry()
        {
            ToggleAssist(AssistRetryKey);
            UpdateAssistControls();
            SetAssistStatus();
        }

        private static void ToggleAssist(string key)
        {
            int value = PlayerPrefs.GetInt(key, 0) == 1 ? 0 : 1;
            PlayerPrefs.SetInt(key, value);
            PlayerPrefs.Save();
        }

        private void UpdateAssistControls()
        {
            if (_assistSlowLabel != null)
            {
                _assistSlowLabel.text = PlayerPrefs.GetInt(AssistSlowTideKey, 0) == 1
                    ? "慢速潮汐：开"
                    : "慢速潮汐：关";
            }

            if (_assistEchoLabel != null)
            {
                _assistEchoLabel.text = PlayerPrefs.GetInt(AssistEchoKey, 0) == 1
                    ? "回响常驻：开"
                    : "回响常驻：关";
            }

            if (_assistRetryLabel != null)
            {
                _assistRetryLabel.text = PlayerPrefs.GetInt(AssistRetryKey, 0) == 1
                    ? "宽容重试：开"
                    : "宽容重试：关";
            }
        }

        private void SetAssistStatus()
        {
            if (_settingsStatus != null)
            {
                _settingsStatus.text = "辅助设置已保存，下一关生效。";
            }
        }

        private void ResetProgress()
        {
            PlayerPrefs.SetInt("dissociation.mirror.unlocked", 0);
            PlayerPrefs.DeleteKey(CompletedKey);
            PlayerPrefs.DeleteKey(AchievementKey);
            PlayerPrefs.DeleteKey(ShardsKey);
            PlayerPrefs.Save();

            if (_recollectionEntry != null)
            {
                _recollectionEntry.SetActive(false);
            }

            if (_settingsStatus != null)
            {
                _settingsStatus.text = "关卡进度、回忆、成就与碎片已重置。";
            }
        }

        private static void QuitGame()
        {
            Application.Quit();
        }

        private static void FadeIn(Graphic graphic, float delay, float duration = 0.4f)
        {
            FadeIn(graphic.gameObject, delay, duration);
        }

        private static void FadeIn(GameObject target, float delay, float duration = 0.4f)
        {
            CanvasGroup group = target.AddComponent<CanvasGroup>();
            group.alpha = 0f;
            UiMotion.Run(UiMotion.Fade(group, 1f, duration, delay));
        }

        private void StartMirrorChapter()
        {
            MirrorChapter.ChallengeMode = false;
            if (PlayerPrefs.GetInt(CompletedKey, 0) == 1)
            {
                ShowRecollection();
                return;
            }

            if (_starting)
            {
                return;
            }

            _starting = true;
            SfxPlayer.PlayStart();

            if (GameFlow.Instance != null)
            {
                GameFlow.Instance.LoadMirrorChapter();
                return;
            }

            SceneManager.LoadScene("MirrorChapter");
        }
    }
}
