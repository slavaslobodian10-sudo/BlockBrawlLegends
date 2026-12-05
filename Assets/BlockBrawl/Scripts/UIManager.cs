using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem.UI;
#endif
using static BlockBrawl.UIKit;

namespace BlockBrawl
{
    public class UIManager : MonoBehaviour
    {
        public static UIManager I;
        Canvas canvas; CanvasScaler scaler; RectTransform root;
        GameObject topBar, main, worlds, fighters, upgrades, achievements, settings, hud, pause, results;
        GameObject settingsReturn;
        public bool InFighterScreen => fighters != null && fighters.activeSelf;

        static readonly Color Green = new Color(.25f, .78f, .3f), Blue = new Color(.2f, .55f, .95f), Orange = new Color(1f, .55f, .1f),
            Purple = new Color(.55f, .35f, .9f), Red = new Color(.9f, .25f, .25f), Gray = new Color(.35f, .38f, .45f), Gold = new Color(1f, .78f, .15f),
            Dark = new Color(.08f, .09f, .14f, .88f), Darker = new Color(.04f, .05f, .08f, .94f);

        // top bar
        Text coinsText, levelText; Bar xpBar;
        // main
        Button giftBtn; Text mainFighterText, title1, title2;
        // worlds
        readonly List<Action> refreshers = new List<Action>();
        // fighters
        int viewFighter;
        Text fName, fTitle, fDesc, fSpecial, fReq; Bar fHp, fDmg, fSpd; Button fAction; readonly List<Button> fButtons = new List<Button>();
        // hud
        Bar hpBar, rageBar, bossBar, hudXp; Text hpText, rageText, waveText, enemiesText, runCoinsText, comboText, comboLabel, bossName, levelHud, fpsText, hintText, announceText;
        RectTransform comboRoot, announceRoot, toastRoot, bossRoot, coinIcon;
        Image hurtImg; float hurtA;
        Bar qBar, dashBar, rBar; Text qText, rKey;
        float announceT, announceDur, comboPulseT, coinPulseT, hintT;
        // damage numbers
        class DN { public Text t; public Vector3 world; public float life; public Vector3 vel; }
        readonly List<DN> dns = new List<DN>(); int dnNext;
        // toasts
        class Toaster { public RectTransform r; public float life; }
        readonly List<Toaster> toasts = new List<Toaster>();
        // results
        Text resTitle, resStats; Button resNext, resRetry;
        // pause
        Text pauseStats;
        float fpsAcc; int fpsFrames;

        // ═════════════════════════ BUILD ═════════════════════════
        public void Build()
        {
            I = this;
            Init();
            if (FindAnyObjectByType<EventSystem>() == null)
            {
                var es = new GameObject("EventSystem", typeof(EventSystem));
#if ENABLE_INPUT_SYSTEM
                es.AddComponent<InputSystemUIInputModule>();
#else
                es.AddComponent<StandaloneInputModule>();
#endif
                DontDestroyOnLoad(es);
            }
            var cg = new GameObject("UI", typeof(RectTransform));
            DontDestroyOnLoad(cg);
            canvas = cg.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            scaler = cg.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            cg.AddComponent<GraphicRaycaster>();
            root = (RectTransform)cg.transform;

            BuildHUD();
            BuildTopBar();
            BuildMain();
            BuildWorlds();
            BuildFighters();
            BuildUpgrades();
            BuildAchievements();
            BuildSettings();
            BuildPause();
            BuildResults();
            BuildOverlays();
            ApplyScale();
        }

        public void ApplyScale()
        {
            if (scaler == null) return;
            float s = Mathf.Clamp(Save.D.settings.uiScale, 0.7f, 1.3f);
            scaler.referenceResolution = new Vector2(1920f / s, 1080f / s);
        }

        GameObject MakeScreen(string name, bool dim = false)
        {
            var r = Stretch(Node(root, name));
            if (dim) { var img = r.gameObject.AddComponent<Image>(); img.color = new Color(0, 0, 0, 0.55f); }
            r.gameObject.SetActive(false);
            return r.gameObject;
        }

        Text Header(Transform p, string s, Color c)
        {
            var t = Txt(p, s, 72, c, TextAnchor.UpperLeft);
            Place(t.rectTransform, 0, 1, 60, -30, 1080, 100); // left-aligned so it never touches the level/coin boxes
            return t;
        }

        Button BackBtn(Transform p, Action a)
        {
            var b = Btn(p, "< BACK", Gray, a, 34);
            Place((RectTransform)b.transform, 0, 0, 50, 40, 240, 80);
            return b;
        }

        void HideAll()
        {
            foreach (var g in new[] { main, worlds, fighters, upgrades, achievements, settings, hud, pause, results }) g.SetActive(false);
        }

        // ───────── top bar (coins + level) ─────────
        void BuildTopBar()
        {
            topBar = Stretch(Node(root, "TopBar")).gameObject;
            var coinBox = Panel(topBar.transform, Dark);
            Place(coinBox.rectTransform, 1, 1, -40, -30, 330, 76);
            var icon = Panel(coinBox.transform, Gold, true, "CoinIcon");
            Place(icon.rectTransform, 0, .5f, 22, 0, 40, 40); icon.rectTransform.localRotation = Quaternion.Euler(0, 0, 45);
            coinsText = Txt(coinBox.transform, "0", 40, Gold, TextAnchor.MiddleRight);
            coinsText.rectTransform.offsetMax = new Vector2(-22, 0);

            var lvBox = Panel(topBar.transform, Dark);
            Place(lvBox.rectTransform, 1, 1, -390, -30, 330, 76);
            levelText = Txt(lvBox.transform, "LV 1", 32, new Color(.5f, .9f, 1f), TextAnchor.UpperLeft);
            levelText.rectTransform.offsetMin = new Vector2(20, 0); levelText.rectTransform.offsetMax = new Vector2(-10, -8);
            xpBar = MakeBar(lvBox.transform, new Color(0, 0, 0, .5f), new Color(.4f, .85f, 1f));
            Place((RectTransform)xpBar.transform, .5f, 0, 0, 10, 290, 22);
        }

        void RefreshTop()
        {
            coinsText.text = Save.D.coins.ToString("N0");
            levelText.text = "LEVEL " + Save.D.level + "   <size=20>" + Save.D.xp + " / " + Save.XpToNext(Save.D.level) + " XP</size>";
            xpBar.Set(Save.D.xp / (float)Save.XpToNext(Save.D.level));
        }

