using System.Collections;
using Dissociation.Prototypes;
using UnityEngine;
using UnityEngine.UI;

namespace Dissociation.UI
{
    /// <summary>
    /// 开始前两页提示：内容警示与解离症科普。
    /// 白底黑/灰字，点击屏幕继续，结束后淡入隐私门禁。
    /// </summary>
    public sealed class IntroSequence : MonoBehaviour
    {
        private CanvasGroup _gate;
        private GameObject _canvasObject;
        private GameObject _pageOne;
        private GameObject _pageTwo;
        private Text _pageIndicator;
        private int _pageIndex;
        private bool _busy;

        public static void Play(CanvasGroup gate)
        {
            GameObject host = new GameObject("IntroSequence");
            IntroSequence sequence = host.AddComponent<IntroSequence>();
            sequence._gate = gate;
            sequence.Initialize();
        }

        private void Initialize()
        {
            BuildCanvas();
            _pageOne = BuildPageOne();
            _pageTwo = BuildPageTwo();
            _pageTwo.SetActive(false);
            ShowPage(0);
        }

        private void BuildCanvas()
        {
            _canvasObject = new GameObject(
                "IntroCanvas",
                typeof(Canvas),
                typeof(CanvasScaler),
                typeof(GraphicRaycaster),
                typeof(SafeAreaFitter));

            Canvas canvas = _canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 300;

            CanvasScaler scaler = _canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            RectTransform root = (RectTransform)_canvasObject.transform;

            UiFactory.CreateLiquidBackground("Background", root);
            UiFactory.CreateMeteorLayer("Meteors", root);

            Image glowTop = UiFactory.CreateCircle("GlowTop", root, new Color(1f, 1f, 1f, 0.55f), 940f);
            UiFactory.SetAnchored(glowTop.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(620f, 240f), new Vector2(940f, 940f));

            Image glowBottom = UiFactory.CreateCircle("GlowBottom", root, new Color(1f, 1f, 1f, 0.38f), 760f);
            UiFactory.SetAnchored(glowBottom.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(-700f, -320f), new Vector2(760f, 760f));

            Image ring = UiFactory.CreateRing("Ring", root, new Color(0.07f, 0.08f, 0.09f, 0.035f), 560f);
            UiFactory.SetAnchored(ring.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(720f, -300f), new Vector2(560f, 560f));

            UiFactory.CreateFullScreenClickCatcher("ClickCatcher", root, Advance);

            _pageIndicator = UiFactory.CreateText(
                "PageIndicator",
                root,
                "01 / 02",
                18,
                UiFactory.TextTertiary,
                TextAnchor.MiddleRight);
            _pageIndicator.rectTransform.anchorMin = new Vector2(1f, 0f);
            _pageIndicator.rectTransform.anchorMax = new Vector2(1f, 0f);
            _pageIndicator.rectTransform.pivot = new Vector2(1f, 0f);
            _pageIndicator.rectTransform.anchoredPosition = new Vector2(-72f, 52f);
            _pageIndicator.rectTransform.sizeDelta = new Vector2(160f, 30f);
        }

        private GameObject BuildPageOne()
        {
            RectTransform page = UiFactory.CreateRect("PageOne", _canvasObject.transform);
            UiFactory.Stretch(page);
            CanvasGroup group = page.gameObject.AddComponent<CanvasGroup>();

            RectTransform content = UiFactory.CreateRect("Content", page);
            UiFactory.SetAnchored(content, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1400f, 900f));

            Text eyebrow = UiFactory.CreateText(
                "Eyebrow",
                content,
                "C O N T E N T   A D V I S O R Y",
                15,
                UiFactory.TextTertiary);
            UiFactory.SetAnchored(eyebrow.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 372f), new Vector2(800f, 30f));

