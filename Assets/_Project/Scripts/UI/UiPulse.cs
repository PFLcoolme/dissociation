using UnityEngine;
using UnityEngine.UI;

namespace Dissociation.UI
{
    /// <summary>
    /// 文字透明度呼吸，用于「点击屏幕继续」提示。
    /// </summary>
    [RequireComponent(typeof(Text))]
    [DisallowMultipleComponent]
    public sealed class UiPulse : MonoBehaviour
    {
        public float minAlpha = 0.35f;
        public float maxAlpha = 0.95f;
        public float speed = 2.2f;

        private Text _text;
        private Color _baseColor;

        private void Awake()
        {
            _text = GetComponent<Text>();
            _baseColor = _text.color;
        }

        private void OnEnable()
        {
            if (_text == null)
            {
                _text = GetComponent<Text>();
                _baseColor = _text.color;
            }
        }

        private void Update()
        {
            if (_text == null)
            {
                return;
            }

            float wave = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * speed);
            Color color = _baseColor;
            color.a = Mathf.Lerp(minAlpha, maxAlpha, wave);
            _text.color = color;
        }
    }
}
