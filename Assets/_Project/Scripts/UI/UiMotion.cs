using System;
using System.Collections;
using UnityEngine;

namespace Dissociation.UI
{
    /// <summary>
    /// 统一 UI 动效协程：淡入、位移、缩放与延时。
    /// 全部使用 unscaledDeltaTime，避免受暂停与时间缩放影响。
    /// </summary>
    public static class UiMotion
    {
        private sealed class Runner : MonoBehaviour
        {
        }

        private static Runner _runner;

        private static Runner Host
        {
            get
            {
                if (_runner == null)
                {
                    GameObject host = new GameObject("UiMotionHost");
                    host.hideFlags = HideFlags.HideAndDontSave;
                    UnityEngine.Object.DontDestroyOnLoad(host);
                    _runner = host.AddComponent<Runner>();
                }

                return _runner;
            }
        }

        public static Coroutine Run(IEnumerator routine)
        {
            return Host.StartCoroutine(routine);
        }

        public static void Delayed(float delay, Action action)
        {
            if (action == null)
            {
                return;
            }

            Run(DelayedRoutine(delay, action));
        }

        private static IEnumerator DelayedRoutine(float delay, Action action)
        {
            float elapsed = 0f;
            while (elapsed < delay)
            {
                elapsed += Time.unscaledDeltaTime;
                yield return null;
            }

            action();
        }

        public static IEnumerator Fade(CanvasGroup group, float to, float duration, float delay = 0f)
        {
            if (group == null)
            {
                yield break;
            }

            float elapsed = 0f;
            while (elapsed < delay)
            {
                elapsed += Time.unscaledDeltaTime;
                if (group == null)
                {
                    yield break;
                }

                yield return null;
            }

            float from = group.alpha;
            elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                if (group == null)
                {
                    yield break;
                }

                float progress = Mathf.Clamp01(elapsed / duration);
                group.alpha = Mathf.Lerp(from, to, Mathf.SmoothStep(0f, 1f, progress));
                yield return null;
            }

            if (group != null)
            {
                group.alpha = to;
            }
        }

        public static IEnumerator SlideFade(
            CanvasGroup group,
            RectTransform rect,
            Vector2 offset,
            float duration,
            float delay = 0f)
        {
            if (group == null || rect == null)
            {
                yield break;
            }

            Vector2 target = rect.anchoredPosition;
            rect.anchoredPosition = target + offset;
            group.alpha = 0f;

            float elapsed = 0f;
            while (elapsed < delay)
            {
                elapsed += Time.unscaledDeltaTime;
                if (group == null || rect == null)
                {
                    yield break;
                }

                yield return null;
            }

            elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                if (group == null || rect == null)
                {
                    yield break;
                }

                float progress = Mathf.Clamp01(elapsed / duration);
                float eased = Mathf.SmoothStep(0f, 1f, progress);
                group.alpha = eased;
                rect.anchoredPosition = Vector2.Lerp(target + offset, target, eased);
                yield return null;
            }

            if (group != null && rect != null)
            {
                group.alpha = 1f;
                rect.anchoredPosition = target;
            }
        }

        public static IEnumerator ScaleFade(
            CanvasGroup group,
            RectTransform rect,
            float fromScale,
            float duration,
            float delay = 0f)
        {
            if (group == null || rect == null)
            {
                yield break;
            }

            group.alpha = 0f;
            rect.localScale = new Vector3(fromScale, fromScale, 1f);

            float elapsed = 0f;
            while (elapsed < delay)
            {
                elapsed += Time.unscaledDeltaTime;
                if (group == null || rect == null)
                {
                    yield break;
                }

                yield return null;
            }

            elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                if (group == null || rect == null)
                {
                    yield break;
                }

                float progress = Mathf.Clamp01(elapsed / duration);
                float eased = Mathf.SmoothStep(0f, 1f, progress);
                group.alpha = eased;
                float scale = Mathf.Lerp(fromScale, 1f, eased);
                rect.localScale = new Vector3(scale, scale, 1f);
                yield return null;
            }

            if (group != null && rect != null)
            {
                group.alpha = 1f;
                rect.localScale = Vector3.one;
            }
        }
    }
}
