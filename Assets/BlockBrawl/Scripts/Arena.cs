using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace BlockBrawl
{
    /// <summary>Builds one of the five themed arenas out of blocks, plus lighting, fog and sky.</summary>
    public class Arena : MonoBehaviour
    {
        public const float Half = 28f;
        public int built = -1;
        Transform root;
        readonly List<Transform> spinners = new List<Transform>();
        readonly List<Transform> floaters = new List<Transform>();
        readonly List<Vector3> floaterBase = new List<Vector3>();
        readonly List<JumpPad> pads = new List<JumpPad>();
        ParticleSnow snow;

        class JumpPad { public Vector3 pos; public Transform top; public float cd; }
        class ParticleSnow { public Transform[] flakes; }

        public Vector3[] SpawnPoints()
        {
            var pts = new Vector3[10];
            for (int i = 0; i < pts.Length; i++)
            {
                float a = i / (float)pts.Length * Mathf.PI * 2f + 0.3f;
                pts[i] = new Vector3(Mathf.Cos(a) * 22f, 0.5f, Mathf.Sin(a) * 22f);
            }
            return pts;
        }

        public void Build(int w)
        {
            if (built == w && root != null) return;
            if (root != null) Destroy(root.gameObject);
            spinners.Clear(); floaters.Clear(); floaterBase.Clear(); pads.Clear(); snow = null;
            built = w;
            var th = Themes.All[w];
            root = new GameObject("Arena_" + th.name).transform;
            var rnd = new System.Random(100 + w);

            // ── lighting & atmosphere
            var g = Game.I;
            g.sun.color = th.sun;
            g.sun.intensity = th.sunIntensity;
            g.sun.transform.rotation = Quaternion.Euler(48f, -35f + w * 25f, 0);
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = th.ambientSky;
            RenderSettings.ambientEquatorColor = Color.Lerp(th.ambientSky, th.ambientGround, 0.5f);
            RenderSettings.ambientGroundColor = th.ambientGround;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = th.fog;
            RenderSettings.fogDensity = th.fogDensity;
            var sky = Mats.Sky(th.skyTop, th.skyHorizon, th.fog, w >= 3);
            if (sky != null) { RenderSettings.skybox = sky; g.cam.clearFlags = CameraClearFlags.Skybox; }
            else { g.cam.clearFlags = CameraClearFlags.SolidColor; g.cam.backgroundColor = th.skyHorizon; }
            DynamicGI.UpdateEnvironment();

            // ── floor tiles (top surface at y = 0)
            int tiles = 14; float ts = Half * 2f / tiles;
            var floor = new GameObject("Floor").transform; floor.SetParent(root);
            for (int x = 0; x < tiles; x++)
                for (int z = 0; z < tiles; z++)
                {
                    bool alt = (x + z) % 2 == 0;
                    Color c = alt ? th.ground1 : th.ground2;
                    c *= 0.94f + (float)rnd.NextDouble() * 0.1f; c.a = 1;
                    float px = -Half + ts * (x + 0.5f), pz = -Half + ts * (z + 0.5f);
                    Block(floor, new Vector3(px, -1f, pz), new Vector3(ts, 2f, ts), c, 0, th.snow ? 0.5f : 0.15f);
                }
            if (th.neonGrid)
                for (int i = 0; i <= tiles; i++)
                {
                    float p = -Half + i * ts;
                    Color lc = i % 2 == 0 ? th.accent : new Color(.2f, .8f, 1f);
                    Deco(floor, new Vector3(p, 0.01f, 0), new Vector3(0.08f, 0.03f, Half * 2f), lc, 3f);
                    Deco(floor, new Vector3(0, 0.01f, p), new Vector3(Half * 2f, 0.03f, 0.08f), lc, 3f);
                }
            if (th.lavaFloor)
                for (int i = 0; i < 26; i++)
                {
                    Vector3 p = new Vector3(Rf(rnd, -Half + 2, Half - 2), 0.01f, Rf(rnd, -Half + 2, Half - 2));
                    Deco(floor, p, new Vector3(Rf(rnd, 2f, 6f), 0.03f, 0.18f), th.accent, 3f, new Vector3(0, Rf(rnd, 0, 180), 0));
                }

            // ── outer ring ground (below / around arena)
            Color outer = Color.Lerp(th.ground2, th.edge, 0.5f);
            if (th.lavaFloor)
            {
                Deco(root, new Vector3(0, -2.5f, 0), new Vector3(400, 1, 400), th.accent, 2.2f);
                Block(root, new Vector3(0, -2.2f, 0), new Vector3(Half * 2 + 6, 2.2f, Half * 2 + 6), th.edge);
            }
            else Block(root, new Vector3(0, -1.6f, 0), new Vector3(400, 1, 400), outer * 0.85f);

            // ── border walls
            for (int side = 0; side < 4; side++)
            {
                for (int i = 0; i < tiles; i++)
                {
                    float p = -Half + ts * (i + 0.5f);
                    float h = 1.2f + (i % 3 == 0 ? 0.6f : 0f);
                    Vector3 pos = side switch
                    {
                        0 => new Vector3(p, h / 2, Half + 0.75f),
                        1 => new Vector3(p, h / 2, -Half - 0.75f),
                        2 => new Vector3(Half + 0.75f, h / 2, p),
                        _ => new Vector3(-Half - 0.75f, h / 2, p),
                    };
                    Vector3 size = side < 2 ? new Vector3(ts, h, 1.5f) : new Vector3(1.5f, h, ts);
                    Block(root, pos, size, i % 2 == 0 ? th.edge : th.edge * 0.85f);
                    if (i % 3 == 0) Deco(root, pos + Vector3.up * (h / 2 + 0.08f), new Vector3(size.x * 0.7f, 0.12f, size.z * 0.7f), th.accent, Mathf.Max(0.5f, th.accentGlow));
                }
                // invisible tall walls
                var wall = new GameObject("Bound").AddComponent<BoxCollider>();
                wall.transform.SetParent(root);
                wall.transform.position = side switch { 0 => new Vector3(0, 10, Half + 1), 1 => new Vector3(0, 10, -Half - 1), 2 => new Vector3(Half + 1, 10, 0), _ => new Vector3(-Half - 1, 10, 0) };
                wall.size = side < 2 ? new Vector3(Half * 2 + 4, 24, 2) : new Vector3(2, 24, Half * 2 + 4);
            }
            // corner towers
            for (int c = 0; c < 4; c++)
            {
                float sx = c % 2 == 0 ? 1 : -1, sz = c < 2 ? 1 : -1;
                Vector3 p = new Vector3(sx * (Half + 1), 0, sz * (Half + 1));
                Block(root, p + Vector3.up * 2.5f, new Vector3(3, 5, 3), th.edge * 0.8f);
                Deco(root, p + Vector3.up * 5.3f, new Vector3(2.2f, 0.6f, 2.2f), th.accent, Mathf.Max(1f, th.accentGlow));
                var l = new GameObject("TowerLight").AddComponent<Light>();
                l.transform.SetParent(root); l.transform.position = p + Vector3.up * 6.5f;
                l.type = LightType.Point; l.color = th.accent; l.range = 16; l.intensity = th.accentGlow > 0 ? 6 : 2; l.shadows = LightShadows.None;
            }

            // ── platforms (jumpable, 2m high) with steps
            for (int i = 0; i < 4; i++)
            {
                float a = i * Mathf.PI * 0.5f + Mathf.PI * 0.25f;
                Vector3 c = new Vector3(Mathf.Cos(a) * 14f, 0, Mathf.Sin(a) * 14f);
                Block(root, c + Vector3.up * 1f, new Vector3(6, 2, 6), th.edge);
                Block(root, c + Vector3.up * 2.05f, new Vector3(6.2f, 0.12f, 6.2f), th.ground1 * 1.08f);
                Deco(root, c + Vector3.up * 2.14f, new Vector3(1.2f, 0.05f, 1.2f), th.accent, Mathf.Max(1f, th.accentGlow));
                Vector3 inward = -c.normalized;
                Block(root, c + inward * 3.9f + Vector3.up * 0.5f, new Vector3(1.8f, 1f, 1.8f), th.edge * 0.9f);
            }
            // ── jump pads
            for (int i = 0; i < 4; i++)
            {
                float a = i * Mathf.PI * 0.5f;
                Vector3 p = new Vector3(Mathf.Cos(a) * 20f, 0, Mathf.Sin(a) * 20f);
                Block(root, p + Vector3.up * 0.1f, new Vector3(2.4f, 0.2f, 2.4f), new Color(.2f, .2f, .25f));
                var top = Deco(root, p + Vector3.up * 0.25f, new Vector3(1.8f, 0.1f, 1.8f), new Color(.3f, 1f, .9f), 3f);
                pads.Add(new JumpPad { pos = p, top = top });
            }

            // ── props outside the arena
            var props = new GameObject("Props").transform; props.SetParent(root);
            for (int i = 0; i < 70; i++)
            {
                float a = Rf(rnd, 0, Mathf.PI * 2f), r = Rf(rnd, Half + 5f, 75f);
                Vector3 p = new Vector3(Mathf.Cos(a) * r, -1.1f, Mathf.Sin(a) * r);
                if (th.lavaFloor) p.y = -2f;
                MakeProp(props, th, p, rnd, r);
            }
            // distant mountains / skyline
            for (int i = 0; i < 26; i++)
            {
                float a = i / 26f * Mathf.PI * 2f + Rf(rnd, 0, 0.2f);
                float r = Rf(rnd, 110f, 150f);
                float h = Rf(rnd, 20f, 55f);
                Vector3 p = new Vector3(Mathf.Cos(a) * r, h / 2f - 2f, Mathf.Sin(a) * r);
                Color mc = th.props == Prop.NeonTowers ? new Color(.06f, .05f, .1f) : Color.Lerp(th.edge, th.fog, 0.45f);
                var t = Block(root, p, new Vector3(Rf(rnd, 18f, 35f), h, Rf(rnd, 18f, 35f)), mc);
                t.rotation = Quaternion.Euler(0, Rf(rnd, 0, 90), 0);
                if (th.props == Prop.NeonTowers)
                    for (int k = 0; k < 4; k++)
                        Deco(root, p + new Vector3(0, -h / 2 + Rf(rnd, 3, h), 0), new Vector3(t.localScale.x * 1.01f, 0.4f, t.localScale.z * 1.01f), k % 2 == 0 ? th.accent : new Color(.2f, .8f, 1f), 3f).rotation = t.rotation;
                if (th.snow) Block(root, p + Vector3.up * (h / 2f), new Vector3(t.localScale.x * 0.7f, 3f, t.localScale.z * 0.7f), Color.white).rotation = t.rotation;
            }
            // floating islands
            for (int i = 0; i < 6; i++)
            {
                float a = Rf(rnd, 0, Mathf.PI * 2f), r = Rf(rnd, 45f, 80f);
                Vector3 p = new Vector3(Mathf.Cos(a) * r, Rf(rnd, 14f, 28f), Mathf.Sin(a) * r);
                var isl = new GameObject("Island").transform; isl.SetParent(root); isl.position = p;
                Block(isl, Vector3.zero, new Vector3(8, 2, 8), th.ground1, 0, 0.2f, true);
                Block(isl, new Vector3(0, -2f, 0), new Vector3(5, 2.5f, 5), th.edge, 0, 0.2f, true);
                Block(isl, new Vector3(0, -4f, 0), new Vector3(2.5f, 2f, 2.5f), th.edge * 0.8f, 0, 0.2f, true);
                MakeProp(isl, th, isl.position + Vector3.up * 1f, rnd, 40f);
                floaters.Add(isl); floaterBase.Add(p);
            }
            // snow
            if (th.snow || th.lavaFloor || th.neonGrid)
            {
                snow = new ParticleSnow { flakes = new Transform[90] };
                Color fc = th.snow ? Color.white : th.accent;
                for (int i = 0; i < snow.flakes.Length; i++)
                {
                    var f = Deco(root, new Vector3(Rf(rnd, -40, 40), Rf(rnd, 0, 25), Rf(rnd, -40, 40)), Vector3.one * (th.snow ? 0.14f : 0.09f), fc, th.snow ? 0.8f : 4f);
                    snow.flakes[i] = f;
                }
            }

            StaticBatchingUtility.Combine(floor.gameObject);
            ApplyShadows();
        }

        public void ApplyShadows()
        {
            if (Game.I == null) return;
            Game.I.sun.shadows = Save.D.settings.shadows ? LightShadows.Soft : LightShadows.None;
        }

        void MakeProp(Transform parent, ThemeDef th, Vector3 p, System.Random rnd, float r)
        {
            float s = Rf(rnd, 0.8f, 1.6f);
            switch (th.props)
            {
                case Prop.Trees:
                    Block(parent, p + new Vector3(0, 2f * s, 0), new Vector3(0.8f, 4f, 0.8f) * s, new Color(.45f, .3f, .18f));
                    Block(parent, p + new Vector3(0, 4.8f * s, 0), new Vector3(3.6f, 2.4f, 3.6f) * s, new Color(.2f, .55f, .2f) * Rf(rnd, 0.85f, 1.15f));
                    Block(parent, p + new Vector3(0, 6.4f * s, 0), new Vector3(2.2f, 1.4f, 2.2f) * s, new Color(.25f, .65f, .25f));
                    if (rnd.NextDouble() < 0.3) Deco(parent, p + new Vector3(1.2f * s, 4.6f * s, 1.2f * s), Vector3.one * 0.35f, new Color(1f, .3f, .3f), 0.8f);
                    break;
                case Prop.Cacti:
                    if (rnd.NextDouble() < 0.6)
                    {
                        Color cg = new Color(.3f, .6f, .3f);
                        Block(parent, p + new Vector3(0, 2.2f * s, 0), new Vector3(0.9f, 4.4f, 0.9f) * s, cg);
                        Block(parent, p + new Vector3(0.9f * s, 2.6f * s, 0), new Vector3(1f, 0.6f, 0.6f) * s, cg);
                        Block(parent, p + new Vector3(1.2f * s, 3.4f * s, 0), new Vector3(0.6f, 1.5f, 0.6f) * s, cg);
                        Block(parent, p + new Vector3(-0.8f * s, 1.8f * s, 0), new Vector3(0.8f, 0.6f, 0.6f) * s, cg);
                        Block(parent, p + new Vector3(-1.1f * s, 2.4f * s, 0), new Vector3(0.6f, 1.2f, 0.6f) * s, cg);
                    }
                    else Block(parent, p + new Vector3(0, 1.5f * s, 0), new Vector3(Rf(rnd, 3, 6), 3f, Rf(rnd, 3, 6)) * s, Color.Lerp(th.edge, th.ground1, 0.3f)).rotation = Quaternion.Euler(0, Rf(rnd, 0, 90), 0);
                    break;
                case Prop.Crystals:
                    if (rnd.NextDouble() < 0.5)
                    {
                        var c = Block(parent, p + new Vector3(0, 2.5f * s, 0), new Vector3(1.2f, 5f, 1.2f) * s, new Color(.5f, .85f, 1f), 1.2f, 0.95f);
                        c.rotation = Quaternion.Euler(Rf(rnd, -15, 15), Rf(rnd, 0, 90), Rf(rnd, -15, 15));
                        spinners.Add(c);
                    }
                    else
                    {
                        Block(parent, p + new Vector3(0, 2.2f * s, 0), new Vector3(1f, 2.5f, 1f) * s, new Color(.35f, .25f, .2f));
                        Block(parent, p + new Vector3(0, 4.2f * s, 0), new Vector3(3.4f, 2f, 3.4f) * s, new Color(.2f, .4f, .3f));
                        Block(parent, p + new Vector3(0, 5.4f * s, 0), new Vector3(3.5f, 0.4f, 3.5f) * s, Color.white);
                        Block(parent, p + new Vector3(0, 6.2f * s, 0), new Vector3(2f, 1.6f, 2f) * s, new Color(.2f, .45f, .32f));
                        Block(parent, p + new Vector3(0, 7.1f * s, 0), new Vector3(2.1f, 0.3f, 2.1f) * s, Color.white);
                    }
                    break;
                case Prop.LavaRocks:
                    var rock = Block(parent, p + new Vector3(0, 2.5f * s, 0), new Vector3(Rf(rnd, 2, 4), Rf(rnd, 4, 9), Rf(rnd, 2, 4)) * s, new Color(.15f, .11f, .1f));
                    rock.rotation = Quaternion.Euler(Rf(rnd, -10, 10), Rf(rnd, 0, 90), Rf(rnd, -10, 10));
                    Deco(rock, new Vector3(0, 0.1f, 0.51f), new Vector3(0.15f, 0.8f, 0.02f), th.accent, 3f);
                    break;
                case Prop.NeonTowers:
                    float h = Rf(rnd, 8, 30) * s;
                    var tw = Block(parent, p + new Vector3(0, h / 2, 0), new Vector3(Rf(rnd, 3, 6), h, Rf(rnd, 3, 6)), new Color(.08f, .07f, .13f));
                    Color nc = rnd.NextDouble() < 0.5 ? th.accent : new Color(.2f, .85f, 1f);
                    for (float y = 2; y < h - 1; y += Rf(rnd, 2, 4))
                        Deco(parent, new Vector3(p.x, p.y + y, p.z), new Vector3(tw.localScale.x * 1.02f, 0.25f, tw.localScale.z * 1.02f), nc, 3.5f);
                    break;
            }
        }

        static float Rf(System.Random r, float a, float b) => a + (float)r.NextDouble() * (b - a);

        Transform Block(Transform parent, Vector3 pos, Vector3 size, Color c, float glow = 0f, float smooth = 0.15f, bool local = false)
        {
            var g = GameObject.CreatePrimitive(PrimitiveType.Cube);
            g.transform.SetParent(parent, false);
            if (local) g.transform.localPosition = pos; else g.transform.position = pos;
            g.transform.localScale = size;
            g.GetComponent<Renderer>().sharedMaterial = Mats.Lit(c, glow, smooth);
            g.isStatic = false;
            return g.transform;
        }

        Transform Deco(Transform parent, Vector3 pos, Vector3 size, Color c, float glow, Vector3 euler = default)
        {
            var g = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(g.GetComponent<Collider>());
            g.transform.SetParent(parent, false);
            g.transform.position = pos;
            g.transform.rotation = Quaternion.Euler(euler);
            g.transform.localScale = size;
            var r = g.GetComponent<Renderer>();
            r.sharedMaterial = Mats.Glow(c, glow);
            r.shadowCastingMode = ShadowCastingMode.Off;
            return g.transform;
        }

        void Update()
        {
            float t = Time.time, dt = Time.deltaTime;
            foreach (var s in spinners) if (s != null) s.Rotate(0, 20f * dt, 0, Space.World);
            for (int i = 0; i < floaters.Count; i++) if (floaters[i] != null) floaters[i].position = floaterBase[i] + Vector3.up * Mathf.Sin(t * 0.5f + i) * 1.2f;
            if (snow != null)
                foreach (var f in snow.flakes)
                {
                    if (f == null) continue;
                    Vector3 p = f.position;
                    p.y -= dt * (built == 2 ? 2.2f : -1.2f);
                    p.x += Mathf.Sin(t + p.z) * dt * 0.6f;
                    if (p.y < 0) p.y = 25f; if (p.y > 25f) p.y = 0f;
                    f.position = p;
                }
            // jump pads
            var pl = Game.I != null ? Game.I.player : null;
            foreach (var pad in pads)
            {
                pad.cd -= dt;
                if (pad.top != null) pad.top.localScale = new Vector3(1.8f, 0.1f + Mathf.Abs(Mathf.Sin(t * 3f)) * 0.08f, 1.8f);
                if (pl == null || pl.dead || pad.cd > 0) continue;
                Vector3 d = pl.transform.position - pad.pos; d.y = 0;
                if (d.magnitude < 1.4f && pl.transform.position.y < 1f)
                {
                    pad.cd = 0.5f;
                    pl.vel.y = 24f;
                    pl.knock += -pad.pos.normalized * 10f;
                    AudioFx.Play("jump", 0.7f);
                    FX.Ring(pad.pos + Vector3.up * 0.3f, new Color(.3f, 1f, .9f), 1f, 20, 8f, 0.2f);
                }
            }
        }
    }
}
