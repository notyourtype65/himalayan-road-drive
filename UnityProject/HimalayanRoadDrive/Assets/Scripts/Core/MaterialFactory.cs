using UnityEngine;

namespace HimalayanRoadDrive
{
    /// <summary>
    /// Creates Built-in Standard (or URP Lit fallback) materials and procedural Texture2D maps
    /// using zero external image files so the project opens with zero pink shaders.
    /// </summary>
    public static class MaterialFactory
    {
        private static Shader _cachedShader;

        public static Shader GetLitShader()
        {
            if (_cachedShader != null) return _cachedShader;
            _cachedShader = Shader.Find("Universal Render Pipeline/Lit");
            if (_cachedShader == null) _cachedShader = Shader.Find("Standard");
            if (_cachedShader == null) _cachedShader = Shader.Find("Diffuse");
            return _cachedShader;
        }

        public static Material CreateLit(string name, Color color, float smoothness = 0.25f, float metallic = 0.0f)
        {
            var mat = new Material(GetLitShader()) { name = name };
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
            if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", smoothness);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);
            return mat;
        }

        public static Material CreateEmissive(string name, Color baseColor, Color emissiveColor, float intensity = 1.5f)
        {
            var mat = CreateLit(name, baseColor, 0.35f, 0.1f);
            mat.EnableKeyword("_EMISSION");
            if (mat.HasProperty("_EmissionColor"))
                mat.SetColor("_EmissionColor", emissiveColor * intensity);
            return mat;
        }

        public static Material CreateGlass(string name, Color tint, float smoothness = 0.92f)
        {
            var mat = CreateLit(name, tint, smoothness, 0.15f);
            mat.SetFloat("_Mode", 3f);
            mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            mat.SetInt("_ZWrite", 0);
            mat.DisableKeyword("_ALPHATEST_ON");
            mat.EnableKeyword("_ALPHABLEND_ON");
            mat.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            mat.renderQueue = 3000;
            return mat;
        }

        public static void SetEmission(Material mat, Color color, float intensity)
        {
            if (mat == null) return;
            if (intensity > 0.01f) mat.EnableKeyword("_EMISSION");
            else mat.DisableKeyword("_EMISSION");
            if (mat.HasProperty("_EmissionColor"))
                mat.SetColor("_EmissionColor", color * intensity);
        }

        public static void SetSmoothness(Material mat, float smoothness)
        {
            if (mat == null) return;
            if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", smoothness);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
        }

        public static Texture2D CreateAsphaltTexture(int width = 512, int height = 512)
        {
            var tex = new Texture2D(width, height, TextureFormat.RGBA32, true)
            {
                wrapMode = TextureWrapMode.Repeat,
                filterMode = FilterMode.Bilinear,
                anisoLevel = 8
            };

            var pixels = new Color32[width * height];
            var rng = new System.Random(4209);

            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    float u = (float)x / width;
                    float v = (float)y / height;

                    // Subtle tarmac aggregate noise + damp wheel wear darker bands
                    float grain = (float)(rng.NextDouble() * 0.08 - 0.04);
                    float edgeSnow = Mathf.SmoothStep(0.0f, 1.0f, Mathf.InverseLerp(0.84f, 0.98f, Mathf.Abs(u - 0.5f) * 2.0f));
                    float wheelWear = (Mathf.Abs(u - 0.28f) < 0.09f || Mathf.Abs(u - 0.72f) < 0.09f) ? -0.045f : 0f;

                    float lum = Mathf.Clamp01(0.24f + grain + wheelWear);
                    Color c = new Color(lum, lum * 1.01f, lum * 1.04f, 1f);

                    // Crisp white outer shoulder lines
                    if ((u > 0.055f && u < 0.075f) || (u > 0.925f && u < 0.945f))
                        c = new Color(0.88f, 0.89f, 0.90f, 1f);

                    // Dashed amber center divider line (India NH-5 style)
                    if (Mathf.Abs(u - 0.5f) < 0.012f && (v % 0.25f) < 0.13f)
                        c = new Color(0.95f, 0.74f, 0.15f, 1f);

                    // Light Himalayan shoulder snow dust
                    c = Color.Lerp(c, new Color(0.84f, 0.88f, 0.93f, 1f), edgeSnow * 0.75f);

                    pixels[y * width + x] = c;
                }
            }

            tex.SetPixels32(pixels);
            tex.Apply(true);
            return tex;
        }

        public static Texture2D CreateHazardStripeTexture(int size = 128)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, true)
            {
                wrapMode = TextureWrapMode.Repeat
            };
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    bool yellow = (((x + y) / 24) % 2) == 0;
                    pixels[y * size + x] = yellow
                        ? new Color32(238, 194, 24, 255)
                        : new Color32(22, 24, 28, 255);
                }
            }
            tex.SetPixels32(pixels);
            tex.Apply(true);
            return tex;
        }

        public static Font GetDefaultFont()
        {
            Font f = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (f == null) f = Resources.GetBuiltinResource<Font>("Arial.ttf");
            return f;
        }
    }
}
