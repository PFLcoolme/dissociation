using System.Collections;
using UnityEngine;

namespace Dissociation.Mirror
{
    /// <summary>镜面闸门：解锁后关闭碰撞，横向收拢并淡出，随后隐藏。</summary>
    public sealed class MirrorGate : MonoBehaviour
    {
        public SpriteRenderer Renderer;
        public BoxCollider2D Collider;

        private Vector3 _restScale;
        private Color _restColor = Color.white;
        private bool _open;

        private void Awake()
        {
            _restScale = transform.localScale;
        }

        public void Open()
        {
            if (_open)
            {
                return;
            }

            _open = true;
            if (Collider != null)
            {
                Collider.enabled = false;
            }

            if (Renderer != null)
            {
                _restColor = Renderer.color;
            }

            StartCoroutine(OpenRoutine());
        }

        private IEnumerator OpenRoutine()
        {
            const float duration = 0.28f;
            float time = 0f;
            while (time < duration)
            {
                time += Time.deltaTime;
                float t = Mathf.Clamp01(time / duration);
                float ease = t * t * (3f - 2f * t);

                transform.localScale = new Vector3(
                    Mathf.Lerp(_restScale.x, 0.02f, ease),
                    Mathf.Lerp(_restScale.y, _restScale.y * 1.06f, ease),
                    1f);

                if (Renderer != null)
                {
                    Color color = _restColor;
                    color.a = Mathf.Lerp(1f, 0f, ease);
                    Renderer.color = color;
                }

                yield return null;
            }

            gameObject.SetActive(false);
        }
    }
}
