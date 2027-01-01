using System.Collections.Generic;
using UnityEngine;

namespace Dissociation.Mirror
{
    /// <summary>
    /// 镜面视觉：中央竖向反光带 + 高斯光晕 + 散落碎片 + 缓慢漂移的高光条纹。
    /// 全部使用运行时生成的 Sprite 与 SpriteRenderer，不依赖外部贴图。
    /// </summary>
    public sealed class MirrorSurfaceFx : MonoBehaviour
    {
        private sealed class Streak
        {
            public Transform Transform;
            public SpriteRenderer Renderer;
            public float BaseY;
            public float BaseAlpha;
            public float Phase;
        }

        private sealed class Shard
        {
            public Transform Transform;
            public float BaseY;
            public float Phase;
        }

        private static Sprite _auraSprite;
        private static Sprite _panelSprite;
        private static Sprite _shardSprite;
        private static Sprite _streakSprite;
        private static Sprite _squareSprite;

        private readonly List<Streak> _streaks = new List<Streak>();
        private readonly List<Shard> _shards = new List<Shard>();
        private SpriteRenderer _panel;

        public void Build(Transform parent, float height)
        {
            transform.SetParent(parent, false);
            transform.localPosition = Vector3.zero;

            _panel = CreateSprite(
                "Panel",
                PanelSprite,
                new Color(0.60f, 0.64f, 0.70f, 0.50f),
                0.9f,
                height,
                -5,
                Vector3.zero,
                0f);

            CreateSprite(
                "Aura",
                AuraSprite,
                new Color(0.07f, 0.08f, 0.09f, 0.10f),
                4.4f,
                height,
                -6,
                Vector3.zero,
                0f);

            CreateSprite(
                "Seam",
                SquareSprite,
                new Color(0.07f, 0.08f, 0.09f, 0.28f),
                0.022f,
                height,
                -3,
                Vector3.zero,
                0f);

            for (int i = 0; i < 10; i++)
            {
                float side = i % 2 == 0 ? 1f : -1f;
                float offset = 0.52f + (i % 5) * 0.30f;
                GameObject shardObject = CreateSpriteObject(
                    $"Shard{i}",
                    ShardSprite,
                    new Color(0.10f, 0.11f, 0.13f, 0.08f + (i % 3) * 0.04f),
                    0.06f + (i % 4) * 0.03f,
                    0.06f + (i % 4) * 0.03f,
                    -4,
                    new Vector3(side * offset, -3.6f + i * 0.8f, 0f),
                    i * 37f);

                _shards.Add(new Shard
                {
                    Transform = shardObject.transform,
                    BaseY = -3.6f + i * 0.8f,
                    Phase = i * 0.9f
                });
            }

            for (int i = 0; i < 4; i++)
            {
                float y = -3f + i * 1.9f;
                GameObject streakObject = CreateSpriteObject(
                    $"Streak{i}",
                    StreakSprite,
                    new Color(1f, 1f, 1f, 0.20f + i * 0.03f),
                    0.05f,
                    1.8f + i * 0.4f,
                    -2,
                    new Vector3(i % 2 == 0 ? -0.14f : 0.14f, y, 0f),
                    16f);

                SpriteRenderer renderer = streakObject.GetComponent<SpriteRenderer>();
                _streaks.Add(new Streak
                {
                    Transform = streakObject.transform,
                    Renderer = renderer,
                    BaseY = y,
                    BaseAlpha = renderer.color.a,
                    Phase = i * 1.7f
                });
            }
        }

        private void Update()
        {
            float time = Time.time;

            if (_panel != null)
            {
                Color color = _panel.color;
                color.a = 0.50f + Mathf.Sin(time * 0.6f) * 0.04f;
                _panel.color = color;
            }

            for (int i = 0; i < _shards.Count; i++)
            {
                Shard shard = _shards[i];
                Vector3 position = shard.Transform.localPosition;
                position.y = shard.BaseY + Mathf.Sin(time * 0.45f + shard.Phase) * 0.06f;
                shard.Transform.localPosition = position;
                shard.Transform.localRotation = Quaternion.Euler(
                    0f,
                    0f,
                    Mathf.Sin(time * 0.3f + shard.Phase) * 4f);
            }

            for (int i = 0; i < _streaks.Count; i++)
            {
                Streak streak = _streaks[i];
                Vector3 position = streak.Transform.localPosition;
                position.y = streak.BaseY + Mathf.Sin(time * 0.32f + streak.Phase) * 0.5f;
                streak.Transform.localPosition = position;

                Color color = streak.Renderer.color;
                color.a = streak.BaseAlpha * (0.55f + 0.45f * Mathf.Sin(time * 0.7f + streak.Phase));
                streak.Renderer.color = color;
            }
        }

        private SpriteRenderer CreateSprite(
            string name,
            Sprite sprite,
            Color color,
            float width,
            float height,
            int sortingOrder,
            Vector3 localPosition,
            float angle)
        {
            return CreateSpriteObject(name, sprite, color, width, height, sortingOrder, localPosition, angle)
                .GetComponent<SpriteRenderer>();
        }

