using System.Collections;
using UnityEngine;

namespace BlockBrawl
{
    public enum EnemyType { Grunt, Speedy, Brute, Thrower, Boss }

    public class Enemy : Fighter
    {
        public EnemyType type;
        public bool elite;
        public string displayName;
        public int coinValue, xpValue;
        float attackCd, thinkT, strafeDir = 1f;
        bool attacking;
        Transform barRoot, barFill;
        GameObject iceBlock;
        float spawnT = 0.6f;
        float bossPhaseT;
        bool enraged;
        static int attackersNow;
        bool hasToken;

        public static Enemy Spawn(EnemyType type, Vector3 pos, ThemeDef th, float hpMul, float dmgMul, bool elite)
        {
            var g = new GameObject(type.ToString());
            g.transform.position = pos;
            var e = g.AddComponent<Enemy>();
            e.type = type; e.team = 1; e.elite = elite;
            var look = new FighterLook
            {
                skin = th.enemySkin,
                shirt = th.enemyShirts[Random.Range(0, th.enemyShirts.Length)],
                pants = Color.Lerp(th.enemyShirts[Random.Range(0, th.enemyShirts.Length)], Color.black, 0.5f),
                accent = th.accent,
                hair = Color.Lerp(th.enemySkin, Color.black, 0.6f),
                angry = true,
                glow = th.accentGlow > 0 ? 1f : 0f,
            };
            float scale = 1f;
            float hp = 60, dmg = 8, spd = 4.6f; int coins = 6, xp = 5;
            switch (type)
            {
                case EnemyType.Grunt: look.hat = (Hat)Random.Range(0, 3) == 0 ? Hat.Mohawk : (Random.value < 0.5f ? Hat.Cap : Hat.None); break;
                case EnemyType.Speedy: scale = 0.8f; hp = 32; dmg = 5; spd = 7.2f; coins = 5; xp = 4; look.hat = Hat.Headband; break;
                case EnemyType.Brute: scale = 1.45f; hp = 190; dmg = 17; spd = 3.4f; coins = 16; xp = 14; look.hat = Random.value < 0.5f ? Hat.Horns : Hat.Helmet; look.back = Back.Backpack; break;
                case EnemyType.Thrower: hp = 44; dmg = 11; spd = 4.2f; coins = 9; xp = 7; look.hat = Hat.TopHat; break;
                case EnemyType.Boss: scale = 2.6f; hp = 1600; dmg = 24; spd = 4.4f; coins = 350; xp = 220; look.hat = Hat.Crown; look.back = Back.Cape; look.glow = 1.5f; look.eyes = new Color(1f, .2f, .1f); break;
            }
            if (elite) { scale *= 1.15f; hp *= 2.6f; dmg *= 1.4f; coins *= 3; xp *= 3; look.accent = new Color(1f, .8f, .2f); look.glow = 1.5f; look.hat = Hat.Spikes; }
            e.SetupBody(look, scale);
            e.maxHp = e.hp = hp * hpMul;
            e.damage = dmg * dmgMul;
            e.moveSpeed = spd * Random.Range(0.92f, 1.08f);
            e.coinValue = coins; e.xpValue = xp;
            e.armor = type == EnemyType.Boss ? 0.1f : 0f;
            e.displayName = type == EnemyType.Boss ? th.bossName : (elite ? "ELITE " : "") + type.ToString().ToUpper();
            e.attackCd = Random.Range(0.5f, 1.5f);
            if (type != EnemyType.Boss) e.BuildBar();
            if (elite) e.model.AddAura(new Color(1f, .8f, .2f));
            if (type == EnemyType.Boss) e.model.AddAura(th.accent);
            e.model.transform.localScale = Vector3.zero;
            FX.Burst(pos + Vector3.up, th.accent, 14, 6f, 0.2f, 0.6f, -4f, 3f, true);
            return e;
        }

