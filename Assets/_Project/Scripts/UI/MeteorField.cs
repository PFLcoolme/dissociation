using Dissociation.Prototypes;
using UnityEngine;
using UnityEngine.UI;

namespace Dissociation.UI
{
    /// <summary>
    /// 背景流星层：细长光束从左上向右下掠过，与液体背景叠加。
    /// 只使用 uGUI Image 与运行时生成的拖尾 Sprite，不依赖粒子系统或第三方包。
    /// </summary>
    public sealed class MeteorField : MonoBehaviour
    {
        [SerializeField] private int meteorCount = 14;

        private static readonly Vector2 Direction = new Vector2(0.6f, -0.8f);

        private RectTransform _rect;
        private Meteor[] _meteors;
        private float _width;
        private float _height;

        private sealed class Meteor
        {
            public Image Image;
            public RectTransform Rect;
            public Vector2 Start;
            public float Distance;
            public float Travel;
            public float Speed;
            public float Length;
            public float Width;
            public float Alpha;
        }

        private void Start()
        {
            _rect = (RectTransform)transform;
            _width = _rect.rect.width > 1f ? _rect.rect.width : 1920f;
            _height = _rect.rect.height > 1f ? _rect.rect.height : 1080f;

            _meteors = new Meteor[meteorCount];
            for (int index = 0; index < meteorCount; index++)
            {
                _meteors[index] = CreateMeteor(index);
            }
        }

        private Meteor CreateMeteor(int index)
        {
            Image image = UiFactory.CreateImage($"Meteor{index}", transform, Color.white);
            image.sprite = UiFactory.MeteorTrailSprite;
            image.type = Image.Type.Simple;
            image.raycastTarget = false;

            Meteor meteor = new Meteor
            {
                Image = image,
                Rect = image.rectTransform
            };

            ResetMeteor(meteor, true);
            return meteor;
        }

        private void ResetMeteor(Meteor meteor, bool initial)
        {
            meteor.Length = Random.Range(120f, 300f);
            meteor.Width = Random.Range(1.6f, 3.8f);
            meteor.Alpha = Random.Range(0.10f, 0.24f);
            meteor.Speed = Random.Range(220f, 480f);
            meteor.Start = new Vector2(
                Random.Range(-0.35f, 0.55f) * _width,
                Random.Range(1.0f, 1.35f) * _height);
            meteor.Travel = _height * 1.9f + meteor.Length;
            meteor.Distance = initial ? Random.Range(0f, meteor.Travel) : 0f;

            meteor.Rect.sizeDelta = new Vector2(meteor.Width, meteor.Length);
            meteor.Rect.localRotation = Quaternion.Euler(0f, 0f, 36.87f);
            meteor.Image.color = new Color(0.42f, 0.46f, 0.54f, 0f);
        }

        private void Update()
        {
            if (_meteors == null)
            {
                return;
            }

            float dt = Time.unscaledDeltaTime;
            for (int index = 0; index < _meteors.Length; index++)
            {
                Meteor meteor = _meteors[index];
                meteor.Distance += meteor.Speed * dt;
                if (meteor.Distance > meteor.Travel)
                {
                    ResetMeteor(meteor, false);
                }

                float normalized = Mathf.Clamp01(meteor.Distance / meteor.Travel);
                float fadeIn = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(normalized / 0.08f));
                float fadeOut = 1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((normalized - 0.82f) / 0.18f));

                Color color = meteor.Image.color;
                color.a = meteor.Alpha * fadeIn * fadeOut;
                meteor.Image.color = color;

                Vector2 position = meteor.Start + Direction * meteor.Distance;
                meteor.Rect.anchoredPosition = position - new Vector2(_width * 0.5f, _height * 0.5f);
            }
        }
    }
}
