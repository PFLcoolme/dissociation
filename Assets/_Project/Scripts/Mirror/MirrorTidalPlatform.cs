using UnityEngine;

namespace Dissociation.Mirror
{
    /// <summary>
    /// 潮汐平台：按固定周期在实体与虚化之间切换，虚化时关闭碰撞，角色会穿过平台坠落。
    /// 相位由 Time.fixedTime 计算，保证物理步进下判定稳定，也便于离线复算。
    /// </summary>
    public sealed class MirrorTidalPlatform : MonoBehaviour
    {
        public float Period = 4f;
        public float SolidRatio = 0.62f;
        public float Phase;
        public BoxCollider2D Body;

        private SpriteRenderer[] _layers;
        private Color[] _baseColors;
        private bool _solid = true;

        private void Awake()
        {
            if (Body == null)
            {
                Body = GetComponent<BoxCollider2D>();
            }

            _layers = GetComponentsInChildren<SpriteRenderer>(true);
            _baseColors = new Color[_layers.Length];
            for (int i = 0; i < _layers.Length; i++)
            {
                _baseColors[i] = _layers[i].color;
            }
        }

        private void FixedUpdate()
        {
            float solidWindow = Period * SolidRatio;
            // Mathf.Repeat 把相位差折算回周期内，避免长时间运行后浮点累积。
            float time = Mathf.Repeat(Time.fixedTime + Phase, Period);
            bool solid = time < solidWindow;

            if (solid != _solid)
            {
                _solid = solid;
                if (Body != null)
                {
                    // 只切换碰撞开关，不销毁对象，避免重建时出现一帧闪烁。
                    Body.enabled = solid;
                }
            }

            float remain = solidWindow - time;
            float visibility = 1f;
            if (!_solid)
            {
                // 虚化保留 14% 轮廓，让玩家仍能记住平台位置。
                visibility = 0.14f;
            }
            else if (remain < 0.6f)
            {
                // 实体结束前 0.6 秒闪烁预警，给玩家反应时间。
                visibility = 0.6f + 0.4f * Mathf.Abs(Mathf.Sin(remain * 12f));
            }

            for (int i = 0; i < _layers.Length; i++)
            {
                Color color = _baseColors[i];
                color.a *= visibility;
                _layers[i].color = color;
            }
        }
    }
}
