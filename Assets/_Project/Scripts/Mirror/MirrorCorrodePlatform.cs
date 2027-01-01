using UnityEngine;

namespace Dissociation.Mirror
{
    /// <summary>
    /// 腐蚀平台：当前受控角色踩上时，强制把控制权交给另一个角色。
    /// </summary>
    public sealed class MirrorCorrodePlatform : MonoBehaviour
    {
        public MirrorChapter Chapter;
        public SpriteRenderer Renderer;
        public float Cooldown = 0.8f;

        private static readonly Color PulseColor = new Color(0.62f, 0.95f, 0.55f, 1f);
        private Color _baseColor;
        private float _nextSwitchTime;

        private void Start()
        {
            if (Renderer != null)
            {
                _baseColor = Renderer.color;
            }
        }

        private void Update()
        {
            if (Renderer == null)
            {
                return;
            }

            float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * 2.6f);
            Renderer.color = Color.Lerp(_baseColor, PulseColor, pulse * 0.18f);
        }

        private void OnCollisionEnter2D(Collision2D collision)
        {
            if (Chapter == null || Time.time < _nextSwitchTime)
            {
                return;
            }

            MirrorRunner runner = collision.collider.GetComponentInParent<MirrorRunner>();
            if (runner == null || runner.RunnerId != Chapter.ActiveRunner)
            {
                return;
            }

            if (runner.transform.position.y < transform.position.y)
            {
                return;
            }

            _nextSwitchTime = Time.time + Cooldown;
            Chapter.ForceSwitchRunner();
        }
    }
}