        // ───────── main menu ─────────
        void BuildMain()
        {
            main = MakeScreen("Main");
            title1 = Txt(main.transform, "BLOCK BRAWL", 130, new Color(1f, .85f, .2f), TextAnchor.UpperLeft);
            Place(title1.rectTransform, 0, 1, 80, -40, 1100, 150);
            title2 = Txt(main.transform, "L E G E N D S", 64, new Color(1f, .45f, .2f), TextAnchor.UpperLeft);
            Place(title2.rectTransform, 0, 1, 92, -175, 900, 80);

            string[] labels = { "PLAY", "FIGHTERS", "UPGRADES", "ACHIEVEMENTS", "SETTINGS", "QUIT" };
            Color[] cols = { Green, Blue, Orange, Purple, Gray, Red };
            Action[] acts = { ShowWorlds, ShowFighters, ShowUpgrades, ShowAchievements, () => ShowSettings(main), Quit };
            for (int i = 0; i < labels.Length; i++)
            {
                var b = Btn(main.transform, labels[i], cols[i], acts[i], i == 0 ? 52 : 38);
                Place((RectTransform)b.transform, 0, 1, 90, -300 - i * 108 - (i > 0 ? 20 : 0), i == 0 ? 520 : 460, i == 0 ? 112 : 92);
                if (i == 0) b.GetComponent<UIHover>().pulse = 1f;
            }
            giftBtn = Btn(main.transform, "DAILY GIFT!", Gold, () =>
            {
                int amt = Game.I.ClaimGift();
                if (amt > 0) { AudioFx.Play("buy"); Toast("DAILY GIFT", "+" + amt + " coins!  Come back tomorrow for more", Gold); }
                RefreshMain();
            }, 32);
            Place((RectTransform)giftBtn.transform, 1, 0, -50, 50, 360, 90);
            giftBtn.GetComponent<UIHover>().pulse = 1f;

            mainFighterText = Txt(main.transform, "", 34, Color.white, TextAnchor.LowerCenter);
            Place(mainFighterText.rectTransform, .62f, 0, 0, 150, 700, 100);

            var tip = Txt(main.transform, "", 22, new Color(1, 1, 1, .7f), TextAnchor.LowerLeft, true, FontStyle.Normal);
            Place(tip.rectTransform, 0, 0, 90, 30, 1000, 40);
            tip.text = "Tip: Hit enemies without getting hit to build huge COMBOS for bonus coins!";
            refreshers.Add(() =>
            {
                string[] tips = {
                    "Tip: Hit enemies without getting hit to build huge COMBOS for bonus coins!",
                    "Tip: Fill your RAGE meter, then press R to go berserk!",
                    "Tip: Hold F to block attacks from the front.",
                    "Tip: Press RMB in the air for a ground slam!",
                    "Tip: Bosses show a red circle before they slam. MOVE!",
                    "Tip: Upgrade AIR JUMP to double-jump.",
                    "Tip: Harder difficulties give way more coins and XP.",
                    "Tip: Step on the glowing jump pads to fly!" };
                tip.text = tips[UnityEngine.Random.Range(0, tips.Length)];
            });
        }

        void RefreshMain()
        {
            var d = Fighters.All[Save.D.selected];
            mainFighterText.text = "<size=52>" + d.name + "</size>\n<color=#ffd75a>" + d.title + "</color>";
            giftBtn.gameObject.SetActive(Game.I.GiftAvailable);
            if (Game.I.GiftAvailable) giftBtn.Label().text = "DAILY GIFT!\n<size=22>+" + Game.I.GiftAmount + " coins</size>";
        }

        // ───────── world select ─────────
        int diffView => Save.D.settings.difficulty;
        static readonly string[] DiffNames = { "EASY", "NORMAL", "HARD", "INSANE" };
        static readonly Color[] DiffCols = { new Color(.4f, .9f, .4f), Color.white, new Color(1f, .6f, .2f), new Color(1f, .25f, .25f) };
        Text diffText;
        readonly List<Action> worldRefresh = new List<Action>();

        void BuildWorlds()
        {
            worlds = MakeScreen("Worlds", true);
            Header(worlds.transform, "CHOOSE YOUR ARENA", Color.white);
            for (int i = 0; i < Themes.All.Length; i++)
            {
                int w = i;
                var th = Themes.All[i];
                var card = Panel(worlds.transform, Color.Lerp(th.skyTop, Color.black, 0.35f));
                Place(card.rectTransform, .5f, .5f, (i - 2) * 350, 60, 330, 470);
                var band = Panel(card.transform, th.ground1);
                Place(band.rectTransform, .5f, 1, 0, -14, 300, 140);
                var acc = Panel(band.transform, th.accent);
                Place(acc.rectTransform, .5f, 0, 0, 14, 120, 18);
                var num = Txt(band.transform, (i + 1).ToString(), 80, Color.white);
                var nm = Txt(card.transform, th.name, 34, Color.white);
                Place(nm.rectTransform, .5f, 1, 0, -170, 310, 90);
                var sub = Txt(card.transform, th.sub, 22, new Color(1, 1, 1, .8f), TextAnchor.UpperCenter, false, FontStyle.Italic);
                Place(sub.rectTransform, .5f, 1, 0, -255, 290, 60);
                var info = Txt(card.transform, "", 24, Color.white);
                Place(info.rectTransform, .5f, 0, 0, 115, 300, 80);
                var go = Btn(card.transform, "FIGHT!", Green, () => Game.I.StartRun(w, false), 38);
                Place((RectTransform)go.transform, .5f, 0, 0, 22, 260, 80);
                var lockImg = Panel(card.transform, new Color(.03f, .03f, .06f, .93f));
                Stretch(lockImg.rectTransform);
                var lockT = Txt(lockImg.transform, "LOCKED\n<size=22>Beat " + (i > 0 ? Themes.All[i - 1].name : "") + "\nto unlock</size>", 42, new Color(1, 1, 1, .9f));
                worldRefresh.Add(() =>
                {
                    bool unlocked = w < Save.D.worldsUnlocked;
                    lockImg.gameObject.SetActive(!unlocked);
                    nm.gameObject.SetActive(unlocked); sub.gameObject.SetActive(unlocked); info.gameObject.SetActive(unlocked);
                    go.interactable = unlocked;
                    int best = Save.D.bestWave[w];
                    string stars = "";
                    for (int s = 0; s < 4; s++) stars += Save.D.clearedOnDiff[w] > s ? "<color=#ffd030>★</color>" : "<color=#ffffff40>★</color>";
                    info.text = (best >= WaveManager.WavesPerWorld ? "<color=#7dff7d>CLEARED</color>" : "Best: wave " + best + "/" + WaveManager.WavesPerWorld) + "\n" + stars;
                });
            }
            // difficulty
            var dRow = Panel(worlds.transform, Dark);
            Place(dRow.rectTransform, .5f, 0, -260, 150, 760, 110);
            var dl = Txt(dRow.transform, "DIFFICULTY", 26, new Color(1, 1, 1, .7f), TextAnchor.UpperCenter);
            dl.rectTransform.offsetMax = new Vector2(0, -6);
            diffText = Txt(dRow.transform, "", 44, Color.white);
            diffText.rectTransform.offsetMin = new Vector2(0, -12);
            var minus = Btn(dRow.transform, "<", Gray, () => { Save.D.settings.difficulty = (Save.D.settings.difficulty + 3) % 4; Save.Write(); RefreshWorlds(); }, 44);
            Place((RectTransform)minus.transform, 0, .5f, 16, 0, 90, 80);
            var plus = Btn(dRow.transform, ">", Gray, () => { Save.D.settings.difficulty = (Save.D.settings.difficulty + 1) % 4; Save.Write(); RefreshWorlds(); }, 44);
            Place((RectTransform)plus.transform, 1, .5f, -16, 0, 90, 80);

            var endless = Btn(worlds.transform, "ENDLESS MODE", Purple, () => Game.I.StartRun(0, true), 34);
            Place((RectTransform)endless.transform, .5f, 0, 390, 150, 460, 110);
            worldRefresh.Add(() =>
            {
                bool ok = Save.D.worldsUnlocked >= 3;
                endless.interactable = ok;
                endless.Label().text = ok ? "ENDLESS MODE\n<size=22>Best: wave " + Save.D.endlessBest + "</size>" : "ENDLESS MODE\n<size=22>Unlocks at world 3</size>";
            });
            BackBtn(worlds.transform, ShowMain);
        }

