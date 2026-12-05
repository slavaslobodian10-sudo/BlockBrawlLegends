using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace BlockBrawl
{
    public class PlayerController : Fighter
    {
        public FighterDef def;
        public float specialCd, specialTimer, dashTimer, rage, rageTimer;
        public int combo; public float comboTimer;
        public int airJumpsLeft;
        float attackLock, comboWindow; int comboStep;
        float regenPerSec, lifesteal, rageGain, critChance, critMult;
        bool slamming;
        float rageDmgMult => rageTimer > 0 ? 1.8f : 1f;
        public bool Raging => rageTimer > 0;
        public float SpecialReady01 => specialCd <= 0 ? 1f : 1f - Mathf.Clamp01(specialTimer / specialCd);
        public float DashReady01 => 1f - Mathf.Clamp01(dashTimer / 0.8f);

        public override float CritChance => critChance;
        public override float CritMult => critMult;

        public static PlayerController Spawn(FighterDef def, Vector3 pos)
        {
            var g = new GameObject("Player");
            g.transform.position = pos;
            var p = g.AddComponent<PlayerController>();
            p.def = def;
            p.team = 0;
            p.SetupBody(def.look, 1f);
            p.ApplyStats();
            p.hp = p.maxHp;
            return p;
        }

        public void ApplyStats()
        {
            float lvl = 1f + (Save.D.level - 1) * 0.03f;
            maxHp = 100f * def.hp * (1f + Upgrades.L(Upgrades.Vitality) * 0.10f) * lvl;
            damage = 12f * def.dmg * (1f + Upgrades.L(Upgrades.Power) * 0.08f) * lvl;
            moveSpeed = 7.2f * def.speed * (1f + Upgrades.L(Upgrades.Agility) * 0.03f);
            critChance = 0.05f + Upgrades.L(Upgrades.Critical) * 0.02f;
            critMult = 1.5f + Upgrades.L(Upgrades.CritDmg) * 0.1f;
            regenPerSec = Upgrades.L(Upgrades.Regen) * 0.005f;
            lifesteal = Upgrades.L(Upgrades.Lifesteal) * 0.01f + (def.special == SpecialType.Whirlwind ? 0.03f : 0f);
            specialCd = def.specialCd * (1f - Upgrades.L(Upgrades.Cooldown) * 0.04f);
            rageGain = 1f + Upgrades.L(Upgrades.Rage) * 0.10f;
            armor = Mathf.Min(0.6f, Upgrades.L(Upgrades.Armor) * 0.025f);
        }

        public float MagnetRange => 3f + Upgrades.L(Upgrades.Magnet);
        public float CoinMult => 1f + Upgrades.L(Upgrades.Greed) * 0.10f;

        void Update()
        {
            if (dead || Game.I == null || Game.I.state != GState.Playing) { if (model != null) model.speed01 = 0; return; }
            float dt = Time.deltaTime;

            // timers
            stun -= dt; invuln -= dt; frozen -= dt; attackLock -= dt; comboWindow -= dt;
            specialTimer -= dt; dashTimer -= dt;
            if (rageTimer > 0) { rageTimer -= dt; if (rageTimer <= 0) { model.RemoveAura(); } FX.Trail(Center + Random.insideUnitSphere * 0.8f, new Color(1f, .3f, .1f)); }
            if (comboTimer > 0) { comboTimer -= dt; if (comboTimer <= 0) combo = 0; }
            if (regenPerSec > 0 && hp < maxHp) Heal(maxHp * regenPerSec * dt);
            if (Grounded) airJumpsLeft = Upgrades.L(Upgrades.AirJump);

            // movement input relative to camera
            Vector2 mv = stun > 0 ? Vector2.zero : Inp.Move();
            Transform cam = Game.I.cam.transform;
            Vector3 fwd = cam.forward; fwd.y = 0; fwd.Normalize();
            Vector3 right = cam.right; right.y = 0; right.Normalize();
            Vector3 wishDir = fwd * mv.y + right * mv.x;
            blocking = stun <= 0 && Grounded && Inp.Block() && attackLock <= 0;
            float spd = moveSpeed * (Raging ? 1.25f : 1f) * (blocking ? 0.35f : 1f) * (attackLock > 0 ? 0.35f : 1f);
            Vector3 wish = wishDir * spd;
            if (wishDir.sqrMagnitude > 0.01f && attackLock <= 0) FaceTowards(wishDir, dt, 16f);
            model.speed01 = Mathf.Clamp01(wish.magnitude / 7f);
            model.blocking = blocking;

            if (stun <= 0)
            {
                if (Inp.Jump())
                {
                    if (Grounded) { vel.y = 12.5f; AudioFx.Play("jump"); FX.Burst(transform.position, Color.white, 6, 3f, 0.15f, 0.3f, 5f); }
                    else if (airJumpsLeft > 0) { airJumpsLeft--; vel.y = 11.5f; AudioFx.Play("jump", 1.3f); FX.Ring(transform.position + Vector3.up * 0.2f, new Color(.6f, 1f, 1f), 0.5f, 14, 6f, 0.15f); }
                }
                if (Inp.Dash() && dashTimer <= 0) StartCoroutine(DoDash(wishDir.sqrMagnitude > 0.01f ? wishDir.normalized : transform.forward));
                if (attackLock <= 0 && !blocking)
                {
                    if (Inp.Heavy()) { if (!Grounded && !slamming) StartCoroutine(AirSlam()); else HeavyAttack(); }
                    else if (Inp.Attack() || (Inp.AttackHeld() && comboWindow > 0 && comboWindow < 0.25f)) LightAttack();
                    else if (Inp.Special() && specialTimer <= 0) DoSpecial();
                    else if (Inp.Special()) { AudioFx.Play("deny", 1f, 0.5f); }
                }
                if (Inp.Ultimate())
                {
                    if (rage >= 100f && !Raging) StartRage();
                    else if (!Raging) AudioFx.Play("deny", 1f, 0.5f);
                }
            }
            Motor(wish, dt);
        }

        // ───────── attacks ─────────
        Fighter AutoTarget(float range)
        {
            if (!Save.D.settings.autoAim) return null;
            Fighter best = null; float bestScore = float.MaxValue;
            Vector3 camF = Game.I.cam.transform.forward; camF.y = 0; camF.Normalize();
            foreach (var f in All)
            {
                if (f.dead || f.team == team) continue;
                Vector3 d = f.transform.position - transform.position; d.y = 0;
                float dist = d.magnitude;
                if (dist > range + f.cc.radius) continue;
                float ang = Vector3.Angle(transform.forward, d);
                float score = dist + ang * 0.03f;
                if (ang < 100f && score < bestScore) { bestScore = score; best = f; }
            }
            return best;
        }

        void LightAttack()
        {
            if (comboWindow <= 0) comboStep = 0;
            int step = comboStep % 3;
            comboStep++;
            var t = AutoTarget(4.5f);
            if (t != null)
            {
                Vector3 d = t.transform.position - transform.position; d.y = 0;
                FaceTowards(d, 0);
                if (d.magnitude > 1.8f + t.cc.radius) knock += d.normalized * 9f; // lunge
            }
            float dur = step == 2 ? 0.34f : 0.22f;
            attackLock = dur * 0.8f;
            comboWindow = dur + 0.35f;
            model.Punch(step, dur);
            AudioFx.Play("whoosh", 1.2f + step * 0.1f, 0.5f);
            StartCoroutine(DelayedHit(dur * 0.3f, step));
        }

        IEnumerator DelayedHit(float delay, int step)
        {
            yield return new WaitForSeconds(delay);
            if (dead) yield break;
            var h = new Hit
            {
                dmg = damage * rageDmgMult * (step == 2 ? 1.6f : 1f),
                knock = step == 2 ? 9f : 3.5f,
                lift = step == 2 ? 9f : 0f,
                stun = step == 2 ? 0.55f : 0.3f,
                dir = transform.forward, src = this, canCrit = true, heavy = step == 2,
                fx = Raging ? new Color(1f, .35f, .1f) : def.look.accent
            };
            int n = HitArea(transform.position + transform.forward * 1.4f + Vector3.up * 1.2f, 1.25f, h);
            if (n > 0)
            {
                AudioFx.Play("punch", 1f + step * 0.08f);
                if (step == 2) { Game.HitStop(0.06f); CameraRig.Shake(0.25f); }
                else Game.HitStop(0.025f);
            }
        }

        void HeavyAttack()
        {
            var t = AutoTarget(5f);
            if (t != null) { Vector3 d = t.transform.position - transform.position; FaceTowards(d, 0); }
            attackLock = 0.5f;
            comboWindow = 0;
            model.Kick(0.42f);
            knock += transform.forward * 7f;
            AudioFx.Play("whoosh", 0.8f, 0.6f);
            StartCoroutine(HeavyHit());
        }

        IEnumerator HeavyHit()
        {
            yield return new WaitForSeconds(0.14f);
            if (dead) yield break;
            var h = new Hit { dmg = damage * 2.2f * rageDmgMult, knock = 16f, lift = 5f, stun = 0.8f, dir = transform.forward, src = this, canCrit = true, heavy = true, fx = def.look.accent };
            int n = HitArea(transform.position + transform.forward * 1.6f + Vector3.up * 1f, 1.5f, h);
            if (n > 0) { AudioFx.Play("heavy"); Game.HitStop(0.08f); CameraRig.Shake(0.35f); }
        }

        IEnumerator AirSlam()
        {
            slamming = true;
            attackLock = 2f;
            vel.y = -38f;
            model.Punch(3, 0.4f);
            AudioFx.Play("dash", 0.7f);
            float t = 0;
            while (!Grounded && t < 1.5f) { t += Time.deltaTime; FX.Trail(Center, def.look.accent, 0.25f); yield return null; }
            attackLock = 0.25f;
            slamming = false;
            var h = new Hit { dmg = damage * 2f * rageDmgMult, knock = 13f, lift = 7f, stun = 0.7f, src = this, canCrit = true, heavy = true, fx = def.look.accent };
            HitArea(transform.position, 3.2f, h, null, true);
            FX.Ring(transform.position, def.look.accent, 3f, 26, 13f);
            AudioFx.Play("boom", 1.4f, 0.8f);
            CameraRig.Shake(0.45f);
        }

        IEnumerator DoDash(Vector3 dir)
        {
            dashTimer = 0.8f;
            invuln = 0.3f;
            AudioFx.Play("dash");
            float t = 0;
            FaceTowards(dir, 0);
            while (t < 0.18f)
            {
                t += Time.deltaTime;
                cc.Move(dir * 26f * Time.deltaTime);
                FX.Trail(Center, new Color(.7f, .9f, 1f), 0.25f);
                yield return null;
            }
        }

        // ───────── specials ─────────
        void DoSpecial()
        {
            specialTimer = specialCd;
            Save.D.specialsUsed++;
            AudioFx.Play("special");
            Color c = def.look.accent;
            float dm = damage * rageDmgMult;
            switch (def.special)
            {
                case SpecialType.Shockwave:
                    model.Punch(3, 0.5f); attackLock = 0.4f;
                    HitArea(transform.position + Vector3.up, 5.5f, new Hit { dmg = dm * 2.5f, knock = 22f, lift = 8f, stun = 1f, src = this, canCrit = true, heavy = true, fx = c }, null, true);
                    FX.Ring(transform.position, c, 5f, 40, 18f, 0.3f); FX.Shell(Center, c, 5.5f);
                    CameraRig.Shake(0.5f); Game.HitStop(0.08f);
                    break;
                case SpecialType.DashStrike: StartCoroutine(DashStrike()); break;
                case SpecialType.GroundSlam: StartCoroutine(GroundSlam()); break;
                case SpecialType.Fireball:
                    model.Cast(0.4f); attackLock = 0.3f;
                    var t = AutoTarget(25f);
                    Vector3 d = t != null ? (t.Center - (Center + transform.forward)).normalized : transform.forward;
                    if (t != null) FaceTowards(d, 0);
                    Projectile.Fire(this, Center + transform.forward * 1.2f, d * 22f, 0.7f, new Hit { dmg = dm * 3.5f, knock = 16f, lift = 6f, stun = 0.8f, src = this, canCrit = true, heavy = true, fx = new Color(1f, .5f, .1f) }, new Color(1f, .45f, .05f), 4f);
                    AudioFx.Play("fire");
                    break;
                case SpecialType.Lightning: StartCoroutine(Lightning(dm)); break;
                case SpecialType.IceNova:
                    model.Cast(0.5f); attackLock = 0.4f;
                    HitArea(transform.position + Vector3.up, 7f, new Hit { dmg = dm * 2f, knock = 6f, stun = 0.2f, freeze = 3f, src = this, canCrit = true, fx = new Color(.6f, .9f, 1f) }, null, true);
                    FX.Ring(transform.position, new Color(.6f, .95f, 1f), 6f, 50, 16f, 0.3f); FX.Shell(Center, new Color(.6f, .9f, 1f), 7f, 0.5f);
                    AudioFx.Play("freeze"); CameraRig.Shake(0.3f);
                    break;
                case SpecialType.Whirlwind: StartCoroutine(Whirlwind(dm)); break;
                case SpecialType.Meteor: StartCoroutine(MeteorStorm(dm)); break;
            }
        }

        IEnumerator DashStrike()
        {
            invuln = 0.6f; attackLock = 0.45f;
            var t = AutoTarget(12f);
            Vector3 dir = transform.forward;
            if (t != null) { dir = t.transform.position - transform.position; dir.y = 0; dir.Normalize(); FaceTowards(dir, 0); }
            model.Punch(3, 0.4f);
            var hitSet = new HashSet<Fighter>();
            float el = 0;
            while (el < 0.28f)
            {
                el += Time.deltaTime;
                cc.Move(dir * 38f * Time.deltaTime);
                HitArea(transform.position + Vector3.up, 2f, new Hit { dmg = damage * rageDmgMult * 3f, knock = 8f, lift = 10f, stun = 1f, dir = Vector3.Cross(dir, Vector3.up), src = this, canCrit = true, heavy = true, fx = def.look.accent }, hitSet);
                FX.Trail(Center, def.look.accent, 0.35f); FX.Trail(Center, Color.black, 0.3f);
                yield return null;
            }
            if (hitSet.Count > 0) { Game.HitStop(0.1f); CameraRig.Shake(0.4f); }
        }

        IEnumerator GroundSlam()
        {
            attackLock = 3f; invuln = 1.2f;
            vel.y = 17f; knock += transform.forward * 6f;
            model.Cheer(0.4f);
            yield return new WaitForSeconds(0.35f);
            vel.y = -45f;
            float el = 0;
            while (!Grounded && el < 1.5f) { el += Time.deltaTime; FX.Trail(Center, def.look.accent, 0.3f); yield return null; }
            attackLock = 0.3f;
            HitArea(transform.position, 7f, new Hit { dmg = damage * rageDmgMult * 3.2f, knock = 18f, lift = 12f, stun = 1.6f, src = this, canCrit = true, heavy = true, fx = def.look.accent }, null, true);
            FX.Ring(transform.position, def.look.accent, 6f, 50, 20f, 0.35f);
            FX.Burst(transform.position, Themes.All[Game.I.worldIndex].ground1, 30, 12f, 0.35f, 1f, 20f, 0.2f, true);
            AudioFx.Play("boom"); CameraRig.Shake(0.8f); Game.HitStop(0.12f);
        }

        IEnumerator Lightning(float dm)
        {
            model.Cast(0.5f); attackLock = 0.35f;
            var hitSet = new HashSet<Fighter>();
            Vector3 from = Center + transform.forward * 0.8f;
            Fighter cur = AutoTarget(16f);
            if (cur == null) cur = Nearest(from, 16f, hitSet);
            int jumps = 7;
            Color c = new Color(.4f, .9f, 1f);
            while (cur != null && jumps-- > 0)
            {
                FX.Beam(from, cur.Center, c, 0.2f, 0.3f);
                FX.Beam(from + Random.insideUnitSphere * 0.3f, cur.Center + Random.insideUnitSphere * 0.3f, Color.white, 0.08f, 0.2f);
                hitSet.Add(cur);
                cur.TakeHit(new Hit { dmg = dm * 2.4f, knock = 4f, lift = 3f, stun = 1.2f, dir = (cur.Center - from).normalized, src = this, canCrit = true, fx = c });
                AudioFx.Play("zap", 1f + (7 - jumps) * 0.06f);
                from = cur.Center;
                yield return new WaitForSeconds(0.08f);
                cur = Nearest(from, 9f, hitSet);
            }
            CameraRig.Shake(0.25f);
        }

        Fighter Nearest(Vector3 p, float range, HashSet<Fighter> excl)
        {
            Fighter best = null; float bd = range * range;
            foreach (var f in All)
            {
                if (f.dead || f.team == team || excl.Contains(f)) continue;
                float d = (f.Center - p).sqrMagnitude;
                if (d < bd) { bd = d; best = f; }
            }
            return best;
        }

        IEnumerator Whirlwind(float dm)
        {
            model.Spin(1.8f);
            float el = 0, tick = 0;
            while (el < 1.8f && !dead)
            {
                el += Time.deltaTime; tick -= Time.deltaTime;
                if (tick <= 0)
                {
                    tick = 0.18f;
                    HitArea(transform.position + Vector3.up, 3.2f, new Hit { dmg = dm * 0.9f, knock = 7f, lift = 2f, stun = 0.4f, src = this, canCrit = true, fx = def.look.accent }, null, true);
                    AudioFx.Play("whoosh", 0.9f + Random.value * 0.4f, 0.6f);
                }
                FX.Trail(Center + Random.insideUnitSphere * 2f, def.look.accent, 0.3f);
                yield return null;
            }
        }

        IEnumerator MeteorStorm(float dm)
        {
            model.Cheer(0.8f); attackLock = 0.5f;
            for (int i = 0; i < 9; i++)
            {
                Vector3 p = transform.position + transform.forward * Random.Range(3f, 11f) + transform.right * Random.Range(-6f, 6f);
                var t = Nearest(p, 6f, new HashSet<Fighter>());
                if (t != null && Random.value < 0.6f) p = t.transform.position;
                p.y = 0;
                FX.Telegraph(p, 2.6f, 0.55f, new Color(1f, .5f, .1f));
                Projectile.Fire(this, p + new Vector3(Random.Range(-4f, 4f), 22f, Random.Range(-4f, 4f)), Vector3.zero, 0.9f,
                    new Hit { dmg = dm * 3f, knock = 12f, lift = 9f, stun = 1f, src = this, canCrit = true, heavy = true, fx = new Color(1f, .6f, .2f) },
                    new Color(1f, .5f, .1f), 3.2f, p);
                yield return new WaitForSeconds(0.13f);
            }
        }

        void StartRage()
        {
            rage = 0;
            rageTimer = 9f;
            Save.D.ragesUsed++;
            model.AddAura(new Color(1f, .35f, .1f));
            model.Cheer(0.5f);
            AudioFx.Play("special", 0.7f); AudioFx.Play("boom", 0.8f);
            HitArea(transform.position + Vector3.up, 6f, new Hit { dmg = damage * 3f, knock = 25f, lift = 10f, stun = 1.2f, src = this, canCrit = true, heavy = true, fx = new Color(1f, .4f, .1f) }, null, true);
            FX.Shell(Center, new Color(1f, .35f, .05f), 7f, 0.4f);
            FX.Ring(transform.position, new Color(1f, .5f, .1f), 6f, 60, 22f, 0.35f);
            CameraRig.Shake(0.8f); Game.HitStop(0.15f);
            UIManager.I.Announce("RAGE MODE!", new Color(1f, .4f, .1f), 1.2f);
        }

        // ───────── callbacks ─────────
        public override void OnDealtDamage(float dmg, Fighter victim, bool crit)
        {
            if (lifesteal > 0) Heal(dmg * lifesteal);
            if (!Raging) rage = Mathf.Min(100f, rage + (1.6f + dmg / maxHp * 25f) * rageGain);
            combo++;
            comboTimer = 2.5f;
            if (combo > Game.I.runBestCombo) Game.I.runBestCombo = combo;
            if (combo > Save.D.maxCombo) Save.D.maxCombo = combo;
            UIManager.I.ComboPulse(combo);
        }

        protected override void OnDamaged(float dmg, Hit h, bool crit)
        {
            if (!blocking) { CameraRig.Shake(0.2f + Mathf.Min(0.4f, dmg / maxHp)); invuln = 0.35f; UIManager.I.HurtFlash(); }
            combo = Mathf.Max(0, combo / 2);
        }

        protected override void OnLanded(float air)
        {
            base.OnLanded(air);
            if (air > 0.5f) FX.Burst(transform.position, Color.white, 6, 3f, 0.15f, 0.3f, 5f);
        }

        protected override void OnFellOff()
        {
            transform.position = new Vector3(0, 4f, 0);
            vel = Vector3.zero; knock = Vector3.zero;
        }

        public override void Die(Fighter killer, Vector3 force)
        {
            if (dead) return;
            dead = true;
            AudioFx.Play("oof"); AudioFx.Play("death", 0.8f);
            FX.Shatter(model.transform, force);
            CameraRig.Shake(0.6f);
            cc.enabled = false;
            Game.I.OnPlayerDied();
        }
    }
}
