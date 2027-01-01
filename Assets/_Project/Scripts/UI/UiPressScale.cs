using UnityEngine;
using UnityEngine.EventSystems;

namespace Dissociation.UI
{
    /// <summary>
    /// 指针悬停与按下的缩放反馈，只依赖 uGUI 官方指针事件接口。
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class UiPressScale : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
    {
        public float hoverScale = 1.03f;
        public float pressScale = 0.96f;
        public float speed = 16f;

        private Vector3 _target = Vector3.one;

        private void OnEnable()
        {
            _target = Vector3.one;
            transform.localScale = Vector3.one;
        }

        private void Update()
        {
            float t = 1f - Mathf.Exp(-speed * Time.unscaledDeltaTime);
            transform.localScale = Vector3.Lerp(transform.localScale, _target, t);
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            _target = Vector3.one * hoverScale;
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            _target = Vector3.one;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            _target = Vector3.one * pressScale;
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            _target = Vector3.one;
        }

        private void OnDisable()
        {
            transform.localScale = Vector3.one;
            _target = Vector3.one;
        }
    }
}
