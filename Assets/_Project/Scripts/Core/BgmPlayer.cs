using UnityEngine;

namespace Dissociation.Core
{
    /// <summary>
    /// 全局背景音乐：跨场景常驻，音量与开关写入 PlayerPrefs。
    /// 使用 Unity 官方 AudioSource / Resources API，不依赖第三方音频插件。
    /// </summary>
    public sealed class BgmPlayer : MonoBehaviour
    {
        private const string VolumeKey = "dissociation.audio.music.volume";
        private const string EnabledKey = "dissociation.audio.music.enabled";
        private const float DefaultVolume = 0.55f;

        private static BgmPlayer _instance;

        private AudioSource _source;

        public static float Volume => Mathf.Clamp01(PlayerPrefs.GetFloat(VolumeKey, DefaultVolume));

        public static bool Enabled => PlayerPrefs.GetInt(EnabledKey, 1) == 1;

        public static void Ensure()
        {
            if (_instance != null)
            {
                return;
            }

            GameObject host = new GameObject("BgmPlayer");
            DontDestroyOnLoad(host);
            host.AddComponent<BgmPlayer>();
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
            _source.clip = Resources.Load<AudioClip>("Audio/bgm_gymnopedie");
            _source.loop = true;
            _source.playOnAwake = false;
            _source.spatialBlend = 0f;
            _source.volume = Volume;
            _source.mute = !Enabled;

            if (_source.clip == null)
            {
                Debug.LogWarning("BGM clip missing: Resources/Audio/bgm_gymnopedie");
                return;
            }

            _source.Play();
        }

        public static void SetVolume(float value)
        {
            value = Mathf.Clamp01(value);
            PlayerPrefs.SetFloat(VolumeKey, value);

            if (_instance != null && _instance._source != null)
            {
                _instance._source.volume = value;
            }
        }

        public static void SetEnabled(bool enabled)
        {
            PlayerPrefs.SetInt(EnabledKey, enabled ? 1 : 0);

            if (_instance != null && _instance._source != null)
            {
                _instance._source.mute = !enabled;
            }
        }

        public static void Flush()
        {
            PlayerPrefs.Save();
        }

        private void OnApplicationPause(bool paused)
        {
            if (_source == null || _source.clip == null)
            {
                return;
            }

            if (paused)
            {
                _source.Pause();
            }
            else if (Enabled)
            {
                _source.UnPause();
            }
        }
    }
}
