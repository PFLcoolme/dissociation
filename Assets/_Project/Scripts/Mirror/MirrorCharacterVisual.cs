using System.Collections;
using Dissociation.Core;
using Dissociation.Prototypes;
using UnityEngine;

namespace Dissociation.Mirror
{
    /// <summary>
    /// 几何纸片人角色视觉：圆头、折纸三角身体、细腿与金色耳点。
    /// 全部使用运行时生成的 Sprite 与 SpriteRenderer，官方 2D API，无外部资源。
    /// 行走时腿部摆动、身体起伏；离地时收腿并随垂直速度倾斜。
    /// </summary>
    public sealed class MirrorCharacterVisual : MonoBehaviour
    {
        private const float VisualScale = 1.12f;
        private const float VisualLift = 0.043f;
        private const float FootOffset = -0.36f;

        private static readonly Vector2[] BodyPolygon =
        {
            new Vector2(0.28f, 0.92f),
            new Vector2(0.86f, 0.62f),
            new Vector2(0.70f, 0.10f),
            new Vector2(0.20f, 0.06f)
        };

        private static readonly Vector2[] CrownPolygon =
        {
            new Vector2(0.06f, 0.06f),
            new Vector2(0.94f, 0.06f),
            new Vector2(0.94f, 0.30f),
            new Vector2(0.80f, 0.80f),
            new Vector2(0.63f, 0.42f),
            new Vector2(0.50f, 0.92f),
            new Vector2(0.37f, 0.42f),
            new Vector2(0.20f, 0.80f),
            new Vector2(0.06f, 0.30f)
        };

        private static readonly Vector2 FoldStart = new Vector2(0.32f, 0.85f);
        private static readonly Vector2 FoldEnd = new Vector2(0.68f, 0.14f);

        private static Sprite _bodySprite;
        private static Sprite _legSprite;
        private static Sprite _crownSprite;
        private static Sprite _haloSprite;

        private Transform _visualRoot;
        private Transform _body;
        private Transform _head;
        private Transform _legFront;
        private Transform _legBack;
        private Transform _eyeLeft;
        private Transform _eyeRight;
        private Vector3 _bodyRest;
        private Vector3 _headRest;
        private Vector3 _bodyBaseScale = Vector3.one;
        private Vector3 _eyeLeftBase = Vector3.one;
        private Vector3 _eyeRightBase = Vector3.one;
        private float _squashX = 1f;
        private float _squashY = 1f;
        private float _bob;
        private float _headTilt;
        private float _landSquash;
        private float _turnSquash;
        private float _fallVelocity;
        private float _nextBlink;
        private float _blinkRemaining;
        private float _phase;
        private float _facing = 1f;
        private float _legFrontAngle;
        private float _legBackAngle;
        private float _lean;
        private float _stepTimer;
        private int _stepIndex;
        private bool _wasGrounded = true;
        private Rigidbody2D _rigidbody;
        private MirrorRunner _runner;

