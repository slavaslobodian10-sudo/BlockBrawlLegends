using System.Collections.Generic;
using UnityEngine;

namespace BlockBrawl
{
    /// <summary>Pooled cube particles, flying body-part debris, ground telegraphs and beams.</summary>
    public class FX : MonoBehaviour
    {
        public static FX I;
        const int Max = 500;
        Transform[] parts; Renderer[] rends; Vector3[] vel; float[] life, maxLife, size, grav; Vector3[] spin;
        int cursor;
        readonly List<Debris> debris = new List<Debris>();
        readonly List<Temp> temps = new List<Temp>();
        Transform root;

        class Debris { public Transform t; public Vector3 v, spin; public float life; public Vector3 s0; }
        class Temp { public Transform t; public float life, max; public Vector3 s0, s1; public bool fadeY; }

        public static void Init(GameObject host)
        {
            I = host.AddComponent<FX>();
            I.Build();
        }

        void Build()
        {
            root = new GameObject("FX").transform;
            DontDestroyOnLoad(root.gameObject);
            parts = new Transform[Max]; rends = new Renderer[Max]; vel = new Vector3[Max]; life = new float[Max]; maxLife = new float[Max];
            size = new float[Max]; grav = new float[Max]; spin = new Vector3[Max];
            for (int i = 0; i < Max; i++)
            {
                var g = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Destroy(g.GetComponent<Collider>());
                g.transform.SetParent(root);
                g.SetActive(false);
                var r = g.GetComponent<Renderer>();
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                r.receiveShadows = false;
                parts[i] = g.transform; rends[i] = r;
            }
        }

        static float Mult => Save.D.settings.particles ? 1f : 0.35f;

        public static void Burst(Vector3 pos, Color c, int count, float speed, float sz = 0.18f, float lifeT = 0.6f, float gravity = 14f, float glow = 2.5f, bool upward = false)
        {
            if (I == null) return;
            count = Mathf.Max(1, Mathf.RoundToInt(count * Mult));
            var m = Mats.Glow(c, glow);
            for (int k = 0; k < count; k++)
            {
                Vector3 d = Random.onUnitSphere;
                if (upward) d.y = Mathf.Abs(d.y) + 0.4f;
                I.Emit(pos, d * speed * Random.Range(0.4f, 1f), sz * Random.Range(0.6f, 1.3f), lifeT * Random.Range(0.6f, 1.2f), gravity, m);
            }
        }

        public static void Ring(Vector3 pos, Color c, float radius, int count, float speed = 10f, float sz = 0.25f)
        {
            if (I == null) return;
            count = Mathf.Max(4, Mathf.RoundToInt(count * Mult));
            var m = Mats.Glow(c, 3f);
            for (int k = 0; k < count; k++)
            {
                float a = k / (float)count * Mathf.PI * 2f;
                Vector3 d = new Vector3(Mathf.Cos(a), 0.15f, Mathf.Sin(a));
                I.Emit(pos + d * radius * 0.15f + Vector3.up * 0.2f, d * speed, sz, 0.45f, 2f, m);
            }
        }

        public static void Trail(Vector3 pos, Color c, float sz = 0.2f)
        {
            if (I == null || Random.value > Mult) return;
            I.Emit(pos + Random.insideUnitSphere * 0.2f, Random.insideUnitSphere * 0.6f, sz, 0.35f, -1f, Mats.Glow(c, 3f));
        }

        void Emit(Vector3 p, Vector3 v, float s, float l, float g, Material m)
        {
            int i = cursor; cursor = (cursor + 1) % Max;
            parts[i].gameObject.SetActive(true);
            parts[i].position = p;
            parts[i].rotation = Random.rotation;
            parts[i].localScale = Vector3.one * s;
            rends[i].sharedMaterial = m;
            vel[i] = v; life[i] = l; maxLife[i] = l; size[i] = s; grav[i] = g;
            spin[i] = Random.insideUnitSphere * 720f;
        }

        /// <summary>Detach the renderers of a model and throw them around (blocky "oof" break-apart).</summary>
        public static void Shatter(Transform modelRoot, Vector3 force)
        {
            if (I == null) return;
            var rs = modelRoot.GetComponentsInChildren<Renderer>();
            Vector3 c = modelRoot.position + Vector3.up;
            foreach (var r in rs)
            {
                var t = r.transform;
                t.SetParent(I.root, true);
                var d = new Debris { t = t, life = 2.2f + Random.value * 0.6f, s0 = t.localScale };
                Vector3 outDir = (t.position - c); outDir.y = Mathf.Abs(outDir.y) + 0.5f;
                d.v = outDir.normalized * Random.Range(4f, 9f) + force + Vector3.up * Random.Range(3f, 7f);
                d.spin = Random.insideUnitSphere * 600f;
                I.debris.Add(d);
            }
        }

