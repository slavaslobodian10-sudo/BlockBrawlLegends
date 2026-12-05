using System;
using System.Collections.Generic;
using UnityEngine;

namespace BlockBrawl
{
    // ───────────────────────── SETTINGS ─────────────────────────
    [Serializable]
    public class SettingsData
    {
        // Audio
        public float master = 0.8f, music = 0.5f, sfx = 0.8f;
        // Controls
        public float sens = 1f; public bool invertY = false; public float fov = 65f; public bool autoAim = true;
        public float camDistance = 6.5f;
        // Graphics
        public int preset = 2;            // 0 Low, 1 Medium, 2 High, 3 Ultra
        public bool vsync = true; public int fpsCap = 1; // 30, 60, 120, 144, Unlimited
        public bool fullscreen = true; public float renderScale = 1f;
        public bool shadows = true; public bool bloom = true; public bool vignette = true; public bool particles = true;
        // Gameplay
        public int difficulty = 1;        // Easy, Normal, Hard, Insane
        public bool shake = true; public float shakeAmt = 1f; public bool hitStop = true;
        public bool dmgNumbers = true; public bool showFps = false; public bool enemyBars = true; public float uiScale = 1f;
    }

    // ───────────────────────── SAVE ─────────────────────────
    [Serializable]
    public class SaveData
    {
        public int coins = 0, level = 1, xp = 0;
        public int[] upg = new int[0];
        public List<int> owned = new List<int> { 0 };
        public int selected = 0;
        public int worldsUnlocked = 1;
        public int[] bestWave = new int[5];
        public int[] clearedOnDiff = new int[5]; // highest difficulty+1 cleared per world
        public int endlessBest = 0;
        public List<string> ach = new List<string>();
        public int kills, bossKills, totalCoins, maxCombo, runs, specialsUsed, ragesUsed;
        public float playTime;
        public string lastGift = "";
        public int giftStreak = 0;
        public SettingsData settings = new SettingsData();
    }

    public static class Save
    {
        const string Key = "BlockBrawlLegends_Save_v1";
        public static SaveData D;

        public static void Load()
        {
            string s = PlayerPrefs.GetString(Key, "");
            if (!string.IsNullOrEmpty(s)) { try { D = JsonUtility.FromJson<SaveData>(s); } catch { D = null; } }
            if (D == null) D = new SaveData();
            if (D.settings == null) D.settings = new SettingsData();
            if (D.upg == null || D.upg.Length != Upgrades.All.Length) { var n = new int[Upgrades.All.Length]; if (D.upg != null) Array.Copy(D.upg, n, Mathf.Min(D.upg.Length, n.Length)); D.upg = n; }
            if (D.bestWave == null || D.bestWave.Length != Themes.All.Length) D.bestWave = new int[Themes.All.Length];
            if (D.clearedOnDiff == null || D.clearedOnDiff.Length != Themes.All.Length) D.clearedOnDiff = new int[Themes.All.Length];
            if (D.owned == null || D.owned.Count == 0) D.owned = new List<int> { 0 };
            if (D.ach == null) D.ach = new List<string>();
            if (!D.owned.Contains(D.selected)) D.selected = 0;
        }

        public static void Write()
        {
            PlayerPrefs.SetString(Key, JsonUtility.ToJson(D));
            PlayerPrefs.Save();
        }

        public static void ResetAll()
        {
            var keep = D.settings;
            D = new SaveData { settings = keep };
            Write();
            Load();
        }

        public static int XpToNext(int lvl) => 60 + lvl * 40 + lvl * lvl * 4;

        /// <summary>Adds XP, returns number of levels gained.</summary>
        public static int AddXp(int amount)
        {
            int gained = 0;
            D.xp += amount;
            while (D.level < 99 && D.xp >= XpToNext(D.level)) { D.xp -= XpToNext(D.level); D.level++; gained++; }
            return gained;
        }

        public static void AddCoins(int c)
        {
            D.coins += c;
            if (c > 0) D.totalCoins += c;
        }
    }