        public void Build(Color tint, bool mirrored)
        {
            _rigidbody = GetComponent<Rigidbody2D>();
            _runner = GetComponent<MirrorRunner>();
            _facing = mirrored ? -1f : 1f;

            _visualRoot = new GameObject("Visual").transform;
            _visualRoot.SetParent(transform, false);
            _visualRoot.localPosition = new Vector3(0f, VisualLift, 0f);
            _visualRoot.localScale = new Vector3(_facing * VisualScale, VisualScale, 1f);

            Color outline = Shade(tint, 0.22f);
            Color eye = new Color(0.07f, 0.08f, 0.09f, tint.a);
            Color gold = new Color(0.86f, 0.69f, 0.34f, tint.a);

            _legBack = CreateLeg("LegBack", new Vector3(-0.075f, -0.21f, 0f), outline, tint, 3);

            CreateSprite("BodyOutline", BodySprite, outline, 0.60f, 0.43f, new Vector3(0.02f, -0.040f, 0f), 4);
            _body = CreateSprite("Body", BodySprite, tint, 0.58f, 0.41f, new Vector3(0.02f, -0.035f, 0f), 5).transform;
            _bodyRest = _body.localPosition;
            _bodyBaseScale = _body.localScale;

            _legFront = CreateLeg("LegFront", new Vector3(0.075f, -0.21f, 0f), outline, tint, 6);

            _head = new GameObject("Head").transform;
            _head.SetParent(_visualRoot, false);
            _head.localPosition = new Vector3(0f, 0.30f, 0f);
            _headRest = _head.localPosition;

            CreateSprite("HeadOutline", UiFactory.CircleSprite, outline, 0.30f, 0.30f, Vector3.zero, 6, _head);
            CreateSprite("Head", UiFactory.CircleSprite, tint, 0.28f, 0.28f, Vector3.zero, 7, _head);
            _eyeLeft = CreateSprite("EyeLeft", UiFactory.CircleSprite, eye, 0.036f, 0.036f, new Vector3(-0.050f, 0.022f, 0f), 8, _head).transform;
            _eyeRight = CreateSprite("EyeRight", UiFactory.CircleSprite, eye, 0.036f, 0.036f, new Vector3(0.050f, 0.022f, 0f), 8, _head).transform;
            _eyeLeftBase = _eyeLeft.localScale;
            _eyeRightBase = _eyeRight.localScale;
            CreateSprite("Earring", UiFactory.CircleSprite, gold, 0.028f, 0.028f, new Vector3(0.098f, -0.015f, 0f), 8, _head);

            SpriteRenderer crownOutline = CreateSprite(
                "CrownOutline",
                CrownSprite,
                outline,
                0.205f,
                0.140f,
                new Vector3(0.020f, 0.200f, 0f),
                8,
                _head);
            crownOutline.transform.localRotation = Quaternion.Euler(0f, 0f, 10f);

            SpriteRenderer crown = CreateSprite(
                "Crown",
                CrownSprite,
                gold,
                0.185f,
                0.125f,
                new Vector3(0.020f, 0.200f, 0f),
                9,
                _head);
            crown.transform.localRotation = Quaternion.Euler(0f, 0f, 10f);
        }