        void RefreshWorlds()
        {
            int d = diffView;
            string[] info = { "weaker enemies, x1 coins", "x1.35 coins & XP", "tough!  x1.7 coins", "brutal!!  x2 coins" };
            diffText.text = "<color=#" + ColorUtility.ToHtmlStringRGB(DiffCols[d]) + ">" + DiffNames[d] + "</color>  <size=22>" + info[d] + "</size>";
            foreach (var a in worldRefresh) a();
        }

        // ───────── fighters ─────────
        void BuildFighters()
        {
            fighters = MakeScreen("Fighters");
            var hdr = Header(fighters.transform, "FIGHTERS", Color.white);
            for (int i = 0; i < Fighters.All.Length; i++)
            {
                int f = i;
                var b = Btn(fighters.transform, Fighters.All[i].name, Gray, () => { viewFighter = f; Game.I.ShowShowcase(f); RefreshFighters(); }, 30);
                Place((RectTransform)b.transform, 0, 1, 50, -150 - i * 98, 420, 88);
                b.Label().alignment = TextAnchor.MiddleLeft;
                b.Label().rectTransform.offsetMin = new Vector2(24, 4);
                fButtons.Add(b);
            }
            var info = Panel(fighters.transform, Dark);
            Place(info.rectTransform, 1, .5f, -50, 10, 640, 820);
            fName = Txt(info.transform, "", 64, Color.white, TextAnchor.UpperLeft); Place(fName.rectTransform, 0, 1, 30, -20, 580, 80);
            fTitle = Txt(info.transform, "", 30, Gold, TextAnchor.UpperLeft); Place(fTitle.rectTransform, 0, 1, 32, -95, 580, 40);
            fDesc = Txt(info.transform, "", 26, new Color(1, 1, 1, .85f), TextAnchor.UpperLeft, false, FontStyle.Normal); Place(fDesc.rectTransform, 0, 1, 32, -145, 576, 80);
            string[] sn = { "HEALTH", "POWER", "SPEED" };
            Color[] sc = { new Color(.3f, .9f, .4f), new Color(1f, .35f, .3f), new Color(.3f, .8f, 1f) };
            Bar[] bars = new Bar[3];
            for (int s = 0; s < 3; s++)
            {
                var l = Txt(info.transform, sn[s], 24, Color.white, TextAnchor.MiddleLeft); Place(l.rectTransform, 0, 1, 32, -250 - s * 52, 160, 40);
                bars[s] = MakeBar(info.transform, new Color(0, 0, 0, .5f), sc[s]); Place((RectTransform)bars[s].transform, 0, 1, 190, -250 - s * 52, 410, 34);
            }
            fHp = bars[0]; fDmg = bars[1]; fSpd = bars[2];
            var spPanel = Panel(info.transform, new Color(1, 1, 1, .07f)); Place(spPanel.rectTransform, .5f, 1, 0, -420, 590, 190);
            fSpecial = Txt(spPanel.transform, "", 26, Color.white, TextAnchor.UpperLeft, false, FontStyle.Normal);
            fSpecial.rectTransform.offsetMin = new Vector2(20, 10); fSpecial.rectTransform.offsetMax = new Vector2(-20, -14);
            fReq = Txt(info.transform, "", 26, new Color(1, .6f, .5f)); Place(fReq.rectTransform, .5f, 0, 0, 150, 580, 40);
            fAction = Btn(info.transform, "SELECT", Green, FighterAction, 40); Place((RectTransform)fAction.transform, .5f, 0, 0, 40, 560, 100);
            BackBtn(fighters.transform, ShowMain);
        }

        void FighterAction()
        {
            var d = Fighters.All[viewFighter];
            if (Save.D.owned.Contains(viewFighter)) { Save.D.selected = viewFighter; AudioFx.Play("buy"); }
            else if (Save.D.level >= d.levelReq && Save.D.coins >= d.price)
            {
                Save.D.coins -= d.price; Save.D.owned.Add(viewFighter); Save.D.selected = viewFighter;
                AudioFx.Play("levelup");
                Toast("NEW FIGHTER!", d.name + " joined your team", Gold);
                if (Game.I.showcase != null) Game.I.showcase.Cheer(1.5f);
                FX.Burst(new Vector3(0, 1.5f, 0), d.look.accent, 40, 10f, 0.25f, 1f);
            }
            else { AudioFx.Play("deny"); return; }
            Save.Write(); RefreshFighters(); RefreshTop();
        }

        void RefreshFighters()
        {
            for (int i = 0; i < fButtons.Count; i++)
            {
                var d = Fighters.All[i];
                string status = Save.D.selected == i ? "<color=#7dff7d>EQUIPPED</color>" : Save.D.owned.Contains(i) ? "<color=#a0d8ff>OWNED</color>" :
                    Save.D.level < d.levelReq ? "<color=#ff8c7a>LV " + d.levelReq + "</color>" : "<color=#ffd75a>" + d.price.ToString("N0") + "</color>";
                fButtons[i].Label().text = d.name + "   <size=22>" + status + "</size>";
                fButtons[i].GetComponent<Image>().color = i == viewFighter ? Blue : Gray;
            }
            var f = Fighters.All[viewFighter];
            fName.text = f.name; fTitle.text = f.title; fDesc.text = f.desc;
            fHp.Set(f.hp / 1.8f); fDmg.Set(f.dmg / 1.9f); fSpd.Set(f.speed / 1.35f);
            fSpecial.text = "<b><size=30><color=#" + ColorUtility.ToHtmlStringRGB(f.look.accent) + ">[Q] " + f.specialName + "</color></size></b>\n" + f.specialDesc + "\n<color=#ffffff99>Cooldown: " + f.specialCd.ToString("0.#") + "s</color>";
            bool owned = Save.D.owned.Contains(viewFighter);
            fReq.text = "";
            if (Save.D.selected == viewFighter) { fAction.Label().text = "EQUIPPED"; fAction.interactable = false; fAction.GetComponent<Image>().color = Gray; }
            else if (owned) { fAction.Label().text = "EQUIP"; fAction.interactable = true; fAction.GetComponent<Image>().color = Green; }
            else if (Save.D.level < f.levelReq) { fAction.Label().text = "LOCKED"; fAction.interactable = false; fAction.GetComponent<Image>().color = Gray; fReq.text = "Reach LEVEL " + f.levelReq + " to unlock (you are " + Save.D.level + ")"; }
            else
            {
                bool afford = Save.D.coins >= f.price;
                fAction.Label().text = "BUY  " + f.price.ToString("N0");
                fAction.interactable = afford;
                fAction.GetComponent<Image>().color = afford ? Gold : Gray;
                if (!afford) fReq.text = "Need " + (f.price - Save.D.coins).ToString("N0") + " more coins";
            }
        }