    // ───────────────────────── UPGRADES ─────────────────────────
    public class UpgradeDef
    {
        public string name, desc; public int max; public int baseCost; public float growth; public Color color;
        public Func<int, string> effect;
    }

    public static class Upgrades
    {
        public const int Power = 0, Vitality = 1, Agility = 2, Critical = 3, CritDmg = 4, Regen = 5, Lifesteal = 6,
            Cooldown = 7, Rage = 8, Greed = 9, Magnet = 10, Armor = 11, AirJump = 12;

        public static readonly UpgradeDef[] All =
        {
            new UpgradeDef{ name="POWER",       desc="Hit harder with every attack",      max=25, baseCost=80,  growth=1.24f, color=new Color(1f,.35f,.3f),  effect=l=>"+"+(l*8)+"% damage" },
            new UpgradeDef{ name="VITALITY",    desc="More max health",                   max=25, baseCost=80,  growth=1.24f, color=new Color(.3f,.9f,.4f),  effect=l=>"+"+(l*10)+"% health" },
            new UpgradeDef{ name="AGILITY",     desc="Run faster",                        max=15, baseCost=120, growth=1.28f, color=new Color(.3f,.8f,1f),   effect=l=>"+"+(l*3)+"% speed" },
            new UpgradeDef{ name="CRITICAL",    desc="Chance for critical hits",          max=20, baseCost=150, growth=1.26f, color=new Color(1f,.85f,.2f),  effect=l=>(5+l*2)+"% crit chance" },
            new UpgradeDef{ name="CRUSHER",     desc="Critical hits deal more damage",    max=20, baseCost=150, growth=1.26f, color=new Color(1f,.55f,.1f),  effect=l=>"x"+(1.5f+l*0.1f).ToString("0.0")+" crit damage" },
            new UpgradeDef{ name="REGEN",       desc="Slowly heal over time",             max=15, baseCost=200, growth=1.30f, color=new Color(.4f,1f,.7f),   effect=l=>(l*0.5f).ToString("0.0")+"% HP / sec" },
            new UpgradeDef{ name="VAMPIRE",     desc="Heal from damage you deal",         max=15, baseCost=250, growth=1.30f, color=new Color(.85f,.15f,.3f),effect=l=>(l*1)+"% lifesteal" },
            new UpgradeDef{ name="FOCUS",       desc="Special ability recharges faster",  max=15, baseCost=200, growth=1.29f, color=new Color(.6f,.5f,1f),   effect=l=>"-"+(l*4)+"% cooldown" },
            new UpgradeDef{ name="FURY",        desc="Fill your RAGE meter faster",       max=15, baseCost=200, growth=1.29f, color=new Color(1f,.3f,.7f),   effect=l=>"+"+(l*10)+"% rage gain" },
            new UpgradeDef{ name="GREED",       desc="Earn more coins",                   max=20, baseCost=300, growth=1.27f, color=new Color(1f,.8f,.3f),   effect=l=>"+"+(l*10)+"% coins" },
            new UpgradeDef{ name="MAGNET",      desc="Pick up coins from further away",   max=10, baseCost=100, growth=1.35f, color=new Color(.7f,.7f,.8f),  effect=l=>(3+l)+"m pickup range" },
            new UpgradeDef{ name="ARMOR",       desc="Take less damage",                  max=20, baseCost=180, growth=1.27f, color=new Color(.55f,.65f,.75f),effect=l=>"-"+(l*2.5f).ToString("0.#")+"% damage taken" },
            new UpgradeDef{ name="AIR JUMP",    desc="Jump again while in the air",       max=2,  baseCost=1500,growth=3.0f,  color=new Color(.5f,1f,1f),    effect=l=>l+" extra jumps" },
        };

        public static int Cost(int i, int lvl) => Mathf.RoundToInt(All[i].baseCost * Mathf.Pow(All[i].growth, lvl) / 5f) * 5;
        public static int L(int i) => Save.D.upg[i];
    }