        /// <summary>A flat disc on the ground that grows (attack warning). Returns its object so callers can cancel.</summary>
        public static GameObject Telegraph(Vector3 pos, float radius, float time, Color c)
        {
            var g = new GameObject("Telegraph");
            g.transform.position = new Vector3(pos.x, pos.y + 0.04f, pos.z);
            var outer = Disc(g.transform, radius, 0f, c * 0.6f, 1.2f);
            var inner = Disc(g.transform, radius, 0.02f, c, 2.5f);
            inner.localScale = new Vector3(0.01f, 0.01f, 0.01f);
            I.temps.Add(new Temp { t = inner, life = time, max = time, s0 = new Vector3(0.01f, 0.01f, 0.01f), s1 = new Vector3(radius * 2f, 0.01f, radius * 2f) });
            Destroy(g, time + 0.05f);
            return g;
        }

        static Transform Disc(Transform parent, float radius, float y, Color c, float glow)
        {
            var d = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Destroy(d.GetComponent<Collider>());
            d.transform.SetParent(parent, false);
            d.transform.localPosition = new Vector3(0, y, 0);
            d.transform.localScale = new Vector3(radius * 2f, 0.01f, radius * 2f);
            var r = d.GetComponent<Renderer>();
            r.sharedMaterial = Mats.Glow(c, glow);
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return d.transform;
        }

        /// <summary>Glowing stretched cube between two points, e.g. lightning.</summary>
        public static void Beam(Vector3 a, Vector3 b, Color c, float width = 0.18f, float time = 0.25f)
        {
            var g = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(g.GetComponent<Collider>());
            g.GetComponent<Renderer>().sharedMaterial = Mats.Glow(c, 5f);
            g.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            g.transform.position = (a + b) * 0.5f;
            g.transform.rotation = Quaternion.LookRotation((b - a).normalized + new Vector3(0.0001f, 0, 0));
            Vector3 s = new Vector3(width, width, Vector3.Distance(a, b));
            g.transform.localScale = s;
            I.temps.Add(new Temp { t = g.transform, life = time, max = time, s0 = s, s1 = new Vector3(0, 0, s.z) });
            Destroy(g, time + 0.02f);
        }

        /// <summary>Expanding shell (sphere) used for explosions and rage activation.</summary>
        public static void Shell(Vector3 pos, Color c, float radius, float time = 0.35f)
        {
            var g = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Destroy(g.GetComponent<Collider>());
            var r = g.GetComponent<Renderer>();
            r.sharedMaterial = Mats.Glow(c, 2.5f);
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            g.transform.position = pos;
            I.temps.Add(new Temp { t = g.transform, life = time, max = time, s0 = Vector3.one * 0.3f, s1 = Vector3.one * radius * 2f, fadeY = true });
            Destroy(g, time + 0.02f);
        }

        void Update()
        {
            float dt = Time.deltaTime;
            for (int i = 0; i < Max; i++)
            {
                if (life[i] <= 0) continue;
                life[i] -= dt;
                if (life[i] <= 0) { parts[i].gameObject.SetActive(false); continue; }
                vel[i].y -= grav[i] * dt;
                vel[i] *= 1f - 1.5f * dt;
                var t = parts[i];
                Vector3 p = t.position + vel[i] * dt;
                if (p.y < 0.05f && grav[i] > 0) { p.y = 0.05f; vel[i].y *= -0.4f; vel[i].x *= 0.7f; vel[i].z *= 0.7f; }
                t.position = p;
                t.Rotate(spin[i] * dt);
                t.localScale = Vector3.one * size[i] * Mathf.Clamp01(life[i] / maxLife[i] * 2f);
            }
            for (int i = debris.Count - 1; i >= 0; i--)
            {
                var d = debris[i];
                if (d.t == null) { debris.RemoveAt(i); continue; }
                d.life -= dt;
                d.v.y -= 25f * dt;
                Vector3 p = d.t.position + d.v * dt;
                if (p.y < 0.15f) { p.y = 0.15f; d.v.y *= -0.35f; d.v.x *= 0.75f; d.v.z *= 0.75f; d.spin *= 0.7f; }
                d.t.position = p;
                d.t.Rotate(d.spin * dt, Space.World);
                if (d.life < 0.5f) d.t.localScale = d.s0 * Mathf.Clamp01(d.life / 0.5f);
                if (d.life <= 0) { Destroy(d.t.gameObject); debris.RemoveAt(i); }
            }
            for (int i = temps.Count - 1; i >= 0; i--)
            {
                var tp = temps[i];
                if (tp.t == null) { temps.RemoveAt(i); continue; }
                tp.life -= dt;
                float k = 1f - Mathf.Clamp01(tp.life / tp.max);
                if (tp.fadeY) k = 1f - (1f - k) * (1f - k);
                tp.t.localScale = Vector3.Lerp(tp.s0, tp.s1, k);
                if (tp.life <= 0) temps.RemoveAt(i);
            }
        }

        public static void ClearAll()
        {
            if (I == null) return;
            foreach (var d in I.debris) if (d.t != null) Destroy(d.t.gameObject);
            I.debris.Clear();
            for (int i = 0; i < Max; i++) { I.life[i] = 0; I.parts[i].gameObject.SetActive(false); }
        }
    }
}
