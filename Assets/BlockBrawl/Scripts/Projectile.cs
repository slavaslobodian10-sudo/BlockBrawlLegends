using System.Collections.Generic;
using UnityEngine;

namespace BlockBrawl
{
    public class Projectile : MonoBehaviour
    {
        public static readonly List<Projectile> All = new List<Projectile>();
        Fighter owner; int team; Vector3 vel; float radius, aoe, life = 4f; Hit hit; Color color;
        bool homingTarget; Vector3 target; bool gravity;
        Light glowLight;

        public static Projectile Fire(Fighter owner, Vector3 pos, Vector3 vel, float radius, Hit hit, Color color, float aoe, Vector3? target = null, bool gravity = false)
        {
            var g = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(g.GetComponent<Collider>());
            g.name = "Projectile";
            g.transform.position = pos;
            g.transform.localScale = Vector3.one * radius * 1.4f;
            g.transform.rotation = Random.rotation;
            var r = g.GetComponent<Renderer>();
            r.sharedMaterial = Mats.Glow(color, 3.5f);
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var p = g.AddComponent<Projectile>();
            p.owner = owner; p.team = owner != null ? owner.team : 1; p.vel = vel; p.radius = radius; p.hit = hit; p.color = color; p.aoe = aoe; p.gravity = gravity;
            if (target.HasValue) { p.homingTarget = true; p.target = target.Value; p.vel = (target.Value - pos).normalized * 32f; }
            if (Save.D.settings.preset >= 2)
            {
                p.glowLight = g.AddComponent<Light>();
                p.glowLight.type = LightType.Point; p.glowLight.color = color; p.glowLight.range = 6f; p.glowLight.intensity = 3f;
                p.glowLight.shadows = LightShadows.None;
            }
            All.Add(p);
            return p;
        }

        void OnDestroy() { All.Remove(this); }

        void Update()
        {
            float dt = Time.deltaTime;
            life -= dt;
            if (gravity) vel.y += Fighter.Gravity * 0.5f * dt;
            Vector3 next = transform.position + vel * dt;
            transform.position = next;
            transform.Rotate(new Vector3(360, 520, 0) * dt);
            FX.Trail(transform.position, color, radius * 0.6f);

            bool boom = life <= 0;
            if (homingTarget && (next.y <= target.y + 0.2f)) boom = true;
            if (!homingTarget)
            {
                if (next.y < 0.1f) boom = true;
                if (Physics.CheckSphere(next, radius * 0.5f, 1, QueryTriggerInteraction.Ignore)) boom = true;
                foreach (var f in Fighter.All)
                {
                    if (f.dead || f.team == team) continue;
                    if ((f.Center - next).sqrMagnitude < (radius + f.cc.radius + 0.3f) * (radius + f.cc.radius + 0.3f)) { boom = true; break; }
                }
            }
            if (boom) Explode();
        }

        void Explode()
        {
            Vector3 p = transform.position;
            if (aoe > 0)
            {
                if (owner != null && !owner.dead) owner.HitArea(p, aoe, hit, null, true);
                else HitAreaOrphan(p);
                FX.Shell(p, color, aoe * 0.8f, 0.3f);
                FX.Burst(p, color, 20, 11f, 0.25f, 0.7f);
                AudioFx.Play("boom", 1.2f, 0.7f);
                CameraRig.ShakeAt(p, 0.35f);
            }
            else
            {
                foreach (var f in new List<Fighter>(Fighter.All))
                {
                    if (f.dead || f.team == team) continue;
                    if ((f.Center - p).sqrMagnitude < (radius + f.cc.radius + 0.5f) * (radius + f.cc.radius + 0.5f))
                    { var h = hit; h.dir = vel.normalized; f.TakeHit(h); break; }
                }
                FX.Burst(p, color, 8, 6f, 0.18f, 0.4f);
            }
            Destroy(gameObject);
        }

