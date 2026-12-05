using System.Collections.Generic;
using UnityEngine;

namespace BlockBrawl
{
    /// <summary>Blocky character built from cubes, animated procedurally (walk, punch, kick, block, spin, cast, hurt, jump).</summary>
    public class FighterModel : MonoBehaviour
    {
        public Transform hips, torso, head, armL, armR, legL, legR, backItem;
        readonly List<Renderer> rends = new List<Renderer>();
        Material[] orig;
        float flashT;
        Color flashColor = Color.white;

        // animation inputs
        [HideInInspector] public float speed01;
        [HideInInspector] public bool grounded = true, blocking;
        float walkPhase, punchT, punchDur = 0.25f, kickT, kickDur = 0.35f, spinT, castT, hurtT, squash, cheerT, windT;
        int punchKind; // 0 left jab, 1 right cross, 2 uppercut
        float spinAngle;
        Vector3 hipsBase;
        public FighterLook look;
        Transform aura;
        float auraT;

        // ───────────── construction ─────────────
        public static FighterModel Build(Transform parent, FighterLook L, float scale = 1f)
        {
            var root = new GameObject("Model");
            root.transform.SetParent(parent, false);
            root.transform.localScale = Vector3.one * scale;
            var m = root.AddComponent<FighterModel>();
            m.look = L;
            m.Construct(L);
            return m;
        }

        Transform Pivot(Transform parent, string name, Vector3 pos)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            t.localPosition = pos;
            return t;
        }

        Transform Box(Transform parent, Vector3 pos, Vector3 size, Color c, float glow = 0f, Vector3 euler = default, float smooth = 0.25f, float metal = 0f)
        {
            var g = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(g.GetComponent<Collider>());
            g.transform.SetParent(parent, false);
            g.transform.localPosition = pos;
            g.transform.localScale = size;
            g.transform.localRotation = Quaternion.Euler(euler);
            var r = g.GetComponent<Renderer>();
            r.sharedMaterial = Mats.Lit(c, glow, smooth, metal);
            rends.Add(r);
            return g.transform;
        }

        void Construct(FighterLook L)
        {
            hipsBase = new Vector3(0, 1.0f, 0);
            hips = Pivot(transform, "Hips", hipsBase);
            torso = Pivot(hips, "Torso", Vector3.zero);
            // torso
            Box(torso, new Vector3(0, 0.5f, 0), new Vector3(0.95f, 1.0f, 0.5f), L.shirt);
            if (L.belt) Box(torso, new Vector3(0, 0.06f, 0), new Vector3(0.97f, 0.12f, 0.52f), Color.Lerp(L.pants, Color.black, 0.4f));
            Box(torso, new Vector3(0, 0.62f, 0.255f), new Vector3(0.28f, 0.28f, 0.02f), L.accent, L.glow * 2f); // chest emblem
            // head
            head = Pivot(torso, "Head", new Vector3(0, 1.0f, 0));
            Box(head, new Vector3(0, 0.36f, 0), new Vector3(0.72f, 0.66f, 0.66f), L.skin);
            Box(head, new Vector3(0, 0.03f, 0), new Vector3(0.34f, 0.08f, 0.34f), L.skin * 0.9f); // neck
            // face
            float eyeGlow = L.eyes.maxColorComponent > 0.3f ? 3f : 0f;
            Box(head, new Vector3(-0.15f, 0.43f, 0.335f), new Vector3(0.1f, 0.15f, 0.02f), L.eyes, eyeGlow);
            Box(head, new Vector3(0.15f, 0.43f, 0.335f), new Vector3(0.1f, 0.15f, 0.02f), L.eyes, eyeGlow);
            if (eyeGlow == 0f)
            {
                Box(head, new Vector3(-0.13f, 0.47f, 0.347f), new Vector3(0.035f, 0.045f, 0.01f), Color.white, 0.5f);
                Box(head, new Vector3(0.17f, 0.47f, 0.347f), new Vector3(0.035f, 0.045f, 0.01f), Color.white, 0.5f);
            }
            if (L.angry)
            {
                Box(head, new Vector3(-0.15f, 0.55f, 0.338f), new Vector3(0.17f, 0.045f, 0.02f), Color.black, 0, new Vector3(0, 0, -22));
                Box(head, new Vector3(0.15f, 0.55f, 0.338f), new Vector3(0.17f, 0.045f, 0.02f), Color.black, 0, new Vector3(0, 0, 22));
                Box(head, new Vector3(0, 0.22f, 0.335f), new Vector3(0.26f, 0.045f, 0.02f), new Color(.25f, .05f, .05f));
            }
            else
            {
                Color mouth = new Color(.25f, .1f, .08f);
                Box(head, new Vector3(0, 0.2f, 0.335f), new Vector3(0.2f, 0.045f, 0.02f), mouth);
                Box(head, new Vector3(-0.12f, 0.235f, 0.335f), new Vector3(0.05f, 0.05f, 0.02f), mouth);
                Box(head, new Vector3(0.12f, 0.235f, 0.335f), new Vector3(0.05f, 0.05f, 0.02f), mouth);
            }
            BuildHat(L);
            // arms (sleeve + hand)
            armL = Pivot(torso, "ArmL", new Vector3(-0.68f, 0.92f, 0));
            armR = Pivot(torso, "ArmR", new Vector3(0.68f, 0.92f, 0));
            foreach (var a in new[] { armL, armR })
            {
                Box(a, new Vector3(0, -0.27f, 0), new Vector3(0.4f, 0.55f, 0.44f), L.shirt);
                Box(a, new Vector3(0, -0.72f, 0), new Vector3(0.38f, 0.4f, 0.42f), L.skin);
                Box(a, new Vector3(0, -0.5f, 0), new Vector3(0.41f, 0.07f, 0.45f), L.accent, L.glow * 1.5f); // cuff
            }
            // legs (pants + shoe)
            legL = Pivot(hips, "LegL", new Vector3(-0.24f, 0f, 0));
            legR = Pivot(hips, "LegR", new Vector3(0.24f, 0f, 0));
            foreach (var l in new[] { legL, legR })
            {
                Box(l, new Vector3(0, -0.4f, 0), new Vector3(0.45f, 0.8f, 0.48f), L.pants);
                Box(l, new Vector3(0, -0.89f, 0.04f), new Vector3(0.47f, 0.22f, 0.56f), L.shoes);
            }
            BuildBack(L);
        }

