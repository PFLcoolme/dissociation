using System.Collections;
using UnityEngine;

namespace Dissociation.Mirror
{
    /// <summary>
    /// 玻璃平台：首次被踩上后开始倒计时，到时关闭碰撞并淡出，角色随之坠落；
    /// 短暂间隔后重新出现，允许玩家再次尝试。
    /// </summary>
    public sealed class MirrorGlassPlatform : MonoBehaviour
    {
        public float Duration = 5f;
        public float RespawnDelay = 1.1f;
        public SpriteRenderer Renderer;
        public BoxCollider2D Collider;

        private static readonly Color WarningColor = new Color(1f, 0.58f, 0.32f, 0.92f);
        private Color _baseColor;
        private float _timer;
        private bool _started;
        private bool _broken;

        private void Start()
        {
            if (Renderer != null)
            {
                _baseColor = Renderer.color;
            }
        }

        private void OnCollisionEnter2D(Collision2D collision)
        {
            if (_started || _broken)
            {
                return;
            }

            MirrorRunner runner = collision.collider.GetComponentInParent<MirrorRunner>();
            if (runner == null || runner.transform.position.y < transform.position.y)
            {
                return;
            }

            _started = true;
        }

        private void Update()
        {
            if (!_started || _broken)
            {
                return;
            }

            _timer += Time.deltaTime;
            float progress = Mathf.Clamp01(_timer / Duration);
            if (Renderer != null)
            {
                Color warning = Color.Lerp(_baseColor, WarningColor, progress);
                float pulse = progress > 0.65f ? Mathf.Abs(Mathf.Sin(Time.time * 16f)) * 0.25f : 0f;
                warning.a = Mathf.Clamp01(_baseColor.a + pulse);
                Renderer.color = warning;
            }

            if (_timer >= Duration)
            {
                Break();
            }
        }

        private void Break()
        {
            _broken = true;
            if (Collider != null)
            {
                Collider.enabled = false;
            }

            StartCoroutine(BreakRoutine());
        }

        private IEnumerator BreakRoutine()
        {
            Color color = Renderer != null ? Renderer.color : Color.clear;
            yield return Fade(color.a, 0f, 0.18f);
            yield return new WaitForSeconds(RespawnDelay);

            _timer = 0f;
            _started = false;
            _broken = false;
            if (Renderer != null)
            {
                Color reset = _baseColor;
                reset.a = 0f;
                Renderer.color = reset;
            }

            yield return Fade(0f, _baseColor.a, 0.18f);
            if (Renderer != null)
            {
                Renderer.color = _baseColor;
            }

            if (Collider != null)
            {
                Collider.enabled = true;
            }
        }

        private IEnumerator Fade(float from, float to, float duration)
        {
            float time = 0f;
            while (time < duration)
            {
                time += Time.deltaTime;
                if (Renderer != null)
                {
                    Color color = Renderer.color;
                    color.a = Mathf.Lerp(from, to, time / duration);
                    Renderer.color = color;
                }

                yield return null;
            }
        }
    }
}