        void HitAreaOrphan(Vector3 p)
        {
            foreach (var f in new List<Fighter>(Fighter.All))
            {
                if (f.dead || f.team == team) continue;
                Vector3 d = f.transform.position - p; d.y = 0;
                if (d.magnitude < aoe + f.cc.radius) { var h = hit; h.src = null; h.dir = d.normalized; f.TakeHit(h); }
            }
        }

        public static void ClearAll()
        {
            foreach (var p in new List<Projectile>(All)) if (p != null) Destroy(p.gameObject);
            All.Clear();
        }
    }

    public class Pickup : MonoBehaviour
    {
        public static readonly List<Pickup> All = new List<Pickup>();
        public int coins; public float heal; float t; Vector3 v; bool pulled;

        public static void SpawnCoins(Vector3 pos, int total)
        {
            int pieces = Mathf.Clamp(total / 8, 1, 10);
            int each = Mathf.Max(1, total / pieces);
            for (int i = 0; i < pieces; i++) Make(pos, each, 0f);
        }

        public static void SpawnHeal(Vector3 pos, float amount) { Make(pos, 0, amount); }

        static void Make(Vector3 pos, int coins, float heal)
        {
            var g = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(g.GetComponent<Collider>());
            g.name = heal > 0 ? "Heal" : "Coin";
            g.transform.position = pos + Vector3.up;
            g.transform.localScale = heal > 0 ? new Vector3(0.5f, 0.5f, 0.5f) : new Vector3(0.38f, 0.38f, 0.1f);
            var r = g.GetComponent<Renderer>();
            r.sharedMaterial = heal > 0 ? Mats.Glow(new Color(.3f, 1f, .45f), 2.5f) : Mats.Lit(new Color(1f, .78f, .15f), 1.3f, .9f, 1f);
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var p = g.AddComponent<Pickup>();
            p.coins = coins; p.heal = heal;
            p.v = new Vector3(Random.Range(-4f, 4f), Random.Range(6f, 10f), Random.Range(-4f, 4f));
            All.Add(p);
        }

        void OnDestroy() { All.Remove(this); }

        void Update()
        {
            float dt = Time.deltaTime;
            t += dt;
            var pl = Game.I != null ? Game.I.player : null;
            Vector3 pos = transform.position;
            if (pl != null && !pl.dead)
            {
                Vector3 d = pl.Center - pos;
                if (t > 0.5f && (pulled || d.magnitude < pl.MagnetRange)) { pulled = true; v = d.normalized * Mathf.Min(30f, 8f + t * 12f); }
                if (d.magnitude < 1.1f) { Collect(pl); return; }
            }
            if (!pulled)
            {
                v.y -= 25f * dt; v.x *= 1f - 2f * dt; v.z *= 1f - 2f * dt;
                if (pos.y + v.y * dt < 0.5f) { v.y = Mathf.Abs(v.y) * 0.4f; if (v.y < 1f) v.y = 0; pos.y = 0.5f; }
            }
            transform.position = pos + v * dt + (pulled ? Vector3.zero : Vector3.up * Mathf.Sin(t * 4f) * 0.003f);
            transform.Rotate(0, 240f * dt, 0, Space.World);
            if (t > 25f) Destroy(gameObject);
        }

        void Collect(PlayerController pl)
        {
            if (heal > 0) { pl.Heal(pl.maxHp * heal); AudioFx.Play("heal"); FX.Burst(pl.Center, new Color(.3f, 1f, .45f), 10, 4f, 0.15f, 0.5f, -2f); UIManager.DamageNumberText(pl.Center + Vector3.up, "+HP", new Color(.4f, 1f, .5f)); }
            else
            {
                int c = Mathf.RoundToInt(coins * pl.CoinMult * (1f + Mathf.Min(0.5f, pl.combo * 0.01f)));
                Game.I.runCoins += c;
                Save.AddCoins(c);
                AudioFx.Play("coin", 1f, 0.45f);
                UIManager.I.CoinPulse();
            }
            Destroy(gameObject);
        }

        public static void ClearAll()
        {
            foreach (var p in new List<Pickup>(All)) if (p != null) Destroy(p.gameObject);
            All.Clear();
        }
    }
}
