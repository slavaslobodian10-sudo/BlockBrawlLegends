using System.Collections.Generic;
using UnityEngine;

namespace BlockBrawl
{
    public class WaveManager : MonoBehaviour
    {
        public const int WavesPerWorld = 10;
        public int wave, toSpawn, killedThisWave, totalThisWave;
        public bool bossWave, running;
        public Enemy boss;
        public readonly List<Enemy> alive = new List<Enemy>();
        float spawnTimer, interTimer;
        bool intermission;
        Vector3[] spawns;

        static readonly float[] DiffHp = { 0.65f, 1f, 1.45f, 2.1f };
        static readonly float[] DiffDmg = { 0.6f, 1f, 1.4f, 2f };

        int WorldTier => Game.I.endless ? Mathf.Min(6, (wave - 1) / 10) : Game.I.worldIndex;
        public int ThemeIndex => Game.I.endless ? ((wave - 1) / 5) % Themes.All.Length : Game.I.worldIndex;

        public void Begin()
        {
            wave = 0; running = true; boss = null; alive.Clear();
            Enemy.ResetTokens();
            spawns = Game.I.arena.SpawnPoints();
            intermission = true; interTimer = 1.5f;
        }

        public void Stop()
        {
            running = false;
            foreach (var e in new List<Enemy>(alive)) if (e != null) Destroy(e.gameObject);
            alive.Clear(); boss = null;
            Enemy.ResetTokens();
        }

        void NextWave()
        {
            wave++;
            if (Game.I.endless)
            {
                int ti = ThemeIndex;
                if (Game.I.arena.built != ti) { Game.I.worldIndex = ti; Game.I.arena.Build(ti); spawns = Game.I.arena.SpawnPoints(); }
            }
            bossWave = wave % WavesPerWorld == 0;
            int w = WorldTier;
            killedThisWave = 0;
            if (bossWave)
            {
                toSpawn = 2 + w;
                totalThisWave = toSpawn + 1;
                SpawnBoss();
                AudioFx.Music(2);
                AudioFx.Play("boss");
                UIManager.I.Announce("BOSS: " + Themes.All[ThemeIndex].bossName, new Color(1f, .25f, .2f), 2.5f);
            }
            else
            {
                toSpawn = Mathf.RoundToInt(5 + (wave % WavesPerWorld) * 1.7f + w * 1.5f + (Game.I.endless ? wave * 0.3f : 0));
                totalThisWave = toSpawn;
                AudioFx.Music(1);
                AudioFx.Play("horn", 1f, 0.6f);
                UIManager.I.Announce("WAVE " + wave, Color.white, 1.6f);
            }
            spawnTimer = 0.8f;
        }

        float HpMul(int w) => Mathf.Pow(1.6f, w) * (1f + 0.07f * ((wave - 1) % WavesPerWorld)) * DiffHp[Game.I.Difficulty] * (Game.I.endless ? 1f + wave * 0.02f : 1f);
        float DmgMul(int w) => Mathf.Pow(1.45f, w) * (1f + 0.05f * ((wave - 1) % WavesPerWorld)) * DiffDmg[Game.I.Difficulty] * (Game.I.endless ? 1f + wave * 0.015f : 1f);

        void SpawnBoss()
        {
            Vector3 p = spawns[0];
            float far = -1;
            foreach (var s in spawns)
            {
                float d = Game.I.player != null ? (s - Game.I.player.transform.position).sqrMagnitude : 0;
                if (d > far) { far = d; p = s; }
            }
            int w = WorldTier;
            boss = Enemy.Spawn(EnemyType.Boss, p, Themes.All[ThemeIndex], HpMul(w), DmgMul(w), false);
            alive.Add(boss);
        }

        public void SummonMinions(Vector3 at, int n)
        {
            int w = WorldTier;
            for (int i = 0; i < n; i++)
            {
                Vector3 p = at + new Vector3(Random.Range(-5f, 5f), 0.5f, Random.Range(-5f, 5f));
                p.x = Mathf.Clamp(p.x, -Arena.Half + 2, Arena.Half - 2); p.z = Mathf.Clamp(p.z, -Arena.Half + 2, Arena.Half - 2);
                var e = Enemy.Spawn(Random.value < 0.6f ? EnemyType.Speedy : EnemyType.Grunt, p, Themes.All[ThemeIndex], HpMul(w) * 0.7f, DmgMul(w), false);
                alive.Add(e);
                totalThisWave++;
            }
        }

        EnemyType PickType()
        {
            float r = Random.value;
            int wv = (wave - 1) % WavesPerWorld + 1 + WorldTier * 3;
            if (wv >= 4 && r < 0.15f) return EnemyType.Brute;
            if (wv >= 3 && r < 0.32f) return EnemyType.Thrower;
            if (wv >= 2 && r < 0.55f) return EnemyType.Speedy;
            return EnemyType.Grunt;
        }

        void Update()
        {
            if (!running || Game.I.state != GState.Playing) return;
            float dt = Time.deltaTime;
            alive.RemoveAll(e => e == null || e.dead);

            if (intermission)
            {
                interTimer -= dt;
                if (interTimer <= 0) { intermission = false; NextWave(); }
                return;
            }

            if (toSpawn > 0)
            {
                spawnTimer -= dt;
                int maxAlive = Mathf.Min(14, 5 + WorldTier + wave / 3 + Game.I.Difficulty);
                if (spawnTimer <= 0 && alive.Count < maxAlive)
                {
                    spawnTimer = Random.Range(0.35f, 0.9f);
                    SpawnOne();
                }
            }
            else if (alive.Count == 0)
            {
                // wave cleared
                if (bossWave && !Game.I.endless) { running = false; Game.I.Victory(); return; }
                intermission = true; interTimer = 3.5f;
                UIManager.I.Announce("WAVE CLEAR!", new Color(.4f, 1f, .5f), 1.6f);
                AudioFx.Play("win", 1f, 0.6f);
                var pl = Game.I.player;
                if (pl != null) { pl.Heal(pl.maxHp * 0.2f); }
                int bonus = (20 + wave * 5) * (WorldTier + 1);
                Game.I.runCoins += bonus; Save.AddCoins(bonus);
                UIManager.I.Toast("Wave bonus", "+" + bonus + " coins, +20% HP", new Color(.4f, 1f, .5f));
                if (Game.I.endless && wave > Save.D.endlessBest) Save.D.endlessBest = wave;
                if (!Game.I.endless && wave > Save.D.bestWave[Game.I.worldIndex]) Save.D.bestWave[Game.I.worldIndex] = wave;
                Save.Write();
            }
        }

        void SpawnOne()
        {
            toSpawn--;
            Vector3 p = spawns[Random.Range(0, spawns.Length)];
            var pl = Game.I.player;
            for (int tries = 0; tries < 5 && pl != null && (p - pl.transform.position).sqrMagnitude < 64f; tries++) p = spawns[Random.Range(0, spawns.Length)];
            p += new Vector3(Random.Range(-1.5f, 1.5f), 0, Random.Range(-1.5f, 1.5f));
            int w = WorldTier;
            bool elite = wave >= 4 && Random.value < 0.04f + w * 0.02f + Game.I.Difficulty * 0.02f;
            var e = Enemy.Spawn(PickType(), p, Themes.All[ThemeIndex], HpMul(w), DmgMul(w), elite);
            alive.Add(e);
        }

        public int Remaining => toSpawn + alive.Count;
    }
}
