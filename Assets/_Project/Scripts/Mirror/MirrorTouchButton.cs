using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Dissociation.Mirror
{
    /// <summary>
    /// 触屏按住按钮。只依赖 uGUI 官方指针事件接口，供方向键与跳跃键复用。
    /// </summary>
    public sealed class MirrorTouchButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        public bool IsPressed { get; private set; }

        public event Action Pressed;

        public void OnPointerDown(PointerEventData eventData)
        {
            IsPressed = true;
            Pressed?.Invoke();
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            IsPressed = false;
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            IsPressed = false;
        }

        private void OnDisable()
        {
            IsPressed = false;
        }
    }
}