        void BuildHat(FighterLook L)
        {
            Transform h = head;
            switch (L.hat)
            {
                case Hat.None:
                    Box(h, new Vector3(0, 0.71f, -0.02f), new Vector3(0.76f, 0.1f, 0.7f), L.hair);
                    Box(h, new Vector3(0, 0.45f, -0.3f), new Vector3(0.76f, 0.5f, 0.1f), L.hair);
                    break;
                case Hat.Cap:
                    Box(h, new Vector3(0, 0.74f, 0), new Vector3(0.78f, 0.18f, 0.72f), L.shirt * 0.8f);
                    Box(h, new Vector3(0, 0.67f, 0.45f), new Vector3(0.74f, 0.05f, 0.32f), L.accent);
                    Box(h, new Vector3(0, 0.45f, -0.3f), new Vector3(0.76f, 0.4f, 0.1f), L.hair);
                    break;
                case Hat.Headband:
                    Box(h, new Vector3(0, 0.74f, -0.02f), new Vector3(0.76f, 0.12f, 0.7f), L.hair);
                    Box(h, new Vector3(0, 0.6f, 0), new Vector3(0.76f, 0.1f, 0.7f), L.accent, L.glow);
                    Box(h, new Vector3(0.1f, 0.55f, -0.42f), new Vector3(0.08f, 0.08f, 0.35f), L.accent, L.glow, new Vector3(30, 20, 0));
                    Box(h, new Vector3(-0.1f, 0.52f, -0.42f), new Vector3(0.08f, 0.08f, 0.35f), L.accent, L.glow, new Vector3(40, -15, 0));
                    break;
                case Hat.Helmet:
                    Box(h, new Vector3(0, 0.66f, 0), new Vector3(0.82f, 0.36f, 0.76f), new Color(.55f, .58f, .62f), 0, default, .7f, .8f);
                    Box(h, new Vector3(0, 0.88f, 0), new Vector3(0.12f, 0.12f, 0.8f), L.accent, 0.5f, default, .7f, .6f);
                    Box(h, new Vector3(-0.42f, 0.4f, 0), new Vector3(0.06f, 0.4f, 0.5f), new Color(.5f, .53f, .58f), 0, default, .7f, .8f);
                    Box(h, new Vector3(0.42f, 0.4f, 0), new Vector3(0.06f, 0.4f, 0.5f), new Color(.5f, .53f, .58f), 0, default, .7f, .8f);
                    break;
                case Hat.FlameHair:
                    for (int i = 0; i < 7; i++)
                    {
                        float x = -0.3f + i * 0.1f;
                        float hgt = 0.25f + Mathf.Sin(i * 1.7f) * 0.08f + (i == 3 ? 0.15f : 0f);
                        Color c = Color.Lerp(new Color(1f, .3f, 0f), new Color(1f, .9f, .2f), i % 2);
                        Box(h, new Vector3(x, 0.7f + hgt * 0.5f, -0.05f), new Vector3(0.14f, hgt, 0.5f), c, 2.5f, new Vector3(-15, 0, (i - 3) * 6));
                    }
                    break;
                case Hat.Visor:
                    Box(h, new Vector3(0, 0.71f, 0), new Vector3(0.76f, 0.1f, 0.7f), L.shirt);
                    Box(h, new Vector3(0, 0.44f, 0.35f), new Vector3(0.74f, 0.17f, 0.05f), L.accent, 3f);
                    Box(h, new Vector3(-0.4f, 0.75f, 0), new Vector3(0.05f, 0.35f, 0.05f), new Color(.6f, .6f, .65f));
                    Box(h, new Vector3(-0.4f, 0.95f, 0), new Vector3(0.1f, 0.1f, 0.1f), L.accent, 4f);
                    break;
                case Hat.Crown:
                    Box(h, new Vector3(0, 0.72f, -0.02f), new Vector3(0.76f, 0.1f, 0.7f), L.hair);
                    Box(h, new Vector3(0, 0.48f, -0.32f), new Vector3(0.76f, 0.6f, 0.1f), L.hair);
                    Color gold = new Color(.75f, .9f, 1f);
                    Box(h, new Vector3(0, 0.82f, 0), new Vector3(0.6f, 0.12f, 0.55f), gold, 1.5f, default, .9f, .7f);
                    for (int i = -1; i <= 1; i++) Box(h, new Vector3(i * 0.22f, 0.95f, 0.22f), new Vector3(0.08f, 0.18f, 0.08f), gold, 2f, new Vector3(0, 45, 0));
                    Box(h, new Vector3(0, 0.84f, 0.29f), new Vector3(0.1f, 0.1f, 0.03f), new Color(.3f, .7f, 1f), 4f);
                    break;
                case Hat.Hood:
                    Box(h, new Vector3(0, 0.75f, -0.05f), new Vector3(0.86f, 0.2f, 0.82f), L.shirt);
                    Box(h, new Vector3(-0.42f, 0.4f, -0.05f), new Vector3(0.08f, 0.7f, 0.82f), L.shirt);
                    Box(h, new Vector3(0.42f, 0.4f, -0.05f), new Vector3(0.08f, 0.7f, 0.82f), L.shirt);
                    Box(h, new Vector3(0, 0.4f, -0.42f), new Vector3(0.86f, 0.75f, 0.1f), L.shirt);
                    Box(h, new Vector3(0, 0.85f, -0.35f), new Vector3(0.3f, 0.2f, 0.3f), L.shirt, 0, new Vector3(-30, 0, 0));
                    break;
                case Hat.GoldHelm:
                    Color g2 = new Color(1f, .8f, .25f);
                    Box(h, new Vector3(0, 0.68f, 0), new Vector3(0.82f, 0.3f, 0.76f), g2, 0.4f, default, .9f, 1f);
                    Box(h, new Vector3(0, 0.98f, -0.05f), new Vector3(0.1f, 0.35f, 0.6f), new Color(1f, .3f, .2f), 0.6f);
                    Box(h, new Vector3(-0.5f, 0.75f, 0), new Vector3(0.08f, 0.3f, 0.3f), g2, 0.5f, new Vector3(0, 0, 25), .9f, 1f);
                    Box(h, new Vector3(0.5f, 0.75f, 0), new Vector3(0.08f, 0.3f, 0.3f), g2, 0.5f, new Vector3(0, 0, -25), .9f, 1f);
                    break;
                case Hat.Horns:
                    Box(h, new Vector3(-0.3f, 0.8f, 0), new Vector3(0.12f, 0.35f, 0.12f), new Color(.95f, .9f, .8f), 0, new Vector3(0, 0, 25));
                    Box(h, new Vector3(0.3f, 0.8f, 0), new Vector3(0.12f, 0.35f, 0.12f), new Color(.95f, .9f, .8f), 0, new Vector3(0, 0, -25));
                    break;
                case Hat.Mohawk:
                    for (int i = 0; i < 5; i++) Box(h, new Vector3(0, 0.78f, 0.25f - i * 0.13f), new Vector3(0.12f, 0.25f, 0.12f), L.hair, L.glow);
                    break;
                case Hat.TopHat:
                    Box(h, new Vector3(0, 0.7f, 0), new Vector3(0.95f, 0.05f, 0.9f), new Color(.1f, .1f, .12f));
                    Box(h, new Vector3(0, 0.98f, 0), new Vector3(0.6f, 0.55f, 0.6f), new Color(.1f, .1f, .12f));
                    Box(h, new Vector3(0, 0.78f, 0), new Vector3(0.62f, 0.1f, 0.62f), L.accent, 0.8f);
                    break;
                case Hat.Spikes:
                    for (int i = 0; i < 4; i++) Box(h, new Vector3(-0.27f + i * 0.18f, 0.78f, 0), new Vector3(0.14f, 0.22f, 0.14f), L.accent, L.glow, new Vector3(0, 45, 0));
                    break;
            }
        }