        private void Update()
        {
            if (_visualRoot == null)
            {
                return;
            }

            float dt = Time.deltaTime;
            if (dt <= 0f)
            {
                return;
            }

            float velocityX = _rigidbody != null ? _rigidbody.linearVelocity.x : 0f;
            float velocityY = _rigidbody != null ? _rigidbody.linearVelocity.y : 0f;
            bool grounded = _runner != null && _runner.IsGrounded;

            if (Mathf.Abs(velocityX) > 0.3f)
            {
                float newFacing = Mathf.Sign(velocityX);
                if (!Mathf.Approximately(newFacing, _facing))
                {
                    _facing = newFacing;
                    _turnSquash = 1f;
                }
            }

            if (!grounded)
            {
                _fallVelocity = velocityY;
            }

            if (_wasGrounded && !grounded && velocityY > 0.5f)
            {
                SpawnHalo();
            }

            if (!_wasGrounded && grounded && Mathf.Abs(_fallVelocity) > 3f)
            {
                _landSquash = Mathf.Clamp01(Mathf.Abs(_fallVelocity) / 18f);
            }

            _wasGrounded = grounded;

            float targetFront;
            float targetBack;
            float targetLean;
            float targetBob;
            float targetScaleX;
            float targetScaleY;
            float targetHeadTilt;

            if (!grounded)
            {
                targetFront = 36f;
                targetBack = -18f;
                targetLean = Mathf.Clamp(-velocityY * 1.2f, -10f, 10f);
                targetBob = 0f;
                float stretch = Mathf.Clamp(velocityY * 0.012f, -0.06f, 0.08f);
                targetScaleY = 1f + stretch;
                targetScaleX = 1f - stretch * 0.6f;
                targetHeadTilt = Mathf.Clamp(-velocityY * 1.4f, -8f, 8f);
            }
            else if (Mathf.Abs(velocityX) > 0.3f)
            {
                _phase += dt * (7f + Mathf.Abs(velocityX) * 1.2f);
                float swing = Mathf.Sin(_phase) * 24f;
                targetFront = swing;
                targetBack = -swing;
                targetLean = -3f + Mathf.Sin(_phase) * 1.4f;
                float plant = Mathf.Abs(Mathf.Cos(_phase));
                targetBob = Mathf.Abs(Mathf.Sin(_phase)) * 0.030f;
                targetScaleY = 1f - plant * 0.035f;
                targetScaleX = 1f + plant * 0.022f;
                targetHeadTilt = Mathf.Sin(_phase) * 1.8f;
            }
            else
            {
                float breathe = Mathf.Sin(Time.time * 2f);
                targetFront = 0f;
                targetBack = 0f;
                targetLean = breathe * 0.6f;
                targetBob = breathe * 0.009f;
                targetScaleY = 1f + breathe * 0.014f;
                targetScaleX = 1f - breathe * 0.010f;
                targetHeadTilt = Mathf.Sin(Time.time * 1.1f) * 1.8f;
            }

            float blend = 1f - Mathf.Exp(-14f * dt);
            _legFrontAngle = Mathf.Lerp(_legFrontAngle, targetFront, blend);
            _legBackAngle = Mathf.Lerp(_legBackAngle, targetBack, blend);
            _lean = Mathf.Lerp(_lean, targetLean, blend);
            _headTilt = Mathf.Lerp(_headTilt, targetHeadTilt, blend);
            _bob = Mathf.Lerp(_bob, targetBob, blend);
            _squashX = Mathf.Lerp(_squashX, targetScaleX, 1f - Mathf.Exp(-18f * dt));
            _squashY = Mathf.Lerp(_squashY, targetScaleY, 1f - Mathf.Exp(-18f * dt));

            _landSquash = Mathf.MoveTowards(_landSquash, 0f, dt * 5.5f);
            _turnSquash = Mathf.MoveTowards(_turnSquash, 0f, dt * 9f);

            float landY = 1f - _landSquash * 0.16f;
            float landX = 1f + _landSquash * 0.10f;

            _visualRoot.localScale = new Vector3(
                _facing * VisualScale * (1f - _turnSquash * 0.22f),
                VisualScale,
                1f);
            _legFront.localRotation = Quaternion.Euler(0f, 0f, _legFrontAngle);
            _legBack.localRotation = Quaternion.Euler(0f, 0f, _legBackAngle);
            _body.localRotation = Quaternion.Euler(0f, 0f, _lean);
            _body.localPosition = _bodyRest + new Vector3(0f, _bob, 0f);
            _body.localScale = new Vector3(
                _bodyBaseScale.x * _squashX * landX,
                _bodyBaseScale.y * _squashY * landY,
                1f);
            _head.localRotation = Quaternion.Euler(0f, 0f, _lean * 0.6f + _headTilt);
            _head.localPosition = _headRest + new Vector3(0f, _bob * 0.8f, 0f);

            _nextBlink -= dt;
            if (_nextBlink <= 0f)
            {
                _blinkRemaining = 0.11f;
                _nextBlink = UnityEngine.Random.Range(2.4f, 5.2f);
            }

            if (_blinkRemaining > 0f)
            {
                _blinkRemaining -= dt;
            }

            if (_eyeLeft != null)
            {
                float eyeOpen = _blinkRemaining > 0f ? 0.12f : 1f;
                _eyeLeft.localScale = new Vector3(_eyeLeftBase.x, _eyeLeftBase.y * eyeOpen, 1f);
                _eyeRight.localScale = new Vector3(_eyeRightBase.x, _eyeRightBase.y * eyeOpen, 1f);
            }

            if (grounded && Mathf.Abs(velocityX) > 0.5f && _runner != null && _runner.RunnerId == 0)
            {
                _stepTimer -= dt;
                if (_stepTimer <= 0f)
                {
                    SfxPlayer.PlayStep(_stepIndex);
                    _stepIndex++;
                    _stepTimer = Mathf.Clamp(0.42f - Mathf.Abs(velocityX) * 0.03f, 0.22f, 0.40f);
                }
            }
            else
            {
                _stepTimer = 0.08f;
            }
        }

        private Transform CreateLeg(string name, Vector3 hip, Color outline, Color tint, int order)
        {
            GameObject root = new GameObject(name);
            root.transform.SetParent(_visualRoot, false);
            root.transform.localPosition = hip;

            CreateSprite("Outline", LegSprite, outline, 0.094f, 0.155f, Vector3.zero, order, root.transform);
            CreateSprite("Fill", LegSprite, tint, 0.075f, 0.14f, Vector3.zero, order + 1, root.transform);
            return root.transform;
        }

