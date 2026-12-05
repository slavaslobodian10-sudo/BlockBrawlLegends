using System.Collections.Generic;
using UnityEngine;

namespace BlockBrawl
{
    public struct Hit
    {
        public float dmg, knock, lift, stun, freeze;
        public Vector3 dir;
        public Fighter src;
        public bool canCrit, heavy, unblockable;
        public Color fx;
    }

    /// <summary>Shared logic for the player and enemies: health, movement motor, taking hits, dying.</summary>
    public abstract class Fighter : MonoBehaviour
    {
        public static readonly List<Fighter> All = new List<Fighter>();
        public const float Gravity = -32f;

        public int team;
        public float maxHp = 100, hp = 100, damage = 10, moveSpeed = 6, armor = 0;
        public float size = 1f;
        public CharacterController cc;
        public FighterModel model;
        public Vector3 vel, knock;
        public float stun, invuln, frozen, slowed;
        public bool blocking, dead;
        protected bool wasGrounded = true;
        protected float airTime;

        public virtual float CritChance => 0f;
        public virtual float CritMult => 1.5f;
        public bool Grounded => cc != null && cc.isGrounded;
        public Vector3 Center => transform.position + Vector3.up * 1.3f * size;

        protected virtual void OnEnable() { All.Add(this); }
        protected virtual void OnDisable() { All.Remove(this); }

        protected void SetupBody(FighterLook look, float scale)
        {
            size = scale;
            gameObject.layer = 2; // Ignore Raycast: camera and projectiles don't hit characters' capsules
            cc = gameObject.AddComponent<CharacterController>();
            cc.height = 2.7f * scale;
            cc.radius = 0.5f * scale;
            cc.center = new Vector3(0, 1.35f * scale + 0.02f, 0);
            cc.stepOffset = 0.5f;
            cc.slopeLimit = 50f;
            cc.skinWidth = 0.05f;
            model = FighterModel.Build(transform, look, scale);
        }

        protected void Motor(Vector3 wish, float dt)
        {
            bool g = cc.isGrounded;
            if (g && vel.y < 0) vel.y = -3f;
            vel.y += Gravity * dt;
            if (vel.y < -40f) vel.y = -40f;
            knock = Vector3.Lerp(knock, Vector3.zero, 1f - Mathf.Exp(-(g ? 7f : 2.5f) * dt));
            Vector3 m = wish + knock;
            m.y = vel.y + knock.y;
            knock.y = Mathf.MoveTowards(knock.y, 0f, 30f * dt);
            cc.Move(m * dt);
            bool ng = cc.isGrounded;
            if (ng && !wasGrounded && airTime > 0.25f) OnLanded(airTime);
            airTime = ng ? 0f : airTime + dt;
            wasGrounded = ng;
            if (model != null) model.grounded = ng || airTime < 0.12f;
            if (transform.position.y < -25f) OnFellOff();
        }

        protected virtual void OnLanded(float air) { if (model != null) model.Land(Mathf.Min(0.3f, air * 0.3f)); }
        protected virtual void OnFellOff() { }

        public void FaceTowards(Vector3 dir, float dt, float speed = 14f)
        {
            dir.y = 0;
            if (dir.sqrMagnitude < 0.0001f) return;
            var q = Quaternion.LookRotation(dir);
            transform.rotation = dt <= 0 ? q : Quaternion.Slerp(transform.rotation, q, 1f - Mathf.Exp(-speed * dt));
        }

        /// <summary>Hits every enemy of this fighter inside a sphere. Returns number hit.</summary>
        public int HitArea(Vector3 center, float radius, Hit h, HashSet<Fighter> exclude = null, bool radialKnock = false)
        {
            int n = 0;
            var list = new List<Fighter>(All);
            foreach (var f in list)
            {
                if (f == null || f.dead || f.team == team) continue;
                if (exclude != null && exclude.Contains(f)) continue;
                Vector3 d = f.transform.position - center; d.y = 0;
                float r = radius + f.cc.radius;
                if (d.sqrMagnitude > r * r) continue;
                if (Mathf.Abs((f.transform.position.y + f.size) - center.y) > 2.5f + radius * 0.5f) continue;
                var hh = h;
                if (radialKnock || hh.dir == Vector3.zero) hh.dir = d.sqrMagnitude > 0.01f ? d.normalized : transform.forward;
                if (f.TakeHit(hh)) { n++; exclude?.Add(f); }
            }
            return n;
        }

        public virtual bool TakeHit(Hit h)
        {
            if (dead || invuln > 0) return false;
            float d = h.dmg;
            bool crit = false;
            if (h.src != null && h.canCrit && Random.value < h.src.CritChance) { d *= h.src.CritMult; crit = true; }
            bool blocked = false;
            Vector3 dir = h.dir; dir.y = 0; if (dir.sqrMagnitude < 0.001f) dir = -transform.forward; dir.Normalize();
            if (blocking && !h.unblockable && Vector3.Dot(transform.forward, -dir) > 0.1f)
            {
                blocked = true;
                d *= 0.15f;
                AudioFx.Play("block", 1f, 0.8f);
                FX.Burst(Center + transform.forward * 0.6f, Color.white, 8, 6f, 0.12f, 0.3f);
            }
            d *= 1f - armor;
            if (frozen > 0) d *= 1.25f;
            d = Mathf.Max(1f, d);
            hp -= d;

            UIManager.DamageNumber(Center + Vector3.up * 0.8f * size, d, crit, team == 0);
            if (!blocked)
            {
                model.Flash(Color.white, 0.07f);
                model.Hurt();
                knock += dir * h.knock / Mathf.Max(1f, size * 0.8f);
                if (h.lift > 0) vel.y = Mathf.Max(vel.y, h.lift / Mathf.Max(1f, size));
                stun = Mathf.Max(stun, h.stun / Mathf.Max(1f, size * 0.7f));
                if (h.freeze > 0) Freeze(h.freeze);
                FX.Burst(Center, h.fx == default ? new Color(1f, .9f, .5f) : h.fx, crit ? 16 : 9, crit ? 10f : 7f, 0.16f, 0.45f);
                AudioFx.Play(h.heavy ? "heavy" : "hit", crit ? 0.85f : 1f, 0.9f);
            }
            else knock += dir * h.knock * 0.25f;

            if (h.src != null) h.src.OnDealtDamage(d, this, crit);
            OnDamaged(d, h, crit);
            if (hp <= 0) { hp = 0; Die(h.src, dir * Mathf.Max(4f, h.knock * 0.6f)); }
            return true;
        }

        public void Freeze(float t)
        {
            if (frozen <= 0) model.SetShadows(true);
            frozen = Mathf.Max(frozen, t / Mathf.Max(1f, size * 0.6f));
            stun = Mathf.Max(stun, frozen);
            FX.Burst(Center, new Color(.6f, .9f, 1f), 10, 4f, 0.2f, 0.6f, 2f);
        }

        public virtual void OnDealtDamage(float dmg, Fighter victim, bool crit) { }
        protected virtual void OnDamaged(float dmg, Hit h, bool crit) { }
        public abstract void Die(Fighter killer, Vector3 force);

        public void Heal(float amount)
        {
            if (dead) return;
            hp = Mathf.Min(maxHp, hp + amount);
        }
    }
}
