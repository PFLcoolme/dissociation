using UnityEngine;
using UnityEngine.EventSystems;

namespace Dissociation.Mirror
{
    /// <summary>
    /// 横向椭圆移动滑轨：拖动小球左右移动，松手后小球平滑回中。
    /// 仅使用 uGUI 官方指针事件与 RectTransformUtility。
    /// </summary>
    public sealed class MirrorMoveSlider : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        public RectTransform handle;
        public float trackHalfWidth = 166f;
        public float handleRadius = 28f;

        /// <summary>当前移动输入，范围 [-1, 1]。</summary>
        public float Value { get; private set; }

        private RectTransform _rect;
        private bool _dragging;

        private void Awake()
        {
            _rect = (RectTransform)transform;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            _dragging = true;
            UpdateFromPointer(eventData);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (!_dragging)
            {
                return;
            }

            UpdateFromPointer(eventData);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            _dragging = false;
            Value = 0f;
        }

        private void Update()
        {
            if (_dragging || handle == null)
            {
                return;
            }

            handle.anchoredPosition = Vector2.MoveTowards(
                handle.anchoredPosition,
                Vector2.zero,
                Time.unscaledDeltaTime * 900f);
        }

        private void OnDisable()
        {
            _dragging = false;
            Value = 0f;
        }

        private void UpdateFromPointer(PointerEventData eventData)
        {
            if (handle == null)
            {
                return;
            }

            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
                    _rect,
                    eventData.position,
                    eventData.pressEventCamera,
                    out Vector2 local))
            {
                return;
            }

            float limit = Mathf.Max(1f, trackHalfWidth - handleRadius);
            float x = Mathf.Clamp(local.x, -limit, limit);
            handle.anchoredPosition = new Vector2(x, 0f);
            Value = Mathf.Clamp(x / limit, -1f, 1f);
        }
    }
}