        private SpriteRenderer CreateSprite(
            string name,
            Sprite sprite,
            Color color,
            float width,
            float height,
            Vector3 localPosition,
            int sortingOrder,
            Transform parent = null)
        {
            GameObject part = new GameObject(name);
            part.transform.SetParent(parent != null ? parent : _visualRoot, false);
            part.transform.localPosition = localPosition;

            SpriteRenderer renderer = part.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.color = color;
            renderer.sortingOrder = sortingOrder;

            Vector2 size = sprite.bounds.size;
            part.transform.localScale = new Vector3(width / size.x, height / size.y, 1f);
            return renderer;
        }

        private static Color Shade(Color tint, float alpha)
        {
            Color color = Color.Lerp(tint, Color.black, 0.82f);
            color.a = tint.a * alpha;
            return color;
        }

        private void SpawnHalo()
        {
            GameObject haloObject = new GameObject("JumpHalo");
            haloObject.transform.SetParent(transform.parent, true);
            haloObject.transform.position = transform.position + new Vector3(0f, FootOffset, 0f);

            SpriteRenderer renderer = haloObject.AddComponent<SpriteRenderer>();
            renderer.sprite = HaloSprite;
            renderer.color = new Color(0.86f, 0.70f, 0.36f, 0.55f);
            renderer.sortingOrder = 1;

            StartCoroutine(HaloRoutine(haloObject.transform, renderer));
        }

        private static IEnumerator HaloRoutine(Transform halo, SpriteRenderer renderer)
        {
            const float duration = 0.42f;
            float elapsed = 0f;
            Color start = renderer.color;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float progress = Mathf.Clamp01(elapsed / duration);
                float eased = 1f - (1f - progress) * (1f - progress);
                float scale = Mathf.Lerp(0.45f, 1.55f, eased);
                halo.localScale = new Vector3(scale, scale * 0.42f, 1f);

                Color color = start;
                color.a = start.a * (1f - eased);
                renderer.color = color;
                yield return null;
            }

            UnityEngine.Object.Destroy(halo.gameObject);
        }

        private static Sprite BodySprite
        {
            get
            {
                if (_bodySprite == null)
                {
                    _bodySprite = BuildBodySprite();
                }

                return _bodySprite;
            }
        }

        private static Sprite LegSprite
        {
            get
            {
                if (_legSprite == null)
                {
                    _legSprite = BuildLegSprite();
                }

                return _legSprite;
            }
        }

        private static Sprite CrownSprite
        {
            get
            {
                if (_crownSprite == null)
                {
                    _crownSprite = BuildCrownSprite();
                }

                return _crownSprite;
            }
        }

        private static Sprite HaloSprite
        {
            get
            {
                if (_haloSprite == null)
                {
                    _haloSprite = BuildHaloSprite();
                }

                return _haloSprite;
            }
        }

