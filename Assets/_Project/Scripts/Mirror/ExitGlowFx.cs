using UnityEngine;

namespace Dissociation.Mirror
{
    /// <summary>终点光晕：柔和的半透明方框与更大范围的呼吸光晕。</summary>
    public sealed class ExitGlowFx : MonoBehaviour
    {
        private SpriteRenderer _core;
        private SpriteRenderer _halo;
        private Color _coreColor;
        private Color _haloColor;

        public void Init(SpriteRenderer core, SpriteRenderer halo)
        {
            _core = core;
            _halo = halo;
            _coreColor = core != null ? core.color : Color.white;
            _haloColor = halo != null ? halo.color : Color.white;
        }

        private void Update()
        {
            float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * 2.2f);

            if (_core != null)
            {
                Color color = _coreColor;
                color.a = _coreColor.a * (0.75f + 0.25f * pulse);
                _core.color = color;
            }

            if (_halo != null)
            {
                Color color = _haloColor;
                color.a = _haloColor.a * (0.55f + 0.45f * pulse);
                _halo.color = color;
            }

            transform.localScale = Vector3.one * (1f + pulse * 0.04f);
        }
    }
}
