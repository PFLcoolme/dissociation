using UnityEngine;

namespace Dissociation.Mirror
{
    /// <summary>
    /// 镜面锚点：当前受控角色走进触发区时请求一次位置互换。
    /// 触发后需要离开再进入才会再次生效，避免站在锚点内反复互换。
    /// </summary>
    public sealed class MirrorSwapAnchor : MonoBehaviour
    {
        public MirrorChapter Chapter;
        public SpriteRenderer Shell;
        public Color BaseColor = Color.white;

        private bool _armed = true;
        private float _pulse;

        private void Update()
        {
            if (Shell == null)
            {
                return;
            }

            // 只保留传送门式的呼吸光感，不再显示额外图标。
            _pulse += Time.deltaTime;
            float breathe = 0.82f + Mathf.Sin(_pulse * 2.2f) * 0.18f;
            Shell.color = new Color(BaseColor.r, BaseColor.g, BaseColor.b, BaseColor.a * breathe);
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (Chapter == null || !_armed)
            {
                return;
            }

            MirrorRunner runner = other.GetComponent<MirrorRunner>();
            if (runner == null || runner.RunnerId != Chapter.ActiveRunner)
            {
                return;
            }

            if (Chapter.SwapRunners())
            {
                _armed = false;
            }
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            MirrorRunner runner = other.GetComponent<MirrorRunner>();
            if (runner != null)
            {
                _armed = true;
            }
        }
    }
}