        // ───────── upgrades ─────────
        readonly List<Action> upgRefresh = new List<Action>();
        void BuildUpgrades()
        {
            upgrades = MakeScreen("Upgrades", true);
            Header(upgrades.transform, "UPGRADES", Color.white);
            int cols = 4;
            for (int i = 0; i < Upgrades.All.Length; i++)
            {
                int u = i;
                var def = Upgrades.All[i];
                int cx = i % cols, cy = i / cols;
                var card = Panel(upgrades.transform, Dark);
                Place(card.rectTransform, .5f, 1, (cx - 1.5f) * 440, -150 - cy * 200, 420, 186);
                var stripe = Panel(card.transform, def.color); Place(stripe.rectTransform, 0, .5f, 10, 0, 14, 160);
                var nm = Txt(card.transform, def.name, 32, def.color, TextAnchor.UpperLeft); Place(nm.rectTransform, 0, 1, 36, -12, 250, 44);
                var lv = Txt(card.transform, "", 24, Color.white, TextAnchor.UpperRight); Place(lv.rectTransform, 1, 1, -16, -16, 140, 40);
                var ds = Txt(card.transform, def.desc, 20, new Color(1, 1, 1, .7f), TextAnchor.UpperLeft, false, FontStyle.Normal); Place(ds.rectTransform, 0, 1, 36, -54, 370, 30);
                var ef = Txt(card.transform, "", 22, Color.white, TextAnchor.UpperLeft, false); Place(ef.rectTransform, 0, 1, 36, -82, 370, 30);
                var pips = MakeBar(card.transform, new Color(0, 0, 0, .5f), def.color); Place((RectTransform)pips.transform, 0, 0, 36, 18, 180, 26);
                var buy = Btn(card.transform, "", Gold, () => BuyUpgrade(u), 28); Place((RectTransform)buy.transform, 1, 0, -14, 12, 180, 64);
                upgRefresh.Add(() =>
                {
                    int l = Save.D.upg[u];
                    bool max = l >= def.max;
                    lv.text = "LV " + l + "/" + def.max;
                    ef.text = max ? def.effect(l) + "  <color=#7dff7d>MAX</color>" : (l > 0 ? def.effect(l) + " → " : "") + "<color=#7dff7d>" + def.effect(l + 1) + "</color>";
                    pips.Set(l / (float)def.max);
                    int cost = Upgrades.Cost(u, l);
                    buy.Label().text = max ? "MAXED" : cost.ToString("N0");
                    buy.interactable = !max && Save.D.coins >= cost;
                    buy.GetComponent<Image>().color = max ? Gray : (Save.D.coins >= cost ? Gold : Gray);
                });
            }
            var note = Txt(upgrades.transform, "Upgrades are permanent and work for every fighter.", 24, new Color(1, 1, 1, .6f), TextAnchor.LowerCenter, false, FontStyle.Italic);
            Place(note.rectTransform, .5f, 0, 0, 50, 1000, 40);
            BackBtn(upgrades.transform, ShowMain);
        }

        void BuyUpgrade(int u)
        {
            int l = Save.D.upg[u];
            if (l >= Upgrades.All[u].max) return;
            int cost = Upgrades.Cost(u, l);
            if (Save.D.coins < cost) { AudioFx.Play("deny"); return; }
            Save.D.coins -= cost; Save.D.upg[u]++;
            AudioFx.Play("buy", 1f + l * 0.02f);
            Save.Write();
            Achievements.Check();
            RefreshUpgrades(); RefreshTop();
        }

        void RefreshUpgrades() { foreach (var a in upgRefresh) a(); }

        // ───────── achievements ─────────
        readonly List<Action> achRefresh = new List<Action>();
        Text achCount;
        void BuildAchievements()
        {
            achievements = MakeScreen("Achievements", true);
            Header(achievements.transform, "ACHIEVEMENTS", Color.white);
            achCount = Txt(achievements.transform, "", 28, Gold); Place(achCount.rectTransform, .5f, 1, 0, -125, 800, 40);
            int n = Achievements.All.Length, half = (n + 1) / 2;
            for (int i = 0; i < n; i++)
            {
                var a = Achievements.All[i];
                int col = i / half, row = i % half;
                var p = Panel(achievements.transform, Dark);
                Place(p.rectTransform, .5f, 1, (col == 0 ? -1 : 1) * 445, -165 - row * 76, 870, 68);
                var check = Panel(p.transform, Gray); Place(check.rectTransform, 0, .5f, 14, 0, 46, 46);
                var nm = Txt(p.transform, a.name, 28, Color.white, TextAnchor.MiddleLeft); Place(nm.rectTransform, 0, .5f, 80, 10, 460, 36);
                var ds = Txt(p.transform, a.desc, 20, new Color(1, 1, 1, .7f), TextAnchor.MiddleLeft, false, FontStyle.Normal); Place(ds.rectTransform, 0, .5f, 80, -16, 560, 30);
                var rw = Txt(p.transform, "+" + a.reward.ToString("N0"), 26, Gold, TextAnchor.MiddleRight); Place(rw.rectTransform, 1, .5f, -20, 0, 200, 40);
                achRefresh.Add(() =>
                {
                    bool done = Save.D.ach.Contains(a.id);
                    check.color = done ? Green : new Color(1, 1, 1, .12f);
                    nm.color = done ? new Color(.6f, 1f, .6f) : Color.white;
                    rw.color = done ? new Color(1, 1, 1, .4f) : Gold;
                });
            }
            BackBtn(achievements.transform, ShowMain);
        }

