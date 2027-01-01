using UnityEngine;
using UnityEngine.InputSystem;

namespace Dissociation.UI
{
    /// <summary>
    /// 横屏沉浸 HUD：无操作时淡出，触摸或点击时恢复。
    /// </summary>
    [RequireComponent(typeof(CanvasGroup))]
    public sealed class HudAutoHide : MonoBehaviour
    {
        [SerializeField] private float idleSeconds = 5f;
        [SerializeField] private float fadeSeconds = 0.35f;

        private CanvasGroup _canvasGroup;
        private float _idleTime;

        private void Awake()
        {
            _canvasGroup = GetComponent<CanvasGroup>();
            Show();
        }

        private void Update()
        {
            if (IsPointerActive())
            {
                Show();
                return;
            }

            _idleTime += Time.unscaledDeltaTime;
            if (_idleTime >= idleSeconds && _canvasGroup.alpha > 0f)
            {
                _canvasGroup.alpha = Mathf.MoveTowards(
                    _canvasGroup.alpha,
                    0f,
                    Time.unscaledDeltaTime / Mathf.Max(0.01f, fadeSeconds));
            }
        }

        public void Show()
        {
            _idleTime = 0f;
            _canvasGroup.alpha = 1f;
            _canvasGroup.blocksRaycasts = true;
            _canvasGroup.interactable = true;
        }

        private static bool IsPointerActive()
        {
            if (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.isPressed)
            {
                return true;
            }

            if (Mouse.current != null && Mouse.current.leftButton.isPressed)
            {
                return true;
            }

            return false;
        }
    }
}
