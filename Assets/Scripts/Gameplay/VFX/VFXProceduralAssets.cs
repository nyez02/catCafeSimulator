using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace CatCafe.VFX
{
    public enum VFXImportanceTier
    {
        Ambient = -2,
        Interact = 0,
        Feedback = 4,
        Climax = 8
    }

    /// <summary>
    /// Nguồn tài nguyên VFX thủ tục dùng chung (zero-asset-bloat, tối ưu WebGL/Mobile):
    /// - Texture SDF sắc nét (trái tim, ngôi sao 4 cánh, cánh hoa anh đào, làn khói mềm, dải ruy-băng, bụi nắng).
    /// - Mesh vòng tròn & nón tia nắng (Mesh-first giảm overdraw thay vì xếp chồng mây mờ).
    /// - Material URP Particles/Unlit & CozyVFXScrollGlow dùng chung + đường cong EaseOut phi tuyến.
    /// </summary>
    public static class VFXProceduralAssets
    {
        private static Texture2D _softGlowTex;
        private static Texture2D _heartTex;
        private static Texture2D _starTex;
        private static Texture2D _sakuraTex;
        private static Texture2D _softPuffTex;
        private static Texture2D _confettiTex;
        private static Texture2D _scrollStreakTex;

        private static Mesh _ringMesh;
        private static Mesh _sunbeamConeMesh;

        private static readonly Dictionary<int, Material> _particleMatCache = new Dictionary<int, Material>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetCaches()
        {
            _particleMatCache.Clear();
            _softGlowTex = null;
            _heartTex = null;
            _starTex = null;
            _sakuraTex = null;
            _softPuffTex = null;
            _confettiTex = null;
            _scrollStreakTex = null;
            _ringMesh = null;
            _sunbeamConeMesh = null;
        }

        public static Texture2D SoftGlowTexture => _softGlowTex != null ? _softGlowTex : (_softGlowTex = BuildSoftGlowTex());
        public static Texture2D HeartTexture => _heartTex != null ? _heartTex : (_heartTex = BuildHeartTex());
        public static Texture2D StarSparkleTexture => _starTex != null ? _starTex : (_starTex = BuildStarTex());
        public static Texture2D SakuraPetalTexture => _sakuraTex != null ? _sakuraTex : (_sakuraTex = BuildSakuraTex());
        public static Texture2D SoftPuffTexture => _softPuffTex != null ? _softPuffTex : (_softPuffTex = BuildSoftPuffTex());
        public static Texture2D ConfettiQuadTexture => _confettiTex != null ? _confettiTex : (_confettiTex = BuildConfettiTex());
        public static Texture2D ScrollStreakTexture => _scrollStreakTex != null ? _scrollStreakTex : (_scrollStreakTex = BuildScrollStreakTex());

        public static Mesh RingMesh => _ringMesh != null ? _ringMesh : (_ringMesh = BuildRingMesh(0.72f, 1.0f, 32));
        public static Mesh SunbeamConeMesh => _sunbeamConeMesh != null ? _sunbeamConeMesh : (_sunbeamConeMesh = BuildSunbeamConeMesh(0.45f, 1.45f, 4.5f, 20));

        public static Material GetParticleMaterial(Texture2D tex, bool additive)
        {
            int key = (tex != null ? System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(tex) : 0) ^ (additive ? 0x102030 : 0x040506);
            if (_particleMatCache.TryGetValue(key, out Material cached) && cached != null)
            {
                return cached;
            }

            Shader sh = Shader.Find("Universal Render Pipeline/Particles/Unlit")
                ?? Shader.Find("Particles/Standard Unlit")
                ?? Shader.Find("Sprites/Default");

            Material mat = new Material(sh)
            {
                name = $"CatCafe_VFXMat_{(tex != null ? tex.name : "Blank")}_{(additive ? "Add" : "Alpha")}",
                enableInstancing = true
            };

            if (tex != null)
            {
                if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
                if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", tex);
            }

            if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f);
            if (mat.HasProperty("_Blend")) mat.SetFloat("_Blend", additive ? 2f : 0f);
            if (mat.HasProperty("_SrcBlend")) mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            if (mat.HasProperty("_DstBlend")) mat.SetFloat("_DstBlend", (float)(additive ? BlendMode.One : BlendMode.OneMinusSrcAlpha));
            if (mat.HasProperty("_ZWrite")) mat.SetFloat("_ZWrite", 0f);
            if (mat.HasProperty("_SoftParticlesEnabled")) mat.SetFloat("_SoftParticlesEnabled", 0f);

            if (additive)
            {
                mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                mat.EnableKeyword("_ALPHAPREMULTIPLY_ON");
            }
            else
            {
                mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            }

            _particleMatCache[key] = mat;
            return mat;
        }

        public static Material CreateScrollGlowMaterial(Color hdrColor, Vector2 scrollSpeed, float pulseSpeed = 1.6f, bool additive = true)
        {
            Shader sh = Shader.Find("CatCafe/CozyVFXScrollGlow")
                ?? Shader.Find("Universal Render Pipeline/Unlit")
                ?? Shader.Find("Sprites/Default");

            Material mat = new Material(sh)
            {
                name = "CatCafe_ScrollGlow_Mat",
                enableInstancing = true
            };
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", hdrColor);
            if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", ScrollStreakTexture);
            if (mat.HasProperty("_ScrollSpeed")) mat.SetVector("_ScrollSpeed", new Vector4(scrollSpeed.x, scrollSpeed.y, 0f, 0f));
            if (mat.HasProperty("_PulseSpeed")) mat.SetFloat("_PulseSpeed", pulseSpeed);
            if (mat.HasProperty("_BlendSrc")) mat.SetFloat("_BlendSrc", (float)BlendMode.SrcAlpha);
            if (mat.HasProperty("_BlendDst")) mat.SetFloat("_BlendDst", (float)(additive ? BlendMode.One : BlendMode.OneMinusSrcAlpha));
            return mat;
        }

        public static void ConfigureRenderer(ParticleSystemRenderer psr, Material mat, VFXImportanceTier tier, float maxParticleSize = 0.35f)
        {
            if (psr == null) return;
            if (mat != null) psr.sharedMaterial = mat;
            psr.sortingOrder = (int)tier;
            psr.maxParticleSize = maxParticleSize;
            psr.shadowCastingMode = ShadowCastingMode.Off;
            psr.receiveShadows = false;
            psr.allowRoll = false;
        }

        public static AnimationCurve CreateEaseOutPopCurve(float peak = 1.15f, float end = 0.0f)
        {
            return new AnimationCurve(
                new Keyframe(0f, 0.15f, 0f, 6.5f),
                new Keyframe(0.18f, peak, 1.2f, -0.8f),
                new Keyframe(0.75f, peak * 0.72f, -0.6f, -1.6f),
                new Keyframe(1f, end, -2.8f, 0f)
            );
        }

        public static AnimationCurve CreateSoftWispSizeCurve(float start = 0.55f, float end = 1.45f)
        {
            return new AnimationCurve(
                new Keyframe(0f, start, 0f, 1.8f),
                new Keyframe(0.45f, Mathf.Lerp(start, end, 0.7f), 0.7f, 0.5f),
                new Keyframe(1f, end, 0.1f, 0f)
            );
        }

        public static Gradient CreateCleanTailAlphaGradient(Color startCol, Color endCol, float peakAlpha = 1f)
        {
            Gradient g = new Gradient();
            g.SetKeys(
                new[] { new GradientColorKey(startCol, 0f), new GradientColorKey(endCol, 1f) },
                new[]
                {
                    new GradientAlphaKey(0f, 0f),
                    new GradientAlphaKey(peakAlpha, 0.12f),
                    new GradientAlphaKey(peakAlpha * 0.85f, 0.55f),
                    new GradientAlphaKey(0f, 1f)
                });
            return g;
        }

        private static Texture2D CreateBlankTex(string name, int size)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = name,
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            return tex;
        }

        private static Texture2D BuildSoftGlowTex()
        {
            const int size = 64;
            Texture2D tex = CreateBlankTex("VFX_SoftGlow", size);
            Color[] px = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float u = (x + 0.5f) / size * 2f - 1f;
                    float v = (y + 0.5f) / size * 2f - 1f;
                    float r = Mathf.Sqrt(u * u + v * v);
                    float a = Mathf.Clamp01(1f - r);
                    a = a * a * (3f - 2f * a);
                    px[y * size + x] = new Color(1f, 1f, 1f, a);
                }
            }
            tex.SetPixels(px);
            tex.Apply(false, true);
            return tex;
        }

        private static Texture2D BuildHeartTex()
        {
            const int size = 64;
            Texture2D tex = CreateBlankTex("VFX_Heart", size);
            Color[] px = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float pxX = ((x + 0.5f) / size * 2f - 1f) * 1.22f;
                    float pxY = ((y + 0.5f) / size * 2f - 1f) * 1.22f + 0.16f;
                    float ax = Mathf.Abs(pxX);
                    float eq = pxX * pxX + Mathf.Pow(pxY - Mathf.Pow(ax, 0.65f) * 0.72f, 2f) - 0.55f;
                    float a = Mathf.Clamp01(1f - Mathf.SmoothStep(-0.08f, 0.12f, eq));
                    float highlight = Mathf.Clamp01(1f - Vector2.Distance(new Vector2(pxX, pxY), new Vector2(-0.28f, 0.28f)) * 2.2f);
                    float lum = Mathf.Lerp(0.92f, 1f, highlight);
                    px[y * size + x] = new Color(lum, lum, lum, a);
                }
            }
            tex.SetPixels(px);
            tex.Apply(false, true);
            return tex;
        }

        private static Texture2D BuildStarTex()
        {
            const int size = 64;
            Texture2D tex = CreateBlankTex("VFX_StarSparkle", size);
            Color[] px = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float u = Mathf.Abs((x + 0.5f) / size * 2f - 1f);
                    float v = Mathf.Abs((y + 0.5f) / size * 2f - 1f);
                    float cross = Mathf.Max(
                        Mathf.Clamp01(1f - u * 5.2f) * Mathf.Clamp01(1f - v * 1.15f),
                        Mathf.Clamp01(1f - v * 5.2f) * Mathf.Clamp01(1f - u * 1.15f));
                    float core = Mathf.Clamp01(1f - Mathf.Sqrt(u * u + v * v) * 2.6f);
                    float a = Mathf.Clamp01(cross + core * core);
                    px[y * size + x] = new Color(1f, 1f, 1f, a);
                }
            }
            tex.SetPixels(px);
            tex.Apply(false, true);
            return tex;
        }

        private static Texture2D BuildSakuraTex()
        {
            const int size = 64;
            Texture2D tex = CreateBlankTex("VFX_SakuraPetal", size);
            Color[] px = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float u = (x + 0.5f) / size * 2f - 1f;
                    float v = (y + 0.5f) / size * 2f - 1f;
                    float width = Mathf.Lerp(0.28f, 0.72f, Mathf.Clamp01((v + 0.85f) * 0.58f));
                    float oval = (u * u) / (width * width) + (v * v) / 0.76f;
                    float notch = v > 0.35f ? Mathf.Clamp01(1f - Mathf.Abs(u) * 4.5f) * 0.35f : 0f;
                    float a = Mathf.Clamp01(1f - Mathf.SmoothStep(0.75f, 1.0f, oval + notch));
                    px[y * size + x] = new Color(1f, Mathf.Lerp(0.88f, 1f, (v + 1f) * 0.5f), 0.96f, a);
                }
            }
            tex.SetPixels(px);
            tex.Apply(false, true);
            return tex;
        }

        private static Texture2D BuildSoftPuffTex()
        {
            const int size = 64;
            Texture2D tex = CreateBlankTex("VFX_SoftPuff", size);
            Color[] px = new Color[size * size];
            Vector2[] lobes =
            {
                new Vector2(0f, 0f),
                new Vector2(-0.24f, 0.14f),
                new Vector2(0.24f, 0.10f),
                new Vector2(0f, -0.22f)
            };
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float u = (x + 0.5f) / size * 2f - 1f;
                    float v = (y + 0.5f) / size * 2f - 1f;
                    float maxA = 0f;
                    for (int i = 0; i < lobes.Length; i++)
                    {
                        float d = Vector2.Distance(new Vector2(u, v), lobes[i]) / 0.68f;
                        float a = Mathf.Clamp01(1f - d);
                        maxA = Mathf.Max(maxA, a * a);
                    }
                    px[y * size + x] = new Color(1f, 1f, 1f, maxA * 0.85f);
                }
            }
            tex.SetPixels(px);
            tex.Apply(false, true);
            return tex;
        }

        private static Texture2D BuildConfettiTex()
        {
            const int size = 32;
            Texture2D tex = CreateBlankTex("VFX_Confetti", size);
            Color[] px = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float u = Mathf.Abs((x + 0.5f) / size * 2f - 1f);
                    float v = Mathf.Abs((y + 0.5f) / size * 2f - 1f);
                    float a = (u < 0.65f && v < 0.88f) ? 1f : 0f;
                    px[y * size + x] = new Color(1f, 1f, 1f, a);
                }
            }
            tex.SetPixels(px);
            tex.Apply(false, true);
            return tex;
        }

        private static Texture2D BuildScrollStreakTex()
        {
            const int size = 64;
            Texture2D tex = CreateBlankTex("VFX_ScrollStreak", size);
            tex.wrapMode = TextureWrapMode.Repeat;
            Color[] px = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float u = (x + 0.5f) / size;
                    float streak = 0.55f
                        + 0.25f * Mathf.Sin(u * Mathf.PI * 6f)
                        + 0.20f * Mathf.Cos(u * Mathf.PI * 10f);
                    px[y * size + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(streak));
                }
            }
            tex.SetPixels(px);
            tex.Apply(false, true);
            return tex;
        }

        private static Mesh BuildRingMesh(float innerR, float outerR, int segments)
        {
            Mesh m = new Mesh { name = "VFX_RingMesh" };
            int vCount = (segments + 1) * 2;
            Vector3[] verts = new Vector3[vCount];
            Vector2[] uvs = new Vector2[vCount];
            int[] tris = new int[segments * 6];

            for (int i = 0; i <= segments; i++)
            {
                float t = (float)i / segments;
                float ang = t * Mathf.PI * 2f;
                float c = Mathf.Cos(ang);
                float s = Mathf.Sin(ang);

                int idx = i * 2;
                verts[idx] = new Vector3(c * innerR, 0f, s * innerR);
                verts[idx + 1] = new Vector3(c * outerR, 0f, s * outerR);
                uvs[idx] = new Vector2(t, 0f);
                uvs[idx + 1] = new Vector2(t, 1f);

                if (i < segments)
                {
                    int ti = i * 6;
                    tris[ti] = idx;
                    tris[ti + 1] = idx + 1;
                    tris[ti + 2] = idx + 2;
                    tris[ti + 3] = idx + 1;
                    tris[ti + 4] = idx + 3;
                    tris[ti + 5] = idx + 2;
                }
            }

            m.vertices = verts;
            m.uv = uvs;
            m.triangles = tris;
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }

        private static Mesh BuildSunbeamConeMesh(float topR, float bottomR, float height, int segments)
        {
            Mesh m = new Mesh { name = "VFX_SunbeamConeMesh" };
            int vCount = (segments + 1) * 2;
            Vector3[] verts = new Vector3[vCount];
            Vector2[] uvs = new Vector2[vCount];
            Color[] colors = new Color[vCount];
            int[] tris = new int[segments * 6];

            for (int i = 0; i <= segments; i++)
            {
                float t = (float)i / segments;
                float ang = t * Mathf.PI * 2f;
                float c = Mathf.Cos(ang);
                float s = Mathf.Sin(ang);

                int idx = i * 2;
                verts[idx] = new Vector3(c * topR, height * 0.5f, s * topR);
                verts[idx + 1] = new Vector3(c * bottomR, -height * 0.5f, s * bottomR);
                uvs[idx] = new Vector2(t, 1f);
                uvs[idx + 1] = new Vector2(t, 0f);
                colors[idx] = new Color(1f, 1f, 1f, 0.75f);
                colors[idx + 1] = new Color(1f, 1f, 1f, 0.05f);

                if (i < segments)
                {
                    int ti = i * 6;
                    tris[ti] = idx;
                    tris[ti + 1] = idx + 2;
                    tris[ti + 2] = idx + 1;
                    tris[ti + 3] = idx + 1;
                    tris[ti + 4] = idx + 2;
                    tris[ti + 5] = idx + 3;
                }
            }

            m.vertices = verts;
            m.uv = uvs;
            m.colors = colors;
            m.triangles = tris;
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }
    }
}
