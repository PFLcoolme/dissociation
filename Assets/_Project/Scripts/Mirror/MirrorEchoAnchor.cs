using UnityEngine;

namespace Dissociation.Mirror
{
    /// <summary>
    /// 回响锚点：当前受控角色走进触发区时激活影子回响。
    /// 视觉为三道错开脉动的竖光，形成回声波纹，区别于圆形的镜面锚点。
    /// </summary>
    public sealed class MirrorEchoAnchor : MonoBehaviour
    {
        public MirrorChapter Chapter;
        public SpriteRenderer[] Bars;
        public Color BaseColor = Color.white;

        private bool _inside;
        private float _pulse;

        private void Update()
        {
            if (Bars == null)
            {
                return;
            }

            _pulse += Time.deltaTime * 2.6f;
            for (int i = 0; i < Bars.Length; i++)
            {
                if (Bars[i] == null)
                {
                    continue;
                }

                float wave = 0.45f + 0.55f * Mathf.Abs(Mathf.Sin(_pulse - i * 0.65f));
                Bars[i].color = new Color(BaseColor.r, BaseColor.g, BaseColor.b, BaseColor.a * wave);
            }
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (Chapter == null || _inside)
            {
                return;
            }

            MirrorRunner runner = other.GetComponent<MirrorRunner>();
            if (runner == null || runner.RunnerId != Chapter.ActiveRunner)
            {
                return;
            }

            _inside = true;
            Chapter.ActivateEcho();
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            MirrorRunner runner = other.GetComponent<MirrorRunner>();
            if (runner != null)
            {
                _inside = false;
            }
        }
    }
}