        private static Sprite BuildBodySprite()
        {
            const int size = 128;
            Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.filterMode = FilterMode.Bilinear;

            Color32[] pixels = new Color32[size * size];
            Color32 fill = new Color32(255, 255, 255, 255);
            Color32 fold = new Color32(206, 208, 212, 255);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float coverage = 0f;
                    for (int sy = 0; sy < 2; sy++)
                    {
                        for (int sx = 0; sx < 2; sx++)
                        {
                            Vector2 sample = new Vector2(
                                (x + 0.25f + sx * 0.5f) / size,
                                (y + 0.25f + sy * 0.5f) / size);
                            if (IsInsidePolygon(BodyPolygon, sample))
                            {
                                coverage += 0.25f;
                            }
                        }
                    }

                    if (coverage <= 0f)
                    {
                        pixels[y * size + x] = new Color32(0, 0, 0, 0);
                        continue;
                    }

                    Vector2 point = new Vector2((x + 0.5f) / size, (y + 0.5f) / size);
                    Color32 color = DistanceToSegment(point, FoldStart, FoldEnd) < 0.012f ? fold : fill;
                    color.a = (byte)(coverage * 255f);
                    pixels[y * size + x] = color;
                }
            }

            texture.SetPixels32(pixels);
            texture.Apply();
            return Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), size);
        }

        private static Sprite BuildLegSprite()
        {
            const int width = 32;
            const int height = 96;
            Texture2D texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.filterMode = FilterMode.Bilinear;

            Color32[] pixels = new Color32[width * height];
            for (int y = 0; y < height; y++)
            {
                float halfWidth = Mathf.Lerp(1.2f, 5f, y / (height - 1f));
                for (int x = 0; x < width; x++)
                {
                    float distance = halfWidth - Mathf.Abs(x - (width - 1) * 0.5f);
                    float alpha = Mathf.Clamp01(distance + 0.5f);
                    pixels[y * width + x] = new Color32(255, 255, 255, (byte)(alpha * 255f));
                }
            }

            texture.SetPixels32(pixels);
            texture.Apply();
            return Sprite.Create(texture, new Rect(0f, 0f, width, height), new Vector2(0.5f, 1f), 100f);
        }

        private static Sprite BuildCrownSprite()
        {
            const int size = 128;
            Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.filterMode = FilterMode.Bilinear;

            Color32[] pixels = new Color32[size * size];
            Color32 fill = new Color32(255, 255, 255, 255);
            Color32 band = new Color32(196, 196, 196, 255);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float coverage = 0f;
                    for (int sy = 0; sy < 2; sy++)
                    {
                        for (int sx = 0; sx < 2; sx++)
                        {
                            Vector2 sample = new Vector2(
                                (x + 0.25f + sx * 0.5f) / size,
                                (y + 0.25f + sy * 0.5f) / size);
                            if (IsInsidePolygon(CrownPolygon, sample))
                            {
                                coverage += 0.25f;
                            }
                        }
                    }

                    if (coverage <= 0f)
                    {
                        pixels[y * size + x] = new Color32(0, 0, 0, 0);
                        continue;
                    }

                    Vector2 point = new Vector2((x + 0.5f) / size, (y + 0.5f) / size);
                    bool isBand = point.y < 0.30f;
                    bool isGem = Vector2.Distance(point, new Vector2(0.25f, 0.19f)) < 0.022f
                        || Vector2.Distance(point, new Vector2(0.50f, 0.19f)) < 0.022f
                        || Vector2.Distance(point, new Vector2(0.75f, 0.19f)) < 0.022f;

                    Color32 color = isBand && !isGem ? band : fill;
                    color.a = (byte)(coverage * 255f);
                    pixels[y * size + x] = color;
                }
            }

            texture.SetPixels32(pixels);
            texture.Apply();
            return Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0f), size);
        }

        private static Sprite BuildHaloSprite()
        {
            const int size = 128;
            Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.filterMode = FilterMode.Bilinear;

            Color32[] pixels = new Color32[size * size];
            float center = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float radius = Vector2.Distance(new Vector2(x, y), new Vector2(center, center)) / center;
                    float alpha = Mathf.Clamp01(1f - Mathf.Abs(radius - 0.84f) / 0.09f);
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)(alpha * 255f));
                }
            }

            texture.SetPixels32(pixels);
            texture.Apply();
            return Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), size);
        }

        private static bool IsInsidePolygon(Vector2[] polygon, Vector2 point)
        {
            bool inside = false;
            for (int i = 0, j = polygon.Length - 1; i < polygon.Length; j = i++)
            {
                Vector2 a = polygon[i];
                Vector2 b = polygon[j];
                if ((a.y > point.y) != (b.y > point.y) &&
                    point.x < (b.x - a.x) * (point.y - a.y) / (b.y - a.y) + a.x)
                {
                    inside = !inside;
                }
            }

            return inside;
        }

        private static float DistanceToSegment(Vector2 point, Vector2 a, Vector2 b)
        {
            Vector2 ab = b - a;
            float lengthSquared = ab.sqrMagnitude;
            if (lengthSquared <= 0.0001f)
            {
                return Vector2.Distance(point, a);
            }

            float t = Mathf.Clamp01(Vector2.Dot(point - a, ab) / lengthSquared);
            return Vector2.Distance(point, a + ab * t);
        }
    }
}