            Text title = UiFactory.CreateText(
                "Title",
                content,
                "游戏开始前的提示",
                46,
                UiFactory.TextPrimary);
            UiFactory.SetAnchored(title.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 330f), new Vector2(900f, 70f));

            Image line = UiFactory.CreateHairline("Line", content, UiFactory.Hairline);
            UiFactory.SetAnchored(line.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 272f), new Vector2(72f, 1f));

            Text body = UiFactory.CreateText(
                "Body",
                content,
                "本游戏不是功能游戏，也不具备任何治疗或诊断作用。\n" +
                "如有需要，请前往具备资质的心理服务机构或正规医院寻求帮助。\n\n" +
                "本游戏以解离体验为灵感，希望为公众提供一次理解「自我断裂」的契机。\n" +
                "游戏过程中会出现镜面破碎、空间错位、重复与失重等画面。\n" +
                "这些内容可能带来压力、眩晕或不安，请确认自己已做好心理准备。\n\n" +
                "如果你此刻情绪状态不佳，建议不要急于开始。\n" +
                "如果在游玩过程中感到不适，请及时暂停或退出游戏。",
                27,
                UiFactory.TextPrimary);
            body.lineSpacing = 1.55f;
            UiFactory.SetAnchored(body.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 0f), new Vector2(1240f, 380f));

            Text footer = UiFactory.CreateText(
                "Footer",
                content,
                "点击屏幕继续",
                22,
                UiFactory.TextSecondary);
            UiFactory.SetAnchored(footer.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, -420f), new Vector2(600f, 40f));
            footer.gameObject.AddComponent<UiPulse>();

            group.alpha = 0f;
            return page.gameObject;
        }

        private GameObject BuildPageTwo()
        {
            RectTransform page = UiFactory.CreateRect("PageTwo", _canvasObject.transform);
            UiFactory.Stretch(page);
            CanvasGroup group = page.gameObject.AddComponent<CanvasGroup>();

            RectTransform content = UiFactory.CreateRect("Content", page);
            UiFactory.SetAnchored(content, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1400f, 900f));

            Image line = UiFactory.CreateImage("SideLine", content, UiFactory.Hairline);
            UiFactory.SetAnchored(line.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(-660f, 40f), new Vector2(1f, 620f));

            Text eyebrow = UiFactory.CreateText(
                "Eyebrow",
                content,
                "D I S S O C I A T I O N",
                15,
                UiFactory.TextTertiary,
                TextAnchor.MiddleLeft);
            UiFactory.SetAnchored(eyebrow.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(-120f, 378f), new Vector2(600f, 30f));

            Text title = UiFactory.CreateText(
                "Title",
                content,
                "解离症",
                44,
                UiFactory.TextPrimary,
                TextAnchor.MiddleLeft);
            UiFactory.SetAnchored(title.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(-120f, 312f), new Vector2(600f, 60f));

            Text subtitle = UiFactory.CreateText(
                "Subtitle",
                content,
                "指记忆、身份、意识与自我感知之间出现断裂的一类心理状态",
                22,
                UiFactory.TextSecondary,
                TextAnchor.MiddleLeft);
            UiFactory.SetAnchored(subtitle.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(-120f, 258f), new Vector2(1000f, 40f));

            Text body = UiFactory.CreateText(
                "Body",
                content,
                "在中国，越来越多的人正在经历不同程度的解离体验。\n" +
                "他们可能上一秒还在交谈，下一秒却觉得声音与身体都不属于自己；\n" +
                "熟悉的世界像隔着一层玻璃，真实感忽然退远。\n\n" +
                "游戏将特定患者的生命经验转译为镜像与关卡，\n" +
                "试图抽象地呈现这种困境与心境，\n" +
                "也期望唤起更多关注、理解、包容与共情。",
                26,
                UiFactory.TextPrimary,
                TextAnchor.UpperLeft);
            body.lineSpacing = 1.6f;
            UiFactory.SetAnchored(body.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(-120f, 40f), new Vector2(1000f, 320f));

            Text note = UiFactory.CreateText(
                "Note",
                content,
                "本作人物与情节均为虚构，不构成医学建议。",
                18,
                UiFactory.TextTertiary,
                TextAnchor.MiddleLeft);
            UiFactory.SetAnchored(note.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(-120f, -262f), new Vector2(900f, 30f));

            Text footer = UiFactory.CreateText(
                "Footer",
                content,
                "点击屏幕继续",
                22,
                UiFactory.TextSecondary);
            UiFactory.SetAnchored(footer.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, -420f), new Vector2(600f, 40f));
            footer.gameObject.AddComponent<UiPulse>();

            group.alpha = 0f;
            return page.gameObject;
        }

        private void ShowPage(int index)
        {
            _pageIndex = index;
            GameObject page = index == 0 ? _pageOne : _pageTwo;
            CanvasGroup group = page.GetComponent<CanvasGroup>();
            RectTransform content = (RectTransform)page.transform.Find("Content");
            content.anchoredPosition = Vector2.zero;
            group.alpha = 0f;
            UiMotion.Run(UiMotion.SlideFade(group, content, new Vector2(0f, -18f), 0.5f));
            _pageIndicator.text = $"0{index + 1} / 02";
        }

        private void Advance()
        {
            if (_busy)
            {
                return;
            }

            _busy = true;
            CanvasGroup current = (_pageIndex == 0 ? _pageOne : _pageTwo).GetComponent<CanvasGroup>();
            StartCoroutine(AdvanceRoutine(current));
        }

        private IEnumerator AdvanceRoutine(CanvasGroup current)
        {
            yield return UiMotion.Fade(current, 0f, 0.22f);

            if (_pageIndex == 0)
            {
                _pageOne.SetActive(false);
                _pageTwo.SetActive(true);
                ShowPage(1);
                _busy = false;
                yield break;
            }

            Finish();
        }

        private void Finish()
        {
            CanvasGroup canvasGroup = _canvasObject.AddComponent<CanvasGroup>();
            canvasGroup.alpha = 1f;
            StartCoroutine(FinishRoutine(canvasGroup));
        }

        private IEnumerator FinishRoutine(CanvasGroup canvasGroup)
        {
            yield return UiMotion.Fade(canvasGroup, 0f, 0.3f);

            if (_gate != null)
            {
                _gate.blocksRaycasts = true;
                _gate.interactable = true;
                UiMotion.Run(UiMotion.Fade(_gate, 1f, 0.45f));
            }

            Destroy(_canvasObject);
            Destroy(gameObject);
        }
    }
}