        // ───────── settings ─────────
        GameObject[] tabs; Button[] tabBtns; readonly List<Action> setRefresh = new List<Action>();
        static SettingsData s => Save.D.settings; // always the live settings object (survives reset/defaults)
        int resetClicks;
        void BuildSettings()
        {
            settings = MakeScreen("Settings", true);
            Header(settings.transform, "SETTINGS", Color.white);
            string[] names = { "AUDIO", "CONTROLS", "GRAPHICS", "GAMEPLAY" };
            tabs = new GameObject[names.Length]; tabBtns = new Button[names.Length];
            var frame = Panel(settings.transform, Darker); Place(frame.rectTransform, .5f, .5f, 0, -50, 1300, 760);
            for (int i = 0; i < names.Length; i++)
            {
                int t = i;
                tabBtns[i] = Btn(settings.transform, names[i], Gray, () => ShowTab(t), 30);
                Place((RectTransform)tabBtns[i].transform, .5f, 1, (i - 1.5f) * 300, -135, 280, 70);
                tabs[i] = Stretch(Node(frame.transform, names[i])).gameObject;
            }
            // AUDIO
            int r = 0;
            Row(tabs[0], r++, "Master volume", () => Pct(s.master), d => s.master = Step(s.master, d, 0.1f, 0f, 1f));
            Row(tabs[0], r++, "Music volume", () => Pct(s.music), d => s.music = Step(s.music, d, 0.1f, 0f, 1f));
            Row(tabs[0], r++, "Sound effects", () => Pct(s.sfx), d => { s.sfx = Step(s.sfx, d, 0.1f, 0f, 1f); AudioFx.Play("coin"); });
            // CONTROLS
            r = 0;
            Row(tabs[1], r++, "Mouse sensitivity", () => s.sens.ToString("0.0"), d => s.sens = Step(s.sens, d, 0.1f, 0.2f, 4f));
            Row(tabs[1], r++, "Invert camera Y", () => OnOff(s.invertY), d => s.invertY = !s.invertY);
            Row(tabs[1], r++, "Field of view", () => Mathf.RoundToInt(s.fov).ToString(), d => s.fov = Step(s.fov, d, 5f, 50f, 100f));
            Row(tabs[1], r++, "Camera distance", () => s.camDistance.ToString("0.0") + " m", d => s.camDistance = Step(s.camDistance, d, 0.5f, 3.5f, 12f));
            Row(tabs[1], r++, "Auto-aim attacks", () => OnOff(s.autoAim), d => s.autoAim = !s.autoAim);
            var help = Txt(tabs[1].transform,
                "<color=#ffd75a>WASD</color> move   <color=#ffd75a>MOUSE</color> look   <color=#ffd75a>SPACE</color> jump   <color=#ffd75a>SHIFT/E</color> dash\n" +
                "<color=#ffd75a>LEFT CLICK</color> punch combo   <color=#ffd75a>RIGHT CLICK</color> kick (in air: slam)   <color=#ffd75a>F / CTRL</color> block\n" +
                "<color=#ffd75a>Q</color> special power   <color=#ffd75a>R</color> RAGE mode   <color=#ffd75a>SCROLL</color> zoom   <color=#ffd75a>ESC</color> pause\n" +
                "<size=22><color=#ffffff99>Gamepad: stick move, A jump, X punch, Y kick, B dash, RB special, LB rage, LT block</color></size>",
                24, Color.white, TextAnchor.UpperCenter, false, FontStyle.Normal);
            Place(help.rectTransform, .5f, 0, 0, 40, 1200, 170);
            // GRAPHICS
            r = 0;
            string[] presets = { "LOW", "MEDIUM", "HIGH", "ULTRA" };
            Row(tabs[2], r++, "Quality preset", () => presets[s.preset], d =>
            {
                s.preset = Mathf.Clamp(s.preset + d, 0, 3);
                s.shadows = s.preset >= 1; s.bloom = s.preset >= 1; s.particles = s.preset >= 1; s.vignette = s.preset >= 2;
                s.renderScale = s.preset == 0 ? 0.75f : (s.preset == 3 ? 1.25f : 1f);
            });
            Row(tabs[2], r++, "Render resolution", () => Mathf.RoundToInt(s.renderScale * 100) + "%", d => s.renderScale = Step(s.renderScale, d, 0.05f, 0.5f, 1.5f));
            Row(tabs[2], r++, "Shadows", () => OnOff(s.shadows), d => s.shadows = !s.shadows);
            Row(tabs[2], r++, "Bloom glow", () => OnOff(s.bloom), d => s.bloom = !s.bloom);
            Row(tabs[2], r++, "Vignette", () => OnOff(s.vignette), d => s.vignette = !s.vignette);
            Row(tabs[2], r++, "Particles", () => s.particles ? "FULL" : "REDUCED", d => s.particles = !s.particles);
            Row(tabs[2], r++, "V-Sync", () => OnOff(s.vsync), d => s.vsync = !s.vsync);
            string[] caps = { "30", "60", "120", "144", "UNLIMITED" };
            Row(tabs[2], r++, "FPS limit (V-Sync off)", () => caps[s.fpsCap], d => s.fpsCap = Mathf.Clamp(s.fpsCap + d, 0, 4));
            Row(tabs[2], r++, "Fullscreen", () => OnOff(s.fullscreen), d => s.fullscreen = !s.fullscreen);
            // GAMEPLAY
            r = 0;
            Row(tabs[3], r++, "Difficulty", () => DiffNames[s.difficulty], d => s.difficulty = Mathf.Clamp(s.difficulty + d, 0, 3));
            Row(tabs[3], r++, "Screen shake", () => s.shake ? Pct(s.shakeAmt) : "OFF", d =>
            {
                if (!s.shake) { s.shake = true; s.shakeAmt = 0.5f; }
                else { s.shakeAmt = Mathf.Round((s.shakeAmt + d * 0.25f) * 4f) / 4f; if (s.shakeAmt <= 0.01f) { s.shake = false; s.shakeAmt = 0.25f; } s.shakeAmt = Mathf.Min(s.shakeAmt, 2f); }
            });
            Row(tabs[3], r++, "Hit-stop (impact freeze)", () => OnOff(s.hitStop), d => s.hitStop = !s.hitStop);
            Row(tabs[3], r++, "Damage numbers", () => OnOff(s.dmgNumbers), d => s.dmgNumbers = !s.dmgNumbers);
            Row(tabs[3], r++, "Enemy health bars", () => OnOff(s.enemyBars), d => s.enemyBars = !s.enemyBars);
            Row(tabs[3], r++, "Show FPS", () => OnOff(s.showFps), d => s.showFps = !s.showFps);
            Row(tabs[3], r++, "Interface size", () => Pct(s.uiScale), d => s.uiScale = Step(s.uiScale, d, 0.05f, 0.75f, 1.25f));
            var reset = Btn(tabs[3].transform, "RESET ALL PROGRESS", Red, () =>
            {
                resetClicks++;
                if (resetClicks >= 3) { Save.ResetAll(); resetClicks = 0; Toast("PROGRESS RESET", "Starting fresh!", Red); Game.I.ApplySettings(); RefreshAllSettings(); RefreshTop(); }
                else Toast("Are you sure?", "Click " + (3 - resetClicks) + " more time(s) to erase everything", Red);
            }, 26);
            Place((RectTransform)reset.transform, .5f, 0, 0, 30, 420, 70);

            var reset2 = Btn(settings.transform, "DEFAULTS", Gray, () => { Save.D.settings = new SettingsData(); Save.Write(); Game.I.ApplySettings(); RefreshAllSettings(); Toast("SETTINGS", "Restored defaults", Blue); }, 28);
            Place((RectTransform)reset2.transform, 1, 0, -50, 40, 240, 80);
            BackBtn(settings.transform, () => { if (settingsReturn == pause) ShowPause(); else ShowMain(); });
            ShowTab(0);
        }

        void ShowTab(int t)
        {
            for (int i = 0; i < tabs.Length; i++)
            {
                tabs[i].SetActive(i == t);
                tabBtns[i].GetComponent<Image>().color = i == t ? Blue : Gray;
            }
            resetClicks = 0;
        }

        static string Pct(float v) => Mathf.RoundToInt(v * 100) + "%";
        static string OnOff(bool b) => b ? "<color=#7dff7d>ON</color>" : "<color=#ff7d7d>OFF</color>";
        static float Step(float v, int d, float step, float min, float max) => Mathf.Clamp(Mathf.Round((v + d * step) / step) * step, min, max);

        void Row(GameObject tab, int idx, string label, Func<string> get, Action<int> change)
        {
            var p = Panel(tab.transform, new Color(1, 1, 1, idx % 2 == 0 ? .06f : .03f));
            Place(p.rectTransform, .5f, 1, 0, -30 - idx * 74, 1220, 66);
            var l = Txt(p.transform, label, 28, Color.white, TextAnchor.MiddleLeft, false, FontStyle.Normal);
            l.rectTransform.offsetMin = new Vector2(30, 0);
            var val = Txt(p.transform, "", 30, Color.white, TextAnchor.MiddleCenter);
            Place(val.rectTransform, 1, .5f, -94, 0, 240, 60);
            Action refresh = () => val.text = get();
            Action<int> apply = d => { change(d); Save.Write(); Game.I.ApplySettings(); refresh(); };
            var minus = Btn(p.transform, "<", Gray, () => apply(-1), 32); Place((RectTransform)minus.transform, 1, .5f, -344, 0, 70, 54);
            var plus = Btn(p.transform, ">", Gray, () => apply(1), 32); Place((RectTransform)plus.transform, 1, .5f, -14, 0, 70, 54);
            setRefresh.Add(refresh);
        }

        void RefreshAllSettings() { foreach (var a in setRefresh) a(); }

