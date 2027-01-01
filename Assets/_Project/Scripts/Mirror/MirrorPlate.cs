using System.Collections;
using UnityEngine;

namespace Dissociation.Mirror
{
    /// <summary>解谜开关：角色踩上后永久激活对应连线，并播放压入动画。</summary>
    public sealed class MirrorPlate : MonoBehaviour
    {
        public int Link;
        /// <summary>只允许指定角色触发；-1 表示任意角色。</summary>
        public int RunnerId = -1;
        public MirrorChapter Chapter;
        public SpriteRenderer Fill;
        public Transform FillTransform;

        private Vector3 _restScale = new Vector3(0.30f, 0.26f, 1f);
        private Vector3 _restPosition = new Vector3(0f, 0.06f, 0f);
        private bool _captured;
        private bool _pressed;

        private void Start()
        {
            CaptureRest();
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            MirrorRunner runner = other.GetComponent<MirrorRunner>();
            if (Chapter == null || runner == null)
            {
                return;
            }

            if (RunnerId >= 0 && runner.RunnerId != RunnerId)
            {
                return;
            }

            CaptureRest();
            Chapter.ActivateLink(Link);

            if (_pressed)
            {
                return;
            }

            _pressed = true;
            StartCoroutine(PressRoutine());
        }

        private void CaptureRest()
        {
            if (_captured || FillTransform == null)
            {
                return;
            }

            _captured = true;
            _restScale = FillTransform.localScale;
            _restPosition = FillTransform.localPosition;
        }

        private IEnumerator PressRoutine()
        {
            if (FillTransform == null || Fill == null)
            {
                yield break;
            }

            const float duration = 0.16f;
            float time = 0f;
            while (time < duration)
            {
                time += Time.deltaTime;
                float t = Mathf.Clamp01(time / duration);
                float ease = 1f - Mathf.Pow(1f - t, 3f);

                FillTransform.localScale = new Vector3(
                    Mathf.Lerp(_restScale.x, _restScale.x * 1.12f, ease),
                    Mathf.Lerp(_restScale.y, _restScale.y * 0.48f, ease),
                    1f);
                FillTransform.localPosition = new Vector3(
                    _restPosition.x,
                    Mathf.Lerp(_restPosition.y, _restPosition.y - 0.05f, ease),
                    _restPosition.z);
                Fill.color = Color.Lerp(Color.white, new Color(0.50f, 0.52f, 0.55f, 1f), ease);
                yield return null;
            }
        }
    }
}
