using UnityEngine;

namespace Dissociation.UI
{
    /// <summary>
    /// 装饰元素缓慢上下漂浮，用于标题页碎镜片。
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class UiFloat : MonoBehaviour
    {
        public float amplitude = 6f;
        public float speed = 0.6f;
        public float phase;

        private RectTransform _rectTransform;
        private Vector2 _basePosition;

        private void Awake()
        {
            _rectTransform = (RectTransform)transform;
            _basePosition = _rectTransform.anchoredPosition;
        }

        private void OnEnable()
        {
            if (_rectTransform == null)
            {
                _rectTransform = (RectTransform)transform;
            }

            _basePosition = _rectTransform.anchoredPosition;
        }

        private void Update()
        {
            if (_rectTransform == null)
            {
                return;
            }

            float offset = Mathf.Sin(Time.unscaledTime * speed + phase) * amplitude;
            _rectTransform.anchoredPosition = _basePosition + new Vector2(0f, offset);
        }
    }
}
