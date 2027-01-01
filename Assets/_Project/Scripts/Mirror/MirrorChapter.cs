using System;
using System.Collections;
using System.Collections.Generic;
using Dissociation.Core;
using Dissociation.Prototypes;
using Dissociation.UI;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Dissociation.Mirror
{
    /// <summary>
    /// 镜像闯关章节：双角色反向同步、三关垂直切片、触屏与键盘输入、HUD 与流程。
    /// 物理与输入均使用 Unity 官方 API。
    /// </summary>
    public sealed class MirrorChapter : MonoBehaviour
    {
        private const int GroundLayer = 8;
        private const int RunnerLayer = 9;
        private const int WallLayer = 10;
        private const string UnlockedKey = "dissociation.mirror.unlocked";
        private const string CompletedKey = "dissociation.mirror.completed";
        private const string AchievementKey = "dissociation.mirror.achievement";
        private const string SkippedKey = "dissociation.mirror.skipped";
        /// <summary>记忆碎片收集位掩码：第 n 关对应第 n-1 位。</summary>
        public const string ShardsKey = "dissociation.mirror.shards";
        private const string AssistSlowTideKey = "dissociation.settings.assist.slowtide";
        private const string AssistEchoKey = "dissociation.settings.assist.echofree";
        private const string AssistRetryKey = "dissociation.settings.assist.easyretry";
        private const float FlashDuration = 0.35f;
        private const float SwapCooldown = 1.0f;
        /// <summary>影子回响延迟帧数：60Hz 物理帧下约 0.9 秒，50Hz 下约 1.08 秒。</summary>
        private const int EchoDelayFrames = 54;
        /// <summary>走进回响锚点后影子持续跟随的时间。</summary>
        private const float EchoDuration = 8f;

        /// <summary>
        /// 从「回忆」面板重玩时传入的关卡索引；-1 表示从第一关开始。
        /// </summary>
        public static int RequestedLevel = -1;

        /// <summary>每日挑战标记：为 true 时只构建一关，且不写主线存档。</summary>
        public static bool ChallengeMode;

        /// <summary>每日挑战的布局种子，由日期决定。</summary>
        public static int ChallengeSeed;

        /// <summary>每日挑战复用的关卡模板索引（0–8）。</summary>
        public static int ChallengeTemplate;

        private const string ChallengeDateKey = "dissociation.challenge.date";
        private const string ChallengeBestKey = "dissociation.challenge.best";
        private const string ChallengeTemplateKey = "dissociation.challenge.template";

        /// <summary>
        /// 切换能力预留接口：切换键独立于跳跃键，后续接入能力切换时订阅该事件。
        /// </summary>
        public event Action SwitchRequested;

        /// <summary>触发一次切换请求，供后续能力切换逻辑调用。</summary>
        public void TriggerSwitch()
        {
            SwitchRequested?.Invoke();
        }

        private static readonly Color HazardColor = new Color(0.70f, 0.33f, 0.36f, 1f);
        private static readonly Color LeftSlabColor = new Color(0.055f, 0.062f, 0.072f, 1f);
        private static readonly Color RightSlabColor = new Color(0.965f, 0.963f, 0.955f, 1f);
        private static readonly Color PlayerColor = new Color(1f, 1f, 1f, 1f);
        private static readonly Color ReflectionColor = new Color(0.72f, 0.74f, 0.77f, 0.92f);
        private static readonly Color PlatformFill = new Color(0.05f, 0.055f, 0.065f, 1f);
        private static readonly Color Gold = new Color(0.84f, 0.68f, 0.35f, 1f);

        private sealed class LevelDef
        {
            public string Hint;
            public Rect[] Platforms;
            public Rect[] Hazards;
            public Vector2 PlayerStart;
            public Vector2 ReflectionStart;
            public Rect PlayerExit;
            public Rect ReflectionExit;
            public GateDef[] Gates;
            public BridgeDef[] Bridges;
            public PlateDef[] Plates;
            public MoverDef[] Movers;
            public Rect[] GlassPlatforms;
            public Rect[] CorrodePlatforms;
            public TidalDef[] TidalPlatforms;
            public Color PlatformColor;
            public Color AccentColor;
            public float PlatformThickness;
            public ElevatorDef[] Elevators;
            public SweeperDef[] Sweepers;
            /// <summary>该关是否放置镜面锚点（位置互换机关）。</summary>
            public bool Swap;
            /// <summary>镜面锚点触发区，左右各一个。</summary>
            public Rect[] SwapAnchors;
            /// <summary>该关的回响锚点触发区；为 null 表示该关没有影子回响。</summary>
            public Rect[] EchoAnchors;
            /// <summary>镜面盲区：受控角色进入后隐藏本侧上方路径，仅保留碰撞。</summary>
            public Rect[] BlindZones;
            /// <summary>关卡开场独白。</summary>
            public string IntroLine;
            /// <summary>关卡结束独白。</summary>
            public string OutroLine;
            /// <summary>记忆碎片位置；HasShard 为 false 时不生成。</summary>
            public Vector2 ShardPosition;
            public bool HasShard;
        }

        private struct TidalDef
        {
            public Rect Rect;
            /// <summary>完整周期，单位秒。</summary>
            public float Period;
            /// <summary>实体占周期比例，建议 0.55 ~ 0.70。</summary>
            public float SolidRatio;
            /// <summary>0 ~ Period 的相位偏移。</summary>
            public float Phase;
        }

        private struct TidalCandidate
        {
            public int Side;
            public int Step;
            public Rect Rect;
        }

        private struct EchoFrame
        {
            /// <summary>换算到世界方向的移动输入，回放时再按目标角色的镜像状态还原。</summary>
            public float WorldMove;
            public bool Jump;
        }

        private struct ElevatorDef
        {
            public Vector2 From;
            public Vector2 To;
            public float Speed;
            public float Phase;
            public Vector2 Size;
        }

        private struct SweeperDef
        {
            public Vector2 From;
            public Vector2 To;
            public float Speed;
            public float Phase;
            public Vector2 Size;
        }

        private struct GateDef
        {
            public Rect Rect;
            public int Link;
        }

        private struct BridgeDef
        {
            public Rect Rect;
            public int Link;
        }

        private struct PlateDef
        {
            public Rect Rect;
            public int Link;
            /// <summary>允许踩板的角色编号；-1 表示任意角色。</summary>
            public int RunnerId;
        }

        private struct MoverDef
        {
            public Vector2 From;
            public Vector2 To;
            public float Speed;
            public float Phase;
            public float Size;
        }

        private sealed class GateRuntime
        {
            public MirrorGate Gate;
            public int Link;
        }

        private sealed class BridgeRuntime
        {
            public GameObject Collider;
            public GameObject Slab;
            public GameObject Edge;
            public int Link;
        }

        private static Sprite _squareSprite;
        private static Sprite _exitSprite;
        private static Sprite _softTrackSprite;
        private static Sprite _softCircleSprite;
        private static Sprite _spikeStripSprite;
        private static Sprite _hazardStarSprite;
        private static Sprite _padSprite;
        private static Sprite _gateSprite;
        private static Sprite _softGlowSprite;
        private static Sprite _frostNoiseSprite;
        private static Sprite _portalBandSprite;
        private static Sprite _bladeSprite;
        private static Sprite _glassSprite;
        private static Sprite _corrodeSprite;

        private LevelDef[] _levels;
        private Transform _levelRoot;
        private MirrorRunner _player;
        private MirrorRunner _reflection;
        private Text _levelText;
        private Text _hintText;
        private Text _stateText;
        private Text _achievementText;
        private Button _nextButton;
        private MirrorMoveSlider _moveSlider;
        private RectTransform _settingsRoot;
        private bool _settingsOpen;
        private GameObject _skipRoot;
        private int _failCount;

        private float _moveInput;
        private bool _jumpQueued;
        private int _jumpTarget;
        private int _activeRunner;
        private bool _won;
        private bool _exitPlayer;
        private bool _exitReflection;
        private float _resetCooldown;
        private float _swapCooldown;
        private float _echoTimer;
        private int _levelIndex;
        private int _unlocked;
        private bool _replayMode;
        private RectTransform _hudRoot;
        private Text _activeText;
        private GameObject _activeMarker;
        private readonly Dictionary<int, bool> _links = new Dictionary<int, bool>();
        private readonly List<EchoFrame> _echoHistory = new List<EchoFrame>();
        private sealed class MeteorRuntime
        {
            public Transform Node;
            public float Speed;
            public float Drift;
            public float MinX;
            public float MaxX;
        }

        private readonly List<MeteorRuntime> _meteors = new List<MeteorRuntime>();
        private static Sprite _meteorSprite;
        private readonly List<GateRuntime> _gates = new List<GateRuntime>();
        private readonly List<BridgeRuntime> _bridges = new List<BridgeRuntime>();
        private Image _flashImage;
        private Color _flashColor = Color.clear;
        private float _flashTime;
        private float _flashPeak;
        private Transform _leftSideRoot;
        private Transform _rightSideRoot;
        private GameObject _phantomRoot;
        private SpriteRenderer _phantomFill;
        private SpriteRenderer _phantomGlow;
        private Coroutine _sideEnterRoutine;
        private Text _monologueText;
        private CanvasGroup _monologueGroup;
        private Coroutine _monologueRoutine;
        private bool _blindActive;
        private int _blindZoneIndex = -1;
        private bool _blindHold;
        private int _blindHoldIndex = -1;
        private GameObject _shardRoot;
        private Vector3 _shardBaseLocal;
        private bool _shardTaken;
        private float _levelStartTime;
        private float _shardHintTimer;
        private bool _assistEchoFree;

        private void Start()
        {
            _unlocked = PlayerPrefs.GetInt(UnlockedKey, 0);
            ConfigureCamera();
            BuildLevels();
            BuildHud();

            int startIndex = Mathf.Clamp(RequestedLevel, 0, _levels.Length - 1);
            _replayMode = RequestedLevel >= 0;
            RequestedLevel = -1;
            LoadLevel(startIndex);
        }

        private void ConfigureCamera()
        {
            Camera camera = Camera.main;
            if (camera == null)
            {
                return;
            }

            camera.orthographic = true;
            camera.orthographicSize = 6.75f;
            camera.transform.position = new Vector3(0f, 0f, -10f);
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = UiFactory.Background;
        }

        private void BuildLevels()
        {
            if (ChallengeMode)
            {
                _levels = new LevelDef[1];
                _levels[0] = GenerateLevel(ChallengeTemplate, ChallengeSeed);
                return;
            }

            _levels = new LevelDef[9];
            for (int i = 0; i < _levels.Length; i++)
            {
                // 主线使用固定种子，保证九关布局不随版本变化。
                _levels[i] = GenerateLevel(i, 7919 * (i + 1) + 17);
            }
        }

        private LevelDef GenerateLevel(int levelIndex, int seed)
        {
            LevelTheme theme = Themes[levelIndex];
            System.Random rng = new System.Random(seed);
            float difficulty = levelIndex / 8f;
            // 每侧 8 级小平台，画面更密。前两关教学用更宽的台面和更近的间隙，
            // 后两关收窄台面、拉大间隙，鼓励用二段跳衔接。
            int steps = 8;
            float rise = 8.7f / (steps - 1);
            bool tutorial = levelIndex < 2;
            bool lateGame = levelIndex >= 6;
            float widthBase = tutorial
                ? 2.15f
                : Mathf.Lerp(1.85f, 1.5f, Mathf.InverseLerp(2f, 8f, levelIndex));
            float thickness = Mathf.Lerp(0.18f, 0.135f, difficulty);
            float minGap = tutorial ? 0.90f : (lateGame ? 1.25f : 1.05f);
            float maxGap = tutorial ? 1.25f : (lateGame ? 2.10f : 1.55f);

            int elevatorSide = levelIndex == 0 ? 0 : (rng.Next(2) == 0 ? -1 : 1);
            // 升降台占用链路中间的一级平台，玩家必须踩它才能跨过两级的垂直落差。
            int elevatorStep = elevatorSide == 0 ? -1 : Mathf.Clamp(steps / 2, 2, steps - 3);
            int elevatorChainSide = elevatorSide < 0 ? 0 : 1;

            List<Rect> leftChain = BuildRandomChain(
                rng, -1, steps, rise, widthBase, thickness, -11.4f, -0.8f,
                elevatorSide < 0 ? elevatorStep : -1, minGap, maxGap);
            List<Rect> rightChain = BuildRandomChain(
                rng, 1, steps, rise, widthBase, thickness, 0.8f, 11.4f,
                elevatorSide > 0 ? elevatorStep : -1, minGap, maxGap);

            Rect ground = R(-12f, -6f, 24f, 1.5f);

            List<Rect> platforms = new List<Rect> { ground };
            List<Rect> glass = new List<Rect>();
            List<Rect> corrode = new List<Rect>();
            List<Rect> spikes = new List<Rect>();
            List<BridgeDef> bridges = new List<BridgeDef>();
            List<PlateDef> plates = new List<PlateDef>();
            List<MoverDef> movers = new List<MoverDef>();
            List<ElevatorDef> elevators = new List<ElevatorDef>();
            List<SweeperDef> sweepers = new List<SweeperDef>();
            List<TidalCandidate> tidalCandidates = new List<TidalCandidate>();

            int glassCap = levelIndex < 2 ? 0 : 1 + levelIndex / 4;
            int corrodeCap = levelIndex < 3 ? 0 : levelIndex / 3;
            int spikeTarget = levelIndex / 2;
            int bridgeTarget = levelIndex < 2 ? 0 : (levelIndex >= 6 ? 2 : 1);
            int glassAssigned = 0;
            int corrodeAssigned = 0;
            int bridgesPlaced = 0;
            int spikesPlaced = 0;
            int linkId = 1;

            // 跨侧开关：镜像（1 号角色）踩右链的开关，为主角（0 号角色）展开左链的桥。
            int crossStep = levelIndex >= 2 ? Mathf.Clamp(steps / 2, 2, steps - 3) : -1;
            if (crossStep == elevatorStep)
            {
                crossStep = crossStep + 1 <= steps - 3 ? crossStep + 1 : crossStep - 1;
            }

            if (crossStep >= 0)
            {
                Rect bridgeRect = leftChain[crossStep];
                Rect plateBase = rightChain[crossStep];
                const float crossPlateWidth = 0.9f;
                float plateX = plateBase.x + (plateBase.width - crossPlateWidth) * 0.5f;
                bridges.Add(new BridgeDef { Rect = bridgeRect, Link = linkId });
                plates.Add(new PlateDef
                {
                    Rect = R(plateX, plateBase.yMax, crossPlateWidth, 0.15f),
                    Link = linkId,
                    RunnerId = 1
                });
                linkId++;
            }

            for (int side = 0; side < 2; side++)
            {
                List<Rect> chain = side == 0 ? leftChain : rightChain;
                bool elevatorChain = side == elevatorChainSide && elevatorStep >= 0;
                HashSet<int> glassSteps = new HashSet<int>();
                HashSet<int> corrodeSteps = new HashSet<int>();
                HashSet<int> bridgeSteps = new HashSet<int>();
                HashSet<int> plateSteps = new HashSet<int>();

                for (int k = 1; k <= steps - 2; k++)
                {
                    if (elevatorChain && Mathf.Abs(k - elevatorStep) <= 1)
                    {
                        continue;
                    }

                    if (k == crossStep)
                    {
                        // 跨侧开关所用的两级保持普通平台：左链放桥，右链放开关。
                        continue;
                    }

                    double roll = rng.NextDouble();
                    if (glassAssigned < glassCap && roll < 0.30)
                    {
                        glassSteps.Add(k);
                        glassAssigned++;
                    }
                    else if (corrodeAssigned < corrodeCap && roll < 0.58)
                    {
                        corrodeSteps.Add(k);
                        corrodeAssigned++;
                    }
                }

                if (rise >= 0.85f)
                {
                    for (int attempt = 0; attempt < 12 && bridgesPlaced < bridgeTarget; attempt++)
                    {
                        int k = 2 + rng.Next(Mathf.Max(1, steps - 4));
                        if (k >= steps - 1 || k >= steps - 2 || k == crossStep)
                        {
                            continue;
                        }

                        if (elevatorChain && Mathf.Abs(k - elevatorStep) <= 2)
                        {
                            continue;
                        }

                        if (glassSteps.Contains(k) || corrodeSteps.Contains(k) ||
                            bridgeSteps.Contains(k) || plateSteps.Contains(k))
                        {
                            continue;
                        }

                        if (glassSteps.Contains(k + 1) || corrodeSteps.Contains(k + 1) ||
                            bridgeSteps.Contains(k + 1) || bridgeSteps.Contains(k - 1) ||
                            plateSteps.Contains(k + 1))
                        {
                            continue;
                        }

                        Rect lower = chain[k + 1];
                        const float plateWidth = 0.9f;
                        float minPlateX = lower.x + 0.2f;
                        float maxPlateX = lower.xMax - plateWidth - 0.2f;
                        float plateX = maxPlateX > minPlateX
                            ? Range(rng, minPlateX, maxPlateX)
                            : lower.x + (lower.width - plateWidth) * 0.5f;

                        bridgeSteps.Add(k);
                        plateSteps.Add(k + 1);
                        bridges.Add(new BridgeDef { Rect = chain[k], Link = linkId });
                        plates.Add(new PlateDef
                        {
                            Rect = R(plateX, lower.yMax, plateWidth, 0.15f),
                            Link = linkId,
                            RunnerId = -1
                        });
                        bridgesPlaced++;
                        linkId++;
                    }
                }

                for (int k = 0; k < steps; k++)
                {
                    if (bridgeSteps.Contains(k) || (elevatorChain && k == elevatorStep))
                    {
                        continue;
                    }

                    if (side == 0 && k == crossStep)
                    {
                        // 左链这一级由跨侧开关的桥替代，先隐藏。
                        continue;
                    }

                    Rect rect = chain[k];
                    if (glassSteps.Contains(k))
                    {
                        glass.Add(rect);
                    }
                    else if (corrodeSteps.Contains(k))
                    {
                        corrode.Add(rect);
                    }
                    else
                    {
                        platforms.Add(rect);
                        tidalCandidates.Add(new TidalCandidate
                        {
                            Side = side,
                            Step = k,
                            Rect = rect
                        });
                    }

                    if (spikesPlaced >= spikeTarget || k < 1 || k > steps - 2)
                    {
                        continue;
                    }

                    if (glassSteps.Contains(k) || corrodeSteps.Contains(k) ||
                        plateSteps.Contains(k) || bridgeSteps.Contains(k) || rect.width < 2.2f ||
                        k == crossStep)
                    {
                        continue;
                    }

                    if (elevatorChain && Mathf.Abs(k - elevatorStep) <= 1)
                    {
                        continue;
                    }

                    if (rng.NextDouble() >= 0.62)
                    {
                        continue;
                    }

                    // 地刺内收，给起跳和落地留出边缘。
                    bool leftEdge = rng.Next(2) == 0;
                    float spikeWidth = 0.32f;
                    float spikeInset = 0.5f;
                    float spikeX = leftEdge
                        ? rect.x + spikeInset
                        : rect.xMax - spikeWidth - spikeInset;
                    spikes.Add(R(spikeX, rect.yMax, spikeWidth, 0.3f));
                    spikesPlaced++;
                }
            }

            List<TidalDef> tidal = BuildTidalPlatforms(
                levelIndex, tidalCandidates, spikes, crossStep, steps, platforms);

            int moverCount = levelIndex < 2 ? 0 : 1 + (levelIndex - 1) / 2 + (levelIndex >= 6 ? 1 : 0);
            float moverSpeed = Mathf.Lerp(0.55f, 0.95f, difficulty);

            // 销毁物不能压在平台上方 0.95 以内，否则玩家站在平台上或刚起跳就会直接撞上，
            // 看起来就像“平台踩不上去”。
            List<Rect> moverBlockers = new List<Rect>(platforms);
            foreach (TidalDef tidalDef in tidal)
            {
                moverBlockers.Add(tidalDef.Rect);
            }

            moverBlockers.AddRange(glass);
            moverBlockers.AddRange(corrode);
            foreach (BridgeDef bridge in bridges)
            {
                moverBlockers.Add(bridge.Rect);
            }
            if (elevatorSide != 0)
            {
                List<Rect> elevatorChain = elevatorChainSide == 0 ? leftChain : rightChain;
                moverBlockers.Add(elevatorChain[elevatorStep]);
            }

            for (int m = 0; m < moverCount; m++)
            {
                for (int attempt = 0; attempt < 24; attempt++)
                {
                    int side = rng.Next(2);
                    float speed = moverSpeed + Range(rng, -0.05f, 0.08f);
                    float phase = (float)rng.NextDouble();
                    float size = Range(rng, 0.5f, 0.62f);
                    MoverDef candidate;

                    if (rng.NextDouble() < 0.6)
                    {
                        float y = Range(rng, -1.6f, 4.0f);
                        float x1 = side == 0 ? Range(rng, -8.0f, -3.0f) : Range(rng, 3.0f, 8.0f);
                        float length = Range(rng, 1.8f, 3.0f);
                        float x2 = side == 0 ? x1 - length : x1 + length;
                        candidate = new MoverDef
                        {
                            From = new Vector2(x1, y),
                            To = new Vector2(x2, Mathf.Clamp(x2, -8.6f, 8.6f)),
                            Speed = speed,
                            Phase = phase,
                            Size = size
                        };
                    }
                    else
                    {
                        float x = side == 0 ? Range(rng, -7.5f, -1.8f) : Range(rng, 1.8f, 7.5f);
                        float y1 = Range(rng, -1.4f, 2.6f);
                        float y2 = Mathf.Min(4.3f, y1 + Range(rng, 1.2f, 2.2f));
                        candidate = new MoverDef
                        {
                            From = new Vector2(x, y1),
                            To = new Vector2(x, y2),
                            Speed = speed,
                            Phase = phase,
                            Size = size
                        };
                    }

                    float pad = size * 0.4f + 0.95f;
                    Rect sweep = Rect.MinMaxRect(
                        Mathf.Min(candidate.From.x, candidate.To.x) - pad,
                        Mathf.Min(candidate.From.y, candidate.To.y) - pad,
                        Mathf.Max(candidate.From.x, candidate.To.x) + pad,
                        Mathf.Max(candidate.From.y, candidate.To.y) + pad);
                    bool blocked = false;
                    foreach (Rect blocker in moverBlockers)
                    {
                        if (sweep.Overlaps(new Rect(
                            blocker.x - 0.15f,
                            blocker.y - 0.15f,
                            blocker.width + 0.3f,
                            blocker.height + 0.3f)))
                        {
                            blocked = true;
                            break;
                        }
                    }

                    if (blocked)
                    {
                        continue;
                    }

                    movers.Add(candidate);
                    break;
                }
            }

            if (elevatorSide != 0)
            {
                List<Rect> elevatorChain = elevatorChainSide == 0 ? leftChain : rightChain;
                Rect slot = elevatorChain[elevatorStep];
                Rect lower = elevatorChain[elevatorStep + 1];
                Rect upper = elevatorChain[elevatorStep - 1];

                // 升降台补在链路中间被抽掉的一级，衔接上下两段平台。
                float elevatorX = slot.x + slot.width * 0.5f;
                float lowTop = lower.yMax - 0.1f;
                float highTop = upper.yMax - 0.35f;
                elevators.Add(new ElevatorDef
                {
                    From = new Vector2(elevatorX, lowTop - 0.13f),
                    To = new Vector2(elevatorX, highTop - 0.13f),
                    Speed = 0.5f + difficulty * 0.1f,
                    Phase = (float)rng.NextDouble(),
                    Size = new Vector2(3.2f, 0.26f)
                });

                // 横扫只覆盖升降台左侧，右侧留出安全站位；教学关不出横扫。
                if (levelIndex >= 2)
                {
                    float sweepY = (lowTop + highTop) * 0.5f;
                    sweepers.Add(new SweeperDef
                    {
                        From = new Vector2(elevatorX - 0.95f, sweepY),
                        To = new Vector2(elevatorX + 0.1f, sweepY),
                        Speed = 0.5f + difficulty * 0.12f,
                        Phase = (float)rng.NextDouble(),
                        Size = new Vector2(0.7f, 0.3f)
                    });
                }
            }

            // 黑色刺球专门守着普通平台：在平台表面上方横向往返，
            // 玩家必须跳过去或换位置。红色横扫只留给升降台。
            if (levelIndex >= 2)
            {
                List<Rect> ballCandidates = new List<Rect>();
                foreach (Rect platform in platforms)
                {
                    if (platform.y <= -2.0f || platform.y >= 3.6f || platform.width < 1.2f)
                    {
                        continue;
                    }

                    // 带开关方砖的平台不能放刺球：刺球贴地横扫会让玩家踩方砖时必死。
                    bool hostsPlate = false;
                    foreach (PlateDef plate in plates)
                    {
                        if (plate.Rect.x < platform.xMax + 0.1f &&
                            plate.Rect.xMax > platform.x - 0.1f &&
                            plate.Rect.y >= platform.yMax - 0.05f &&
                            plate.Rect.y <= platform.yMax + 0.25f)
                        {
                            hostsPlate = true;
                            break;
                        }
                    }

                    if (hostsPlate)
                    {
                        continue;
                    }

                    ballCandidates.Add(platform);
                }

                if (ballCandidates.Count > 0)
                {
                    Rect ballPlatform = ballCandidates[rng.Next(ballCandidates.Count)];
                    float half = Mathf.Max(0.35f, ballPlatform.width * 0.5f - 0.05f);
                    movers.Add(new MoverDef
                    {
                        // 抬到 1.15：角色高 0.72，站在平台上时头顶仍留有安全间隙，
                        // 只有起跳穿过时才会被判定命中。
                        From = new Vector2(ballPlatform.center.x - half, ballPlatform.yMax + 1.15f),
                        To = new Vector2(ballPlatform.center.x + half, ballPlatform.yMax + 1.15f),
                        Speed = 0.45f + difficulty * 0.15f,
                        Phase = (float)rng.NextDouble(),
                        Size = 0.55f
                    });
                }
            }

            Rect leftBottom = leftChain[steps - 1];
            Rect rightBottom = rightChain[steps - 1];
            // 开局站在最大的初始平台（地面）上，站在最底层小平台旁边。
            float playerStartX = leftBottom.x - 1.2f >= -11.6f
                ? leftBottom.x - 1.2f
                : leftBottom.xMax + 1.2f;
            float reflectionStartX = rightBottom.xMax + 1.2f <= 11.6f
                ? rightBottom.xMax + 1.2f
                : rightBottom.x - 1.2f;
            Vector2 playerStart = new Vector2(playerStartX, -4.14f);
            Vector2 reflectionStart = new Vector2(reflectionStartX, -4.14f);

            Rect leftTop = leftChain[0];
            Rect rightTop = rightChain[0];

            Rect[] echoAnchors = BuildEchoAnchors(
                levelIndex, leftChain, rightChain, platforms, glass, corrode);

            // 记忆碎片放在中上层的一块既有平台上，随机选一侧，不另造平台。
            Rect shardHost = rng.Next(2) == 0 ? leftChain[2] : rightChain[2];

            return new LevelDef
            {
                Hint = LevelHints[levelIndex],
                Platforms = platforms.ToArray(),
                GlassPlatforms = glass.ToArray(),
                CorrodePlatforms = corrode.ToArray(),
                Hazards = spikes.ToArray(),
                PlayerStart = playerStart,
                ReflectionStart = reflectionStart,
                PlayerExit = R(
                    leftTop.x + leftTop.width * 0.5f - 0.55f,
                    5.2f,
                    1.1f,
                    1.2f),
                ReflectionExit = R(
                    rightTop.x + rightTop.width * 0.5f - 0.55f,
                    5.2f,
                    1.1f,
                    1.2f),
                Bridges = bridges.ToArray(),
                Plates = plates.ToArray(),
                Movers = movers.ToArray(),
                Elevators = elevators.ToArray(),
                Sweepers = sweepers.ToArray(),
                TidalPlatforms = tidal.ToArray(),
                PlatformColor = theme.Platform,
                AccentColor = theme.Accent,
                PlatformThickness = thickness,
                // 第 5 关起在两侧中段平台各放一个镜面锚点，走进即触发位置互换。
                Swap = levelIndex >= 4,
                SwapAnchors = levelIndex >= 4
                    ? new[] { AnchorRect(leftChain[3]), AnchorRect(rightChain[3]) }
                    : null,
                // 第 8 关在两侧中段设置镜面盲区：站上去后本侧上方路径隐去。
                BlindZones = levelIndex == 7
                    ? new[] { BlindZoneRect(leftChain[4]), BlindZoneRect(rightChain[4]) }
                    : null,
                // 第 7、9 关放置回响锚点：走进后影子会在 8 秒内延迟重放操作。
                EchoAnchors = echoAnchors,
                IntroLine = LevelIntros[levelIndex],
                OutroLine = LevelOutros[levelIndex],
                ShardPosition = new Vector2(shardHost.center.x, shardHost.yMax + 0.62f),
                HasShard = true
            };
        }

        /// <summary>
        /// 从普通平台中挑出潮汐平台：只选中间层，避开顶层、起始层、锚点层、跨侧开关层与地刺。
        /// 返回的节点会同时从 <paramref name="platforms"/> 移除，避免叠出双层碰撞。
        /// </summary>
        private static List<TidalDef> BuildTidalPlatforms(
            int levelIndex,
            List<TidalCandidate> candidates,
            List<Rect> spikes,
            int crossStep,
            int steps,
            List<Rect> platforms)
        {
            List<TidalDef> tidal = new List<TidalDef>();
            int count = levelIndex == 3 ? 1
                : levelIndex == 5 ? 2
                : levelIndex == 7 ? 2
                : levelIndex == 8 ? 3
                : 0;
            if (count <= 0)
            {
                return tidal;
            }

            float period = levelIndex == 8 ? 3.4f : levelIndex == 3 ? 5f : 4.2f;
            float solidRatio = levelIndex == 3 ? 0.70f : 0.62f;

            List<TidalCandidate> available = new List<TidalCandidate>();
            for (int i = 0; i < candidates.Count; i++)
            {
                TidalCandidate candidate = candidates[i];
                if (candidate.Step <= 0 || candidate.Step >= steps - 1 || candidate.Step == 3)
                {
                    continue;
                }

                // 跨侧开关所在的层级保持稳定，否则开关与桥会同时失效。
                if (candidate.Step == crossStep)
                {
                    continue;
                }

                if (candidate.Rect.width < 1.6f)
                {
                    continue;
                }

                bool spikeAbove = false;
                for (int s = 0; s < spikes.Count; s++)
                {
                    Rect spike = spikes[s];
                    if (spike.y >= candidate.Rect.yMax - 0.01f &&
                        spike.y <= candidate.Rect.yMax + 0.05f &&
                        spike.xMax > candidate.Rect.x &&
                        spike.x < candidate.Rect.xMax)
                    {
                        spikeAbove = true;
                        break;
                    }
                }

                if (spikeAbove)
                {
                    continue;
                }

                available.Add(candidate);
            }

            // 从高层向下每隔一层挑一块，且同一层只放一块，
            // 保证每块潮汐平台附近都有稳定的替代落脚点，最坏也只需等一个周期。
            for (int step = steps - 2; step >= 1 && tidal.Count < count; step -= 2)
            {
                for (int side = 0; side < 2 && tidal.Count < count; side++)
                {
                    int targetSide = side;
                    int targetStep = step;
                    int index = available.FindIndex(c => c.Side == targetSide && c.Step == targetStep);
                    if (index < 0)
                    {
                        continue;
                    }

                    TidalCandidate candidate = available[index];
                    available.RemoveAt(index);
                    platforms.Remove(candidate.Rect);
                    tidal.Add(new TidalDef
                    {
                        Rect = candidate.Rect,
                        Period = period,
                        SolidRatio = solidRatio,
                        Phase = tidal.Count % 2 == 0 ? 0f : period * 0.5f
                    });
                    break;
                }
            }

            return tidal;
        }

        /// <summary>
        /// 回响锚点只在第 7、9 关出现。第 7 关一个，第 9 关左右各一个。
        /// 锚点优先落在实际存在的实体、玻璃或腐蚀平台上，避免悬空。
        /// </summary>
        private static Rect[] BuildEchoAnchors(
            int levelIndex,
            List<Rect> leftChain,
            List<Rect> rightChain,
            List<Rect> platforms,
            List<Rect> glass,
            List<Rect> corrode)
        {
            if (levelIndex != 6 && levelIndex != 8)
            {
                return null;
            }

            List<Rect> anchors = new List<Rect>
            {
                EchoAnchorOn(leftChain, platforms, glass, corrode)
            };

            if (levelIndex == 8)
            {
                anchors.Add(EchoAnchorOn(rightChain, platforms, glass, corrode));
            }

            return anchors.ToArray();
        }

        private static Rect EchoAnchorOn(
            List<Rect> chain,
            List<Rect> platforms,
            List<Rect> glass,
            List<Rect> corrode)
        {
            // 从上层往下找，跳过第 4 级（互换锚点层）与顶层、起始层。
            for (int k = 6; k >= 2; k--)
            {
                if (k == 3)
                {
                    continue;
                }

                Rect rect = chain[k];
                if (platforms.Contains(rect) || glass.Contains(rect) || corrode.Contains(rect))
                {
                    return AnchorRect(rect);
                }
            }

            return AnchorRect(chain[5]);
        }

        private static List<Rect> BuildRandomChain(
            System.Random rng,
            int sign,
            int steps,
            float rise,
            float widthBase,
            float thickness,
            float minX,
            float maxX,
            int wideStep,
            float minGap,
            float maxGap)
        {
            // 间隙范围按 1.24 的层高和 11.6 的起跳速度推导，并由调用方按难度调整；
            // 后两关允许更大的间隙，配合二段跳衔接。
            const float HeadClearance = 2.3f;
            const float EdgeMargin = 0.001f;
            const float ScanStep = 0.1f;

            float[] widths = new float[steps];
            for (int k = 0; k < steps; k++)
            {
                if (k == wideStep)
                {
                    // 升降台所在这一级略宽，保证升降台有足够的落脚面。
                    widths[k] = Range(rng, 2.2f, 2.4f);
                }
                else if (k == 0)
                {
                    widths[k] = Mathf.Clamp(widthBase + Range(rng, 0.05f, 0.35f), 1.9f, 2.3f);
                }
                else
                {
                    widths[k] = Mathf.Clamp(widthBase + Range(rng, -0.25f, 0.35f), 1.35f, 2.1f);
                }
            }

            List<Rect> chain = new List<Rect>(steps);
            int budget = 4000;
            bool placed = PlaceChain(
                rng, chain, widths, 0, steps, rise, thickness, minX, maxX,
                minGap, maxGap, HeadClearance, EdgeMargin, ScanStep,
                ref budget);

            if (!placed)
            {
                // 理论上不会走到这里：DFS 总能在半区内找到一条满足起跳净空的链路。
                chain.Clear();
                float fallbackWidth = Mathf.Clamp(widthBase, 1.8f, 2.4f);
                for (int k = 0; k < steps; k++)
                {
                    float top = 5.2f - k * rise;
                    float span = maxX - minX - fallbackWidth;
                    float x = k == 0
                        ? (sign < 0 ? minX : maxX - fallbackWidth)
                        : minX + span * (k % 2 == 0 ? 0.25f : 0.75f);
                    chain.Add(R(Mathf.Clamp(x, minX, maxX - fallbackWidth), top - thickness, fallbackWidth, thickness));
                }
            }

            return chain;
        }

        private static bool PlaceChain(
            System.Random rng,
            List<Rect> chain,
            float[] widths,
            int k,
            int steps,
            float rise,
            float thickness,
            float minX,
            float maxX,
            float minGap,
            float maxGap,
            float headClearance,
            float edgeMargin,
            float scanStep,
            ref int budget)
        {
            if (k >= steps)
            {
                return true;
            }

            if (--budget < 0)
            {
                return false;
            }

            float width = widths[k];
            float top = 5.2f - k * rise;
            float low = minX;
            float high = maxX - width;

            if (k == 0)
            {
                List<float> roots = new List<float>(32);
                for (float x = low; x <= high + 0.001f; x += 0.5f)
                {
                    roots.Add(x);
                }

                Shuffle(roots, rng);
                for (int i = 0; i < roots.Count; i++)
                {
                    chain.Add(R(roots[i], top - thickness, width, thickness));
                    if (PlaceChain(
                        rng, chain, widths, k + 1, steps, rise, thickness, minX, maxX,
                        minGap, maxGap, headClearance, edgeMargin, scanStep, ref budget))
                    {
                        return true;
                    }

                    chain.RemoveAt(chain.Count - 1);
                }

                return false;
            }

            List<float> candidates = new List<float>(96);
            for (float x = low; x <= high + 0.001f; x += scanStep)
            {
                if (IsPlacementValid(
                    chain, k, x, width, top, minGap, maxGap, headClearance, edgeMargin))
                {
                    candidates.Add(x);
                }
            }

            Shuffle(candidates, rng);
            for (int i = 0; i < candidates.Count; i++)
            {
                chain.Add(R(candidates[i], top - thickness, width, thickness));
                if (PlaceChain(
                    rng, chain, widths, k + 1, steps, rise, thickness, minX, maxX,
                    minGap, maxGap, headClearance, edgeMargin, scanStep,
                    ref budget))
                {
                    return true;
                }

                chain.RemoveAt(chain.Count - 1);
            }

            return false;
        }

        private static void Shuffle(List<float> values, System.Random rng)
        {
            for (int i = values.Count - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                float swap = values[i];
                values[i] = values[j];
                values[j] = swap;
            }
        }

        private static bool IsPlacementValid(
            List<Rect> chain,
            int index,
            float x,
            float width,
            float top,
            float minGap,
            float maxGap,
            float headClearance,
            float verticalGap)
        {
            if (index > 0)
            {
                float gap = EdgeGap(chain[index - 1], x, width);
                if (gap < minGap || gap > maxGap)
                {
                    return false;
                }
            }

            // 层高 1.45、跳高约 1.69，头顶最高点仍低于上上层平台的底面，
            // 因此不再限制上上层平台的横向位置，平台可以完全随机散布。
            return true;
        }

        private static float EdgeGap(Rect previous, float x, float width)
        {
            if (x >= previous.xMax)
            {
                return x - previous.xMax;
            }

            if (x + width <= previous.x)
            {
                return previous.x - (x + width);
            }

            return -1f;
        }

        private static float Range(System.Random rng, float min, float max)
        {
            return min + (float)rng.NextDouble() * (max - min);
        }

        private struct LevelTheme
        {
            public Color Platform;
            public Color Accent;
        }

        private static readonly LevelTheme[] Themes =
        {
            new LevelTheme { Platform = new Color(0.05f, 0.055f, 0.065f, 1f), Accent = new Color(0.55f, 0.58f, 0.62f, 1f) },
            new LevelTheme { Platform = new Color(0.045f, 0.09f, 0.15f, 1f), Accent = new Color(0.35f, 0.75f, 0.88f, 1f) },
            new LevelTheme { Platform = new Color(0.15f, 0.08f, 0.055f, 1f), Accent = new Color(0.88f, 0.56f, 0.26f, 1f) },
            new LevelTheme { Platform = new Color(0.15f, 0.14f, 0.13f, 1f), Accent = new Color(0.90f, 0.86f, 0.76f, 1f) },
            new LevelTheme { Platform = new Color(0.055f, 0.12f, 0.075f, 1f), Accent = new Color(0.55f, 0.85f, 0.45f, 1f) },
            new LevelTheme { Platform = new Color(0.12f, 0.07f, 0.16f, 1f), Accent = new Color(0.78f, 0.46f, 0.96f, 1f) },
            new LevelTheme { Platform = new Color(0.10f, 0.10f, 0.105f, 1f), Accent = new Color(0.96f, 0.46f, 0.26f, 1f) },
            new LevelTheme { Platform = new Color(0.15f, 0.095f, 0.05f, 1f), Accent = new Color(0.96f, 0.73f, 0.36f, 1f) },
            new LevelTheme { Platform = new Color(0.04f, 0.04f, 0.05f, 1f), Accent = new Color(0.88f, 0.22f, 0.32f, 1f) }
        };

        private static readonly string[] LevelHints =
        {
            "黑曜层：教学关。空中再点一次跳跃可以二段跳。",
            "深海层：教学关。镜像踩上右侧开关，会为主角展开平台。",
            "锈蚀层：玻璃平台只能撑 5 秒，升降台会衔接上下两段。",
            "骨白层：腐蚀平台会强行换人，注意另一侧的位置。发白闪烁的平台会短暂虚化。",
            "苔痕层：方砖会架起断桥，先踩方砖再跳。走进镜面锚点可与对方交换位置。",
            "紫镜层：升降台是衔接上下的必经环节，躲开横扫再上去。锚点在中段平台，潮汐平台交替虚化。",
            "灰烬层：镜蚀更快，不要在平台上停留。走进回响锚点，影子会跟随你 8 秒。",
            "铜镜层：断桥、腐蚀与高速镜蚀叠加。潮汐平台和升降台要连着等。中段站上盲区后，上方路径会隐去，凭记忆跳。",
            "虚空层：所有机关同时启动，潮汐切换最快。回响锚点可让影子替你踩机关。失败 8 次可跳过，但不计成就。"
        };

        private static readonly string[] LevelIntros =
        {
            "醒来时，只剩一半的自己在动。",
            "镜子里的人比你先一步迈出脚。",
            "有些平台只是暂时存在。",
            "脚下的白，是从前的骨头磨成的。",
            "苔痕往上爬，像记忆在找出口。",
            "紫色是淤青的颜色，也是天快亮时的颜色。",
            "灰烬里还留着形状。",
            "铜镜照不清脸，只照得见动作。",
            "最后一层没有参照物，只有彼此。"
        };

        private static readonly string[] LevelOutros =
        {
            "至少，你还能分辨哪一半是疼的。",
            "你们开始学会共用同一条路。",
            "你开始相信不会一直站不稳。",
            "换过来的时候，你没有那么慌了。",
            "你允许自己借对方的位置活一会儿。",
            "你不再急着把两边分开。",
            "影子替你走了一段，你听见自己的呼吸。",
            "闭着眼，你也知道下一步落在哪。",
            "九段自我，重新拼合。"
        };

        private static Rect R(float x, float y, float width, float height)
        {
            return new Rect(x, y, width, height);
        }

        /// <summary>镜面锚点触发区：贴在指定平台上方，走进即触发互换。</summary>
        private static Rect AnchorRect(Rect platform)
        {
            const float width = 0.9f;
            const float height = 1.25f;
            return new Rect(
                platform.center.x - width * 0.5f,
                platform.yMax + 0.02f,
                width,
                height);
        }

        /// <summary>镜面盲区触发区：以平台为中心向上覆盖，站上去后本侧上方路径不可见。</summary>
        private static Rect BlindZoneRect(Rect platform)
        {
            const float extra = 0.8f;
            return new Rect(
                platform.xMin - extra,
                platform.y - 1.4f,
                platform.width + extra * 2f,
                4.6f);
        }

        private void CreateSwapAnchor(Rect rect)
        {
            GameObject root = new GameObject("SwapAnchor");
            root.transform.SetParent(_levelRoot, false);
            root.transform.position = new Vector3(rect.center.x, rect.center.y, 0f);

            bool left = rect.center.x < 0f;
            Color body = left
                ? new Color(0.05f, 0.055f, 0.065f, 0.10f)
                : new Color(1f, 1f, 1f, 0.12f);

            Vector2 shellSize = SoftCircleSprite.bounds.size;
            SpriteRenderer shell = root.AddComponent<SpriteRenderer>();
            shell.sprite = SoftCircleSprite;
            shell.color = body;
            shell.sortingOrder = 4;
            shell.transform.localScale = new Vector3(
                rect.width / shellSize.x,
                rect.height / shellSize.y,
                1f);

            BoxCollider2D collider = root.AddComponent<BoxCollider2D>();
            collider.size = new Vector2(rect.width, rect.height);
            collider.isTrigger = true;

            MirrorSwapAnchor anchor = root.AddComponent<MirrorSwapAnchor>();
            anchor.Chapter = this;
            anchor.Shell = shell;
            anchor.BaseColor = body;
        }

        /// <summary>回响锚点：沿用传送门光感，用青白色与镜面锚点区分。</summary>
        /// <summary>回响锚点：三道错开脉动的竖光，形成回声波纹，区别于圆形传送门。</summary>
        private void CreateEchoAnchor(Rect rect)
        {
            GameObject root = new GameObject("EchoAnchor");
            root.transform.SetParent(_levelRoot, false);
            root.transform.position = new Vector3(rect.center.x, rect.center.y, 0f);

            bool left = rect.center.x < 0f;
            Color barColor = left
                ? new Color(0.06f, 0.34f, 0.40f, 0.34f)
                : new Color(0.55f, 0.94f, 1f, 0.42f);
            Color glowColor = left
                ? new Color(0.06f, 0.34f, 0.40f, 0.05f)
                : new Color(0.55f, 0.94f, 1f, 0.07f);

            BoxCollider2D collider = root.AddComponent<BoxCollider2D>();
            collider.size = new Vector2(rect.width, rect.height);
            collider.isTrigger = true;

            GameObject glow = CreatePlatformLayer(
                "EchoGlow", rect.center.x, rect.center.y,
                rect.width * 1.3f, rect.height * 0.9f,
                SoftGlowSprite, glowColor, 3);
            glow.transform.SetParent(root.transform, true);

            float[] offsets = { -0.22f, 0f, 0.22f };
            float[] heights = { 0.82f, 1.16f, 0.82f };
            SpriteRenderer[] bars = new SpriteRenderer[offsets.Length];
            for (int i = 0; i < offsets.Length; i++)
            {
                GameObject bar = CreatePlatformLayer(
                    $"EchoBar{i}",
                    rect.center.x + offsets[i],
                    rect.center.y,
                    i == 1 ? 0.06f : 0.042f,
                    heights[i],
                    SquareSprite,
                    barColor,
                    5);
                bar.transform.SetParent(root.transform, true);
                bars[i] = bar.GetComponent<SpriteRenderer>();
            }

            MirrorEchoAnchor anchor = root.AddComponent<MirrorEchoAnchor>();
            anchor.Chapter = this;
            anchor.Bars = bars;
            anchor.BaseColor = barColor;
        }

        /// <summary>走进回响锚点时调用：重置影子回响的持续时间。</summary>
        public void ActivateEcho()
        {
            if (_won)
            {
                return;
            }

            _echoTimer = EchoDuration;
            MirrorRunner active = _activeRunner == 0 ? _player : _reflection;
            if (active != null)
            {
                SpawnBurst(active.transform.position, new Color(0.55f, 0.92f, 1f, 1f), 0.9f);
            }

            SfxPlayer.PlayEcho();
        }

        private void LoadLevel(int index)
        {
            _levelIndex = index;
            _won = false;
            _exitPlayer = false;
            _exitReflection = false;
            _resetCooldown = 0.2f;
            _jumpQueued = false;
            _jumpTarget = 0;
            _activeRunner = 0;
            _moveInput = 0f;
            _links.Clear();
            _gates.Clear();
            _bridges.Clear();
            _echoHistory.Clear();

            if (_levelRoot != null)
            {
                Destroy(_levelRoot.gameObject);
            }

            GameObject root = new GameObject("MirrorLevel");
            _levelRoot = root.transform;

            CreateBackdrop();
            _leftSideRoot = CreateSideRoot("LeftSide");
            _rightSideRoot = CreateSideRoot("RightSide");
            CreatePhantom();
            _sideEnterRoutine = null;

            LevelDef level = _levels[index];

            foreach (Rect rect in level.Platforms)
            {
                CreatePlatform(rect, level.PlatformColor, level.AccentColor, level.PlatformThickness);
            }

            if (level.GlassPlatforms != null)
            {
                foreach (Rect rect in level.GlassPlatforms)
                {
                    CreateGlassPlatform(rect);
                }
            }

            if (level.CorrodePlatforms != null)
            {
                foreach (Rect rect in level.CorrodePlatforms)
                {
                    CreateCorrodePlatform(rect);
                }
            }

            if (level.TidalPlatforms != null)
            {
                foreach (TidalDef tidal in level.TidalPlatforms)
                {
                    CreateTidalPlatform(tidal);
                }
            }

            foreach (Rect rect in level.Hazards)
            {
                CreateSpikeHazard(rect);
            }

            _player = CreateRunner("Player", level.PlayerStart, PlayerColor, false, 0);
            _reflection = CreateRunner("Reflection", level.ReflectionStart, ReflectionColor, true, 1);

            CreateExit(level.PlayerExit, 0);
            CreateExit(level.ReflectionExit, 1);
            BuildPuzzle(level);
            CreateActiveMarker();
            SetActiveRunner(0, false);

            CreateBlock(R(-0.15f, -6.75f, 0.3f, 13.5f), new Color(0f, 0f, 0f, 0f), WallLayer, false);

            GameObject mirrorObject = new GameObject("MirrorSurface");
            MirrorSurfaceFx mirror = mirrorObject.AddComponent<MirrorSurfaceFx>();
            mirror.Build(_levelRoot, 13.5f);

            if (ChallengeMode)
            {
                _levelText.text = $"今日挑战 · {MirrorLevelCatalog.Levels[ChallengeTemplate].Title}";
            }
            else
            {
                _levelText.text = $"第 {index + 1} 关 · {MirrorLevelCatalog.Levels[index].Title}    {index + 1} / {_levels.Length}";
            }
            _hintText.text = level.Hint;
            _stateText.text = string.Empty;
            _stateText.color = UiFactory.TextSecondary;
            _achievementText.text = string.Empty;
            _nextButton.gameObject.SetActive(false);

            if (level.SwapAnchors != null)
            {
                foreach (Rect anchor in level.SwapAnchors)
                {
                    CreateSwapAnchor(anchor);
                }
            }

            if (level.EchoAnchors != null)
            {
                foreach (Rect anchor in level.EchoAnchors)
                {
                    CreateEchoAnchor(anchor);
                }
            }

            if (!ChallengeMode && level.HasShard && !HasShardCollected(index))
            {
                CreateShard(level.ShardPosition);
            }

            _swapCooldown = 0f;
            _echoTimer = 0f;
            _blindActive = false;
            _blindZoneIndex = -1;
            _blindHold = false;
            _blindHoldIndex = -1;
            _shardTaken = false;
            _shardHintTimer = 0f;
            _levelStartTime = Time.time;
            _shardRoot = null;
            _assistEchoFree = PlayerPrefs.GetInt(AssistEchoKey, 0) == 1;
            ResetMonologue();
            ShowMonologue(level.IntroLine, 2.0f);

            // 关卡入场：当前侧从左侧滑入，配合一次轻微闪光。
            if (_leftSideRoot != null)
            {
                if (_sideEnterRoutine != null)
                {
                    StopCoroutine(_sideEnterRoutine);
                }

                _sideEnterRoutine = StartCoroutine(SideEnterRoutine(_leftSideRoot, -1f));
                TriggerFlash(new Color(1f, 1f, 1f, 1f), 0.12f);
            }
        }

        private void CreateBackdrop()
        {
            CreateBackdropHalf("BackdropLeft", -12f, 12f, new Color(0.985f, 0.984f, 0.978f, 1f));
            CreateBackdropHalf("BackdropRight", 0f, 12f, new Color(0.045f, 0.050f, 0.058f, 1f));
            CreateMeteorField();
        }

        private void CreateMeteorField()
        {
            _meteors.Clear();
            const int perSide = 11;
            for (int side = 0; side < 2; side++)
            {
                bool dark = side == 1;
                Color meteorColor = dark
                    ? new Color(1f, 1f, 1f, UnityEngine.Random.Range(0.14f, 0.30f))
                    : new Color(0.06f, 0.07f, 0.08f, UnityEngine.Random.Range(0.10f, 0.22f));

                for (int i = 0; i < perSide; i++)
                {
                    GameObject node = new GameObject(dark ? "MeteorWhite" : "MeteorBlack");
                    node.transform.SetParent(_levelRoot, false);

                    SpriteRenderer renderer = node.AddComponent<SpriteRenderer>();
                    renderer.sprite = MeteorSprite;
                    renderer.color = meteorColor;
                    renderer.sortingOrder = -18;

                    float speed = UnityEngine.Random.Range(1.2f, 2.4f);
                    float drift = speed * UnityEngine.Random.Range(0.25f, 0.45f) * (dark ? -1f : 1f);
                    float minX = dark ? 4.5f : -10f;
                    float maxX = dark ? 10f : -4.5f;

                    // 横向按等分车道分布，纵向均匀铺开，避免出现成团或大片空白。
                    float lane = (i + 0.5f) / perSide;
                    float laneX = Mathf.Lerp(minX, maxX, lane);
                    float slotY = -5.2f + 13.6f * ((i + UnityEngine.Random.value) / perSide);

                    node.transform.localPosition = new Vector3(
                        laneX + UnityEngine.Random.Range(-0.35f, 0.35f),
                        slotY,
                        0f);
                    node.transform.localRotation = Quaternion.Euler(
                        0f,
                        0f,
                        Mathf.Atan2(drift, speed) * Mathf.Rad2Deg);
                    node.transform.localScale = new Vector3(
                        UnityEngine.Random.Range(0.10f, 0.16f),
                        UnityEngine.Random.Range(0.8f, 1.7f),
                        1f);

                    _meteors.Add(new MeteorRuntime
                    {
                        Node = node.transform,
                        Speed = speed,
                        Drift = drift,
                        MinX = minX,
                        MaxX = maxX
                    });
                }
            }
        }

        private void UpdateMeteors(float dt)
        {
            for (int i = 0; i < _meteors.Count; i++)
            {
                MeteorRuntime meteor = _meteors[i];
                Vector3 position = meteor.Node.localPosition;
                position.x += meteor.Drift * dt;
                position.y -= meteor.Speed * dt;
                if (position.y < -6.2f)
                {
                    position.x = UnityEngine.Random.Range(meteor.MinX, meteor.MaxX);
                    position.y = UnityEngine.Random.Range(7.0f, 9.2f);
                }

                meteor.Node.localPosition = position;
            }
        }

        private static Sprite MeteorSprite
        {
            get
            {
                if (_meteorSprite == null)
                {
                    _meteorSprite = BuildMeteorSprite();
                }

                return _meteorSprite;
            }
        }

        private static Sprite BuildMeteorSprite()
        {
            const int width = 16;
            const int height = 128;
            Texture2D texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            texture.filterMode = FilterMode.Bilinear;
            texture.wrapMode = TextureWrapMode.Clamp;

            Color32[] pixels = new Color32[width * height];
            float center = (width - 1) * 0.5f;
            for (int y = 0; y < height; y++)
            {
                float v = y / (height - 1f);
                float halfWidth = Mathf.Lerp(6.2f, 0.7f, v);
                float alpha = Mathf.Pow(1f - v, 1.5f);
                if (y < 2)
                {
                    alpha = 1f;
                }

                for (int x = 0; x < width; x++)
                {
                    float distance = halfWidth - Mathf.Abs(x - center);
                    float coverage = Mathf.Clamp01(distance + 0.5f);
                    float finalAlpha = Mathf.Clamp01(coverage * alpha);
                    pixels[y * width + x] = new Color(1f, 1f, 1f, finalAlpha);
                }
            }

            texture.SetPixels32(pixels);
            texture.Apply();
            return Sprite.Create(texture, new Rect(0f, 0f, width, height), new Vector2(0.5f, 0f), 64f);
        }

        private void CreateBackdropHalf(string name, float x, float width, Color color)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(_levelRoot, false);
            go.transform.position = new Vector3(x + width * 0.5f, 0f, 0f);
            go.transform.localScale = new Vector3(width, 13.5f, 1f);

            SpriteRenderer renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = SquareSprite;
            renderer.color = color;
            renderer.sortingOrder = -20;
        }

        private Transform CreateSideRoot(string name)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(_levelRoot, false);
            return go.transform;
        }

        private void AttachToSide(GameObject target, float x)
        {
            if (target == null || Mathf.Abs(x) < 0.01f)
            {
                return;
            }

            Transform parent = x < 0f ? _leftSideRoot : _rightSideRoot;
            if (parent != null)
            {
                target.transform.SetParent(parent, true);
            }
        }

        private GameObject CreatePlatformLayer(
            string name,
            float centerX,
            float centerY,
            float width,
            float height,
            Sprite sprite,
            Color color,
            int sortingOrder)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(_levelRoot, false);
            go.transform.position = new Vector3(centerX, centerY, 0f);
            go.transform.localScale = new Vector3(width, height, 1f);

            SpriteRenderer renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.color = color;
            renderer.sortingOrder = sortingOrder;
            return go;
        }

        private void CreatePhantom()
        {
            _phantomRoot = new GameObject("PlatformPhantom");
            _phantomRoot.transform.SetParent(_levelRoot, false);

            GameObject glow = new GameObject("Glow");
            glow.transform.SetParent(_phantomRoot.transform, false);
            glow.transform.localScale = new Vector3(1.35f, 2.6f, 1f);
            _phantomGlow = glow.AddComponent<SpriteRenderer>();
            _phantomGlow.sprite = SoftGlowSprite;
            _phantomGlow.sortingOrder = 0;

            GameObject fill = new GameObject("Fill");
            fill.transform.SetParent(_phantomRoot.transform, false);
            _phantomFill = fill.AddComponent<SpriteRenderer>();
            _phantomFill.sprite = SquareSprite;
            _phantomFill.sortingOrder = 1;

            _phantomRoot.SetActive(false);
        }

        private GameObject CreatePlatform(Rect rect, Color color, Color accent, float thickness)
        {
            bool left = rect.center.x < 0f;
            Color slabColor = left ? LeftSlabColor : RightSlabColor;
            Color glowColor = left ? new Color(1f, 1f, 1f, 0.40f) : new Color(0f, 0f, 0f, 0.50f);
            Color noiseColor = left ? new Color(1f, 1f, 1f, 0.12f) : new Color(0f, 0f, 0f, 0.16f);
            Color bandColor = left ? new Color(1f, 1f, 1f, 0.24f) : new Color(0f, 0f, 0f, 0.28f);
            Color edgeColor = left ? new Color(1f, 1f, 1f, 0.82f) : new Color(0f, 0f, 0f, 0.78f);

            float slabY = rect.yMax - thickness * 0.5f;
            GameObject glow = CreatePlatformLayer(
                "PlatformGlow", rect.center.x, slabY, rect.width * 1.45f, thickness * 6f,
                SoftGlowSprite, glowColor, -1);
            GameObject block = CreateBlock(rect, new Color(0f, 0f, 0f, 0f), GroundLayer, false);
            GameObject slab = CreateSlab(rect, slabColor, thickness);
            GameObject noise = CreatePlatformLayer(
                "PlatformFrost", rect.center.x, slabY, rect.width, thickness,
                FrostNoiseSprite, noiseColor, 2);
            GameObject band = CreatePlatformLayer(
                "PlatformBand", rect.center.x, slabY, rect.width * 0.98f, thickness * 2.2f,
                PortalBandSprite, bandColor, 3);
            GameObject edge = CreateEdge(rect, edgeColor);
            edge.GetComponent<SpriteRenderer>().sortingOrder = 4;

            AttachToSide(glow, rect.center.x);
            AttachToSide(block, rect.center.x);
            AttachToSide(slab, rect.center.x);
            AttachToSide(noise, rect.center.x);
            AttachToSide(band, rect.center.x);
            AttachToSide(edge, rect.center.x);
            return slab;
        }

        private GameObject CreateEdge(Rect rect, Color accent)
        {
            const float height = 0.045f;
            GameObject edge = new GameObject("PlatformEdge");
            edge.transform.SetParent(_levelRoot, false);
            edge.transform.position = new Vector3(
                rect.x + rect.width * 0.5f,
                rect.yMax - height * 0.5f,
                0f);
            edge.transform.localScale = new Vector3(rect.width, height, 1f);

            SpriteRenderer renderer = edge.AddComponent<SpriteRenderer>();
            renderer.sprite = SquareSprite;
            renderer.color = accent;
            renderer.sortingOrder = 1;
            return edge;
        }

        private void CreateGlassPlatform(Rect rect)
        {
            GameObject block = CreateBlock(rect, Color.white, GroundLayer, false);
            SpriteRenderer renderer = block.GetComponent<SpriteRenderer>();
            renderer.sprite = GlassSprite;
            renderer.color = Color.white;
            renderer.sortingOrder = 1;

            MirrorGlassPlatform glass = block.AddComponent<MirrorGlassPlatform>();
            glass.Renderer = renderer;
            glass.Collider = block.GetComponent<BoxCollider2D>();
            glass.Duration = 5f;
            AttachToSide(block, rect.center.x);
        }

        private void CreateCorrodePlatform(Rect rect)
        {
            GameObject block = CreateBlock(rect, Color.white, GroundLayer, false);
            SpriteRenderer renderer = block.GetComponent<SpriteRenderer>();
            renderer.sprite = CorrodeSprite;
            renderer.color = Color.white;
            renderer.sortingOrder = 1;

            MirrorCorrodePlatform corrode = block.AddComponent<MirrorCorrodePlatform>();
            corrode.Chapter = this;
            corrode.Renderer = renderer;
            AttachToSide(block, rect.center.x);
        }

        /// <summary>
        /// 潮汐平台沿用普通平台的磨砂玻璃视觉，但所有视觉层挂在同一个根节点下，
        /// 由 <see cref="MirrorTidalPlatform"/> 统一控制透明度与碰撞开关。
        /// </summary>
        private void CreateTidalPlatform(TidalDef def)
        {
            Rect rect = def.Rect;
            bool left = rect.center.x < 0f;
            float thickness = _levels[_levelIndex].PlatformThickness;
            Color slabColor = left ? LeftSlabColor : RightSlabColor;
            Color glowColor = left ? new Color(1f, 1f, 1f, 0.40f) : new Color(0f, 0f, 0f, 0.50f);
            Color noiseColor = left ? new Color(1f, 1f, 1f, 0.12f) : new Color(0f, 0f, 0f, 0.16f);
            Color bandColor = left ? new Color(1f, 1f, 1f, 0.24f) : new Color(0f, 0f, 0f, 0.28f);
            Color edgeColor = left ? new Color(1f, 1f, 1f, 0.82f) : new Color(0f, 0f, 0f, 0.78f);

            float slabY = rect.yMax - thickness * 0.5f;

            GameObject root = new GameObject("TidalPlatform");
            root.transform.SetParent(_levelRoot, false);
            root.transform.position = new Vector3(rect.center.x, rect.center.y, 0f);
            root.layer = GroundLayer;

            BoxCollider2D collider = root.AddComponent<BoxCollider2D>();
            collider.size = new Vector2(rect.width, rect.height);
            collider.isTrigger = false;

            GameObject glow = CreatePlatformLayer(
                "TidalGlow", rect.center.x, slabY, rect.width * 1.45f, thickness * 6f,
                SoftGlowSprite, glowColor, -1);
            glow.transform.SetParent(root.transform, true);

            GameObject slab = CreatePlatformLayer(
                "TidalSlab", rect.center.x, slabY, rect.width,
                Mathf.Clamp(thickness, 0.16f, 0.36f), SquareSprite, slabColor, 0);
            slab.transform.SetParent(root.transform, true);

            GameObject noise = CreatePlatformLayer(
                "TidalFrost", rect.center.x, slabY, rect.width, thickness,
                FrostNoiseSprite, noiseColor, 2);
            noise.transform.SetParent(root.transform, true);

            GameObject band = CreatePlatformLayer(
                "TidalBand", rect.center.x, slabY, rect.width * 0.98f, thickness * 2.2f,
                PortalBandSprite, bandColor, 3);
            band.transform.SetParent(root.transform, true);

            GameObject edge = CreateEdge(rect, edgeColor);
            edge.GetComponent<SpriteRenderer>().sortingOrder = 4;
            edge.transform.SetParent(root.transform, true);

            MirrorTidalPlatform tidal = root.AddComponent<MirrorTidalPlatform>();
            tidal.Body = collider;
            // 辅助选项：慢速潮汐把周期拉长 1.5 倍，实体占比不变。
            tidal.Period = def.Period * (PlayerPrefs.GetInt(AssistSlowTideKey, 0) == 1 ? 1.5f : 1f);
            tidal.SolidRatio = def.SolidRatio;
            tidal.Phase = def.Phase;

            AttachToSide(root, rect.center.x);
        }

        private GameObject CreateBlock(Rect rect, Color color, int layer, bool trigger)
        {
            GameObject block = new GameObject(trigger ? "Trigger" : "Block");
            block.transform.SetParent(_levelRoot, false);
            block.transform.position = new Vector3(
                rect.x + rect.width * 0.5f,
                rect.y + rect.height * 0.5f,
                0f);
            block.transform.localScale = new Vector3(rect.width, rect.height, 1f);

            SpriteRenderer renderer = block.AddComponent<SpriteRenderer>();
            renderer.sprite = SquareSprite;
            renderer.color = color;

            BoxCollider2D collider = block.AddComponent<BoxCollider2D>();
            collider.size = Vector2.one;
            collider.isTrigger = trigger;

            block.layer = layer;
            return block;
        }

        private MirrorRunner CreateRunner(string name, Vector2 position, Color color, bool mirrored, int id)
        {
            GameObject runnerObject = new GameObject(name);
            runnerObject.transform.SetParent(_levelRoot, false);
            runnerObject.transform.position = position;
            runnerObject.layer = RunnerLayer;

            Rigidbody2D body = runnerObject.AddComponent<Rigidbody2D>();
            body.gravityScale = 4f;
            body.freezeRotation = true;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

            BoxCollider2D collider = runnerObject.AddComponent<BoxCollider2D>();
            // edgeRadius 会把碰撞体整体向外扩一圈（0.66×0.72 会变成 0.82×0.88），
            // 头顶和身宽都变大，反而卡在平台侧边，所以保持 0。
            collider.size = new Vector2(0.66f, 0.72f);
            collider.edgeRadius = 0f;
            PhysicsMaterial2D runnerSurface = new PhysicsMaterial2D();
            runnerSurface.friction = 0f;
            runnerSurface.bounciness = 0f;
            collider.sharedMaterial = runnerSurface;

            MirrorRunner runner = runnerObject.AddComponent<MirrorRunner>();
            runner.Initialize(id, mirrored);

            MirrorCharacterVisual visual = runnerObject.AddComponent<MirrorCharacterVisual>();
            visual.Build(color, mirrored);
            return runner;
        }

        private void CreateExit(Rect rect, int runnerId)
        {
            const float widthScale = 0.65f;
            const float heightScale = 0.55f;
            Rect triggerRect = new Rect(
                rect.x + rect.width * (1f - widthScale) * 0.5f,
                rect.y + rect.height * (1f - heightScale) * 0.5f,
                rect.width * widthScale,
                rect.height * heightScale);

            MirrorTrigger exit = CreateBlock(triggerRect, new Color(0f, 0f, 0f, 0f), 0, true).AddComponent<MirrorTrigger>();
            exit.Kind = MirrorTriggerKind.Exit;
            exit.RunnerId = runnerId;
            exit.Chapter = this;
            CreateExitGlow(rect);
        }

        private void CreateExitGlow(Rect rect)
        {
            GameObject root = new GameObject("ExitGlow");
            root.transform.SetParent(_levelRoot, false);
            root.transform.position = new Vector3(
                rect.x + rect.width * 0.5f,
                rect.y + rect.height * 0.5f,
                0f);

            bool left = rect.center.x < 0f;
            Color shadowColor = left
                ? new Color(0.07f, 0.08f, 0.09f, 0.18f)
                : new Color(0f, 0f, 0f, 0.35f);
            Color haloColor = left
                ? new Color(0.07f, 0.08f, 0.09f, 0.22f)
                : new Color(1f, 1f, 1f, 0.50f);
            Color coreColor = left
                ? new Color(0.06f, 0.07f, 0.08f, 0.95f)
                : new Color(1f, 1f, 1f, 1f);

            CreateGlowPart(root.transform, "Shadow", 1.5f, shadowColor, -2);
            SpriteRenderer halo = CreateGlowPart(root.transform, "Halo", 1.2f, haloColor, -1);
            SpriteRenderer core = CreateGlowPart(root.transform, "Core", 0.32f, coreColor, 1);

            ExitGlowFx fx = root.AddComponent<ExitGlowFx>();
            fx.Init(core, halo);
        }

        private static SpriteRenderer CreateGlowPart(
            Transform parent,
            string name,
            float size,
            Color color,
            int sortingOrder)
        {
            GameObject part = new GameObject(name);
            part.transform.SetParent(parent, false);

            SpriteRenderer renderer = part.AddComponent<SpriteRenderer>();
            renderer.sprite = ExitSprite;
            renderer.color = color;
            renderer.sortingOrder = sortingOrder;

            Vector2 spriteSize = ExitSprite.bounds.size;
            part.transform.localScale = new Vector3(size / spriteSize.x, size / spriteSize.y, 1f);
            return renderer;
        }

        private void BuildPuzzle(LevelDef level)
        {
            if (level.Gates != null)
            {
                foreach (GateDef gate in level.Gates)
                {
                    GameObject root = CreateBlock(
                        gate.Rect,
                        new Color(0.05f, 0.055f, 0.065f, 1f),
                        GroundLayer,
                        false);

                    SpriteRenderer renderer = root.GetComponent<SpriteRenderer>();
                    renderer.sprite = GateSprite;
                    renderer.color = Color.white;
                    renderer.sortingOrder = 2;

                    MirrorGate gateComponent = root.AddComponent<MirrorGate>();
                    gateComponent.Renderer = renderer;
                    gateComponent.Collider = root.GetComponent<BoxCollider2D>();

                    _gates.Add(new GateRuntime { Gate = gateComponent, Link = gate.Link });
                    AttachToSide(root, gate.Rect.center.x);
                }
            }

            if (level.Bridges != null)
            {
                foreach (BridgeDef bridge in level.Bridges)
                {
                    GameObject collider = CreateBlock(
                        bridge.Rect,
                        new Color(0f, 0f, 0f, 0f),
                        GroundLayer,
                        false);
                    bool bridgeLeft = bridge.Rect.center.x < 0f;
                    GameObject slab = CreateSlab(
                        bridge.Rect,
                        bridgeLeft ? LeftSlabColor : RightSlabColor,
                        level.PlatformThickness);
                    GameObject edge = CreateEdge(
                        bridge.Rect,
                        bridgeLeft
                            ? new Color(1f, 1f, 1f, 0.82f)
                            : new Color(0f, 0f, 0f, 0.78f));
                    collider.SetActive(false);
                    slab.SetActive(false);
                    edge.SetActive(false);
                    _bridges.Add(new BridgeRuntime
                    {
                        Collider = collider,
                        Slab = slab,
                        Edge = edge,
                        Link = bridge.Link
                    });
                    AttachToSide(collider, bridge.Rect.center.x);
                    AttachToSide(slab, bridge.Rect.center.x);
                    AttachToSide(edge, bridge.Rect.center.x);
                }
            }

            if (level.Plates != null)
            {
                foreach (PlateDef plate in level.Plates)
                {
                    GameObject root = new GameObject("Plate");
                    root.transform.SetParent(_levelRoot, false);
                    root.transform.position = new Vector3(
                        plate.Rect.x + plate.Rect.width * 0.5f,
                        plate.Rect.y + plate.Rect.height * 0.5f,
                        0f);

                    BoxCollider2D trigger = root.AddComponent<BoxCollider2D>();
                    trigger.isTrigger = true;
                    trigger.size = new Vector2(plate.Rect.width, 0.8f);
                    trigger.offset = new Vector2(0f, 0.25f);

                    GameObject fillObject = new GameObject("Fill");
                    fillObject.transform.SetParent(root.transform, false);
                    fillObject.transform.localPosition = new Vector3(0f, 0.06f, 0f);
                    fillObject.transform.localScale = new Vector3(0.30f, 0.26f, 1f);

                    SpriteRenderer fill = fillObject.AddComponent<SpriteRenderer>();
                    fill.sprite = PadSprite;
                    fill.color = Color.white;
                    fill.sortingOrder = 1;

                    MirrorPlate plateComponent = root.AddComponent<MirrorPlate>();
                    plateComponent.Link = plate.Link;
                    plateComponent.RunnerId = plate.RunnerId;
                    plateComponent.Chapter = this;
                    plateComponent.Fill = fill;
                    plateComponent.FillTransform = fillObject.transform;
                    AttachToSide(root, plate.Rect.center.x);
                }
            }

            if (level.Movers != null)
            {
                foreach (MoverDef mover in level.Movers)
                {
                    CreateMover(mover);
                }
            }

            if (level.Elevators != null)
            {
                foreach (ElevatorDef elevator in level.Elevators)
                {
                    CreateElevator(elevator, level);
                }
            }

            if (level.Sweepers != null)
            {
                foreach (SweeperDef sweeper in level.Sweepers)
                {
                    CreateSweeper(sweeper);
                }
            }
        }

        private GameObject CreateSlab(Rect rect, Color color, float thickness)
        {
            thickness = Mathf.Clamp(thickness, 0.16f, 0.36f);
            GameObject slab = new GameObject("Platform");
            slab.transform.SetParent(_levelRoot, false);
            slab.transform.position = new Vector3(
                rect.x + rect.width * 0.5f,
                rect.yMax - thickness * 0.5f,
                0f);
            slab.transform.localScale = new Vector3(rect.width, thickness, 1f);

            SpriteRenderer renderer = slab.AddComponent<SpriteRenderer>();
            renderer.sprite = SquareSprite;
            renderer.color = color;
            renderer.sortingOrder = 0;
            return slab;
        }

        private void CreateMover(MoverDef mover)
        {
            GameObject root = new GameObject("MirrorErosion");
            root.transform.SetParent(_levelRoot, false);
            root.transform.position = mover.From;
            root.transform.localScale = Vector3.one * mover.Size;

            BoxCollider2D trigger = root.AddComponent<BoxCollider2D>();
            trigger.isTrigger = true;
            trigger.size = new Vector2(0.8f, 0.8f);

            // Kinematic 刚体让移动中的触发器参与 2D 物理同步，避免只在空白区滑动、
            // 经过角色时漏掉 OnTriggerEnter2D。
            Rigidbody2D body = root.AddComponent<Rigidbody2D>();
            body.bodyType = RigidbodyType2D.Kinematic;
            body.gravityScale = 0f;
            body.freezeRotation = true;

            MirrorTrigger hazard = root.AddComponent<MirrorTrigger>();
            hazard.Kind = MirrorTriggerKind.Hazard;
            hazard.Chapter = this;

            GameObject star = new GameObject("Star");
            star.transform.SetParent(root.transform, false);
            SpriteRenderer starRenderer = star.AddComponent<SpriteRenderer>();
            starRenderer.sprite = HazardStarSprite;
            // 左侧背景为白色，刺球用深色剪影；右侧背景为黑色，刺球用亮色。
            starRenderer.color = mover.From.x < 0f
                ? new Color(0.08f, 0.09f, 0.10f, 1f)
                : new Color(0.94f, 0.94f, 0.92f, 1f);
            starRenderer.sortingOrder = 5;

            GameObject core = new GameObject("Core");
            core.transform.SetParent(root.transform, false);
            core.transform.localScale = Vector3.one * 0.28f;
            SpriteRenderer coreRenderer = core.AddComponent<SpriteRenderer>();
            coreRenderer.sprite = ExitSprite;
            coreRenderer.color = new Color(Gold.r, Gold.g, Gold.b, 0.85f);
            coreRenderer.sortingOrder = 6;

            MirrorHazardMover moverComponent = root.AddComponent<MirrorHazardMover>();
            moverComponent.From = mover.From;
            moverComponent.To = mover.To;
            moverComponent.Speed = mover.Speed;
            moverComponent.Phase = mover.Phase;
            moverComponent.Visual = star.transform;
            moverComponent.Spin = 38f;
        }

        private void CreateElevator(ElevatorDef elevator, LevelDef level)
        {
            Rect rect = new Rect(
                elevator.From.x - elevator.Size.x * 0.5f,
                elevator.From.y - elevator.Size.y * 0.5f,
                elevator.Size.x,
                elevator.Size.y);
            bool left = elevator.From.x < 0f;
            Color slabColor = left ? LeftSlabColor : RightSlabColor;
            Color accentColor = left
                ? new Color(1f, 1f, 1f, 0.82f)
                : new Color(0f, 0f, 0f, 0.78f);

            GameObject root = CreateBlock(rect, new Color(0f, 0f, 0f, 0f), GroundLayer, false);
            root.name = "Elevator";
            AttachToSide(root, elevator.From.x);

            GameObject glow = new GameObject("ElevatorGlow");
            glow.transform.SetParent(root.transform, false);
            glow.transform.localScale = new Vector3(1.5f, 6f, 1f);
            SpriteRenderer glowRenderer = glow.AddComponent<SpriteRenderer>();
            glowRenderer.sprite = SoftGlowSprite;
            glowRenderer.color = left ? new Color(1f, 1f, 1f, 0.40f) : new Color(0f, 0f, 0f, 0.50f);
            glowRenderer.sortingOrder = 1;

            SpriteRenderer renderer = root.GetComponent<SpriteRenderer>();
            renderer.sprite = SquareSprite;
            renderer.color = slabColor;
            renderer.sortingOrder = 2;

            GameObject noise = new GameObject("ElevatorFrost");
            noise.transform.SetParent(root.transform, false);
            SpriteRenderer noiseRenderer = noise.AddComponent<SpriteRenderer>();
            noiseRenderer.sprite = FrostNoiseSprite;
            noiseRenderer.color = left ? new Color(1f, 1f, 1f, 0.12f) : new Color(0f, 0f, 0f, 0.16f);
            noiseRenderer.sortingOrder = 3;

            GameObject band = new GameObject("ElevatorBand");
            band.transform.SetParent(root.transform, false);
            band.transform.localScale = new Vector3(0.98f, 2.2f, 1f);
            SpriteRenderer bandRenderer = band.AddComponent<SpriteRenderer>();
            bandRenderer.sprite = PortalBandSprite;
            bandRenderer.color = left ? new Color(1f, 1f, 1f, 0.24f) : new Color(0f, 0f, 0f, 0.28f);
            bandRenderer.sortingOrder = 4;

            BoxCollider2D collider = root.GetComponent<BoxCollider2D>();
            PhysicsMaterial2D surface = new PhysicsMaterial2D();
            surface.friction = 1f;
            surface.bounciness = 0f;
            collider.sharedMaterial = surface;

            GameObject edge = new GameObject("ElevatorEdge");
            edge.transform.SetParent(root.transform, false);
            edge.transform.localPosition = new Vector3(0f, 0.44f, 0f);
            edge.transform.localScale = new Vector3(1f, 0.1f, 1f);
            SpriteRenderer edgeRenderer = edge.AddComponent<SpriteRenderer>();
            edgeRenderer.sprite = SquareSprite;
            edgeRenderer.color = accentColor;
            edgeRenderer.sortingOrder = 5;

            Rigidbody2D body = root.AddComponent<Rigidbody2D>();
            body.bodyType = RigidbodyType2D.Kinematic;
            body.gravityScale = 0f;
            body.freezeRotation = true;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;

            MirrorElevator elevatorComponent = root.AddComponent<MirrorElevator>();
            elevatorComponent.From = elevator.From;
            elevatorComponent.To = elevator.To;
            elevatorComponent.Speed = elevator.Speed;
            elevatorComponent.Phase = elevator.Phase;
        }

        private void CreateSweeper(SweeperDef sweeper)
        {
            GameObject root = new GameObject("Sweeper");
            root.transform.SetParent(_levelRoot, false);
            root.transform.position = new Vector3(sweeper.From.x, sweeper.From.y, 0f);

            BoxCollider2D trigger = root.AddComponent<BoxCollider2D>();
            trigger.isTrigger = true;
            trigger.size = sweeper.Size;

            Rigidbody2D body = root.AddComponent<Rigidbody2D>();
            body.bodyType = RigidbodyType2D.Kinematic;
            body.gravityScale = 0f;
            body.freezeRotation = true;

            MirrorTrigger hazard = root.AddComponent<MirrorTrigger>();
            hazard.Kind = MirrorTriggerKind.Hazard;
            hazard.Chapter = this;

            // 棱刃：深红透镜形刀身 + 红色光晕 + 高亮芯线，替代原来的纯色横条。
            GameObject blade = new GameObject("Blade");
            blade.transform.SetParent(root.transform, false);
            Vector2 bladeBounds = BladeSprite.bounds.size;
            blade.transform.localScale = new Vector3(
                sweeper.Size.x / bladeBounds.x,
                sweeper.Size.y / bladeBounds.y,
                1f);

            GameObject glow = new GameObject("Glow");
            glow.transform.SetParent(blade.transform, false);
            glow.transform.localScale = new Vector3(1.5f, 6f, 1f);
            SpriteRenderer glowRenderer = glow.AddComponent<SpriteRenderer>();
            glowRenderer.sprite = SoftGlowSprite;
            glowRenderer.color = new Color(1f, 0.16f, 0.20f, 0.45f);
            glowRenderer.sortingOrder = 4;

            SpriteRenderer bladeRenderer = blade.AddComponent<SpriteRenderer>();
            bladeRenderer.sprite = BladeSprite;
            bladeRenderer.color = Color.white;
            bladeRenderer.sortingOrder = 5;

            GameObject core = new GameObject("Core");
            core.transform.SetParent(blade.transform, false);
            core.transform.localScale = new Vector3(0.92f, 0.12f, 1f);
            SpriteRenderer coreRenderer = core.AddComponent<SpriteRenderer>();
            coreRenderer.sprite = SquareSprite;
            coreRenderer.color = new Color(1f, 0.82f, 0.78f, 0.95f);
            coreRenderer.sortingOrder = 6;

            MirrorHazardMover moverComponent = root.AddComponent<MirrorHazardMover>();
            moverComponent.From = sweeper.From;
            moverComponent.To = sweeper.To;
            moverComponent.Speed = sweeper.Speed;
            moverComponent.Phase = sweeper.Phase;
            moverComponent.Visual = blade.transform;
            moverComponent.Spin = 0f;
        }

        private void CreateSpikeHazard(Rect rect)
        {
            float width = rect.width * 0.76f;
            float height = rect.height * 0.62f;
            Rect hit = new Rect(
                rect.x + (rect.width - width) * 0.5f,
                rect.y,
                width,
                height);

            MirrorTrigger hazard = CreateBlock(hit, new Color(0f, 0f, 0f, 0f), 0, true).AddComponent<MirrorTrigger>();
            hazard.Kind = MirrorTriggerKind.Hazard;
            hazard.Chapter = this;

            GameObject visual = new GameObject("SpikeStrip");
            visual.transform.SetParent(_levelRoot, false);
            visual.transform.position = new Vector3(
                rect.x + rect.width * 0.5f,
                rect.y + height * 0.5f,
                0f);

            SpriteRenderer renderer = visual.AddComponent<SpriteRenderer>();
            renderer.sprite = SpikeStripSprite;
            // 左侧平台为黑色，地刺用亮色；右侧平台为白色，地刺用深色。
            renderer.color = rect.center.x < 0f
                ? new Color(0.94f, 0.94f, 0.92f, 1f)
                : new Color(0.07f, 0.08f, 0.09f, 1f);
            renderer.sortingOrder = 1;

            Vector2 size = SpikeStripSprite.bounds.size;
            visual.transform.localScale = new Vector3(width / size.x, height / size.y, 1f);
        }

        private void CreateActiveMarker()
        {
            GameObject marker = new GameObject("ActiveMarker");
            marker.transform.SetParent(_levelRoot, false);
            marker.transform.localScale = new Vector3(0.18f, 0.18f, 1f);
            marker.transform.localRotation = Quaternion.Euler(0f, 0f, 45f);

            SpriteRenderer renderer = marker.AddComponent<SpriteRenderer>();
            renderer.sprite = SquareSprite;
            renderer.color = Gold;
            renderer.sortingOrder = 12;

            _activeMarker = marker;
        }

        private void SetActiveRunner(int runner, bool playSound)
        {
            _activeRunner = Mathf.Clamp(runner, 0, 1);
            if (_activeText != null)
            {
                _activeText.text = _activeRunner == 0
                    ? "当前控制 · 你"
                    : "当前控制 · 镜中的你";
            }

            ApplySideVisibility(playSound);

            if (playSound)
            {
                MirrorRunner active = _activeRunner == 0 ? _player : _reflection;
                if (active != null)
                {
                    SpawnBurst(active.transform.position, Color.white, 1f);
                }

                SfxPlayer.PlaySwitch();
            }
        }

        /// <summary>切换 / 互换时在指定位置生成一次扩散光环。</summary>
        private void SpawnBurst(Vector3 position, Color color, float scale)
        {
            if (_levelRoot == null)
            {
                return;
            }

            GameObject burst = new GameObject("RunnerBurst");
            burst.transform.SetParent(_levelRoot, false);
            burst.transform.position = position;

            SpriteRenderer renderer = burst.AddComponent<SpriteRenderer>();
            renderer.sprite = SoftCircleSprite;
            renderer.color = new Color(color.r, color.g, color.b, 0.55f);
            renderer.sortingOrder = 40;

            StartCoroutine(BurstRoutine(burst.transform, renderer, scale));
        }

        private static IEnumerator BurstRoutine(Transform target, SpriteRenderer renderer, float scale)
        {
            const float duration = 0.34f;
            float time = 0f;
            Color start = renderer.color;
            while (time < duration && target != null)
            {
                time += Time.deltaTime;
                float progress = Mathf.Clamp01(time / duration);
                float ease = 1f - Mathf.Pow(1f - progress, 2f);
                float size = Mathf.Lerp(0.35f, 2.6f, ease) * scale;
                target.localScale = new Vector3(size, size, 1f);
                renderer.color = new Color(start.r, start.g, start.b, Mathf.Lerp(start.a, 0f, progress));
                yield return null;
            }

            if (target != null)
            {
                UnityEngine.Object.Destroy(target.gameObject);
            }
        }

        /// <summary>
        /// 只显示当前受控角色所在的一侧；另一侧隐藏但保留碰撞，角色不会坠落。
        /// 互换后角色会站到对方的一侧，因此显隐按实际坐标判断，而不是按身份。
        /// </summary>
        private void ApplySideVisibility(bool animate)
        {
            MirrorRunner active = _activeRunner == 0 ? _player : _reflection;
            bool leftActive = active == null || active.transform.position.x < 0f;
            SetSideVisible(_leftSideRoot, leftActive);
            SetSideVisible(_rightSideRoot, !leftActive);
            UpdatePhantom();

            if (_blindActive)
            {
                ApplyBlindVisibility(true);
            }

            if (!animate)
            {
                return;
            }

            Transform side = leftActive ? _leftSideRoot : _rightSideRoot;
            if (_sideEnterRoutine != null)
            {
                StopCoroutine(_sideEnterRoutine);
            }

            _sideEnterRoutine = StartCoroutine(SideEnterRoutine(side, leftActive ? -1f : 1f));
            TriggerFlash(new Color(1f, 1f, 1f, 1f), 0.10f);
        }

        /// <summary>盲区判定：受控角色进入区段后隐藏本侧上方路径，离开或坠落时恢复。</summary>
        private void UpdateBlindZone()
        {
            if (_levels == null || _levelIndex < 0 || _levelIndex >= _levels.Length)
            {
                return;
            }

            LevelDef level = _levels[_levelIndex];
            MirrorRunner active = _activeRunner == 0 ? _player : _reflection;
            int inside = -1;

            if (!_won && active != null && level.BlindZones != null)
            {
                Vector2 position = active.transform.position;
                for (int i = 0; i < level.BlindZones.Length; i++)
                {
                    Rect zone = level.BlindZones[i];
                    bool inX = position.x >= zone.xMin && position.x <= zone.xMax;

                    // 离开区段或坠落时解除保持，避免上层平台被误判为盲区。
                    if (!inX || position.y < zone.yMin - 0.8f)
                    {
                        if (_blindHoldIndex == i)
                        {
                            _blindHold = false;
                            _blindHoldIndex = -1;
                        }

                        continue;
                    }

                    // 站上盲区平台或在其上起跳时进入保持状态，跳跃全程不再露出路径。
                    if (position.y <= zone.yMin + 2.0f)
                    {
                        _blindHold = true;
                        _blindHoldIndex = i;
                    }

                    if (_blindHold && _blindHoldIndex == i)
                    {
                        inside = i;
                        break;
                    }
                }
            }

            if (inside == _blindZoneIndex)
            {
                return;
            }

            _blindZoneIndex = inside;
            _blindActive = inside >= 0;

            if (_blindActive)
            {
                ApplyBlindVisibility(true);
                SfxPlayer.PlayBlind();
                if (!_won)
                {
                    _stateText.color = UiFactory.TextSecondary;
                    _stateText.text = "镜面盲区 · 上方路径已隐去";
                }
            }
            else
            {
                ApplySideVisibility(false);
                if (!_won)
                {
                    _stateText.text = string.Empty;
                }
            }
        }

        /// <summary>隐藏当前侧高于盲区平台的渲染器，碰撞体保持不变。</summary>
        private void ApplyBlindVisibility(bool blind)
        {
            if (!blind || _levels == null || _blindZoneIndex < 0)
            {
                return;
            }

            LevelDef level = _levels[_levelIndex];
            if (level.BlindZones == null || _blindZoneIndex >= level.BlindZones.Length)
            {
                return;
            }

            MirrorRunner active = _activeRunner == 0 ? _player : _reflection;
            if (active == null)
            {
                return;
            }

            Transform side = active.transform.position.x < 0f ? _leftSideRoot : _rightSideRoot;
            if (side == null)
            {
                return;
            }

            Rect activeZone = level.BlindZones[_blindZoneIndex];
            if (active.transform.position.x < activeZone.xMin ||
                active.transform.position.x > activeZone.xMax)
            {
                return;
            }

            float threshold = activeZone.yMin + 0.55f;
            SpriteRenderer[] renderers = side.GetComponentsInChildren<SpriteRenderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i].transform.position.y > threshold)
                {
                    renderers[i].enabled = false;
                }
            }
        }

        private static bool HasShardCollected(int index)
        {
            return (PlayerPrefs.GetInt(ShardsKey, 0) & (1 << index)) != 0;
        }

        /// <summary>记忆碎片：菱形核心加柔光，挂到对应侧根节点，随分侧显隐。</summary>
        private void CreateShard(Vector2 position)
        {
            GameObject root = new GameObject("MemoryShard");
            root.transform.SetParent(_levelRoot, false);
            root.transform.position = new Vector3(position.x, position.y, 0f);

            GameObject glowNode = new GameObject("Glow");
            glowNode.transform.SetParent(root.transform, false);
            glowNode.transform.localScale = new Vector3(1.2f, 1.2f, 1f);
            SpriteRenderer glow = glowNode.AddComponent<SpriteRenderer>();
            glow.sprite = SoftCircleSprite;
            glow.color = new Color(1f, 0.92f, 0.72f, 0.26f);
            glow.sortingOrder = 5;

            GameObject coreNode = new GameObject("Core");
            coreNode.transform.SetParent(root.transform, false);
            coreNode.transform.localRotation = Quaternion.Euler(0f, 0f, 45f);
            coreNode.transform.localScale = new Vector3(0.22f, 0.22f, 1f);
            SpriteRenderer core = coreNode.AddComponent<SpriteRenderer>();
            core.sprite = SquareSprite;
            core.color = new Color(1f, 0.95f, 0.82f, 1f);
            core.sortingOrder = 6;

            _shardRoot = root;
            AttachToSide(root, position.x);
            _shardBaseLocal = root.transform.localPosition;
        }

        private void UpdateShard()
        {
            if (_shardRoot == null)
            {
                return;
            }

            float bob = Mathf.Sin(Time.time * 2.4f) * 0.08f;
            _shardRoot.transform.localPosition = _shardBaseLocal + new Vector3(0f, bob, 0f);

            if (_won)
            {
                return;
            }

            MirrorRunner active = _activeRunner == 0 ? _player : _reflection;
            if (active == null)
            {
                return;
            }

            Vector2 delta = (Vector2)_shardRoot.transform.position - (Vector2)active.transform.position;
            if (delta.sqrMagnitude <= 0.49f)
            {
                CollectShard();
            }
        }

        private void CollectShard()
        {
            if (_shardRoot == null)
            {
                return;
            }

            SpawnBurst(_shardRoot.transform.position, new Color(1f, 0.95f, 0.82f, 1f), 1.1f);
            SfxPlayer.PlayShard();
            int mask = PlayerPrefs.GetInt(ShardsKey, 0) | (1 << _levelIndex);
            PlayerPrefs.SetInt(ShardsKey, mask);
            PlayerPrefs.Save();

            _shardTaken = true;
            Destroy(_shardRoot);
            _shardRoot = null;
            _shardHintTimer = 1.8f;

            if (!_won)
            {
                _stateText.color = UiFactory.Accent;
                _stateText.text = "拾起一枚记忆碎片";
            }
        }

        private void ResetMonologue()
        {
            if (_monologueRoutine != null)
            {
                StopCoroutine(_monologueRoutine);
                _monologueRoutine = null;
            }

            if (_monologueGroup != null)
            {
                _monologueGroup.alpha = 0f;
            }

            if (_monologueText != null)
            {
                _monologueText.text = string.Empty;
            }
        }

        private void ShowMonologue(string line, float hold)
        {
            if (_monologueText == null || _monologueGroup == null || string.IsNullOrEmpty(line))
            {
                return;
            }

            if (_monologueRoutine != null)
            {
                StopCoroutine(_monologueRoutine);
            }

            _monologueRoutine = StartCoroutine(MonologueRoutine(line, hold));
        }

        private IEnumerator MonologueRoutine(string line, float hold)
        {
            _monologueText.text = line;
            yield return new WaitForSeconds(0.6f);
            yield return FadeMonologue(0f, 1f, 0.45f);
            yield return new WaitForSeconds(hold);
            yield return FadeMonologue(1f, 0f, 0.55f);
            _monologueText.text = string.Empty;
            _monologueRoutine = null;
        }

        private IEnumerator FadeMonologue(float from, float to, float duration)
        {
            float time = 0f;
            while (time < duration && _monologueGroup != null)
            {
                time += Time.deltaTime;
                _monologueGroup.alpha = Mathf.Lerp(from, to, Mathf.Clamp01(time / duration));
                yield return null;
            }

            if (_monologueGroup != null)
            {
                _monologueGroup.alpha = to;
            }
        }

        private void SetSideVisible(Transform side, bool visible)
        {
            if (side == null)
            {
                return;
            }

            foreach (SpriteRenderer renderer in side.GetComponentsInChildren<SpriteRenderer>(true))
            {
                renderer.enabled = visible;
            }
        }

        private IEnumerator SideEnterRoutine(Transform side, float direction)
        {
            const float duration = 0.22f;
            Vector3 from = new Vector3(direction * 0.55f, 0f, 0f);
            float time = 0f;
            while (time < duration && side != null)
            {
                time += Time.deltaTime;
                float progress = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(time / duration));
                side.localPosition = Vector3.LerpUnclamped(from, Vector3.zero, progress);
                yield return null;
            }

            if (side != null)
            {
                side.localPosition = Vector3.zero;
            }

            _sideEnterRoutine = null;
        }

        /// <summary>未受控角色脚下的平台虚影，只显示支撑他的那一块。</summary>
        private void UpdatePhantom()
        {
            if (_phantomRoot == null || _levels == null)
            {
                return;
            }

            MirrorRunner hidden = _activeRunner == 0 ? _reflection : _player;
            if (hidden == null)
            {
                _phantomRoot.SetActive(false);
                return;
            }

            LevelDef level = _levels[_levelIndex];
            float feet = hidden.transform.position.y - 0.36f;
            bool found = false;
            Rect best = default;
            float bestTop = float.MinValue;

            CheckPhantomRect(level.Platforms, hidden.transform.position.x, feet, ref found, ref best, ref bestTop);
            CheckPhantomRect(level.GlassPlatforms, hidden.transform.position.x, feet, ref found, ref best, ref bestTop);
            CheckPhantomRect(level.CorrodePlatforms, hidden.transform.position.x, feet, ref found, ref best, ref bestTop);

            // 初始地面（超宽平台）不画虚影，否则整块地面会在黑底一侧变成一条白色光带。
            if (!found || best.width > 6f)
            {
                _phantomRoot.SetActive(false);
                return;
            }

            bool mirrorSide = hidden.transform.position.x > 0f;
            Color fill = mirrorSide ? RightSlabColor : LeftSlabColor;
            fill.a = 0.22f;
            _phantomFill.color = fill;
            _phantomGlow.color = mirrorSide
                ? new Color(1f, 1f, 1f, 0.22f)
                : new Color(0f, 0f, 0f, 0.22f);

            _phantomRoot.transform.position = new Vector3(best.center.x, best.yMax - 0.08f, 0f);
            _phantomRoot.transform.localScale = new Vector3(
                best.width * 0.96f,
                Mathf.Max(0.12f, best.height * 0.9f),
                1f);
            _phantomRoot.SetActive(true);
        }

        private static void CheckPhantomRect(
            Rect[] rects,
            float x,
            float feet,
            ref bool found,
            ref Rect best,
            ref float bestTop)
        {
            if (rects == null)
            {
                return;
            }

            foreach (Rect rect in rects)
            {
                if (x < rect.x - 0.05f || x > rect.xMax + 0.05f)
                {
                    continue;
                }

                if (feet < rect.yMax - 0.16f || feet > rect.yMax + 0.10f)
                {
                    continue;
                }

                if (rect.yMax > bestTop)
                {
                    bestTop = rect.yMax;
                    best = rect;
                    found = true;
                }
            }
        }

        /// <summary>当前受控角色编号：0 为实体，1 为镜像。</summary>
        public int ActiveRunner => _activeRunner;

        /// <summary>当前关卡是否存在回响锚点（影子可能被激活）。</summary>
        public bool EchoAvailable => _levels != null &&
            _levelIndex >= 0 && _levelIndex < _levels.Length && _levels[_levelIndex].EchoAnchors != null;

        /// <summary>强制把控制权交给另一个角色，供腐蚀平台等机制调用。</summary>
        public void ForceSwitchRunner()
        {
            if (_won)
            {
                return;
            }

            SetActiveRunner(1 - _activeRunner, true);
        }

        private void RequestJump()
        {
            _jumpQueued = true;
            _jumpTarget = _activeRunner;
        }

        private void RequestSwitch()
        {
            if (_won || _settingsOpen)
            {
                return;
            }

            SetActiveRunner(1 - _activeRunner, true);
        }

        /// <summary>
        /// 镜面锚点触发的位置互换：两个角色交换坐标并保留各自速度，控制权不转移。
        /// 由 MirrorSwapAnchor 在特定关卡位置调用，不提供常驻按钮。
        /// </summary>
        public bool SwapRunners()
        {
            if (_won || _settingsOpen || _swapCooldown > 0f || _player == null || _reflection == null)
            {
                return false;
            }

            if (_levels == null || _levelIndex < 0 || _levelIndex >= _levels.Length || !_levels[_levelIndex].Swap)
            {
                return false;
            }

            Vector2 playerPosition = _player.BodyPosition;
            Vector2 reflectionPosition = _reflection.BodyPosition;

            // 落点被平台占据时直接拒绝，避免角色嵌进碰撞体卡死。
            if (!IsTeleportClear(reflectionPosition) || !IsTeleportClear(playerPosition))
            {
                TriggerFlash(HazardColor, 0.16f);
                return false;
            }

            Vector2 playerVelocity = _player.BodyVelocity;
            Vector2 reflectionVelocity = _reflection.BodyVelocity;

            SpawnBurst(playerPosition, Color.white, 0.9f);
            SpawnBurst(reflectionPosition, Color.white, 0.9f);

            _player.TeleportTo(reflectionPosition, reflectionVelocity);
            _reflection.TeleportTo(playerPosition, playerVelocity);

            _swapCooldown = SwapCooldown;
            ApplySideVisibility(true);
            SfxPlayer.PlaySwap();
            return true;
        }

        private static bool IsTeleportClear(Vector2 position)
        {
            // 判定盒略小于角色碰撞体，允许贴边落点，减少误判。
            return Physics2D.OverlapBox(position, new Vector2(0.60f, 0.66f), 0f, 1 << GroundLayer) == null;
        }

        public void ActivateLink(int link)
        {
            if (_links.TryGetValue(link, out bool active) && active)
            {
                return;
            }

            _links[link] = true;

            foreach (GateRuntime gate in _gates)
            {
                if (gate.Link == link)
                {
                    gate.Gate.Open();
                }
            }

            foreach (BridgeRuntime bridge in _bridges)
            {
                if (bridge.Link == link)
                {
                    bridge.Collider.SetActive(true);
                    bridge.Slab.SetActive(true);
                    if (bridge.Edge != null)
                    {
                        bridge.Edge.SetActive(true);
                    }
                }
            }

            SfxPlayer.PlayClick();
        }

        private void Update()
        {
            UpdateMeteors(Time.deltaTime);

            if (_settingsOpen)
            {
                return;
            }

            UpdateFlash();
            UpdatePhantom();

            if (_player == null || _reflection == null)
            {
                return;
            }

            UpdateBlindZone();
            UpdateShard();

            if (!_won)
            {
                float move = 0f;
                Keyboard keyboard = Keyboard.current;
                if (keyboard != null)
                {
                    if (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed)
                    {
                        move -= 1f;
                    }

                    if (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed)
                    {
                        move += 1f;
                    }

                    if (keyboard.spaceKey.wasPressedThisFrame ||
                        keyboard.wKey.wasPressedThisFrame ||
                        keyboard.upArrowKey.wasPressedThisFrame)
                    {
                        RequestJump();
                    }
                }

                if (_moveSlider != null)
                {
                    move += _moveSlider.Value;
                }

                _moveInput = Mathf.Clamp(move, -1f, 1f);

                bool playerFell = _player.transform.position.y < -8f;
                bool reflectionFell = _reflection.transform.position.y < -8f;

                // 回响影子由延迟输入驱动，掉出场景时只复位影子，
                // 避免玩家的历史操作直接导致重开。
                if (EchoAvailable && playerFell && _activeRunner != 0)
                {
                    _player.ResetTo(_levels[_levelIndex].PlayerStart);
                    playerFell = false;
                }

                if (EchoAvailable && reflectionFell && _activeRunner != 1)
                {
                    _reflection.ResetTo(_levels[_levelIndex].ReflectionStart);
                    reflectionFell = false;
                }

                if (playerFell || reflectionFell)
                {
                    TriggerFlash(HazardColor, 0.28f);
                    RestartLevel();
                }
            }

            if (_activeMarker != null)
            {
                MirrorRunner active = _activeRunner == 0 ? _player : _reflection;
                _activeMarker.transform.position = active.transform.position +
                    new Vector3(0f, 1.05f + Mathf.Sin(Time.time * 3f) * 0.04f, 0f);
            }

            if (_resetCooldown > 0f)
            {
                _resetCooldown -= Time.deltaTime;
            }

            if (_swapCooldown > 0f)
            {
                _swapCooldown -= Time.deltaTime;
            }

            if (_shardHintTimer > 0f)
            {
                _shardHintTimer -= Time.deltaTime;
                if (_shardHintTimer <= 0f && !_won && _stateText.text == "拾起一枚记忆碎片")
                {
                    _stateText.text = string.Empty;
                }
            }

            if (_echoTimer > 0f && !_assistEchoFree)
            {
                _echoTimer -= Time.deltaTime;
                if (_echoTimer < 0f)
                {
                    _echoTimer = 0f;
                }
            }
        }

        private void FixedUpdate()
        {
            if (_player == null || _reflection == null)
            {
                return;
            }

            if (_won)
            {
                _jumpQueued = false;
                return;
            }

            bool jumpPlayer = _jumpQueued && _jumpTarget == 0;
            bool jumpReflection = _jumpQueued && _jumpTarget == 1;
            float movePlayer = _activeRunner == 0 ? _moveInput : 0f;
            float moveReflection = _activeRunner == 1 ? _moveInput : 0f;

            // 影子回响：录制当前受控角色的输入，并把它延迟回放给隐藏角色。
            // 录制时统一换算到世界方向，回放时再按目标角色的镜像状态还原，
            // 这样切换控制权后影子仍会沿着同一世界方向跟随。
            if (_levels[_levelIndex].EchoAnchors != null)
            {
                bool activeIsPlayer = _activeRunner == 0;
                _echoHistory.Add(new EchoFrame
                {
                    WorldMove = activeIsPlayer ? _moveInput : -_moveInput,
                    Jump = _jumpQueued
                });

                if (_echoHistory.Count > EchoDelayFrames)
                {
                    _echoHistory.RemoveAt(0);
                }

                // 只有走进回响锚点后的限定时间内才回放，影子其余时间保持待命。
                if (_echoTimer > 0f && _echoHistory.Count == EchoDelayFrames)
                {
                    EchoFrame echo = _echoHistory[0];
                    if (activeIsPlayer)
                    {
                        moveReflection = -echo.WorldMove;
                        jumpReflection = echo.Jump;
                    }
                    else
                    {
                        movePlayer = echo.WorldMove;
                        jumpPlayer = echo.Jump;
                    }
                }
            }

            _player.Step(movePlayer, jumpPlayer);
            _reflection.Step(moveReflection, jumpReflection);
            _jumpQueued = false;
        }

        public void OnRunnerHurt()
        {
            if (_won || _resetCooldown > 0f)
            {
                return;
            }

            TriggerFlash(HazardColor, 0.28f);
            RestartLevel();
        }

        private void TriggerFlash(Color color, float peak)
        {
            _flashColor = color;
            _flashPeak = peak;
            _flashTime = FlashDuration;

            if (_flashImage != null)
            {
                _flashImage.color = new Color(color.r, color.g, color.b, peak);
            }
        }

        private void UpdateFlash()
        {
            if (_flashImage == null)
            {
                return;
            }

            if (_flashTime > 0f)
            {
                _flashTime -= Time.deltaTime;
                _flashImage.color = new Color(
                    _flashColor.r,
                    _flashColor.g,
                    _flashColor.b,
                    Mathf.Clamp01(_flashTime / FlashDuration) * _flashPeak);
            }
            else if (_flashImage.color.a > 0f)
            {
                _flashImage.color = new Color(_flashColor.r, _flashColor.g, _flashColor.b, 0f);
            }
        }

        private void RestartLevel()
        {
            _failCount++;
            // 辅助选项：宽容重试把跳过门槛从 8 次降到 3 次；挑战模式不提供跳过。
            int skipThreshold = PlayerPrefs.GetInt(AssistRetryKey, 0) == 1 ? 3 : 8;
            if (!ChallengeMode && _failCount >= skipThreshold)
            {
                SfxPlayer.PlayHurt();
                ShowSkipPrompt();
                return;
            }

            _resetCooldown = 0.25f;
            SfxPlayer.PlayHurt();
            LoadLevel(_levelIndex);
            _resetCooldown = 0.25f;
            _stateText.color = UiFactory.TextSecondary;
            _stateText.text = string.Empty;
        }

        public void SetExitState(int runnerId, bool inside)
        {
            if (!inside)
            {
                return;
            }

            if (runnerId == 0)
            {
                _exitPlayer = true;
            }
            else
            {
                _exitReflection = true;
            }

            if (!_won && runnerId == _activeRunner)
            {
                bool otherDone = runnerId == 0 ? _exitReflection : _exitPlayer;
                if (!otherDone)
                {
                    SetActiveRunner(1 - runnerId, false);
                }
            }

            if (_won || !_exitPlayer || !_exitReflection)
            {
                return;
            }

            _won = true;
            _moveInput = 0f;
            _player.Step(0f, false);
            _reflection.Step(0f, false);
            ShowMonologue(_levels[_levelIndex].OutroLine, 1.4f);
            TriggerFlash(new Color(0.07f, 0.08f, 0.09f, 1f), 0.10f);
            SfxPlayer.PlayWin();

            if (ChallengeMode)
            {
                FinishChallenge();
                return;
            }

            bool hasNext = _levelIndex + 1 < _levels.Length;
            if (!_replayMode && _levelIndex + 1 > _unlocked)
            {
                _unlocked = Mathf.Min(_levelIndex + 1, _levels.Length - 1);
                PlayerPrefs.SetInt(UnlockedKey, _unlocked);
                PlayerPrefs.Save();
            }

            _stateText.color = UiFactory.Accent;
            if (_replayMode)
            {
                _stateText.text = "这一段回忆结束了。";
                _nextButton.GetComponentInChildren<Text>().text = "返回回忆";
                _nextButton.gameObject.SetActive(true);
            }
            else if (!hasNext)
            {
                PlayerPrefs.SetInt(CompletedKey, 1);
                bool skipped = PlayerPrefs.GetInt(SkippedKey, 0) == 1;
                if (!skipped)
                {
                    PlayerPrefs.SetInt(AchievementKey, 1);
                    _stateText.text = ResolveEndingText(CountShards());
                    _achievementText.text = $"成就解锁 · {MirrorLevelCatalog.AchievementTitle}";
                }
                else
                {
                    _stateText.text = "九段自我重新拼合，但有一段被跳过。";
                    _achievementText.text = "成就未解锁 · 需要完整走完九关";
                }

                PlayerPrefs.Save();
                _nextButton.GetComponentInChildren<Text>().text = "进入回忆";
                _nextButton.gameObject.SetActive(true);
            }
            else
            {
                float seconds = Mathf.Max(0f, Time.time - _levelStartTime);
                int minutes = Mathf.FloorToInt(seconds / 60f);
                int rest = Mathf.FloorToInt(seconds - minutes * 60f);
                _stateText.color = UiFactory.TextSecondary;
                _stateText.text = $"用时 {minutes:00}:{rest:00} · 碎片 {(_shardTaken ? 1 : 0)}/1";
                _nextButton.gameObject.SetActive(false);
                StartCoroutine(AdvanceLevelRoutine());
            }
        }

        private IEnumerator AdvanceLevelRoutine()
        {
            // 留出结束独白的显示时间，再进入下一关。
            yield return new WaitForSeconds(1.8f);
            if (!_won || _levelIndex + 1 >= _levels.Length)
            {
                yield break;
            }

            _failCount = 0;
            LoadLevel(_levelIndex + 1);
        }

        /// <summary>每日挑战完成：只写挑战存档，不影响主线进度、成就与碎片。</summary>
        private void FinishChallenge()
        {
            DateTime today = DateTime.Now.Date;
            int dayKey = today.Year * 10000 + today.Month * 100 + today.Day;
            float elapsed = Mathf.Max(0f, Time.time - _levelStartTime);
            float best = PlayerPrefs.GetFloat(ChallengeBestKey, 0f);

            if (best <= 0f || elapsed < best)
            {
                best = elapsed;
                PlayerPrefs.SetFloat(ChallengeBestKey, best);
            }

            PlayerPrefs.SetInt(ChallengeDateKey, dayKey);
            PlayerPrefs.SetInt(ChallengeTemplateKey, ChallengeTemplate);
            PlayerPrefs.Save();

            int seconds = Mathf.FloorToInt(elapsed);
            int bestSeconds = Mathf.FloorToInt(best);
            _stateText.color = UiFactory.Accent;
            _stateText.text = $"今日挑战完成 · 用时 {seconds / 60:00}:{seconds % 60:00}";
            _achievementText.text = $"最佳 {bestSeconds / 60:00}:{bestSeconds % 60:00}";
            _nextButton.GetComponentInChildren<Text>().text = "返回标题";
            _nextButton.gameObject.SetActive(true);
        }

        private static int CountShards()
        {
            int mask = PlayerPrefs.GetInt(ShardsKey, 0);
            int count = 0;
            for (int i = 0; i < 9; i++)
            {
                if ((mask & (1 << i)) != 0)
                {
                    count++;
                }
            }

            return count;
        }

        /// <summary>按碎片数量给出结局名，供回忆面板展示。</summary>
        public static string ResolveEndingName(int shardCount)
        {
            if (shardCount >= 8)
            {
                return "重聚";
            }

            return shardCount >= 4 ? "并行" : "疏离";
        }

        private static string ResolveEndingText(int shardCount)
        {
            if (shardCount >= 8)
            {
                return "九段自我，重新拼合。";
            }

            return shardCount >= 4
                ? "不再强求合一，你们学会并肩走。"
                : "两半仍各自生活，但已经能看见彼此。";
        }

        private void NextLevel()
        {
            if (ChallengeMode)
            {
                GoBack();
                return;
            }

            if (!_replayMode && _levelIndex + 1 < _levels.Length)
            {
                _failCount = 0;
                LoadLevel(_levelIndex + 1);
                return;
            }

            TitleScreen.RecollectionStartIndex = _levelIndex;
            TitleScreen.OpenRecollectionOnStart = true;
            GoBack();
        }

        private void BuildHud()
        {
            GameObject canvasObject = new GameObject(
                "MirrorHud",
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

            RectTransform root = (RectTransform)canvasObject.transform;
            _hudRoot = root;

            _levelText = UiFactory.CreateText("Level", root, string.Empty, 28, UiFactory.TextPrimary, TextAnchor.MiddleLeft);
            _levelText.rectTransform.anchorMin = new Vector2(0f, 1f);
            _levelText.rectTransform.anchorMax = new Vector2(0f, 1f);
            _levelText.rectTransform.pivot = new Vector2(0f, 1f);
            _levelText.rectTransform.anchoredPosition = new Vector2(48f, -28f);
            _levelText.rectTransform.sizeDelta = new Vector2(700f, 66f);

            _activeText = UiFactory.CreateText(
                "ActiveRunner",
                root,
                "当前控制 · 你",
                20,
                new Color(0.52f, 0.40f, 0.18f, 1f),
                TextAnchor.MiddleLeft);
            _activeText.rectTransform.anchorMin = new Vector2(0f, 1f);
            _activeText.rectTransform.anchorMax = new Vector2(0f, 1f);
            _activeText.rectTransform.pivot = new Vector2(0f, 1f);
            _activeText.rectTransform.anchoredPosition = new Vector2(48f, -92f);
            _activeText.rectTransform.sizeDelta = new Vector2(420f, 32f);

            _hintText = UiFactory.CreateText("Hint", root, string.Empty, 21, UiFactory.TextSecondary);
            _hintText.alignment = TextAnchor.MiddleLeft;
            _hintText.verticalOverflow = VerticalWrapMode.Overflow;
            _hintText.rectTransform.anchorMin = new Vector2(0f, 1f);
            _hintText.rectTransform.anchorMax = new Vector2(0f, 1f);
            _hintText.rectTransform.pivot = new Vector2(0f, 1f);
            _hintText.rectTransform.anchoredPosition = new Vector2(48f, -140f);
            _hintText.rectTransform.sizeDelta = new Vector2(740f, 64f);

            BuildSettingsButton(root);

            _monologueText = UiFactory.CreateText(
                "Monologue",
                root,
                string.Empty,
                26,
                UiFactory.TextSecondary,
                TextAnchor.MiddleCenter);
            _monologueText.verticalOverflow = VerticalWrapMode.Overflow;
            _monologueGroup = _monologueText.gameObject.AddComponent<CanvasGroup>();
            _monologueGroup.alpha = 0f;
            _monologueGroup.blocksRaycasts = false;
            _monologueGroup.interactable = false;
            UiFactory.SetAnchored(
                _monologueText.rectTransform,
                new Vector2(0.5f, 1f),
                new Vector2(0f, -228f),
                new Vector2(1280f, 96f));

            _stateText = UiFactory.CreateText("State", root, string.Empty, 34, UiFactory.TextSecondary);
            UiFactory.SetAnchored(_stateText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 130f), new Vector2(900f, 60f));

            _achievementText = UiFactory.CreateText(
                "Achievement",
                root,
                string.Empty,
                22,
                UiFactory.TextPrimary);
            UiFactory.SetAnchored(
                _achievementText.rectTransform,
                new Vector2(0.5f, 0.5f),
                new Vector2(0f, 78f),
                new Vector2(900f, 32f));

            _nextButton = UiFactory.CreateGlassButton(
                "Next", root, "下一关", 26, true, NextLevel);
            UiFactory.SetAnchored(
                _nextButton.GetComponent<RectTransform>(),
                new Vector2(0.5f, 0.5f),
                new Vector2(0f, 30f),
                new Vector2(240f, 64f));
            _nextButton.gameObject.SetActive(false);

            BuildMoveSlider(root);

            RectTransform jumpRoot = UiFactory.CreateRect("TouchJump", root);
            UiFactory.SetAnchored(jumpRoot, new Vector2(0.5f, 0.5f), ControlLayout.JumpPosition, new Vector2(136f, 136f));

            Image jumpHit = jumpRoot.gameObject.AddComponent<Image>();
            jumpHit.color = new Color(0f, 0f, 0f, 0f);
            jumpHit.raycastTarget = true;

            Image jumpShape = UiFactory.CreateImage("Shape", jumpRoot, Color.white);
            jumpShape.sprite = SoftCircleSprite;
            jumpShape.type = Image.Type.Simple;
            UiFactory.Stretch(jumpShape.rectTransform);

            Sprite arrowSprite = LoadIconSprite("Art/arrow_up");

            if (arrowSprite != null)
            {
                Image jumpArrow = UiFactory.CreateImage("Arrow", jumpRoot, Color.white);
                jumpArrow.sprite = arrowSprite;
                jumpArrow.preserveAspect = true;
                UiFactory.SetAnchored(
                    jumpArrow.rectTransform,
                    new Vector2(0.5f, 0.5f),
                    new Vector2(0f, 2f),
                    new Vector2(48f, 48f));
            }

            jumpRoot.gameObject.AddComponent<UiPressScale>();
            MirrorTouchButton jumpButton = jumpRoot.gameObject.AddComponent<MirrorTouchButton>();
            jumpButton.Pressed += RequestJump;

            BuildSwitchButton(root);

            BuildSettingsOverlay(root);
            BuildSkipOverlay(root);

            _flashImage = UiFactory.CreateImage("Flash", root, new Color(1f, 1f, 1f, 0f), false);
            UiFactory.Stretch(_flashImage.rectTransform);
            _flashImage.raycastTarget = false;

            SfxPlayer.AttachToButtons(canvasObject);
        }

        private void BuildMoveSlider(RectTransform parent)
        {
            RectTransform track = UiFactory.CreateRect("TouchMove", parent);
            UiFactory.SetAnchored(track, new Vector2(0.5f, 0.5f), ControlLayout.MovePosition, new Vector2(300f, 124f));

            Image hitArea = track.gameObject.AddComponent<Image>();
            hitArea.color = new Color(0f, 0f, 0f, 0f);
            hitArea.raycastTarget = true;

            Image fill = UiFactory.CreateImage("Track", track, Color.white);
            fill.sprite = SoftTrackSprite;
            fill.type = Image.Type.Simple;
            fill.preserveAspect = false;
            UiFactory.Stretch(fill.rectTransform);

            Image knob = UiFactory.CreateCircle("Knob", track, UiFactory.TextPrimary, 50f);
            knob.raycastTarget = false;
            UiFactory.SetAnchored(knob.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(50f, 50f));

            MirrorMoveSlider slider = track.gameObject.AddComponent<MirrorMoveSlider>();
            slider.handle = knob.rectTransform;
            slider.trackHalfWidth = 150f;
            slider.handleRadius = 25f;
            _moveSlider = slider;
        }

        private void BuildSwitchButton(RectTransform parent)
        {
            RectTransform switchRoot = UiFactory.CreateRect("TouchSwitch", parent);
            UiFactory.SetAnchored(
                switchRoot,
                new Vector2(0.5f, 0.5f),
                ControlLayout.SwitchPosition,
                new Vector2(136f, 136f));

            Image hit = switchRoot.gameObject.AddComponent<Image>();
            hit.color = new Color(0f, 0f, 0f, 0f);
            hit.raycastTarget = true;

            Image shape = UiFactory.CreateImage("Shape", switchRoot, Color.white);
            shape.sprite = SoftCircleSprite;
            shape.type = Image.Type.Simple;
            UiFactory.Stretch(shape.rectTransform);

            Sprite switchSprite = LoadIconSprite("Art/p2p_line");
            if (switchSprite != null)
            {
                Image icon = UiFactory.CreateImage("Icon", switchRoot, Color.white);
                icon.sprite = switchSprite;
                icon.preserveAspect = true;
                UiFactory.SetAnchored(
                    icon.rectTransform,
                    new Vector2(0.5f, 0.5f),
                    Vector2.zero,
                    new Vector2(32f, 32f));
            }

            switchRoot.gameObject.AddComponent<UiPressScale>();
            MirrorTouchButton switchButton = switchRoot.gameObject.AddComponent<MirrorTouchButton>();
            switchButton.Pressed += RequestSwitch;
        }

        private static Sprite LoadIconSprite(string path)
        {
            // 图标可能被导入为多切片 Sprite，直接读取 Sprite 只会拿到其中一小块；
            // 这里统一用整张 Texture2D 创建完整 Sprite。
            Texture2D texture = Resources.Load<Texture2D>(path);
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

        private void BuildSettingsButton(RectTransform parent)
        {
            RectTransform root = UiFactory.CreateRect("SettingsButton", parent);
            UiFactory.SetAnchored(root, new Vector2(1f, 1f), new Vector2(-80f, -56f), new Vector2(72f, 72f));

            Image hit = root.gameObject.AddComponent<Image>();
            hit.color = new Color(0f, 0f, 0f, 0f);
            hit.raycastTarget = true;

            Button button = root.gameObject.AddComponent<Button>();
            button.targetGraphic = hit;
            ColorBlock colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(0.92f, 0.93f, 0.94f, 1f);
            colors.pressedColor = new Color(0.80f, 0.81f, 0.83f, 1f);
            colors.selectedColor = Color.white;
            colors.fadeDuration = 0.08f;
            button.colors = colors;
            button.onClick.AddListener(ShowSettings);

            Color glyphColor = new Color(0.07f, 0.08f, 0.09f, 0.78f);
            Sprite glyphSprite = Resources.Load<Sprite>("Art/settings_line");
            if (glyphSprite == null)
            {
                Texture2D texture = Resources.Load<Texture2D>("Art/settings_line");
                if (texture != null)
                {
                    glyphSprite = Sprite.Create(
                        texture,
                        new Rect(0f, 0f, texture.width, texture.height),
                        new Vector2(0.5f, 0.5f),
                        100f);
                }
            }

            if (glyphSprite != null)
            {
                Image glyph = UiFactory.CreateImage("Icon", root, glyphColor);
                glyph.sprite = glyphSprite;
                glyph.type = Image.Type.Simple;
                glyph.preserveAspect = true;
                UiFactory.SetAnchored(glyph.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(44f, 44f));
            }

            root.gameObject.AddComponent<UiPressScale>();
        }

        private void BuildSettingsOverlay(RectTransform parent)
        {
            RectTransform overlay = UiFactory.CreateRect("SettingsOverlay", parent);
            UiFactory.Stretch(overlay);

            Image dim = UiFactory.CreateImage("Dim", overlay, new Color(0.04f, 0.05f, 0.06f, 0.32f), true);
            UiFactory.Stretch(dim.rectTransform);

            RectTransform card = UiFactory.CreateGlassCard("Card", overlay, new Vector2(560f, 460f));
            UiFactory.SetAnchored(card, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(560f, 460f));

            Text title = UiFactory.CreateText("Title", card, "设置", 30, UiFactory.TextPrimary);
            UiFactory.SetAnchored(title.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 168f), new Vector2(400f, 44f));

            Image line = UiFactory.CreateHairline("Line", card, UiFactory.Hairline);
            UiFactory.SetAnchored(line.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 132f), new Vector2(72f, 1f));

            Button resume = UiFactory.CreateGlassButton("Resume", card, "继续游戏", 24, true, CloseSettings);
            UiFactory.SetAnchored(resume.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0f, 66f), new Vector2(320f, 60f));

            Button restart = UiFactory.CreateGlassButton("Restart", card, "重开本关", 23, false, RestartFromSettings);
            UiFactory.SetAnchored(restart.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0f, -10f), new Vector2(320f, 58f));

            Button back = UiFactory.CreateGlassButton("Back", card, "返回标题", 23, false, BackFromSettings);
            UiFactory.SetAnchored(back.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0f, -84f), new Vector2(320f, 58f));

            _settingsRoot = overlay;
            overlay.gameObject.SetActive(false);
        }

        private void BuildSkipOverlay(RectTransform parent)
        {
            RectTransform overlay = UiFactory.CreateRect("SkipOverlay", parent);
            UiFactory.Stretch(overlay);

            Image dim = UiFactory.CreateImage("Dim", overlay, new Color(0.04f, 0.05f, 0.06f, 0.62f), true);
            UiFactory.Stretch(dim.rectTransform);

            RectTransform card = UiFactory.CreateGlassCard("Card", overlay, new Vector2(620f, 400f));
            UiFactory.SetAnchored(card, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(620f, 400f));

            Text title = UiFactory.CreateText("Title", card, "卡住了？", 32, UiFactory.TextPrimary);
            UiFactory.SetAnchored(title.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 132f), new Vector2(480f, 46f));

            Text body = UiFactory.CreateText(
                "Body",
                card,
                "已经尝试 8 次。可以直接跳过本关，但本关不会计入成就。",
                21,
                UiFactory.TextSecondary);
            body.lineSpacing = 1.35f;
            UiFactory.SetAnchored(body.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 52f), new Vector2(520f, 110f));

            Button skip = UiFactory.CreateGlassButton("Skip", card, "跳过本关", 24, true, SkipLevel);
            UiFactory.SetAnchored(skip.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0f, -42f), new Vector2(300f, 58f));

            Button retry = UiFactory.CreateGlassButton("Retry", card, "再试一次", 23, false, RetryAfterSkipPrompt);
            UiFactory.SetAnchored(retry.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0f, -116f), new Vector2(300f, 56f));

            _skipRoot = overlay.gameObject;
            overlay.gameObject.SetActive(false);
        }

        private void ShowSkipPrompt()
        {
            if (_skipRoot == null)
            {
                return;
            }

            Time.timeScale = 0f;
            _skipRoot.SetActive(true);
            _skipRoot.transform.SetAsLastSibling();
        }

        private void SkipLevel()
        {
            if (_skipRoot != null)
            {
                _skipRoot.SetActive(false);
            }

            Time.timeScale = 1f;
            PlayerPrefs.SetInt(SkippedKey, 1);
            PlayerPrefs.Save();
            _failCount = 0;

            if (_levelIndex + 1 < _levels.Length)
            {
                if (!_replayMode && _levelIndex + 1 > _unlocked)
                {
                    _unlocked = Mathf.Min(_levelIndex + 1, _levels.Length - 1);
                    PlayerPrefs.SetInt(UnlockedKey, _unlocked);
                    PlayerPrefs.Save();
                }

                LoadLevel(_levelIndex + 1);
                return;
            }

            GoBack();
        }

        private void RetryAfterSkipPrompt()
        {
            if (_skipRoot != null)
            {
                _skipRoot.SetActive(false);
            }

            Time.timeScale = 1f;
            _failCount = 0;
            LoadLevel(_levelIndex);
        }

        private void ShowSettings()
        {
            if (_settingsRoot == null || _settingsOpen)
            {
                return;
            }

            _settingsOpen = true;
            _settingsRoot.gameObject.SetActive(true);
            _settingsRoot.SetAsLastSibling();
            Time.timeScale = 0f;
        }

        private void CloseSettings()
        {
            if (!_settingsOpen)
            {
                return;
            }

            _settingsOpen = false;
            _settingsRoot.gameObject.SetActive(false);
            Time.timeScale = 1f;
        }

        private void RestartFromSettings()
        {
            CloseSettings();
            RestartLevel();
        }

        private void BackFromSettings()
        {
            CloseSettings();
            GoBack();
        }

        private void GoBack()
        {
            if (GameFlow.Instance != null)
            {
                GameFlow.Instance.LoadTitle();
                return;
            }

            SceneManager.LoadScene("Title");
        }

        private static Sprite SquareSprite
        {
            get
            {
                if (_squareSprite == null)
                {
                    Texture2D texture = new Texture2D(1, 1, TextureFormat.RGBA32, false);
                    texture.SetPixel(0, 0, Color.white);
                    texture.Apply();
                    _squareSprite = Sprite.Create(texture, new Rect(0f, 0f, 1f, 1f), new Vector2(0.5f, 0.5f), 1f);
                }

                return _squareSprite;
            }
        }

        private static Sprite ExitSprite
        {
            get
            {
                if (_exitSprite == null)
                {
                    _exitSprite = BuildExitSprite();
                }

                return _exitSprite;
            }
        }

        private static Sprite BuildExitSprite()
        {
            const int size = 64;
            Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.filterMode = FilterMode.Bilinear;

            Color32[] pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                float dy = (y + 0.5f) / size - 0.5f;
                for (int x = 0; x < size; x++)
                {
                    float dx = (x + 0.5f) / size - 0.5f;
                    float distance = Mathf.Sqrt(dx * dx + dy * dy) * 2f;
                    float alpha = Mathf.Exp(-(distance * distance) / 0.20f);
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)(alpha * 255f));
                }
            }

            texture.SetPixels32(pixels);
            texture.Apply();
            return Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), size);
        }

        private static Sprite SoftGlowSprite
        {
            get
            {
                if (_softGlowSprite == null)
                {
                    _softGlowSprite = BuildSoftGlowSprite();
                }

                return _softGlowSprite;
            }
        }

        private static Sprite FrostNoiseSprite
        {
            get
            {
                if (_frostNoiseSprite == null)
                {
                    _frostNoiseSprite = BuildFrostNoiseSprite();
                }

                return _frostNoiseSprite;
            }
        }

        private static Sprite PortalBandSprite
        {
            get
            {
                if (_portalBandSprite == null)
                {
                    _portalBandSprite = BuildPortalBandSprite();
                }

                return _portalBandSprite;
            }
        }

        private static Sprite BladeSprite
        {
            get
            {
                if (_bladeSprite == null)
                {
                    _bladeSprite = BuildBladeSprite();
                }

                return _bladeSprite;
            }
        }

        private static Sprite BuildSoftGlowSprite()
        {
            const int size = 64;
            Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            texture.filterMode = FilterMode.Bilinear;
            texture.wrapMode = TextureWrapMode.Clamp;

            Color32[] pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float nx = (x + 0.5f) / size * 2f - 1f;
                    float ny = (y + 0.5f) / size * 2f - 1f;
                    float distance = Mathf.Sqrt(nx * nx + ny * ny);
                    float alpha = Mathf.Pow(Mathf.Clamp01(1f - distance), 2.4f);
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)(alpha * 255f));
                }
            }

            texture.SetPixels32(pixels);
            texture.Apply();
            return Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), size);
        }

        private static Sprite BuildFrostNoiseSprite()
        {
            const int size = 96;
            const int passes = 4;
            System.Random rng = new System.Random(20261206);
            float[] noise = new float[size * size];
            for (int i = 0; i < noise.Length; i++)
            {
                noise[i] = 0.5f + ((float)rng.NextDouble() - 0.5f) * 0.7f;
            }

            for (int pass = 0; pass < passes; pass++)
            {
                noise = BlurNoise(noise, size);
            }

            Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            texture.filterMode = FilterMode.Bilinear;
            texture.wrapMode = TextureWrapMode.Clamp;

            Color32[] pixels = new Color32[size * size];
            for (int i = 0; i < pixels.Length; i++)
            {
                byte value = (byte)(Mathf.Clamp01(noise[i]) * 255f);
                pixels[i] = new Color32(value, value, value, 255);
            }

            texture.SetPixels32(pixels);
            texture.Apply();
            return Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), size);
        }

        private static float[] BlurNoise(float[] source, int size)
        {
            float[] result = new float[source.Length];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float sum = 0f;
                    for (int oy = -1; oy <= 1; oy++)
                    {
                        for (int ox = -1; ox <= 1; ox++)
                        {
                            int sx = Mathf.Clamp(x + ox, 0, size - 1);
                            int sy = Mathf.Clamp(y + oy, 0, size - 1);
                            sum += source[sy * size + sx];
                        }
                    }

                    result[y * size + x] = sum / 9f;
                }
            }

            return result;
        }

        private static Sprite BuildPortalBandSprite()
        {
            const int width = 128;
            const int height = 32;
            Texture2D texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            texture.filterMode = FilterMode.Bilinear;
            texture.wrapMode = TextureWrapMode.Clamp;

            Color32[] pixels = new Color32[width * height];
            for (int y = 0; y < height; y++)
            {
                float ny = (y + 0.5f) / height * 2f - 1f;
                float alpha = Mathf.Pow(Mathf.Clamp01(1f - Mathf.Abs(ny)), 1.6f);
                for (int x = 0; x < width; x++)
                {
                    pixels[y * width + x] = new Color32(255, 255, 255, (byte)(alpha * 255f));
                }
            }

            texture.SetPixels32(pixels);
            texture.Apply();
            return Sprite.Create(texture, new Rect(0f, 0f, width, height), new Vector2(0.5f, 0.5f), width);
        }

        private static Sprite BuildBladeSprite()
        {
            const int width = 128;
            const int height = 32;
            Texture2D texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            texture.filterMode = FilterMode.Bilinear;
            texture.wrapMode = TextureWrapMode.Clamp;

            Color32[] pixels = new Color32[width * height];
            Color deep = new Color(0.34f, 0.015f, 0.055f, 1f);
            Color bright = new Color(1f, 0.72f, 0.66f, 1f);
            Color coreColor = new Color(1f, 0.95f, 0.90f, 1f);

            for (int y = 0; y < height; y++)
            {
                float ny = (y + 0.5f) / height * 2f - 1f;
                for (int x = 0; x < width; x++)
                {
                    float nx = (x + 0.5f) / width * 2f - 1f;
                    float shape = nx * nx + Mathf.Pow(Mathf.Abs(ny), 1.4f);
                    if (shape > 1f)
                    {
                        pixels[y * width + x] = new Color32(0, 0, 0, 0);
                        continue;
                    }

                    float edge = Mathf.Clamp01(Mathf.Abs(ny));
                    Color color = Color.Lerp(bright, deep, Mathf.Pow(edge, 0.75f));
                    if (Mathf.Abs(ny) < 0.10f && Mathf.Abs(nx) < 0.86f)
                    {
                        color = Color.Lerp(color, coreColor, 0.82f);
                    }

                    float alpha = Mathf.Clamp01((1f - shape) * 6f);
                    pixels[y * width + x] = color;
                    Color32 pixel = pixels[y * width + x];
                    pixel.a = (byte)(alpha * 255f);
                    pixels[y * width + x] = pixel;
                }
            }

            texture.SetPixels32(pixels);
            texture.Apply();
            return Sprite.Create(texture, new Rect(0f, 0f, width, height), new Vector2(0.5f, 0.5f), width);
        }

        private static Sprite GlassSprite
        {
            get
            {
                if (_glassSprite == null)
                {
                    _glassSprite = BuildGlassSprite();
                }

                return _glassSprite;
            }
        }

        private static Sprite CorrodeSprite
        {
            get
            {
                if (_corrodeSprite == null)
                {
                    _corrodeSprite = BuildCorrodeSprite();
                }

                return _corrodeSprite;
            }
        }

        private static Sprite BuildGlassSprite()
        {
            const int width = 128;
            const int height = 32;
            Texture2D texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            texture.filterMode = FilterMode.Bilinear;
            texture.wrapMode = TextureWrapMode.Clamp;

            Color32[] pixels = new Color32[width * height];
            for (int y = 0; y < height; y++)
            {
                float v = (y + 0.5f) / height;
                for (int x = 0; x < width; x++)
                {
                    float alpha = 0.34f + v * 0.30f;
                    float stripe = Mathf.Abs((x + y * 3) % 41 - 20f);
                    if (stripe < 1.4f)
                    {
                        alpha += 0.22f;
                    }

                    if (y >= height - 2)
                    {
                        alpha = 0.95f;
                    }

                    pixels[y * width + x] = new Color(0.78f, 0.90f, 0.96f, Mathf.Clamp01(alpha));
                }
            }

            texture.SetPixels32(pixels);
            texture.Apply();
            return Sprite.Create(texture, new Rect(0f, 0f, width, height), new Vector2(0.5f, 0.5f), width);
        }

        private static Sprite BuildCorrodeSprite()
        {
            const int width = 128;
            const int height = 32;
            Texture2D texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            texture.filterMode = FilterMode.Bilinear;
            texture.wrapMode = TextureWrapMode.Clamp;

            Color32[] pixels = new Color32[width * height];
            Color deep = new Color(0.045f, 0.060f, 0.052f, 1f);
            Color surface = new Color(0.10f, 0.16f, 0.12f, 1f);
            Color crack = new Color(0.52f, 0.96f, 0.56f, 0.95f);
            Color glow = new Color(0.30f, 0.78f, 0.36f, 0.30f);

            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    float v = (y + 0.5f) / height;
                    Color color = Color.Lerp(deep, surface, v);

                    float crackY = height * 0.58f
                        + Mathf.Sin(x * 0.19f) * 3.2f
                        + Mathf.Sin(x * 0.53f) * 1.4f;
                    float crackY2 = height * 0.33f + Mathf.Sin(x * 0.14f + 1.7f) * 2.4f;

                    if (Mathf.Abs(y - crackY) < 1.1f || Mathf.Abs(y - crackY2) < 0.9f)
                    {
                        color = crack;
                    }
                    else if (Mathf.Abs(y - crackY) < 2.6f || Mathf.Abs(y - crackY2) < 2.2f)
                    {
                        color = Color.Lerp(color, glow, 0.7f);
                    }

                    if (y >= height - 2)
                    {
                        color = new Color(0.62f, 0.98f, 0.64f, 1f);
                    }

                    pixels[y * width + x] = color;
                }
            }

            texture.SetPixels32(pixels);
            texture.Apply();
            return Sprite.Create(texture, new Rect(0f, 0f, width, height), new Vector2(0.5f, 0.5f), width);
        }

        private static Sprite SpikeStripSprite
        {
            get
            {
                if (_spikeStripSprite == null)
                {
                    _spikeStripSprite = BuildSpikeStripSprite();
                }

                return _spikeStripSprite;
            }
        }

        private static Sprite HazardStarSprite
        {
            get
            {
                if (_hazardStarSprite == null)
                {
                    _hazardStarSprite = BuildHazardStarSprite();
                }

                return _hazardStarSprite;
            }
        }

        private static Sprite PadSprite
        {
            get
            {
                if (_padSprite == null)
                {
                    _padSprite = BuildPadSprite();
                }

                return _padSprite;
            }
        }

        private static Sprite GateSprite
        {
            get
            {
                if (_gateSprite == null)
                {
                    _gateSprite = BuildGateSprite();
                }

                return _gateSprite;
            }
        }

        private static Sprite BuildSpikeStripSprite()
        {
            const int width = 128;
            const int height = 64;
            const int teeth = 6;
            const float baseHeight = 8f;
            Texture2D texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.filterMode = FilterMode.Bilinear;

            Color32 tooth = new Color32(255, 255, 255, 255);
            Color32 rim = new Color32(210, 210, 210, 255);
            Color32[] pixels = new Color32[width * height];
            float toothWidth = width / (float)teeth;

            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    float local = ((x + 0.5f) % toothWidth) / toothWidth;
                    float spikeHeight = (1f - Mathf.Abs(local * 2f - 1f)) * (height - baseHeight);
                    if (y + 0.5f > baseHeight + spikeHeight)
                    {
                        pixels[y * width + x] = new Color32(0, 0, 0, 0);
                        continue;
                    }

                    pixels[y * width + x] = y < baseHeight ? rim : tooth;
                }
            }

            texture.SetPixels32(pixels);
            texture.Apply();
            return Sprite.Create(texture, new Rect(0f, 0f, width, height), new Vector2(0.5f, 0.5f), width);
        }

        private static Sprite BuildHazardStarSprite()
        {
            const int size = 128;
            const int spikes = 9;
            Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.filterMode = FilterMode.Bilinear;

            float center = (size - 1) * 0.5f;
            Vector2[] polygon = new Vector2[spikes * 2];
            for (int i = 0; i < polygon.Length; i++)
            {
                float angle = i * Mathf.PI * 2f / polygon.Length - Mathf.PI * 0.5f;
                float radius = i % 2 == 0
                    ? center * (0.90f + i % 3 * 0.04f)
                    : center * 0.46f;
                polygon[i] = new Vector2(
                    center + Mathf.Cos(angle) * radius,
                    center + Mathf.Sin(angle) * radius);
            }

            Color32[] pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float coverage = 0f;
                    for (int sy = 0; sy < 2; sy++)
                    {
                        for (int sx = 0; sx < 2; sx++)
                        {
                            if (PointInPolygon(
                                new Vector2(x + 0.25f + sx * 0.5f, y + 0.25f + sy * 0.5f),
                                polygon))
                            {
                                coverage += 0.25f;
                            }
                        }
                    }

                    pixels[y * size + x] = coverage > 0f
                        ? new Color32(255, 255, 255, (byte)(coverage * 255f))
                        : new Color32(0, 0, 0, 0);
                }
            }

            texture.SetPixels32(pixels);
            texture.Apply();
            return Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), size);
        }

        private static Sprite BuildPadSprite()
        {
            const int size = 64;
            const float radius = 9f;
            Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.filterMode = FilterMode.Bilinear;

            Color bottom = new Color(0.025f, 0.028f, 0.034f, 1f);
            Color top = new Color(0.17f, 0.18f, 0.20f, 1f);
            Color rim = new Color(0.74f, 0.76f, 0.79f, 1f);

            Color32[] pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                float v = (y + 0.5f) / size;
                Color band = Color.Lerp(bottom, top, Mathf.Pow(v, 0.85f));
                for (int x = 0; x < size; x++)
                {
                    float distance = RoundedRectDistance(x + 0.5f, y + 0.5f, size, size, radius);
                    float coverage = Mathf.Clamp01(0.5f - distance);
                    if (coverage <= 0f)
                    {
                        pixels[y * size + x] = new Color32(0, 0, 0, 0);
                        continue;
                    }

                    float inner = Mathf.Max(-distance, 0f);
                    float bevel = Mathf.Clamp01(1f - inner / 2.6f);
                    Color color = Color.Lerp(band, rim, bevel * 0.72f);
                    color.a = coverage;
                    pixels[y * size + x] = color;
                }
            }

            texture.SetPixels32(pixels);
            texture.Apply();
            return Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), size);
        }

        private static readonly Vector2[][] GateCracks =
        {
            new[]
            {
                new Vector2(0.50f, 1.04f), new Vector2(0.45f, 0.84f), new Vector2(0.54f, 0.68f),
                new Vector2(0.48f, 0.48f), new Vector2(0.56f, 0.30f), new Vector2(0.51f, 0.02f)
            },
            new[]
            {
                new Vector2(0.45f, 0.84f), new Vector2(0.29f, 0.77f), new Vector2(0.15f, 0.64f)
            },
            new[]
            {
                new Vector2(0.54f, 0.68f), new Vector2(0.72f, 0.60f), new Vector2(0.85f, 0.46f)
            },
            new[]
            {
                new Vector2(0.48f, 0.48f), new Vector2(0.30f, 0.40f), new Vector2(0.12f, 0.30f)
            },
            new[]
            {
                new Vector2(0.56f, 0.30f), new Vector2(0.74f, 0.20f), new Vector2(0.86f, 0.08f)
            }
        };

        private static Sprite BuildGateSprite()
        {
            const int width = 128;
            const int height = 128;
            const float radius = 10f;
            Texture2D texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.filterMode = FilterMode.Bilinear;

            Color bottom = new Color(0.032f, 0.036f, 0.043f, 1f);
            Color top = new Color(0.155f, 0.165f, 0.185f, 1f);
            Color rim = new Color(0.88f, 0.90f, 0.92f, 1f);

            Color32[] pixels = new Color32[width * height];
            for (int y = 0; y < height; y++)
            {
                float v = (y + 0.5f) / height;
                Color band = Color.Lerp(bottom, top, Mathf.Pow(v, 0.9f));
                for (int x = 0; x < width; x++)
                {
                    float distance = RoundedRectDistance(x + 0.5f, y + 0.5f, width, height, radius);
                    float coverage = Mathf.Clamp01(0.5f - distance);
                    if (coverage <= 0f)
                    {
                        pixels[y * width + x] = new Color32(0, 0, 0, 0);
                        continue;
                    }

                    float inner = Mathf.Max(-distance, 0f);
                    float bevel = Mathf.Clamp01(1f - inner / 3.4f);
                    Color color = Color.Lerp(band, rim, bevel * 0.58f);

                    float u = (x + 0.5f) / width;
                    float sheen = Mathf.Exp(-Mathf.Pow((u - (0.62f - v * 0.18f)) / 0.11f, 2f)) * 0.07f;
                    color.r += sheen;
                    color.g += sheen;
                    color.b += sheen;

                    float crack = 0f;
                    Vector2 point = new Vector2(x + 0.5f, y + 0.5f);
                    for (int i = 0; i < GateCracks.Length; i++)
                    {
                        Vector2[] polyline = GateCracks[i];
                        for (int j = 1; j < polyline.Length; j++)
                        {
                            Vector2 a = new Vector2(polyline[j - 1].x * width, polyline[j - 1].y * height);
                            Vector2 b = new Vector2(polyline[j].x * width, polyline[j].y * height);
                            crack = Mathf.Max(crack, Mathf.Clamp01(1.15f - DistanceToSegment(point, a, b)));
                        }
                    }

                    color = Color.Lerp(color, Color.white, crack * 0.82f);
                    color.a = coverage;
                    pixels[y * width + x] = color;
                }
            }

            texture.SetPixels32(pixels);
            texture.Apply();
            return Sprite.Create(texture, new Rect(0f, 0f, width, height), new Vector2(0.5f, 0.5f), width);
        }

        private static float RoundedRectDistance(float px, float py, float width, float height, float radius)
        {
            float halfWidth = width * 0.5f;
            float halfHeight = height * 0.5f;
            float qx = Mathf.Abs(px - halfWidth) - (halfWidth - radius);
            float qy = Mathf.Abs(py - halfHeight) - (halfHeight - radius);
            float dx = Mathf.Max(qx, 0f);
            float dy = Mathf.Max(qy, 0f);
            return Mathf.Sqrt(dx * dx + dy * dy) + Mathf.Min(Mathf.Max(qx, qy), 0f) - radius;
        }

        private static float DistanceToSegment(Vector2 point, Vector2 a, Vector2 b)
        {
            Vector2 ab = b - a;
            float lengthSq = ab.sqrMagnitude;
            if (lengthSq <= 0.0001f)
            {
                return Vector2.Distance(point, a);
            }

            float t = Mathf.Clamp01(Vector2.Dot(point - a, ab) / lengthSq);
            return Vector2.Distance(point, a + ab * t);
        }

        private static bool PointInPolygon(Vector2 point, Vector2[] polygon)
        {
            bool inside = false;
            for (int i = 0, j = polygon.Length - 1; i < polygon.Length; j = i++)
            {
                Vector2 a = polygon[i];
                Vector2 b = polygon[j];
                if ((a.y > point.y) != (b.y > point.y) &&
                    point.x < (b.x - a.x) * (point.y - a.y) / (b.y - a.y) + a.x)
                {
                    inside = !inside;
                }
            }

            return inside;
        }

        public static Sprite SoftTrackSprite
        {
            get
            {
                if (_softTrackSprite == null)
                {
                    _softTrackSprite = BuildSoftShapeSprite(300, 124, true);
                }

                return _softTrackSprite;
            }
        }

        public static Sprite SoftCircleSprite
        {
            get
            {
                if (_softCircleSprite == null)
                {
                    _softCircleSprite = BuildSoftShapeSprite(136, 136, false);
                }

                return _softCircleSprite;
            }
        }

        private static Sprite BuildSoftShapeSprite(int width, int height, bool capsule)
        {
            float centerX = (width - 1) * 0.5f;
            float centerY = (height - 1) * 0.5f;
            float halfHeight = centerY - 1f;
            float straightHalf = centerX - halfHeight;
            const float sigma = 12f;
            Color interior = new Color(1f, 1f, 1f, 0.26f);
            Color rim = new Color(1f, 1f, 1f, 0.92f);

            Texture2D texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.filterMode = FilterMode.Bilinear;

            Color32[] pixels = new Color32[width * height];
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    float dx = x - centerX;
                    float dy = y - centerY;
                    float distance;
                    if (capsule)
                    {
                        float straight = Mathf.Max(Mathf.Abs(dx) - straightHalf, 0f);
                        distance = halfHeight - Mathf.Sqrt(straight * straight + dy * dy);
                    }
                    else
                    {
                        distance = halfHeight - Mathf.Sqrt(dx * dx + dy * dy);
                    }

                    float inward = Mathf.Max(distance, 0f);
                    float edge = Mathf.Exp(-(inward * inward) / (2f * sigma * sigma));
                    Color color = Color.Lerp(interior, rim, edge);
                    color.a *= Mathf.Clamp01(distance + 1f);
                    pixels[y * width + x] = color;
                }
            }

            texture.SetPixels32(pixels);
            texture.Apply();
            return Sprite.Create(texture, new Rect(0f, 0f, width, height), new Vector2(0.5f, 0.5f), 100f);
        }

        private void OnDestroy()
        {
            Time.timeScale = 1f;
        }
    }
}