    // ───────────────────────── FIGHTERS ─────────────────────────
    public enum Hat { None, Cap, Headband, Helmet, FlameHair, Visor, Crown, Hood, GoldHelm, Horns, Mohawk, TopHat, Spikes }
    public enum Back { None, Katana, Cape, Scythe, Jetpack, Wings, Backpack }
    public enum SpecialType { Shockwave, DashStrike, GroundSlam, Fireball, Lightning, IceNova, Whirlwind, Meteor }

    public class FighterLook
    {
        public Color skin = new Color(1f, .84f, .55f), shirt = Color.blue, pants = new Color(.2f, .25f, .35f), shoes = new Color(.15f, .15f, .15f);
        public Color hair = new Color(.25f, .15f, .08f), accent = Color.white, eyes = Color.black;
        public Hat hat = Hat.None; public Back back = Back.None; public float glow = 0f; public bool angry = false; public bool belt = true;
    }

    public class FighterDef
    {
        public string name, title, desc; public int price, levelReq;
        public float hp = 1, dmg = 1, speed = 1;
        public SpecialType special; public string specialName, specialDesc; public float specialCd = 7f;
        public FighterLook look;
    }

    public static class Fighters
    {
        public static readonly FighterDef[] All =
        {
            new FighterDef{ name="ROOKIE", title="The Newcomer", desc="Balanced and brave. Every legend starts somewhere.", price=0, levelReq=1,
                hp=1f, dmg=1f, speed=1f, special=SpecialType.Shockwave, specialName="POWER WAVE", specialDesc="Blast all nearby enemies away.", specialCd=6.5f,
                look=new FighterLook{ shirt=new Color(.15f,.45f,1f), pants=new Color(.2f,.22f,.3f), hat=Hat.Cap, accent=new Color(1f,.3f,.2f), hair=new Color(.3f,.18f,.08f)} },

            new FighterDef{ name="KENJI", title="Shadow Ninja", desc="Lightning fast. Strikes before you blink.", price=2500, levelReq=3,
                hp=.85f, dmg=1.05f, speed=1.25f, special=SpecialType.DashStrike, specialName="SHADOW SLASH", specialDesc="Dash through enemies, slicing everything in the path.", specialCd=5f,
                look=new FighterLook{ skin=new Color(.95f,.8f,.6f), shirt=new Color(.12f,.12f,.16f), pants=new Color(.1f,.1f,.13f), hat=Hat.Headband, accent=new Color(.9f,.1f,.15f), back=Back.Katana, hair=Color.black, glow=.2f} },

            new FighterDef{ name="BRUNO", title="Iron Tank", desc="A walking fortress. Huge health, huge hits.", price=4500, levelReq=6,
                hp=1.6f, dmg=1.15f, speed=.85f, special=SpecialType.GroundSlam, specialName="EARTHQUAKE", specialDesc="Leap high and crash down, stunning everything.", specialCd=7.5f,
                look=new FighterLook{ skin=new Color(.85f,.62f,.42f), shirt=new Color(.45f,.5f,.55f), pants=new Color(.3f,.32f,.36f), hat=Hat.Helmet, accent=new Color(1f,.75f,.1f), back=Back.Backpack} },

            new FighterDef{ name="BLAZE", title="Fire Brawler", desc="Hot-headed. Literally. Throws fireballs that explode.", price=7000, levelReq=9,
                hp=1f, dmg=1.25f, speed=1.05f, special=SpecialType.Fireball, specialName="INFERNO BALL", specialDesc="Hurl a giant fireball that explodes on impact.", specialCd=4.5f,
                look=new FighterLook{ skin=new Color(1f,.82f,.6f), shirt=new Color(.9f,.25f,.05f), pants=new Color(.25f,.08f,.05f), hat=Hat.FlameHair, accent=new Color(1f,.6f,0f), glow=1f} },

            new FighterDef{ name="VOLT", title="Thunder Bot", desc="A robot full of electricity. Chains lightning between foes.", price=10000, levelReq=13,
                hp=1.1f, dmg=1.3f, speed=1.1f, special=SpecialType.Lightning, specialName="CHAIN LIGHTNING", specialDesc="Zap an enemy, then it jumps to 6 more.", specialCd=5f,
                look=new FighterLook{ skin=new Color(.75f,.78f,.82f), shirt=new Color(.25f,.3f,.4f), pants=new Color(.18f,.2f,.26f), hat=Hat.Visor, accent=new Color(.2f,.9f,1f), back=Back.Jetpack, glow=1f, eyes=new Color(.2f,.9f,1f)} },

            new FighterDef{ name="AURORA", title="Frost Queen", desc="Royal and cold. Freezes enemies solid.", price=15000, levelReq=17,
                hp=1.15f, dmg=1.4f, speed=1.1f, special=SpecialType.IceNova, specialName="BLIZZARD NOVA", specialDesc="Freeze every enemy around you. Frozen foes take extra damage.", specialCd=7f,
                look=new FighterLook{ skin=new Color(.95f,.88f,.85f), shirt=new Color(.55f,.8f,1f), pants=new Color(.85f,.92f,1f), hat=Hat.Crown, accent=new Color(.6f,.95f,1f), hair=new Color(.9f,.95f,1f), back=Back.Cape, glow=.6f} },

            new FighterDef{ name="REAPER", title="Soul Harvester", desc="Spins a giant scythe. Steals life with every hit.", price=22000, levelReq=22,
                hp=1.25f, dmg=1.55f, speed=1.15f, special=SpecialType.Whirlwind, specialName="DEATH SPIRAL", specialDesc="Spin like a tornado, draining life from everyone you touch.", specialCd=8f,
                look=new FighterLook{ skin=new Color(.6f,.6f,.65f), shirt=new Color(.12f,.08f,.18f), pants=new Color(.08f,.05f,.12f), hat=Hat.Hood, accent=new Color(.7f,.2f,1f), back=Back.Scythe, glow=1f, eyes=new Color(.8f,.3f,1f)} },

            new FighterDef{ name="TITAN", title="Golden Legend", desc="The ultimate fighter. Calls meteors from the sky.", price=40000, levelReq=28,
                hp=1.6f, dmg=1.8f, speed=1.15f, special=SpecialType.Meteor, specialName="METEOR STORM", specialDesc="Rain flaming meteors on the battlefield.", specialCd=9f,
                look=new FighterLook{ skin=new Color(1f,.84f,.6f), shirt=new Color(1f,.78f,.2f), pants=new Color(.75f,.55f,.1f), hat=Hat.GoldHelm, accent=new Color(1f,.95f,.6f), back=Back.Wings, glow=.8f} },
        };
    }

