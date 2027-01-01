using System.Collections;
using Dissociation.Prototypes;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Dissociation.UI
{
    /// <summary>点击反馈：菱形 + 十字线，短暂放大旋转并淡出。</summary>
    public static class UiClickFx
    {
        public static void Spawn(RectTransform layer, Vector2 position, Color color)
        {
            if (layer == null)
            {
                return;
            }

            RectTransform effect = UiFactory.CreateRect("ClickFx", layer);
            UiFactory.SetAnchored(effect, new Vector2(0.5f, 0.5f), position, new Vector2(60f, 60f));

            CanvasGroup group = effect.gameObject.AddComponent<CanvasGroup>();
            group.alpha = 1f;

            CreateLine(effect, new Vector2(9f, 9f), -45f, 25.5f, color);
            CreateLine(effect, new Vector2(9f, -9f), 45f, 25.5f, color);
            CreateLine(effect, new Vector2(-9f, -9f), -45f, 25.5f, color);
            CreateLine(effect, new Vector2(-9f, 9f), 45f, 25.5f, color);
            CreateLine(effect, Vector2.zero, 0f, 14f, color);
            CreateLine(effect, Vector2.zero, 90f, 14f, color);

            UiMotion.Run(Routine(group, effect));
        }

        private static void CreateLine(RectTransform parent, Vector2 position, float angle, float length, Color color)
        {
            Image line = UiFactory.CreateImage("FxLine", parent, color);
            RectTransform rect = line.rectTransform;
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = new Vector2(length, 2f);
            rect.localRotation = Quaternion.Euler(0f, 0f, angle);
            line.raycastTarget = false;
        }

        private static IEnumerator Routine(CanvasGroup group, RectTransform effect)
        {
            const float duration = 0.38f;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float progress = Mathf.Clamp01(elapsed / duration);
                float eased = Mathf.SmoothStep(0f, 1f, progress);
                effect.localScale = Vector3.one * Mathf.Lerp(0.55f, 1.35f, eased);
                effect.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(0f, 25f, eased));
                if (group != null)
                {
                    group.alpha = 1f - eased;
                }

                yield return null;
            }

            if (effect != null)
            {
                UnityEngine.Object.Destroy(effect.gameObject);
            }
        }
    }

    /// <summary>铺满屏幕的透明点击层：在点击位置播放 UiClickFx。</summary>
    public sealed class TapClickFx : MonoBehaviour, IPointerDownHandler
    {
        public RectTransform EffectLayer;
        public Color Color = new Color(0.07f, 0.08f, 0.09f, 0.85f);

        public void OnPointerDown(PointerEventData eventData)
        {
            if (EffectLayer == null)
            {
                return;
            }

            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(
                    (RectTransform)transform,
                    eventData.position,
                    eventData.pressEventCamera,
                    out Vector2 local))
            {
                UiClickFx.Spawn(EffectLayer, local, Color);
            }
        }
    }
}
