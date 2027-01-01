using System;
using System.Collections.Concurrent;
using System.Threading.Tasks;
using Dissociation.Core;
using Dissociation.Prototypes;
using Dissociation.UI;
using TapSDK.Compliance;
using TapSDK.Core;
using TapSDK.Login;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Dissociation.Platform
{
    /// <summary>
    /// TapTap 启动门禁：隐私同意 -> SDK 初始化 -> 登录 -> 实名/防沉迷 -> Title。
    /// API 顺序与参数以 TapSDK 4.11.3 官方文档和示例为准。
    /// </summary>
    public sealed class TapTapBootstrap : MonoBehaviour, ITapInitCallback
    {
        private enum Stage
        {
            Consent,
            RetryInit,
            RetryLogin,
            Restricted
        }

        [Serializable]
        private sealed class TapTapConfig
        {
            public string clientId;
            public string clientToken;
            public bool enableLog;
            public bool enableTapTap;
        }

        private Text _statusText;
        private Button _primaryButton;
        private Text _primaryLabel;
        private Button _quitButton;
        private Button _debugButton;
        private CanvasGroup _gateGroup;
        private GameObject _policyRoot;
        private Stage _stage = Stage.Consent;
        private bool _destroyed;
        private bool _complianceCallbackRegistered;
        private bool _compliancePending;
        private float _complianceDeadline;
        private readonly ConcurrentQueue<Action> _mainThreadActions = new ConcurrentQueue<Action>();

        private void Start()
        {
            EnsureEventSystem();
            BuildUi();
            IntroSequence.Play(_gateGroup);
        }

        private void OnDestroy()
        {
            _destroyed = true;
            TapTapSDK.RemoveInitCallback(this);
        }

        public void OnInitSuccess()
        {
            if (_destroyed)
            {
                return;
            }

            Debug.Log("[TapTapBootstrap] TapSDK 初始化成功");
            RegisterComplianceCallback();
            StartLoginAndCompliance();
        }

        public void OnInitFail(int errorCode, string errorMsg)
        {
            if (_destroyed)
            {
                return;
            }

            Debug.LogError($"[TapTapBootstrap] TapSDK 初始化失败 code={errorCode} msg={errorMsg}");
            ShowRetryInit($"TapSDK 初始化失败（{errorCode}）：{errorMsg}");
        }

        private void Update()
        {
            while (_mainThreadActions.TryDequeue(out Action action))
            {
                action();
            }

            if (!_compliancePending || _destroyed)
            {
                return;
            }

            if (Time.unscaledTime < _complianceDeadline)
            {
                return;
            }

            _compliancePending = false;
            Debug.LogError("[TapTapBootstrap] 合规认证回调超时（15 秒）");
            ShowRetryLogin("合规校验没有返回结果。请确认 TapTap 开发者中心已开通「合规认证」服务、包名与签名一致，并检查网络后重试。");
        }

        private void OnPrimaryClicked()
        {
            switch (_stage)
            {
                case Stage.Consent:
                case Stage.RetryInit:
                    StartInitialization();
                    break;
                case Stage.RetryLogin:
                    StartLoginAndCompliance();
                    break;
                case Stage.Restricted:
                    Application.Quit();
                    break;
            }
        }

        private void StartInitialization()
        {
            TapTapConfig config = LoadConfig();
            if (config != null && !config.enableTapTap)
            {
                LoadTitle();
                return;
            }

            if (config == null ||
                string.IsNullOrWhiteSpace(config.clientId) ||
                string.IsNullOrWhiteSpace(config.clientToken))
            {
                ShowConfigMissing();
                return;
            }

            _stage = Stage.RetryInit;
            SetPrimary("正在初始化...", false);
            SetStatus("正在初始化 TapSDK，请稍候。");

            try
            {
                TapTapSdkOptions coreOptions = new TapTapSdkOptions
                {
                    clientId = config.clientId,
                    clientToken = config.clientToken,
                    region = TapTapRegionType.CN,
                    screenOrientation = 1,
                    enableLog = config.enableLog
                };

                TapTapComplianceOption complianceOption = new TapTapComplianceOption
                {
                    showSwitchAccount = false,
                    useAgeRange = true
                };

                TapTapSDK.Init(coreOptions, new TapTapSdkBaseOptions[] { complianceOption });
                TapTapSDK.AddInitCallback(this);
            }
            catch (Exception exception)
            {
                ShowRetryInit($"TapSDK 初始化异常：{exception.Message}");
            }
        }

        private void RegisterComplianceCallback()
        {
            if (_complianceCallbackRegistered)
            {
                return;
            }

            _complianceCallbackRegistered = true;
            TapTapCompliance.RegisterComplianceCallback(OnCompliance);
            Debug.Log("[TapTapBootstrap] 已注册合规认证回调");
        }

        private async void StartLoginAndCompliance()
        {
            if (_destroyed)
            {
                return;
            }

            _stage = Stage.RetryLogin;
            SetPrimary("正在登录...", false);
            SetStatus("正在登录 TapTap 账号。");

            try
            {
                TapTapAccount account = await TapTapLogin.Instance.GetCurrentTapAccount();
                if (account == null)
                {
                    account = await TapTapLogin.Instance.LoginWithScopes(
                        new[] { TapTapLogin.TAP_LOGIN_SCOPE_PUBLIC_PROFILE });
                }

                if (account == null || string.IsNullOrWhiteSpace(account.openId))
                {
                    Debug.LogWarning("[TapTapBootstrap] 登录成功但未获取到 openId");
                    ShowRetryLogin("未获取到 TapTap 账号标识，请重试。");
                    return;
                }

                Debug.Log("[TapTapBootstrap] TapTap 登录成功，开始合规认证");
                RegisterComplianceCallback();
                _compliancePending = true;
                _complianceDeadline = Time.unscaledTime + 15f;
                SetStatus("正在唤起 TapTap 官方实名认证...");
                TapTapCompliance.Startup(account.openId);
            }
            catch (TaskCanceledException)
            {
                ShowRetryLogin("已取消 TapTap 登录，请重新登录。");
            }
            catch (Exception exception)
            {
                Debug.LogError($"[TapTapBootstrap] 登录失败：{exception.Message}");
                ShowRetryLogin($"TapTap 登录失败：{exception.Message}");
            }
        }

        private void OnCompliance(int code, string message)
        {
            Debug.Log($"[TapTapBootstrap] 合规回调 code={code} msg={message}");
            _mainThreadActions.Enqueue(() => HandleCompliance(code, message));
        }

        private void HandleCompliance(int code, string message)
        {
            if (_destroyed)
            {
                return;
            }

            _compliancePending = false;
            switch (code)
            {
                case 500:
                    SetStatus("官方实名认证通过，正在进入游戏。");
                    LoadTitle();
                    break;
                case 1000:
                case 1001:
                    ResetLoginState();
                    ShowRetryLogin("登录状态已失效，请重新登录。");
                    break;
                case 9002:
                    ShowRetryLogin("已关闭实名认证窗口，可重新校验。");
                    break;
                case 1030:
                case 1050:
                case 1100:
                    _stage = Stage.Restricted;
                    SetStatus($"当前账号暂不可进入：{DescribeRestriction(code)}");
                    SetPrimary("退出游戏", true);
                    _quitButton.gameObject.SetActive(false);
                    _debugButton.gameObject.SetActive(false);
                    break;
                case 1200:
                    ShowRetryLogin("TapTap 应用配置无效或网络异常。请确认开发者中心已开通「合规认证」，并核对包名与签名。");
                    break;
                default:
                    ShowRetryLogin($"TapTap 合规返回 {code}：{message}");
                    break;
            }
        }

        private void ResetLoginState()
        {
            try
            {
                TapTapLogin.Instance.Logout();
            }
            catch (Exception exception)
            {
                Debug.LogWarning($"[TapTapBootstrap] 登出异常：{exception.Message}");
            }
        }

        private void ShowConfigMissing()
        {
            _stage = Stage.Restricted;
            SetPrimary("未配置 TapSDK", false);
            _quitButton.gameObject.SetActive(false);
            _debugButton.gameObject.SetActive(true);
            SetStatus("未找到 Client ID / Client Token。请填写 Resources/TapTapConfig.json。");
        }

        private void ShowRetryInit(string message)
        {
            _stage = Stage.RetryInit;
            SetPrimary("重试初始化", true);
            _quitButton.gameObject.SetActive(true);
            _debugButton.gameObject.SetActive(false);
            SetStatus(message);
        }

        private void ShowRetryLogin(string message)
        {
            _stage = Stage.RetryLogin;
            SetPrimary("重新校验", true);
            _quitButton.gameObject.SetActive(true);
            _debugButton.gameObject.SetActive(false);
            SetStatus(message);
        }

        private void LoadTitle()
        {
            if (GameFlow.Instance != null)
            {
                GameFlow.Instance.LoadTitle();
                return;
            }

            SceneManager.LoadScene("Title");
        }

        private void QuitGame()
        {
            Application.Quit();
        }

        private void SetPrimary(string label, bool interactable)
        {
            _primaryLabel.text = label;
            _primaryButton.interactable = interactable;
            _primaryButton.gameObject.SetActive(true);
        }

        private void SetStatus(string message)
        {
            _statusText.text = message;
        }

        private static string DescribeRestriction(int code)
        {
            switch (code)
            {
                case 1030:
                    return "当前时段不可游玩";
                case 1050:
                    return "今日游玩时长已达上限";
                case 1100:
                    return "当前年龄不符合适龄要求";
                default:
                    return "防沉迷限制";
            }
        }

        private static TapTapConfig LoadConfig()
        {
            TextAsset asset = Resources.Load<TextAsset>("TapTapConfig");
            if (asset == null)
            {
                return null;
            }

            try
            {
                return JsonUtility.FromJson<TapTapConfig>(asset.text);
            }
            catch (Exception exception)
            {
                Debug.LogWarning($"TapTapConfig parse failed: {exception.Message}");
                return null;
            }
        }

        private static void EnsureEventSystem()
        {
            if (EventSystem.current != null)
            {
                return;
            }

            new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
        }

        private void BuildUi()
        {
            GameObject canvasObject = new GameObject(
                "TapTapCanvas",
                typeof(Canvas),
                typeof(CanvasScaler),
                typeof(GraphicRaycaster),
                typeof(SafeAreaFitter));

            Canvas canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;

            CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            RectTransform root = UiFactory.CreateRect("GateRoot", canvasObject.transform);
            UiFactory.Stretch(root);

            _gateGroup = root.gameObject.AddComponent<CanvasGroup>();
            _gateGroup.alpha = 0f;
            _gateGroup.blocksRaycasts = false;
            _gateGroup.interactable = false;

            UiFactory.CreateLiquidBackground("Background", root);
            UiFactory.CreateMeteorLayer("Meteors", root);

            Image glow = UiFactory.CreateCircle("Glow", root, new Color(1f, 1f, 1f, 0.5f), 980f);
            UiFactory.SetAnchored(glow.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(640f, 260f), new Vector2(980f, 980f));

            Image ring = UiFactory.CreateRing("Ring", root, new Color(0.07f, 0.08f, 0.09f, 0.03f), 620f);
            UiFactory.SetAnchored(ring.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(-700f, -280f), new Vector2(620f, 620f));

            RectTransform panel = UiFactory.CreateGlassCard("Card", root, new Vector2(1040f, 720f));
            UiFactory.SetAnchored(panel, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1040f, 720f));

            Text title = UiFactory.CreateText("Title", panel, "开心果工作室", 44, UiFactory.TextPrimary);
            UiFactory.SetAnchored(title.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 282f), new Vector2(600f, 60f));

            Text subtitle = UiFactory.CreateText(
                "Subtitle",
                panel.transform,
                "TapTap 账号 · 官方实名认证",
                22,
                UiFactory.TextSecondary);
            UiFactory.SetAnchored(subtitle.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 232f), new Vector2(700f, 36f));

            Image line = UiFactory.CreateHairline("Line", panel, UiFactory.Hairline);
            UiFactory.SetAnchored(line.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 196f), new Vector2(72f, 1f));

            TapTapConfig config = LoadConfig();
            bool tapTapEnabled = config == null || config.enableTapTap;
            string bodyText = tapTapEnabled
                ? "开始前，请阅读并同意下方《隐私政策》。\n\n同意后才会初始化 TapTap SDK，并通过 TapTap 官方实名认证与防沉迷系统完成校验；未同意前不会发起 TapSDK 网络请求。点击下方“隐私政策”可在应用内查看完整条款。"
                : "开始前，请阅读并同意下方《隐私政策》。\n\n当前为测试版本，TapTap 登录与实名/防沉迷校验暂未启用；同意后直接进入游戏，不会发起 TapSDK 网络请求。点击下方“隐私政策”可在应用内查看完整条款。";

            Text body = UiFactory.CreateText(
                "Body",
                panel.transform,
                bodyText,
                23,
                UiFactory.TextPrimary,
                TextAnchor.UpperLeft);
            body.lineSpacing = 1.5f;
            UiFactory.SetAnchored(body.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 95f), new Vector2(880f, 190f));

            Button privacyLink = UiFactory.CreateGlassButton(
                "PrivacyLink",
                panel.transform,
                "隐私政策",
                22,
                false,
                ShowPolicy);
            UiFactory.SetAnchored(
                privacyLink.GetComponent<RectTransform>(),
                new Vector2(0.5f, 0.5f),
                new Vector2(0f, -45f),
                new Vector2(300f, 50f));

            _primaryButton = UiFactory.CreateGlassButton(
                "Primary",
                panel.transform,
                "同意并继续",
                26,
                true,
                OnPrimaryClicked);
            UiFactory.SetAnchored(
                _primaryButton.GetComponent<RectTransform>(),
                new Vector2(0.5f, 0.5f),
                new Vector2(0f, -135f),
                new Vector2(340f, 64f));
            _primaryLabel = _primaryButton.GetComponentInChildren<Text>();

            _quitButton = UiFactory.CreateGlassButton(
                "Quit",
                panel.transform,
                "不同意，退出",
                22,
                false,
                QuitGame);
            UiFactory.SetAnchored(
                _quitButton.GetComponent<RectTransform>(),
                new Vector2(0.5f, 0.5f),
                new Vector2(0f, -220f),
                new Vector2(260f, 56f));

            _debugButton = UiFactory.CreateGlassButton(
                "DebugEnter",
                panel.transform,
                "仅调试进入",
                20,
                false,
                LoadTitle);
            UiFactory.SetAnchored(
                _debugButton.GetComponent<RectTransform>(),
                new Vector2(0.5f, 0.5f),
                new Vector2(0f, -220f),
                new Vector2(220f, 52f));
            _debugButton.gameObject.SetActive(false);

            _statusText = UiFactory.CreateText(
                "Status",
                panel.transform,
                string.Empty,
                19,
                UiFactory.TextSecondary);
            UiFactory.SetAnchored(_statusText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, -295f), new Vector2(880f, 40f));

            BuildPolicyPanel(root);
            SfxPlayer.AttachToButtons(panel.gameObject);
        }

        private void BuildPolicyPanel(RectTransform root)
        {
            RectTransform policy = UiFactory.CreateRect("PrivacyPolicy", root);
            UiFactory.Stretch(policy);

            Image dim = UiFactory.CreateImage("Dim", policy, new Color(0.04f, 0.05f, 0.06f, 0.62f), true);
            UiFactory.Stretch(dim.rectTransform);
            Button dimButton = dim.gameObject.AddComponent<Button>();
            dimButton.transition = Selectable.Transition.None;
            dimButton.onClick.AddListener(HidePolicy);

            RectTransform card = UiFactory.CreateGlassCard("PolicyCard", policy, new Vector2(1240f, 840f));
            UiFactory.SetAnchored(card, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1240f, 840f));

            Text title = UiFactory.CreateText("Title", card, "隐私政策", 34, UiFactory.TextPrimary);
            UiFactory.SetAnchored(title.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 360f), new Vector2(600f, 48f));

            Text subtitle = UiFactory.CreateText(
                "Subtitle",
                card,
                "开心果工作室游戏 · 更新 2026-12-05",
                18,
                UiFactory.TextSecondary);
            UiFactory.SetAnchored(subtitle.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 322f), new Vector2(900f, 30f));

            Image line = UiFactory.CreateHairline("Line", card, UiFactory.Hairline);
            UiFactory.SetAnchored(line.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 296f), new Vector2(72f, 1f));

            RectTransform viewport = UiFactory.CreateRect("PolicyViewport", card);
            UiFactory.SetAnchored(viewport, new Vector2(0.5f, 0.5f), new Vector2(0f, -20f), new Vector2(1100f, 600f));
            Image hit = viewport.gameObject.AddComponent<Image>();
            hit.color = new Color(0f, 0f, 0f, 0f);
            hit.raycastTarget = true;
            viewport.gameObject.AddComponent<RectMask2D>();

            Text body = UiFactory.CreateText(
                "Body",
                viewport,
                LoadPolicyText(),
                19,
                UiFactory.TextPrimary,
                TextAnchor.UpperLeft);
            body.lineSpacing = 1.45f;
            body.verticalOverflow = VerticalWrapMode.Overflow;
            body.rectTransform.anchorMin = new Vector2(0f, 1f);
            body.rectTransform.anchorMax = new Vector2(1f, 1f);
            body.rectTransform.pivot = new Vector2(0.5f, 1f);
            body.rectTransform.anchoredPosition = Vector2.zero;
            body.rectTransform.sizeDelta = new Vector2(0f, 0f);
            ContentSizeFitter fit = body.gameObject.AddComponent<ContentSizeFitter>();
            fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            ScrollRect scroll = viewport.gameObject.AddComponent<ScrollRect>();
            scroll.viewport = viewport;
            scroll.content = body.rectTransform;
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 40f;

            Button close = UiFactory.CreateGlassButton("Close", card, "返回", 24, true, HidePolicy);
            UiFactory.SetAnchored(
                close.GetComponent<RectTransform>(),
                new Vector2(0.5f, 0.5f),
                new Vector2(0f, -380f),
                new Vector2(220f, 56f));

            SfxPlayer.AttachToButtons(policy.gameObject);
            _policyRoot = policy.gameObject;
            _policyRoot.SetActive(false);
        }

        private static string LoadPolicyText()
        {
            TextAsset asset = Resources.Load<TextAsset>("PrivacyPolicy");
            if (asset != null)
            {
                return asset.text;
            }

            Debug.LogWarning("[TapTapBootstrap] 未找到 PrivacyPolicy.txt，使用在线地址兜底");
            return "隐私政策加载失败。\n\n请访问 https://privacy.xn--rhyr4ib67a.top/privacy.html 查看完整条款。";
        }

        private void ShowPolicy()
        {
            if (_policyRoot != null)
            {
                _policyRoot.SetActive(true);
            }
        }

        private void HidePolicy()
        {
            if (_policyRoot != null)
            {
                _policyRoot.SetActive(false);
            }
        }
    }
}