        // ───────── HUD ─────────
        void BuildHUD()
        {
            hud = MakeScreen("HUD");
            // HP
            var hpBox = Panel(hud.transform, Dark); Place(hpBox.rectTransform, 0, 1, 30, -26, 600, 136);
            levelHud = Txt(hpBox.transform, "LV 1", 26, new Color(.5f, .9f, 1f), TextAnchor.UpperLeft); Place(levelHud.rectTransform, 0, 1, 18, -8, 300, 34);
            hpBar = MakeBar(hpBox.transform, new Color(0, 0, 0, .55f), new Color(.3f, .9f, .4f), false, true); Place((RectTransform)hpBar.transform, 0, 1, 14, -42, 572, 44);
            hpText = Txt(hpBar.transform, "", 24, Color.white);
            rageBar = MakeBar(hpBox.transform, new Color(0, 0, 0, .55f), new Color(1f, .45f, .1f)); Place((RectTransform)rageBar.transform, 0, 1, 14, -92, 430, 28);
            rageText = Txt(hpBox.transform, "RAGE", 22, new Color(1f, .6f, .3f), TextAnchor.MiddleLeft); Place(rageText.rectTransform, 0, 1, 456, -92, 140, 28);
            hudXp = MakeBar(hpBox.transform, new Color(0, 0, 0, .4f), new Color(.4f, .85f, 1f)); Place((RectTransform)hudXp.transform, 0, 1, 140, -10, 446, 18);
            // wave
            var wb = Panel(hud.transform, Dark); Place(wb.rectTransform, .5f, 1, 0, -20, 360, 96);
            waveText = Txt(wb.transform, "WAVE 1", 40, Color.white, TextAnchor.UpperCenter); waveText.rectTransform.offsetMax = new Vector2(0, -6);
            enemiesText = Txt(wb.transform, "", 22, new Color(1, 1, 1, .75f), TextAnchor.LowerCenter, false); enemiesText.rectTransform.offsetMin = new Vector2(0, 8);
            // boss bar
            bossRoot = Node(hud.transform, "Boss"); Place(bossRoot, .5f, 1, 0, -126, 980, 80);
            bossName = Txt(bossRoot, "", 30, new Color(1f, .4f, .3f), TextAnchor.UpperCenter);
            bossBar = MakeBar(bossRoot, new Color(0, 0, 0, .65f), new Color(.9f, .15f, .15f), false, true); Place((RectTransform)bossBar.transform, .5f, 0, 0, 0, 980, 40);
            // coins this run
            var cb = Panel(hud.transform, Dark); Place(cb.rectTransform, 1, 1, -30, -26, 300, 76);
            var ci = Panel(cb.transform, Gold); Place(ci.rectTransform, 0, .5f, 22, 0, 36, 36); ci.rectTransform.localRotation = Quaternion.Euler(0, 0, 45); coinIcon = ci.rectTransform;
            runCoinsText = Txt(cb.transform, "0", 38, Gold, TextAnchor.MiddleRight); runCoinsText.rectTransform.offsetMax = new Vector2(-20, 0);
            // combo
            comboRoot = Node(hud.transform, "Combo"); Place(comboRoot, 1, .5f, -120, 160, 340, 170);
            comboText = Txt(comboRoot, "", 96, new Color(1f, .85f, .2f)); comboText.rectTransform.offsetMin = new Vector2(0, 30);
            comboLabel = Txt(comboRoot, "COMBO", 30, Color.white, TextAnchor.LowerCenter);
            // abilities
            string[] keys = { "Q", "SHIFT", "R" };
            Color[] kc = { new Color(.6f, .5f, 1f), new Color(.5f, .85f, 1f), new Color(1f, .45f, .1f) };
            Bar[] ab = new Bar[3]; Text[] at = new Text[3];
            for (int i = 0; i < 3; i++)
            {
                var box = Panel(hud.transform, Dark); Place(box.rectTransform, 1, 0, -30 - (2 - i) * 150, 30, 136, 136);
                ab[i] = MakeBar(box.transform, new Color(0, 0, 0, .3f), new Color(kc[i].r, kc[i].g, kc[i].b, .55f), true);
                Stretch((RectTransform)ab[i].transform, 6, 6, 6, 6);
                at[i] = Txt(box.transform, "", 20, Color.white, TextAnchor.LowerCenter); at[i].rectTransform.offsetMin = new Vector2(4, 10);
                var k = Txt(box.transform, keys[i], 34, kc[i], TextAnchor.UpperCenter); k.rectTransform.offsetMax = new Vector2(0, -10);
                if (i == 2) rKey = k;
            }
            qBar = ab[0]; dashBar = ab[1]; rBar = ab[2]; qText = at[0]; at[1].text = "DASH"; at[2].text = "RAGE";
            // hints, fps
            hintText = Txt(hud.transform, "WASD move • MOUSE look • LMB punch • RMB kick • Q special • R rage • SHIFT dash • F block • SPACE jump", 22, new Color(1, 1, 1, .8f), TextAnchor.LowerLeft, true, FontStyle.Normal);
            Place(hintText.rectTransform, 0, 0, 30, 30, 1300, 40);
            fpsText = Txt(hud.transform, "", 20, new Color(.6f, 1f, .6f), TextAnchor.UpperLeft, true, FontStyle.Normal); Place(fpsText.rectTransform, 0, 1, 34, -168, 200, 30);
        }

        void BuildOverlays()
        {
            hurtImg = Panel(root, new Color(1, 0, 0, 0), false, "Hurt"); Stretch(hurtImg.rectTransform); hurtImg.raycastTarget = false;
            announceRoot = Node(root, "Announce"); Place(announceRoot, .5f, .5f, 0, 230, 1600, 160);
            announceText = Txt(announceRoot, "", 100, Color.white);
            toastRoot = Node(root, "Toasts"); Place(toastRoot, 1, 1, -30, -120, 520, 600);
            for (int i = 0; i < 40; i++)
            {
                var t = Txt(root, "", 36, Color.white);
                t.rectTransform.anchorMin = t.rectTransform.anchorMax = new Vector2(.5f, .5f);
                t.rectTransform.sizeDelta = new Vector2(300, 80);
                t.gameObject.SetActive(false);
                dns.Add(new DN { t = t });
            }
        }

        // ───────── pause & results ─────────
        void BuildPause()
        {
            pause = MakeScreen("Pause", true);
            var t = Txt(pause.transform, "PAUSED", 110, Color.white); Place(t.rectTransform, .5f, .5f, 0, 300, 1000, 140);
            pauseStats = Txt(pause.transform, "", 28, new Color(1, 1, 1, .8f), TextAnchor.MiddleCenter, false, FontStyle.Normal); Place(pauseStats.rectTransform, .5f, .5f, 0, 190, 1000, 60);
            var r = Btn(pause.transform, "RESUME", Green, () => Game.I.Pause(false), 42); Place((RectTransform)r.transform, .5f, .5f, 0, 70, 480, 100);
            var s = Btn(pause.transform, "SETTINGS", Gray, () => ShowSettings(pause), 36); Place((RectTransform)s.transform, .5f, .5f, 0, -50, 480, 90);
            var q = Btn(pause.transform, "QUIT TO MENU", Red, () => { Save.Write(); Game.I.GoMenu(); }, 36); Place((RectTransform)q.transform, .5f, .5f, 0, -160, 480, 90);
            var note = Txt(pause.transform, "Coins you collected are already saved.", 22, new Color(1, 1, 1, .6f), TextAnchor.MiddleCenter, false, FontStyle.Italic); Place(note.rectTransform, .5f, .5f, 0, -240, 800, 40);
        }