        private GameObject CreateSpriteObject(
            string name,
            Sprite sprite,
            Color color,
            float width,
            float height,
            int sortingOrder,
            Vector3 localPosition,
            float angle)
        {
            GameObject part = new GameObject(name);
            part.transform.SetParent(transform, false);
            part.transform.localPosition = localPosition;
            part.transform.localRotation = Quaternion.Euler(0f, 0f, angle);

            SpriteRenderer renderer = part.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.color = color;
            renderer.sortingOrder = sortingOrder;

            Vector2 size = sprite.bounds.size;
            part.transform.localScale = new Vector3(width / size.x, height / size.y, 1f);
            return part;
        }

        private static Sprite AuraSprite
        {
            get
            {
                if (_auraSprite == null)
                {
                    _auraSprite = BuildHorizontalGradient("MirrorAura", 0.25f, 0.20f, 0.45f, 0f);
                }

                return _auraSprite;
            }
        }

        private static Sprite PanelSprite
        {
            get
            {
                if (_panelSprite == null)
                {
                    _panelSprite = BuildHorizontalGradient("MirrorPanel", 0.86f, 0.06f, 0.10f, 0.24f);
                }

                return _panelSprite;
            }
        }

        private static Sprite ShardSprite
        {
            get
            {
                if (_shardSprite == null)
                {
                    _shardSprite = BuildDiamondSprite();
                }

                return _shardSprite;
            }
        }

        private static Sprite StreakSprite
        {
            get
            {
                if (_streakSprite == null)
                {
                    _streakSprite = BuildStreakSprite();
                }

                return _streakSprite;
            }
        }

        private static Sprite SquareSprite
        {
            get
            {
                if (_squareSprite == null)
                {
                    const int size = 8;
                    Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
                    Color32[] pixels = new Color32[size * size];
                    for (int i = 0; i < pixels.Length; i++)
                    {
                        pixels[i] = new Color32(255, 255, 255, 255);
                    }

                    texture.SetPixels32(pixels);
                    texture.Apply();
                    _squareSprite = Sprite.Create(
                        texture,
                        new Rect(0f, 0f, size, size),
                        new Vector2(0.5f, 0.5f),
                        size);
                }

                return _squareSprite;
            }
        }

        private static Sprite BuildHorizontalGradient(
            string name,
            float coreAlpha,
            float coreWidth,
            float broadWidth,
            float edgeFade)
        {
            const int width = 64;
            const int height = 128;
            Texture2D texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.filterMode = FilterMode.Bilinear;

            Color32[] pixels = new Color32[width * height];
            for (int y = 0; y < height; y++)
            {
                float v = (y + 0.5f) / height;
                float vertical = edgeFade <= 0f
                    ? 1f
                    : Mathf.Clamp01(Mathf.Min(v, 1f - v) / edgeFade);
                for (int x = 0; x < width; x++)
                {
                    float u = (x + 0.5f) / width;
                    float distance = u - 0.5f;
                    float core = Mathf.Exp(-(distance * distance) / (coreWidth * coreWidth));
                    float broad = Mathf.Exp(-(distance * distance) / (broadWidth * broadWidth));
                    float alpha = Mathf.Clamp01(core * coreAlpha + broad * 0.12f) * vertical;
                    pixels[y * width + x] = new Color32(255, 255, 255, (byte)(alpha * 255f));
                }
            }

            texture.SetPixels32(pixels);
            texture.Apply();
            return Sprite.Create(texture, new Rect(0f, 0f, width, height), new Vector2(0.5f, 0.5f), 100f);
        }

        private static Sprite BuildDiamondSprite()
        {
            const int size = 24;
            Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.filterMode = FilterMode.Bilinear;

            Color32[] pixels = new Color32[size * size];
            float center = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float alpha = Mathf.Clamp01(0.5f - (Mathf.Abs(x - center) + Mathf.Abs(y - center)) / size + 0.5f);
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)(alpha * 255f));
                }
            }

            texture.SetPixels32(pixels);
            texture.Apply();
            return Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 100f);
        }

        private static Sprite BuildStreakSprite()
        {
            const int size = 16;
            const int height = 128;
            Texture2D texture = new Texture2D(size, height, TextureFormat.RGBA32, false);
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.filterMode = FilterMode.Bilinear;

            Color32[] pixels = new Color32[size * height];
            for (int y = 0; y < height; y++)
            {
                float v = (y + 0.5f) / height;
                float vertical = Mathf.Clamp01(Mathf.Min(v, 1f - v) / 0.10f);
                for (int x = 0; x < size; x++)
                {
                    float u = (x + 0.5f) / size;
                    float distance = u - 0.5f;
                    float alpha = Mathf.Exp(-(distance * distance) / 0.012f) * vertical;
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)(alpha * 255f));
                }
            }

            texture.SetPixels32(pixels);
            texture.Apply();
            return Sprite.Create(texture, new Rect(0f, 0f, size, height), new Vector2(0.5f, 0.5f), 100f);
        }
    }
}
