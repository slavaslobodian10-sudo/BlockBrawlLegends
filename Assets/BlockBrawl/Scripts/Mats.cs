using System.Collections.Generic;
using UnityEngine;

namespace BlockBrawl
{
    /// <summary>Creates and caches URP Lit materials by color. The base material lives in Resources so builds keep the shader.</summary>
    public static class Mats
    {
        static Material litBase;
        static readonly Dictionary<string, Material> cache = new Dictionary<string, Material>();
        static Material white;

        static Material Base()
        {
            if (litBase != null) return litBase;
            litBase = Resources.Load<Material>("BB_Lit");
            if (litBase == null)
            {
                Shader s = Shader.Find("Universal Render Pipeline/Lit");
                if (s == null) s = Shader.Find("Standard");
                litBase = new Material(s);
            }
            return litBase;
        }

        public static Material Lit(Color c, float emission = 0f, float smooth = 0.25f, float metal = 0f)
        {
            string key = ColorUtility.ToHtmlStringRGB(c) + "_" + emission.ToString("0.00") + "_" + smooth.ToString("0.00") + "_" + metal.ToString("0.00");
            if (cache.TryGetValue(key, out var m) && m != null) return m;
            m = new Material(Base());
            m.name = "BB_" + key;
            m.SetColor("_BaseColor", c);
            m.SetColor("_Color", c);
            m.SetFloat("_Smoothness", smooth);
            m.SetFloat("_Glossiness", smooth);
            m.SetFloat("_Metallic", metal);
            if (emission > 0f)
            {
                m.EnableKeyword("_EMISSION");
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
                m.SetColor("_EmissionColor", c * (emission * 0.5f)); // tuned so ACES + bloom keep colors saturated
            }
            else
            {
                m.DisableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", Color.black);
            }
            cache[key] = m;
            return m;
        }

        public static Material Glow(Color c, float intensity = 2f) => Lit(c, intensity, 0.5f, 0f);

        public static Material White
        {
            get
            {
                if (white == null) white = Lit(Color.white, 2.2f, 0f, 0f);
                return white;
            }
        }

        static Material sky;
        /// <summary>Gradient skybox (panoramic shader, generated texture), optional stars.</summary>
        public static Material Sky(Color top, Color horizon, Color ground, bool stars)
        {
            if (sky == null)
            {
                var res = Resources.Load<Material>("BB_Sky");
                if (res != null) sky = new Material(res);
                else
                {
                    Shader s = Shader.Find("Skybox/Panoramic");
                    sky = s != null ? new Material(s) : null;
                }
            }
            if (sky == null) return null;
            int w = stars ? 1024 : 4, h = 256;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.wrapModeU = TextureWrapMode.Repeat; tex.wrapModeV = TextureWrapMode.Clamp;
            var px = new Color[w * h];
            var rnd = new System.Random(7);
            for (int y = 0; y < h; y++)
            {
                float v = y / (float)(h - 1);           // 0 bottom .. 1 top
                float e = (v - 0.5f) * 2f;              // -1..1 elevation
                Color c;
                if (e >= 0) c = Color.Lerp(horizon, top, Mathf.Pow(e, 0.55f));
                else c = Color.Lerp(horizon, ground, Mathf.Clamp01(-e * 4f));
                for (int x = 0; x < w; x++) px[y * w + x] = c;
            }
            if (stars)
            {
                for (int i = 0; i < 900; i++)
                {
                    int x = rnd.Next(w), y = h / 2 + 8 + rnd.Next(h / 2 - 8);
                    float b = 0.4f + (float)rnd.NextDouble() * 0.6f;
                    px[y * w + x] = Color.Lerp(px[y * w + x], Color.white, b);
                }
            }
            tex.SetPixels(px); tex.Apply();
            sky.SetTexture("_MainTex", tex);
            sky.SetFloat("_Mapping", 1f);        // latitude-longitude
            sky.SetFloat("_ImageType", 0f);      // 360
            sky.SetFloat("_Exposure", 1f);
            sky.SetColor("_Tint", new Color(.5f, .5f, .5f, .5f));
            return sky;
        }
    }
}