        void BuildBack(FighterLook L)
        {
            if (L.back == Back.None) return;
            backItem = Pivot(torso, "Back", new Vector3(0, 0.55f, -0.3f));
            switch (L.back)
            {
                case Back.Katana:
                    Box(backItem, new Vector3(0, 0, -0.02f), new Vector3(0.08f, 1.5f, 0.05f), new Color(.85f, .9f, .95f), 0.5f, new Vector3(0, 0, 40), .9f, 1f);
                    Box(backItem, new Vector3(0.28f, -0.33f, 0), new Vector3(0.12f, 0.4f, 0.1f), new Color(.15f, .1f, .1f), 0, new Vector3(0, 0, 40));
                    Box(backItem, new Vector3(0.18f, -0.2f, 0), new Vector3(0.3f, 0.06f, 0.14f), L.accent, 0.5f, new Vector3(0, 0, 40));
                    break;
                case Back.Cape:
                    Box(backItem, new Vector3(0, -0.45f, -0.02f), new Vector3(1.0f, 1.5f, 0.05f), L.accent, L.glow * 0.5f, new Vector3(8, 0, 0));
                    break;
                case Back.Scythe:
                    Box(backItem, new Vector3(0, 0, -0.05f), new Vector3(0.09f, 2.2f, 0.09f), new Color(.2f, .15f, .12f), 0, new Vector3(0, 0, -30));
                    Box(backItem, new Vector3(0.75f, 0.85f, -0.05f), new Vector3(1.0f, 0.18f, 0.05f), L.accent, 2.5f, new Vector3(0, 0, -5), .9f, .8f);
                    break;
                case Back.Jetpack:
                    Box(backItem, new Vector3(-0.2f, -0.1f, 0), new Vector3(0.3f, 0.7f, 0.3f), new Color(.6f, .62f, .66f), 0, default, .7f, .8f);
                    Box(backItem, new Vector3(0.2f, -0.1f, 0), new Vector3(0.3f, 0.7f, 0.3f), new Color(.6f, .62f, .66f), 0, default, .7f, .8f);
                    Box(backItem, new Vector3(-0.2f, -0.5f, 0), new Vector3(0.2f, 0.12f, 0.2f), L.accent, 4f);
                    Box(backItem, new Vector3(0.2f, -0.5f, 0), new Vector3(0.2f, 0.12f, 0.2f), L.accent, 4f);
                    break;
                case Back.Wings:
                    for (int s = -1; s <= 1; s += 2)
                        for (int i = 0; i < 3; i++)
                            Box(backItem, new Vector3(s * (0.45f + i * 0.28f), 0.15f - i * 0.15f, -0.05f), new Vector3(0.5f, 0.18f, 0.05f), Color.Lerp(L.accent, Color.white, i * 0.3f), 1.5f, new Vector3(0, 0, s * (20 + i * 12)));
                    break;
                case Back.Backpack:
                    Box(backItem, new Vector3(0, -0.15f, 0), new Vector3(0.7f, 0.75f, 0.3f), new Color(.35f, .3f, .2f));
                    Box(backItem, new Vector3(0, -0.15f, -0.16f), new Vector3(0.4f, 0.3f, 0.05f), L.accent, 0.4f);
                    break;
            }
        }