        void BuildResults()
        {
            results = MakeScreen("Results", true);
            var panel = Panel(results.transform, Darker); Place(panel.rectTransform, .5f, .5f, 0, 0, 1000, 760);
            resTitle = Txt(panel.transform, "", 110, Color.white); Place(resTitle.rectTransform, .5f, 1, 0, -30, 980, 140);
            resStats = Txt(panel.transform, "", 34, Color.white, TextAnchor.UpperCenter, false, FontStyle.Normal); Place(resStats.rectTransform, .5f, 1, 0, -190, 900, 340);
            resNext = Btn(panel.transform, "NEXT WORLD", Green, () => Game.I.StartRun(Mathf.Min(Game.I.worldIndex + 1, Themes.All.Length - 1), false), 36);
            Place((RectTransform)resNext.transform, .5f, 0, -230, 150, 420, 96);
            resRetry = Btn(panel.transform, "RETRY", Orange, () => Game.I.StartRun(Game.I.worldIndex, Game.I.endless), 36);
            Place((RectTransform)resRetry.transform, .5f, 0, 230, 150, 420, 96);
            var up = Btn(panel.transform, "UPGRADES", Blue, () => { Game.I.GoMenu(); ShowUpgrades(); }, 32);
            Place((RectTransform)up.transform, .5f, 0, -230, 40, 420, 86);
            var mm = Btn(panel.transform, "MAIN MENU", Gray, () => Game.I.GoMenu(), 32);
            Place((RectTransform)mm.transform, .5f, 0, 230, 40, 420, 86);
        }

        // ═════════════════════════ SHOW ═════════════════════════
        void Menu(GameObject screen, CamMode cam)
        {
            HideAll();
            topBar.SetActive(true);
            screen.SetActive(true);
            Game.I.rig.mode = cam;
            RefreshTop();
        }

        public void ShowMain()
        {
            if (Game.I.showcase == null || Game.I.showcase.look != Fighters.All[Save.D.selected].look) Game.I.ShowShowcase(Save.D.selected);
            Menu(main, CamMode.MenuOrbit);
            foreach (var a in refreshers) a();
            RefreshMain();
        }
        public void ShowWorlds() { Menu(worlds, CamMode.MenuOrbit); RefreshWorlds(); }
        public void ShowFighters()
        {
            viewFighter = Save.D.selected;
            Game.I.ShowShowcase(viewFighter);
            Game.I.rig.previewOffset = new Vector3(-0.5f, 0, 0);
            Menu(fighters, CamMode.Preview);
            RefreshFighters();
        }
        public void ShowUpgrades() { Menu(upgrades, CamMode.MenuOrbit); RefreshUpgrades(); }
        public void ShowAchievements()
        {
            Menu(achievements, CamMode.MenuOrbit);
            foreach (var a in achRefresh) a();
            achCount.text = Save.D.ach.Count + " / " + Achievements.All.Length + " unlocked   •   " + Save.D.kills.ToString("N0") + " total KOs   •   best combo " + Save.D.maxCombo;
        }
        public void ShowSettings(GameObject from)
        {
            settingsReturn = from;
            HideAll();
            topBar.SetActive(from != pause);
            settings.SetActive(true);
            RefreshAllSettings();
        }
        public void ShowHUD()
        {
            HideAll(); topBar.SetActive(false); hud.SetActive(true);
            hintT = 25f;
        }
        public void ShowPause()
        {
            HideAll(); topBar.SetActive(false); pause.SetActive(true);
            var g = Game.I;
            pauseStats.text = (g.endless ? "Endless" : Themes.All[g.worldIndex].name) + "  •  Wave " + g.waves.wave + "  •  " + g.runKills + " KOs  •  +" + g.runCoins.ToString("N0") + " coins";
        }
        public void ShowResults(bool won, int bonus, bool unlocked)
        {
            HideAll(); topBar.SetActive(true); results.SetActive(true); RefreshTop();
            announceT = 0; announceRoot.gameObject.SetActive(false);
            var g = Game.I;
            resTitle.text = won ? "<color=#ffd75a>VICTORY!</color>" : (g.endless ? "<color=#c9a0ff>RUN OVER</color>" : "<color=#ff6b5a>K.O.</color>");
            string s = "";
            s += (g.endless ? "Endless  •  reached wave <color=#ffd75a>" + g.waves.wave + "</color>" : Themes.All[g.worldIndex].name + "  •  wave " + g.waves.wave + "/" + WaveManager.WavesPerWorld) + "\n\n";
            s += "Enemies defeated: <color=#ffd75a>" + g.runKills + "</color>\n";
            s += "Best combo: <color=#ffd75a>x" + g.runBestCombo + "</color>\n";
            s += "Coins earned: <color=#ffd75a>+" + g.runCoins.ToString("N0") + "</color>" + (bonus > 0 ? "  <size=26>(incl. +" + bonus.ToString("N0") + " clear bonus)</size>" : "") + "\n";
            s += "XP earned: <color=#7fd8ff>+" + g.runXp + "</color>" + (g.runLevels > 0 ? "  <color=#7fd8ff>(+" + g.runLevels + " levels!)</color>" : "") + "\n";
            if (unlocked) s += "\n<color=#7dff7d>NEW WORLD UNLOCKED: " + Themes.All[g.worldIndex + 1].name + "!</color>";
            else if (!won && !g.endless) s += "\n<size=28><color=#ffffffaa>Spend your coins on UPGRADES and try again!</color></size>";
            resStats.text = s;
            resNext.gameObject.SetActive(won && !g.endless && g.worldIndex + 1 < Themes.All.Length && g.worldIndex + 1 < Save.D.worldsUnlocked);
            resRetry.Label().text = won ? "PLAY AGAIN" : "RETRY";
        }

        public void Back()
        {
            if (main.activeSelf) return;
            if (settings.activeSelf && settingsReturn == pause) { ShowPause(); return; }
            if (results.activeSelf) return;
            ShowMain();
        }

        void Quit()
        {
            Save.Write();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        // ═════════════════════════ FEEDBACK ═════════════════════════
        public void Announce(string s, Color c, float dur)
        {
            announceText.text = s; announceText.color = c;
            announceT = dur; announceDur = dur;
        }

        public void Toast(string title, string body, Color c)
        {
            var p = Panel(toastRoot, Darker);
            p.raycastTarget = false;
            var r = p.rectTransform;
            r.anchorMin = r.anchorMax = r.pivot = new Vector2(1, 1);
            r.sizeDelta = new Vector2(500, 96);
            var stripe = Panel(p.transform, c); Place(stripe.rectTransform, 0, .5f, 8, 0, 10, 76);
            var t = Txt(p.transform, "<color=#" + ColorUtility.ToHtmlStringRGB(c) + ">" + title + "</color>\n<size=20>" + body + "</size>", 28, Color.white, TextAnchor.MiddleLeft);
            t.rectTransform.offsetMin = new Vector2(30, 0);
            toasts.Add(new Toaster { r = r, life = 4f });
            r.anchoredPosition = new Vector2(600, 0);
        }

        public void ComboPulse(int n) { comboPulseT = 1f; }
        public void CoinPulse() { coinPulseT = 1f; }
        public void HurtFlash() { hurtA = 0.35f; }

        public static void DamageNumber(Vector3 world, float v, bool crit, bool onPlayer)
        {
            if (I == null || !Save.D.settings.dmgNumbers) return;
            Color c = onPlayer ? new Color(1f, .3f, .3f) : (crit ? new Color(1f, .8f, .1f) : Color.white);
            string s = Mathf.RoundToInt(v).ToString() + (crit ? "!" : "");
            I.SpawnDN(world, s, c, crit ? 52 : (onPlayer ? 34 : 38));
        }
        public static void DamageNumberText(Vector3 world, string s, Color c) { if (I != null) I.SpawnDN(world, s, c, 36); }

        void SpawnDN(Vector3 world, string s, Color c, int size)
        {
            var d = dns[dnNext]; dnNext = (dnNext + 1) % dns.Count;
            d.t.text = s; d.t.color = c; d.t.fontSize = size;
            d.world = world + UnityEngine.Random.insideUnitSphere * 0.4f;
            d.vel = new Vector3(UnityEngine.Random.Range(-1f, 1f), 3.5f, 0);
            d.life = 0.9f;
            d.t.gameObject.SetActive(true);
            d.t.transform.SetAsLastSibling();
        }

        // ═════════════════════════ UPDATE ═════════════════════════
        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            var g = Game.I; if (g == null) return;

            // title bob
            if (main.activeSelf)
            {
                title1.rectTransform.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(Time.unscaledTime * 1.3f) * 1.5f);
                float s = 1f + Mathf.Sin(Time.unscaledTime * 2.6f) * 0.02f;
                title1.rectTransform.localScale = new Vector3(s, s, 1);
            }