    // ───────────────────────── WORLDS ─────────────────────────
    public enum Prop { Trees, Cacti, Crystals, LavaRocks, NeonTowers }

    public class ThemeDef
    {
        public string name, sub, bossName;
        public Color ground1, ground2, edge, accent, skyTop, skyHorizon, fog, sun, ambientSky, ambientGround;
        public float sunIntensity = 1.3f, fogDensity = 0.008f, accentGlow = 0f;
        public Prop props; public Color[] enemyShirts; public Color enemySkin; public bool lavaFloor, neonGrid, snow;
    }

    public static class Themes
    {
        public static readonly ThemeDef[] All =
        {
            new ThemeDef{ name="GREEN VALLEY", sub="Where every brawler begins", bossName="KING SLAB",
                ground1=new Color(.35f,.72f,.3f), ground2=new Color(.3f,.65f,.27f), edge=new Color(.55f,.45f,.35f), accent=new Color(1f,.9f,.3f),
                skyTop=new Color(.25f,.5f,.95f), skyHorizon=new Color(.75f,.88f,1f), fog=new Color(.7f,.85f,1f), sun=new Color(1f,.96f,.85f),
                ambientSky=new Color(.6f,.7f,.9f), ambientGround=new Color(.35f,.4f,.3f), props=Prop.Trees, fogDensity=0.006f,
                enemyShirts=new[]{ new Color(.85f,.2f,.2f), new Color(.6f,.3f,.15f), new Color(.5f,.5f,.5f)}, enemySkin=new Color(.55f,.85f,.4f) },

            new ThemeDef{ name="SANDSTORM CANYON", sub="Hot sun. Hotter fights.", bossName="DUNE COLOSSUS",
                ground1=new Color(.93f,.78f,.5f), ground2=new Color(.88f,.72f,.45f), edge=new Color(.7f,.45f,.28f), accent=new Color(1f,.5f,.15f),
                skyTop=new Color(.35f,.55f,.85f), skyHorizon=new Color(1f,.82f,.6f), fog=new Color(1f,.85f,.65f), sun=new Color(1f,.88f,.7f),
                ambientSky=new Color(.85f,.75f,.65f), ambientGround=new Color(.6f,.45f,.3f), props=Prop.Cacti, fogDensity=0.009f, sunIntensity=1.5f,
                enemyShirts=new[]{ new Color(.9f,.55f,.15f), new Color(.6f,.2f,.1f), new Color(.95f,.9f,.75f)}, enemySkin=new Color(.85f,.6f,.4f) },

            new ThemeDef{ name="FROZEN PEAKS", sub="Cold steel, colder hearts", bossName="FROST GIANT",
                ground1=new Color(.9f,.95f,1f), ground2=new Color(.82f,.9f,.97f), edge=new Color(.55f,.7f,.85f), accent=new Color(.4f,.85f,1f),
                skyTop=new Color(.4f,.55f,.8f), skyHorizon=new Color(.85f,.92f,1f), fog=new Color(.82f,.9f,1f), sun=new Color(.85f,.92f,1f),
                ambientSky=new Color(.7f,.8f,.95f), ambientGround=new Color(.6f,.7f,.8f), props=Prop.Crystals, fogDensity=0.014f, accentGlow=1.2f, snow=true,
                enemyShirts=new[]{ new Color(.2f,.4f,.8f), new Color(.3f,.3f,.45f), new Color(.6f,.85f,1f)}, enemySkin=new Color(.7f,.85f,.95f) },

            new ThemeDef{ name="LAVA CORE", sub="The floor is literally lava", bossName="MAGMA LORD",
                ground1=new Color(.22f,.17f,.16f), ground2=new Color(.18f,.14f,.13f), edge=new Color(.12f,.1f,.1f), accent=new Color(1f,.4f,.05f),
                skyTop=new Color(.12f,.04f,.04f), skyHorizon=new Color(.7f,.2f,.05f), fog=new Color(.45f,.12f,.05f), sun=new Color(1f,.6f,.4f),
                ambientSky=new Color(.6f,.3f,.2f), ambientGround=new Color(.5f,.15f,.05f), props=Prop.LavaRocks, fogDensity=0.016f, accentGlow=3f, lavaFloor=true, sunIntensity=1.1f,
                enemyShirts=new[]{ new Color(.15f,.12f,.12f), new Color(.6f,.1f,.05f), new Color(.9f,.4f,.05f)}, enemySkin=new Color(.95f,.35f,.15f) },

            new ThemeDef{ name="NEON CITY", sub="The final arena. Only legends survive.", bossName="NEON OVERLORD",
                ground1=new Color(.08f,.07f,.14f), ground2=new Color(.1f,.09f,.17f), edge=new Color(.15f,.12f,.25f), accent=new Color(1f,.2f,.85f),
                skyTop=new Color(.03f,.02f,.08f), skyHorizon=new Color(.35f,.1f,.45f), fog=new Color(.18f,.06f,.28f), sun=new Color(.7f,.6f,1f),
                ambientSky=new Color(.4f,.3f,.7f), ambientGround=new Color(.2f,.1f,.3f), props=Prop.NeonTowers, fogDensity=0.012f, accentGlow=4f, neonGrid=true, sunIntensity=0.8f,
                enemyShirts=new[]{ new Color(.1f,.9f,1f), new Color(1f,.2f,.8f), new Color(.6f,1f,.2f)}, enemySkin=new Color(.75f,.75f,.85f) },
        };
    }

