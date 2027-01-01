using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Dissociation.UI
{
    /// <summary>通用拖动组件：在父区域内移动自身并限制边界，松手回调最终坐标。</summary>
    public sealed class UiDraggable : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        public RectTransform Target;
        public Action<Vector2> Dropped;

        private Vector2 _offset;

        public void OnBeginDrag(PointerEventData eventData)
        {
            if (Target == null)
            {
                Target = (RectTransform)transform;
            }

            RectTransform parent = Target.parent as RectTransform;
            if (parent == null)
            {
                return;
            }

            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(
                    parent,
                    eventData.position,
                    eventData.pressEventCamera,
                    out Vector2 local))
            {
                _offset = Target.anchoredPosition - local;
            }
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (Target == null)
            {
                return;
            }

            RectTransform parent = Target.parent as RectTransform;
            if (parent == null)
            {
                return;
            }

            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
                    parent,
                    eventData.position,
                    eventData.pressEventCamera,
                    out Vector2 local))
            {
                return;
            }

            Vector2 position = local + _offset;
            Vector2 half = parent.rect.size * 0.5f;
            Vector2 own = Target.sizeDelta * 0.5f;
            position.x = Mathf.Clamp(position.x, -half.x + own.x, half.x - own.x);
            position.y = Mathf.Clamp(position.y, -half.y + own.y, half.y - own.y);
            Target.anchoredPosition = position;
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            if (Target != null)
            {
                Dropped?.Invoke(Target.anchoredPosition);
            }
        }
    }
}