        public void AddAura(Color c)
        {
            if (aura != null) return;
            aura = new GameObject("Aura").transform;
            aura.SetParent(transform, false);
            for (int i = 0; i < 6; i++)
            {
                var b = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Destroy(b.GetComponent<Collider>());
                b.transform.SetParent(aura, false);
                float a = i / 6f * Mathf.PI * 2f;
                b.transform.localPosition = new Vector3(Mathf.Cos(a) * 0.9f, 0.3f + (i % 2) * 0.6f, Mathf.Sin(a) * 0.9f);
                b.transform.localScale = Vector3.one * 0.18f;
                b.GetComponent<Renderer>().sharedMaterial = Mats.Glow(c, 4f);
                b.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
        }
        public void RemoveAura() { if (aura != null) { Destroy(aura.gameObject); aura = null; } }

        // ───────────── triggers ─────────────
        public void Punch(int kind, float dur) { punchKind = kind; punchDur = dur; punchT = dur; }
        public void Kick(float dur) { kickDur = dur; kickT = dur; }
        public void Spin(float dur) { spinT = dur; }
        public void Cast(float dur) { castT = dur; }
        public void Hurt() { hurtT = 0.25f; }
        public void Land(float amount) { squash = Mathf.Clamp(amount, 0f, 0.35f); }
        public void Cheer(float dur) { cheerT = dur; }
        public void WindUp(float dur) { windT = dur; }

        public void Flash(Color c, float t = 0.08f)
        {
            if (orig == null)
            {
                orig = new Material[rends.Count];
                for (int i = 0; i < rends.Count; i++) orig[i] = rends[i] != null ? rends[i].sharedMaterial : null;
            }
            flashColor = c;
            var fm = c == Color.white ? Mats.White : Mats.Glow(c, 2f);
            for (int i = 0; i < rends.Count; i++) if (rends[i] != null) rends[i].sharedMaterial = fm;
            flashT = t;
        }

        void EndFlash()
        {
            if (orig == null) return;
            for (int i = 0; i < rends.Count; i++) if (rends[i] != null && orig[i] != null) rends[i].sharedMaterial = orig[i];
        }

        public void SetTint(Color c, float glow)
        {
            // permanently recolor torso/arms emblem: used for elites/frozen. Re-caches originals.
            EndFlash(); orig = null;
            foreach (var r in rends) if (r != null) { var col = r.sharedMaterial.GetColor("_BaseColor"); r.sharedMaterial = Mats.Lit(Color.Lerp(col, c, 0.55f), glow); }
        }

        public void SetShadows(bool on)
        {
            foreach (var r in rends) if (r != null) r.shadowCastingMode = on ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        // ───────────── animation ─────────────
        void LateUpdate()
        {
            float dt = Time.deltaTime;
            if (flashT > 0) { flashT -= dt; if (flashT <= 0) EndFlash(); }

            walkPhase += dt * Mathf.Lerp(2f, 11f, speed01) * (speed01 > 0.05f ? 1f : 0f);
            float swing = Mathf.Sin(walkPhase) * 50f * speed01;
            float breathe = Mathf.Sin(Time.time * 2.2f) * 0.025f;

            Vector3 aL = new Vector3(-swing * 0.85f, 0, -4f), aR = new Vector3(swing * 0.85f, 0, 4f);
            Vector3 lL = new Vector3(swing, 0, 0), lR = new Vector3(-swing, 0, 0);
            Vector3 torsoE = new Vector3(6f * speed01, 0, 0);
            Vector3 headE = Vector3.zero;
            float bob = Mathf.Abs(Mathf.Sin(walkPhase)) * 0.09f * speed01 + breathe;

            if (!grounded)
            {
                aL = new Vector3(-20, 0, -55); aR = new Vector3(-20, 0, 55);
                lL = new Vector3(-35, 0, 0); lR = new Vector3(15, 0, 0);
            }
            if (blocking)
            {
                aL = new Vector3(-95, 25, 0); aR = new Vector3(-95, -25, 0);
                torsoE.x = 10f;
            }
            if (windT > 0)
            {
                windT -= dt;
                aR = new Vector3(-150, 0, 20); aL = new Vector3(-150, 0, -20);
                torsoE.x = -15f;
            }
            if (punchT > 0)
            {
                punchT -= dt;
                float p = 1f - punchT / punchDur;
                float ext = p < 0.3f ? p / 0.3f : 1f - (p - 0.3f) / 0.7f;
                ext = Mathf.SmoothStep(0, 1, ext);
                if (punchKind == 0) { aL = new Vector3(-90f * ext, 0, 0); torsoE.y = -25f * ext; }
                else if (punchKind == 1) { aR = new Vector3(-90f * ext, 0, 0); torsoE.y = 30f * ext; }
                else if (punchKind == 2) { aR = new Vector3(Mathf.Lerp(-20f, -175f, ext), 0, 0); torsoE.x = -12f * ext; bob += 0.15f * ext; }
                else { aL = new Vector3(-90f * ext, 0, 0); aR = new Vector3(-90f * ext, 0, 0); torsoE.x = 15f * ext; }
            }
            if (kickT > 0)
            {
                kickT -= dt;
                float p = 1f - kickT / kickDur;
                float ext = Mathf.SmoothStep(0, 1, p < 0.35f ? p / 0.35f : 1f - (p - 0.35f) / 0.65f);
                lR = new Vector3(-105f * ext, 0, 0);
                lL = new Vector3(10f * ext, 0, 0);
                torsoE.x = -20f * ext;
                aL = new Vector3(-30, 0, -40 * ext); aR = new Vector3(-30, 0, 40 * ext);
            }
            if (castT > 0)
            {
                castT -= dt;
                aL = new Vector3(-90, 12, 0); aR = new Vector3(-90, -12, 0);
                torsoE.x = -5f;
            }
            if (cheerT > 0)
            {
                cheerT -= dt;
                float w = Mathf.Sin(Time.time * 14f) * 15f;
                aL = new Vector3(0, 0, -160 + w); aR = new Vector3(0, 0, 160 - w);
                bob += Mathf.Abs(Mathf.Sin(Time.time * 7f)) * 0.3f;
            }
            if (spinT > 0)
            {
                spinT -= dt;
                spinAngle += 1300f * dt;
                aL = new Vector3(0, 0, -90); aR = new Vector3(0, 0, 90);
            }
            else spinAngle = Mathf.MoveTowardsAngle(spinAngle, 0f, 2000f * dt);
            if (hurtT > 0)
            {
                hurtT -= dt;
                float k = hurtT / 0.25f;
                torsoE.x -= 25f * k;
                headE.x -= 15f * k;
            }

            float s = 12f * dt;
            armL.localRotation = Quaternion.Slerp(armL.localRotation, Quaternion.Euler(aL), Mathf.Min(1f, s * 2f));
            armR.localRotation = Quaternion.Slerp(armR.localRotation, Quaternion.Euler(aR), Mathf.Min(1f, s * 2f));
            legL.localRotation = Quaternion.Slerp(legL.localRotation, Quaternion.Euler(lL), Mathf.Min(1f, s * 2f));
            legR.localRotation = Quaternion.Slerp(legR.localRotation, Quaternion.Euler(lR), Mathf.Min(1f, s * 2f));
            torso.localRotation = Quaternion.Slerp(torso.localRotation, Quaternion.Euler(torsoE), Mathf.Min(1f, s * 1.5f));
            head.localRotation = Quaternion.Slerp(head.localRotation, Quaternion.Euler(headE), Mathf.Min(1f, s));
            hips.localRotation = Quaternion.Euler(0, spinAngle, 0);

            squash = Mathf.MoveTowards(squash, 0f, dt * 1.6f);
            hips.localPosition = hipsBase + Vector3.up * (bob - squash * 0.6f);
            hips.localScale = new Vector3(1f + squash * 0.6f, 1f - squash, 1f + squash * 0.6f);

            if (backItem != null && look != null && look.back == Back.Cape)
                backItem.localRotation = Quaternion.Euler(10f + speed01 * 35f + Mathf.Sin(Time.time * 6f) * 4f, 0, 0);
            if (aura != null)
            {
                auraT += dt;
                aura.localRotation = Quaternion.Euler(0, auraT * 220f, 0);
                aura.localPosition = Vector3.up * (0.3f + Mathf.Sin(auraT * 5f) * 0.2f);
            }
        }
    }
}