    // ───────────────────────── ACHIEVEMENTS ─────────────────────────
    public class AchDef { public string id, name, desc; public int reward; public Func<bool> done; }

    public static class Achievements
    {
        static SaveData D => Save.D;
        public static readonly AchDef[] All =
        {
            new AchDef{ id="k1",    name="First Blood",     desc="Defeat your first enemy",            reward=100,   done=()=>D.kills>=1 },
            new AchDef{ id="k100",  name="Brawler",         desc="Defeat 100 enemies",                 reward=500,   done=()=>D.kills>=100 },
            new AchDef{ id="k1000", name="Destroyer",       desc="Defeat 1,000 enemies",               reward=3000,  done=()=>D.kills>=1000 },
            new AchDef{ id="k5000", name="Unstoppable",     desc="Defeat 5,000 enemies",               reward=12000, done=()=>D.kills>=5000 },
            new AchDef{ id="b1",    name="Giant Slayer",    desc="Defeat your first boss",             reward=800,   done=()=>D.bossKills>=1 },
            new AchDef{ id="b10",   name="Boss Hunter",     desc="Defeat 10 bosses",                   reward=5000,  done=()=>D.bossKills>=10 },
            new AchDef{ id="c10",   name="Combo Starter",   desc="Reach a 10 hit combo",               reward=200,   done=()=>D.maxCombo>=10 },
            new AchDef{ id="c30",   name="Combo Master",    desc="Reach a 30 hit combo",               reward=1000,  done=()=>D.maxCombo>=30 },
            new AchDef{ id="c75",   name="Combo GOD",       desc="Reach a 75 hit combo",               reward=5000,  done=()=>D.maxCombo>=75 },
            new AchDef{ id="lv10",  name="Rising Star",     desc="Reach player level 10",              reward=1000,  done=()=>D.level>=10 },
            new AchDef{ id="lv25",  name="Veteran",         desc="Reach player level 25",              reward=6000,  done=()=>D.level>=25 },
            new AchDef{ id="rich",  name="Money Bags",      desc="Earn 25,000 coins total",            reward=2500,  done=()=>D.totalCoins>=25000 },
            new AchDef{ id="f4",    name="Collector",       desc="Own 4 fighters",                     reward=3000,  done=()=>D.owned.Count>=4 },
            new AchDef{ id="f8",    name="Hall of Legends", desc="Own ALL fighters",                   reward=20000, done=()=>D.owned.Count>=Fighters.All.Length },
            new AchDef{ id="w3",    name="Explorer",        desc="Unlock Frozen Peaks",                reward=1500,  done=()=>D.worldsUnlocked>=3 },
            new AchDef{ id="w5",    name="Conqueror",       desc="Clear NEON CITY",                    reward=15000, done=()=>D.bestWave[4]>=10 },
            new AchDef{ id="e20",   name="Endless Warrior", desc="Reach wave 20 in Endless",           reward=4000,  done=()=>D.endlessBest>=20 },
            new AchDef{ id="hard",  name="Hardcore",        desc="Clear any world on HARD or harder",  reward=5000,  done=()=>{ foreach(var c in D.clearedOnDiff) if(c>=3) return true; return false; } },
            new AchDef{ id="insane",name="INSANE LEGEND",   desc="Clear any world on INSANE",          reward=25000, done=()=>{ foreach(var c in D.clearedOnDiff) if(c>=4) return true; return false; } },
            new AchDef{ id="maxup", name="Maxed Out",       desc="Max out any upgrade",                reward=5000,  done=()=>{ for(int i=0;i<Upgrades.All.Length;i++) if(D.upg[i]>=Upgrades.All[i].max) return true; return false; } },
        };

        /// <summary>Unlocks finished achievements, pays rewards and returns how many were new.</summary>
        public static int Check()
        {
            int n = 0;
            foreach (var a in All)
            {
                if (D.ach.Contains(a.id) || !a.done()) continue;
                D.ach.Add(a.id);
                Save.AddCoins(a.reward);
                n++;
                if (UIManager.I != null) UIManager.I.Toast("ACHIEVEMENT: " + a.name, "+" + a.reward + " coins", new Color(1f, .8f, .2f));
                AudioFx.Play("levelup", 1.2f);
            }
            if (n > 0) Save.Write();
            return n;
        }
    }
}