            // announce
            if (announceT > 0)
            {
                announceT -= dt;
                float k = 1f - announceT / announceDur;
                float sc = k < 0.12f ? Mathf.Lerp(2.2f, 1f, k / 0.12f) : 1f;
                announceRoot.localScale = new Vector3(sc, sc, 1);
                var c = announceText.color; c.a = announceT < 0.35f ? announceT / 0.35f : 1f; announceText.color = c;
                announceRoot.gameObject.SetActive(true);
            }
            else announceRoot.gameObject.SetActive(false);

            // toasts
            float y = 0;
            for (int i = 0; i < toasts.Count; i++)
            {
                var t = toasts[i];
                t.life -= dt;
                float x = t.life > 3.7f ? (t.life - 3.7f) / 0.3f * 600f : (t.life < 0.3f ? (0.3f - t.life) / 0.3f * 600f : 0f);
                t.r.anchoredPosition = Vector2.Lerp(t.r.anchoredPosition, new Vector2(x, y), 1f - Mathf.Exp(-14f * dt));
                y -= 106f;
            }
            for (int i = toasts.Count - 1; i >= 0; i--) if (toasts[i].life <= 0) { Destroy(toasts[i].r.gameObject); toasts.RemoveAt(i); }

            // hurt
            hurtA = Mathf.MoveTowards(hurtA, 0, dt * 1.2f);
            hurtImg.color = new Color(1, 0, 0, hurtA);

            // damage numbers
            var cam = g.cam;
            foreach (var d in dns)
            {
                if (d.life <= 0) continue;
                d.life -= Time.deltaTime > 0 ? dt : 0;
                d.world += d.vel * dt; d.vel.y -= 6f * dt;
                Vector3 sp = cam.WorldToScreenPoint(d.world);
                if (d.life <= 0 || sp.z < 0) { d.t.gameObject.SetActive(false); continue; }
                d.t.gameObject.SetActive(true);
                RectTransformUtility.ScreenPointToLocalPointInRectangle(root, sp, null, out Vector2 lp);
                d.t.rectTransform.anchoredPosition = lp;
                float pop = d.life > 0.75f ? Mathf.Lerp(1f, 1.5f, (d.life - 0.75f) / 0.15f) : 1f;
                d.t.rectTransform.localScale = new Vector3(pop, pop, 1);
                var c = d.t.color; c.a = Mathf.Clamp01(d.life / 0.3f); d.t.color = c;
            }

            if (hud.activeSelf) UpdateHUD(dt);
            if (topBar.activeSelf && Time.frameCount % 10 == 0) RefreshTop();
            if (main.activeSelf && Time.frameCount % 30 == 0) RefreshMain();
        }

        void UpdateHUD(float dt)
        {
            var g = Game.I; var p = g.player;
            if (p == null) return;
            hpBar.Set(p.hp / p.maxHp);
            float hpk = p.hp / p.maxHp;
            hpBar.fillImg.color = hpk > 0.5f ? new Color(.3f, .9f, .4f) : (hpk > 0.25f ? new Color(1f, .8f, .2f) : new Color(1f, .25f, .2f));
            hpText.text = Mathf.CeilToInt(p.hp) + " / " + Mathf.CeilToInt(p.maxHp);
            rageBar.Set(p.Raging ? p.rageTimer / 9f : p.rage / 100f);
            bool full = p.rage >= 100f && !p.Raging;
            rageText.text = p.Raging ? "RAGE!!" : (full ? "PRESS R!" : "RAGE");
            rageText.color = full ? Color.Lerp(new Color(1f, .6f, .3f), Color.white, Mathf.PingPong(Time.unscaledTime * 4f, 1f)) : new Color(1f, .6f, .3f);
            levelHud.text = "LV " + Save.D.level;
            hudXp.Set(Save.D.xp / (float)Save.XpToNext(Save.D.level));

            var w = g.waves;
            waveText.text = g.endless ? "WAVE " + w.wave : "WAVE " + w.wave + "/" + WaveManager.WavesPerWorld;
            enemiesText.text = w.Remaining > 0 ? w.Remaining + " enemies left" : "get ready...";

            bool bossOn = w.boss != null && !w.boss.dead;
            bossRoot.gameObject.SetActive(bossOn);
            if (bossOn) { bossBar.Set(w.boss.hp / w.boss.maxHp); bossName.text = w.boss.displayName; }

            runCoinsText.text = "+" + g.runCoins.ToString("N0");
            coinPulseT = Mathf.MoveTowards(coinPulseT, 0, dt * 4f);
            float cs = 1f + coinPulseT * 0.35f; coinIcon.localScale = new Vector3(cs, cs, 1);
            coinIcon.localRotation = Quaternion.Euler(0, 0, 45 + coinPulseT * 90f);

            // combo
            comboRoot.gameObject.SetActive(p.combo >= 2);
            if (p.combo >= 2)
            {
                comboText.text = "x" + p.combo;
                comboPulseT = Mathf.MoveTowards(comboPulseT, 0, dt * 5f);
                float sc = 1f + comboPulseT * 0.3f;
                comboRoot.localScale = new Vector3(sc, sc, 1);
                comboText.color = p.combo >= 50 ? Color.Lerp(new Color(1f, .3f, .9f), new Color(.3f, .9f, 1f), Mathf.PingPong(Time.unscaledTime * 3f, 1f)) :
                    p.combo >= 20 ? new Color(1f, .4f, .2f) : new Color(1f, .85f, .2f);
                comboLabel.text = p.combo >= 50 ? "LEGENDARY!" : p.combo >= 30 ? "UNSTOPPABLE!" : p.combo >= 15 ? "AWESOME!" : "COMBO";
            }

            qBar.Set(p.SpecialReady01);
            qText.text = p.specialTimer > 0 ? Mathf.CeilToInt(p.specialTimer) + "s" : p.def.specialName;
            dashBar.Set(p.DashReady01);
            rBar.Set(p.Raging ? 1f : p.rage / 100f);
            rKey.color = full ? Color.Lerp(new Color(1f, .45f, .1f), Color.white, Mathf.PingPong(Time.unscaledTime * 4f, 1f)) : new Color(1f, .45f, .1f);

            hintT -= dt;
            hintText.gameObject.SetActive(hintT > 0);

            fpsText.gameObject.SetActive(Save.D.settings.showFps);
            fpsAcc += dt; fpsFrames++;
            if (fpsAcc >= 0.5f) { fpsText.text = Mathf.RoundToInt(fpsFrames / fpsAcc) + " FPS"; fpsAcc = 0; fpsFrames = 0; }
        }
    }
}
