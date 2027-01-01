using UnityEngine;
using UnityEngine.UI;

namespace Dissociation.Core
{
    /// <summary>
    /// 全局音效：运行时合成短音效并跨场景常驻。
    /// 仅使用 Unity 官方 AudioClip.Create / AudioSource.PlayOneShot，不依赖外部音频资源。
    /// </summary>
    public sealed class SfxPlayer : MonoBehaviour
    {
        private const int SampleRate = 44100;

        private static SfxPlayer _instance;

        private AudioSource _source;
        private AudioClip _click;
        private AudioClip _start;
        private AudioClip _jump;
        private AudioClip _land;
        private AudioClip _stepA;
        private AudioClip _stepB;
        private AudioClip _win;
        private AudioClip _hurt;
        private AudioClip _switch;
        private AudioClip _swap;
        private AudioClip _echo;
        private AudioClip _blind;
        private AudioClip _shard;

        private static SfxPlayer Instance
        {
            get
            {
                if (_instance == null)
                {
                    GameObject host = new GameObject("SfxPlayer");
                    DontDestroyOnLoad(host);
                    host.AddComponent<SfxPlayer>();
                }

                return _instance;
            }
        }

        private void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Destroy(gameObject);
                return;
            }

            _instance = this;

            _source = gameObject.AddComponent<AudioSource>();
            _source.playOnAwake = false;
            _source.spatialBlend = 0f;
            _source.volume = 1f;

            _click = MakeTone("sfx_click", 0.06f, 1180f, 880f, 0.32f, 42f);
            _start = MakeTone("sfx_start", 0.30f, 360f, 980f, 0.42f, 5f);
            _jump = MakeTone("sfx_jump", 0.16f, 330f, 760f, 0.45f, 9f);
            _land = MakeNoise("sfx_land", 0.12f, 0.45f, 26f, 0.06f);
            _stepA = MakeTone("sfx_step_a", 0.045f, 210f, 150f, 0.16f, 70f);
            _stepB = MakeTone("sfx_step_b", 0.045f, 250f, 175f, 0.15f, 70f);
            _win = MakeChord("sfx_win", new[] { 523.25f, 659.25f, 783.99f });
            _hurt = MakeNoise("sfx_hurt", 0.22f, 0.50f, 18f, 0.12f);
            _switch = MakeTone("sfx_switch", 0.20f, 920f, 420f, 0.30f, 14f);
            _swap = MakeTone("sfx_swap", 0.26f, 260f, 1180f, 0.34f, 7f);
            _echo = MakeTone("sfx_echo", 0.34f, 480f, 1320f, 0.30f, 4f);
            _blind = MakeTone("sfx_blind", 0.42f, 240f, 130f, 0.26f, 6f);
            _shard = MakeTone("sfx_shard", 0.24f, 880f, 1560f, 0.28f, 10f);
        }

        public static void PlayClick()
        {
            Play(Instance._click, 0.55f);
        }

        public static void PlayStart()
        {
            Play(Instance._start, 0.70f);
        }

        public static void PlayJump()
        {
            Play(Instance._jump, 0.60f);
        }

        public static void PlayLand()
        {
            Play(Instance._land, 0.55f);
        }

        public static void PlayStep(int index)
        {
            Play(index % 2 == 0 ? Instance._stepA : Instance._stepB, 0.35f);
        }

        public static void PlayWin()
        {
            Play(Instance._win, 0.65f);
        }

        public static void PlayHurt()
        {
            Play(Instance._hurt, 0.55f);
        }

        /// <summary>切换控制角色：短促的下行音，与跳跃区分。</summary>
        public static void PlaySwitch()
        {
            Play(Instance._switch, 0.50f);
        }

        /// <summary>镜面锚点互换：上扬的滑音。</summary>
        public static void PlaySwap()
        {
            Play(Instance._swap, 0.60f);
        }

        /// <summary>回响锚点激活：更轻柔的宽滑音，时值略长。</summary>
        public static void PlayEcho()
        {
            Play(Instance._echo, 0.52f);
        }

        /// <summary>进入镜面盲区：低频下行，暗示视野收窄。</summary>
        public static void PlayBlind()
        {
            Play(Instance._blind, 0.45f);
        }

        /// <summary>拾起记忆碎片：短促的清脆上扬音。</summary>
        public static void PlayShard()
        {
            Play(Instance._shard, 0.50f);
        }

        /// <summary>给指定根节点下的所有按钮追加统一的点击音效。</summary>
        public static void AttachToButtons(GameObject root)
        {
            if (root == null)
            {
                return;
            }

            Button[] buttons = root.GetComponentsInChildren<Button>(true);
            for (int i = 0; i < buttons.Length; i++)
            {
                buttons[i].onClick.AddListener(PlayClick);
            }
        }

        private static void Play(AudioClip clip, float volume)
        {
            if (clip == null)
            {
                return;
            }

            SfxPlayer player = Instance;
            if (player._source == null)
            {
                return;
            }

            player._source.PlayOneShot(clip, Mathf.Clamp01(volume));
        }

        private static AudioClip MakeTone(
            string name,
            float duration,
            float startHz,
            float endHz,
            float amplitude,
            float decay)
        {
            int samples = Mathf.Max(1, Mathf.RoundToInt(duration * SampleRate));
            float[] data = new float[samples];
            float phase = 0f;
            for (int i = 0; i < samples; i++)
            {
                float t = i / (float)SampleRate;
                float progress = i / (float)samples;
                float hz = Mathf.Lerp(startHz, endHz, progress);
                phase += 2f * Mathf.PI * hz / SampleRate;
                float attack = Mathf.Clamp01(t / 0.005f);
                data[i] = Mathf.Sin(phase) * amplitude * attack * Mathf.Exp(-decay * t);
            }

            AudioClip clip = AudioClip.Create(name, samples, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip MakeNoise(
            string name,
            float duration,
            float amplitude,
            float decay,
            float smoothing)
        {
            int samples = Mathf.Max(1, Mathf.RoundToInt(duration * SampleRate));
            float[] data = new float[samples];
            float filtered = 0f;
            for (int i = 0; i < samples; i++)
            {
                float t = i / (float)SampleRate;
                float noise = Random.value * 2f - 1f;
                filtered += (noise - filtered) * smoothing;
                float attack = Mathf.Clamp01(t / 0.004f);
                data[i] = filtered * amplitude * attack * Mathf.Exp(-decay * t);
            }

            AudioClip clip = AudioClip.Create(name, samples, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip MakeChord(string name, float[] notes)
        {
            const float duration = 0.60f;
            int samples = Mathf.Max(1, Mathf.RoundToInt(duration * SampleRate));
            float[] data = new float[samples];
            int step = Mathf.RoundToInt(0.07f * SampleRate);
            for (int note = 0; note < notes.Length; note++)
            {
                int start = note * step;
                for (int i = start; i < samples; i++)
                {
                    float t = (i - start) / (float)SampleRate;
                    float attack = Mathf.Clamp01(t / 0.004f);
                    data[i] += Mathf.Sin(2f * Mathf.PI * notes[note] * t) * 0.16f * attack * Mathf.Exp(-6f * t);
                }
            }

            for (int i = 0; i < samples; i++)
            {
                data[i] = Mathf.Clamp(data[i], -1f, 1f);
            }

            AudioClip clip = AudioClip.Create(name, samples, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