        void BuildBar()
        {
            barRoot = new GameObject("Bar").transform;
            barRoot.SetParent(transform, false);
            barRoot.localPosition = new Vector3(0, 3.25f * size, 0);
            var bg = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(bg.GetComponent<Collider>());
            bg.transform.SetParent(barRoot, false);
            bg.transform.localScale = new Vector3(1.3f, 0.16f, 0.02f);
            bg.GetComponent<Renderer>().sharedMaterial = Mats.Lit(new Color(.08f, .08f, .08f), 0.5f);
            var fill = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(fill.GetComponent<Collider>());
            barFill = new GameObject("FillPivot").transform;
            barFill.SetParent(barRoot, false);
            barFill.localPosition = new Vector3(-0.62f, 0, -0.015f);
            fill.transform.SetParent(barFill, false);
            fill.transform.localPosition = new Vector3(0.62f, 0, 0);
            fill.transform.localScale = new Vector3(1.24f, 0.11f, 0.02f);
            fill.GetComponent<Renderer>().sharedMaterial = Mats.Glow(elite ? new Color(1f, .75f, .1f) : new Color(1f, .2f, .2f), 1.5f);
            foreach (var r in barRoot.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            ReleaseToken();
        }

        void ReleaseToken() { if (hasToken) { hasToken = false; attackersNow = Mathf.Max(0, attackersNow - 1); } }
        public static void ResetTokens() { attackersNow = 0; }

        void Update()
        {
            if (dead || Game.I == null) return;
            float dt = Time.deltaTime;
            if (spawnT > 0)
            {
                spawnT -= dt;
                model.transform.localScale = Vector3.one * size * Mathf.SmoothStep(0, 1, 1f - spawnT / 0.6f) * (1f + Mathf.Sin((1f - spawnT / 0.6f) * Mathf.PI) * 0.2f);
                if (spawnT <= 0) model.transform.localScale = Vector3.one * size;
            }
            if (barRoot != null)
            {
                barRoot.gameObject.SetActive(Save.D.settings.enemyBars && hp < maxHp);
                barRoot.rotation = Game.I.cam.transform.rotation;
                barFill.localScale = new Vector3(Mathf.Clamp01(hp / maxHp), 1, 1);
            }
            stun -= dt; frozen -= dt; attackCd -= dt; thinkT -= dt;
            if (frozen > 0 && iceBlock == null) MakeIce();
            if (frozen <= 0 && iceBlock != null) { Destroy(iceBlock); iceBlock = null; FX.Burst(Center, new Color(.7f, .95f, 1f), 10, 5f, 0.2f, 0.5f); }

            Vector3 wish = Vector3.zero;
            var pl = Game.I.player;
            bool playing = Game.I.state == GState.Playing && pl != null && !pl.dead;
            if (stun <= 0 && !attacking && spawnT <= 0 && playing)
            {
                Vector3 to = pl.transform.position - transform.position; to.y = 0;
                float dist = to.magnitude;
                Vector3 dir = dist > 0.01f ? to / dist : transform.forward;
                float reach = 1.7f * size + 0.6f;
                if (thinkT <= 0) { thinkT = Random.Range(0.8f, 2f); strafeDir = Random.value < 0.5f ? -1f : 1f; }

                if (type == EnemyType.Thrower)
                {
                    if (dist < 7f) wish = -dir * moveSpeed;
                    else if (dist > 13f) wish = dir * moveSpeed;
                    else wish = Vector3.Cross(Vector3.up, dir) * strafeDir * moveSpeed * 0.6f;
                    FaceTowards(dir, dt);
                    if (attackCd <= 0 && dist < 20f) StartCoroutine(Throw(pl));
                }
                else if (type == EnemyType.Boss)
                {
                    FaceTowards(dir, dt, 6f);
                    if (dist > reach) wish = dir * moveSpeed * (enraged ? 1.3f : 1f);
                    if (attackCd <= 0) StartCoroutine(BossAttack(pl, dist));
                }
                else
                {
                    FaceTowards(dir, dt);
                    if (!hasToken && attackersNow < 2 + Game.I.Difficulty && dist < 7f) { hasToken = true; attackersNow++; }
                    if (hasToken || dist > 6f)
                    {
                        if (dist > reach) wish = dir * moveSpeed;
                        else if (attackCd <= 0) StartCoroutine(Melee());
                    }
                    else
                    {
                        // wait your turn: circle at medium range
                        Vector3 side = Vector3.Cross(Vector3.up, dir) * strafeDir;
                        wish = (side * 0.7f + dir * (dist - 4.5f) * 0.4f) * moveSpeed * 0.6f;
                    }
                }
                // separation from other enemies
                foreach (var f in All)
                {
                    if (f == this || f.team != team) continue;
                    Vector3 d = transform.position - f.transform.position; d.y = 0;
                    float min = (cc.radius + f.cc.radius) * 1.3f;
                    if (d.sqrMagnitude < min * min && d.sqrMagnitude > 0.0001f) wish += d.normalized * 2.5f;
                }
            }
            float slowMul = frozen > 0 ? 0f : 1f;
            model.speed01 = Mathf.Clamp01(wish.magnitude * slowMul / 6f);
            Motor(wish * slowMul, dt);
        }

        void MakeIce()
        {
            iceBlock = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(iceBlock.GetComponent<Collider>());
            iceBlock.transform.SetParent(transform, false);
            iceBlock.transform.localPosition = new Vector3(0, 1.35f * size, 0);
            iceBlock.transform.localScale = new Vector3(1.6f, 3f, 1.6f) * size;
            iceBlock.GetComponent<Renderer>().sharedMaterial = Mats.Lit(new Color(.55f, .85f, 1f), 0.6f, 0.95f, 0.1f);
        }

        IEnumerator Melee()
        {
            attacking = true;
            float wind = type == EnemyType.Brute ? 0.55f : (type == EnemyType.Speedy ? 0.25f : 0.4f);
            wind *= Game.I.Difficulty >= 3 ? 0.8f : 1f;
            model.WindUp(wind);
            model.Flash(new Color(1f, .3f, .2f), 0.1f);
            yield return new WaitForSeconds(wind);
            if (dead || stun > 0) { attacking = false; attackCd = 0.5f; yield break; }
            bool kick = type == EnemyType.Brute || Random.value < 0.25f;
            if (kick) model.Kick(0.4f); else model.Punch(Random.Range(0, 2), 0.25f);
            knock += transform.forward * 5f;
            AudioFx.Play("whoosh", 0.9f, 0.4f);
            yield return new WaitForSeconds(0.08f);
            if (!dead)
            {
                var h = new Hit { dmg = damage, knock = type == EnemyType.Brute ? 14f : 6f, lift = type == EnemyType.Brute ? 6f : 2f, stun = type == EnemyType.Brute ? 0.5f : 0.25f, dir = transform.forward, src = this, heavy = type == EnemyType.Brute, fx = new Color(1f, .3f, .2f) };
                int n = HitArea(transform.position + transform.forward * (1.3f * size) + Vector3.up * size, 1.1f * size, h);
                if (n > 0) AudioFx.Play("punch", 0.8f);
            }
            yield return new WaitForSeconds(0.25f);
            attacking = false;
            attackCd = Random.Range(0.9f, 1.8f) * (Game.I.Difficulty >= 2 ? 0.8f : 1f);
        }

        IEnumerator Throw(PlayerController pl)
        {
            attacking = true;
            model.WindUp(0.5f);
            yield return new WaitForSeconds(0.5f);
            if (!dead && stun <= 0 && pl != null && !pl.dead)
            {
                model.Punch(1, 0.3f);
                Vector3 from = Center + transform.forward * 0.8f + Vector3.up * 0.6f;
                Vector3 to = pl.Center + pl.vel * 0.15f;
                Vector3 v = (to - from); float t = v.magnitude / 18f;
                Vector3 vel = v / t; vel.y += -Gravity * 0.5f * 0.5f * t; // compensate gravity (half gravity on projectiles)
                Projectile.Fire(this, from, vel, 0.4f, new Hit { dmg = damage, knock = 6f, lift = 2f, stun = 0.3f, src = this, fx = Themes.All[Game.I.worldIndex].accent }, Themes.All[Game.I.worldIndex].accent, 0f, null, true);
                AudioFx.Play("whoosh", 1.3f, 0.5f);
            }
            attacking = false;
            attackCd = Random.Range(2f, 3f) * (Game.I.Difficulty >= 2 ? 0.75f : 1f);
        }

        IEnumerator BossAttack(PlayerController pl, float dist)
        {
            attacking = true;
            int choice = Random.Range(0, enraged ? 4 : 3);
            if (dist > 9f && choice == 0) choice = 1;
            float speedMul = enraged ? 0.75f : 1f;
            switch (choice)
            {
                case 0: // heavy combo
                    for (int i = 0; i < 3 && !dead; i++)
                    {
                        model.WindUp(0.35f * speedMul);
                        yield return new WaitForSeconds(0.35f * speedMul);
                        if (dead || stun > 0) break;
                        model.Punch(i % 2, 0.3f);
                        knock += transform.forward * 9f;
                        HitArea(transform.position + transform.forward * 3f + Vector3.up * 2f, 2.6f, new Hit { dmg = damage, knock = 12f, lift = 4f, stun = 0.4f, dir = transform.forward, src = this, heavy = true, fx = new Color(1f, .3f, .2f) });
                        AudioFx.Play("heavy", 0.7f);
                        CameraRig.ShakeAt(transform.position, 0.25f);
                    }
                    break;
                case 1: // jump slam with telegraph at player position
                    {
                        Vector3 tp = pl.transform.position;
                        FX.Telegraph(tp, 5f, 1.1f * speedMul, new Color(1f, .15f, .1f));
                        model.Cheer(0.4f);
                        vel.y = 20f;
                        float el = 0; Vector3 start = transform.position;
                        while (el < 1.1f * speedMul && !dead)
                        {
                            el += Time.deltaTime;
                            Vector3 flat = Vector3.Lerp(start, tp, el / (1.1f * speedMul)) - transform.position; flat.y = 0;
                            cc.Move(flat);
                            yield return null;
                        }
                        vel.y = -50f;
                        yield return new WaitForSeconds(0.1f);
                        HitArea(transform.position, 5f, new Hit { dmg = damage * 1.6f, knock = 18f, lift = 12f, stun = 0.8f, src = this, heavy = true, unblockable = true, fx = new Color(1f, .3f, .1f) }, null, true);
                        FX.Ring(transform.position, Themes.All[Game.I.worldIndex].accent, 5f, 40, 18f, 0.35f);
                        AudioFx.Play("boom", 0.8f); CameraRig.ShakeAt(transform.position, 0.8f);
                    }
                    break;
                case 2: // charge
                    {
                        Vector3 dir = pl.transform.position - transform.position; dir.y = 0; dir.Normalize();
                        model.WindUp(0.7f * speedMul); model.Flash(new Color(1f, .2f, .1f), 0.3f);
                        AudioFx.Play("horn", 0.6f);
                        yield return new WaitForSeconds(0.7f * speedMul);
                        FaceTowards(dir, 0);
                        var hitSet = new System.Collections.Generic.HashSet<Fighter>();
                        float el = 0;
                        while (el < 0.6f && !dead)
                        {
                            el += Time.deltaTime;
                            cc.Move(dir * 24f * Time.deltaTime);
                            model.speed01 = 1f;
                            HitArea(transform.position + Vector3.up * 2f + dir * 1.5f, 2.2f, new Hit { dmg = damage * 1.3f, knock = 20f, lift = 8f, stun = 0.7f, dir = dir, src = this, heavy = true, fx = new Color(1f, .3f, .2f) }, hitSet);
                            FX.Trail(transform.position + Vector3.up * 0.3f, Themes.All[Game.I.worldIndex].ground1, 0.4f);
                            yield return null;
                        }
                    }
                    break;
                case 3: // summon minions + shockwave
                    model.Cheer(0.8f);
                    AudioFx.Play("boss", 1.2f);
                    yield return new WaitForSeconds(0.5f);
                    Game.I.waves.SummonMinions(transform.position, 3);
                    HitArea(transform.position, 6f, new Hit { dmg = damage * 0.8f, knock = 20f, lift = 6f, stun = 0.3f, src = this, fx = Themes.All[Game.I.worldIndex].accent }, null, true);
                    FX.Ring(transform.position, Themes.All[Game.I.worldIndex].accent, 6f, 40, 16f, 0.3f);
                    break;
            }
            yield return new WaitForSeconds(0.4f);
            attacking = false;
            attackCd = Random.Range(1.2f, 2.2f) * (enraged ? 0.6f : 1f) * (Game.I.Difficulty >= 2 ? 0.8f : 1f);
        }

        protected override void OnDamaged(float dmg, Hit h, bool crit)
        {
            if (type == EnemyType.Boss)
            {
                if (!enraged && hp < maxHp * 0.5f)
                {
                    enraged = true;
                    model.SetTint(new Color(1f, .2f, .1f), 0.4f);
                    UIManager.I.Announce(displayName + " IS ENRAGED!", new Color(1f, .25f, .1f), 1.5f);
                    AudioFx.Play("boss");
                    Game.I.waves.SummonMinions(transform.position, 4);
                }
                stun = Mathf.Min(stun, 0.15f); // bosses barely flinch
            }
            if (type == EnemyType.Brute || elite) stun *= 0.5f;
            if (hasToken && stun > 0.6f) ReleaseToken();
        }

        public override void Die(Fighter killer, Vector3 force)
        {
            if (dead) return;
            dead = true;
            ReleaseToken();
            StopAllCoroutines();
            if (iceBlock != null) Destroy(iceBlock);
            if (barRoot != null) Destroy(barRoot.gameObject);
            AudioFx.Play("oof", type == EnemyType.Boss ? 0.6f : (type == EnemyType.Speedy ? 1.3f : 1f));
            FX.Shatter(model.transform, force + Vector3.up * 2f);
            FX.Burst(Center, Themes.All[Game.I.worldIndex].accent, type == EnemyType.Boss ? 60 : 12, type == EnemyType.Boss ? 16f : 7f, 0.22f, 0.8f);
            if (type == EnemyType.Boss) { Game.HitStop(0.35f); CameraRig.Shake(1.2f); AudioFx.Play("boom", 0.6f); }
            cc.enabled = false;
            Game.I.OnEnemyKilled(this);
            Destroy(gameObject, 0.05f);
        }

        protected override void OnFellOff() { hp = 0; Die(null, Vector3.zero); }
    }
}
