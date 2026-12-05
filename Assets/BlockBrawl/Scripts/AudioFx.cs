using System.Collections.Generic;
using UnityEngine;

namespace BlockBrawl
{
    /// <summary>All sound effects and music are synthesized at startup, so the game needs no audio files.</summary>
    public class AudioFx : MonoBehaviour
    {
        const int SR = 44100;
        static AudioFx I;
        readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
        AudioSource[] pool;
        int next;
        AudioSource musicA;
        AudioClip[] songs;
        int currentSong = -1;
        System.Random rnd = new System.Random(1234);

        public static void Init(GameObject host)
        {
            if (I != null) return;
            I = host.AddComponent<AudioFx>();
            I.Build();
        }

        void Build()
        {
            pool = new AudioSource[24];
            for (int i = 0; i < pool.Length; i++) { pool[i] = gameObject.AddComponent<AudioSource>(); pool[i].playOnAwake = false; pool[i].spatialBlend = 0f; }
            musicA = gameObject.AddComponent<AudioSource>();
            musicA.loop = true; musicA.playOnAwake = false;

            // wave: 0 sine, 1 square, 2 saw, 3 triangle
            clips["punch"]   = Tone("punch",   .14f, 170, 50,  1f, .45f, 28, 0, .25f);
            clips["hit"]     = Tone("hit",     .16f, 320, 80,  .5f, .7f, 24, 1, .35f);
            clips["heavy"]   = Tone("heavy",   .32f, 130, 32,  1f, .6f, 11, 0, .2f);
            clips["whoosh"]  = Tone("whoosh",  .2f,  200, 600, 0f, 1f, 14, 0, .08f);
            clips["dash"]    = Tone("dash",    .25f, 300, 900, .15f, 1f, 10, 3, .12f);
            clips["jump"]    = Tone("jump",    .16f, 280, 720, 1f, 0f, 16, 3, 1f);
            clips["special"] = Tone("special", .7f,  70,  700, .6f, .5f, 4, 2, .3f);
            clips["boom"]    = Tone("boom",    .9f,  90,  25,  .6f, 1f, 4.5f, 0, .1f);
            clips["zap"]     = Tone("zap",     .3f,  1400,180, .6f, .4f, 9, 1, .5f);
            clips["block"]   = Tone("block",   .14f, 1600,1450,.6f, .3f, 30, 1, .6f);
            clips["ui"]      = Tone("ui",      .06f, 650, 950, .6f, 0f, 45, 1, 1f);
            clips["hover"]   = Tone("hover",   .035f,900, 1000,.35f, 0f, 60, 3, 1f);
            clips["death"]   = Tone("death",   .5f,  420, 60,  .7f, .3f, 6, 1, .4f);
            clips["oof"]     = Tone("oof",     .28f, 260, 120, 1f, .1f, 9, 3, .5f);
            clips["boss"]    = Tone("boss",    1.6f, 55,  42,  1f, .35f, 1.6f, 2, .15f);
            clips["freeze"]  = Tone("freeze",  .6f,  1800,3200,.3f, .5f, 5, 3, .7f);
            clips["heal"]    = Tone("heal",    .3f,  500, 1100,1f, 0f, 9, 0, 1f);
            clips["horn"]    = Tone("horn",    .7f,  220, 220, 1f, 0f, 3, 2, .3f);
            clips["fire"]    = Tone("fire",    .5f,  300, 90,  .3f, 1f, 6, 2, .15f);
            clips["coin"]    = Seq("coin",    new[] { 988f, 1319f }, .055f, 1, .5f);
            clips["levelup"] = Seq("levelup", new[] { 523f, 659f, 784f, 1047f, 1319f }, .07f, 1, .45f);
            clips["buy"]     = Seq("buy",     new[] { 784f, 988f, 1175f, 1568f }, .05f, 3, .6f);
            clips["deny"]    = Seq("deny",    new[] { 220f, 165f }, .09f, 1, .45f);
            clips["win"]     = Seq("win",     new[] { 523f, 659f, 784f, 1047f, 784f, 1047f, 1319f, 1568f }, .1f, 1, .45f);
            clips["lose"]    = Seq("lose",    new[] { 392f, 330f, 262f, 196f }, .18f, 2, .4f);

            songs = new[]
            {
                Song("menu",   100, new[]{ 110f, 87.31f, 130.81f, 98f }, false, 0.8f),
                Song("battle", 128, new[]{ 110f, 87.31f, 130.81f, 98f }, true, 1f),
                Song("boss",   150, new[]{ 110f, 116.54f, 110f, 103.83f }, true, 1.15f),
            };
            ApplyVolumes();
        }

        public static void ApplyVolumes()
        {
            if (I == null) return;
            var s = Save.D.settings;
            AudioListener.volume = s.master;
            I.musicA.volume = s.music * 0.55f;
        }

        public static void Play(string name, float pitch = 1f, float vol = 1f)
        {
            if (I == null || !I.clips.TryGetValue(name, out var c)) return;
            var src = I.pool[I.next]; I.next = (I.next + 1) % I.pool.Length;
            src.clip = c;
            src.pitch = pitch * (0.94f + (float)I.rnd.NextDouble() * 0.12f);
            src.volume = vol * Save.D.settings.sfx;
            src.Play();
        }

        /// <summary>0 = menu, 1 = battle, 2 = boss</summary>
        public static void Music(int song)
        {
            if (I == null || I.currentSong == song) return;
            I.currentSong = song;
            I.musicA.clip = I.songs[song];
            I.musicA.Play();
        }

        // ───────────── synthesis ─────────────
        static float Osc(int wave, float ph)
        {
            float p = ph - Mathf.Floor(ph);
            switch (wave)
            {
                case 1: return p < 0.5f ? 0.6f : -0.6f;
                case 2: return (p * 2f - 1f) * 0.7f;
                case 3: return (p < 0.5f ? p * 4f - 1f : 3f - p * 4f);
                default: return Mathf.Sin(p * Mathf.PI * 2f);
            }
        }

        AudioClip Tone(string name, float dur, float f0, float f1, float toneAmt, float noiseAmt, float decay, int wave, float lp)
        {
            int n = Mathf.CeilToInt(dur * SR);
            var d = new float[n];
            float ph = 0, nz = 0;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SR, k = t / dur;
                float f = f0 * Mathf.Pow(f1 / f0, k);
                ph += f / SR;
                nz += (((float)rnd.NextDouble() * 2f - 1f) - nz) * lp;
                float env = Mathf.Min(1f, t / 0.004f) * Mathf.Exp(-t * decay) * (1f - Mathf.Pow(k, 8f));
                d[i] = (Osc(wave, ph) * toneAmt + nz * noiseAmt * 1.6f) * env * 0.55f;
            }
            var c = AudioClip.Create(name, n, 1, SR, false); c.SetData(d, 0); return c;
        }

        AudioClip Seq(string name, float[] notes, float step, int wave, float vol)
        {
            float dur = notes.Length * step + 0.25f;
            int n = Mathf.CeilToInt(dur * SR);
            var d = new float[n];
            for (int j = 0; j < notes.Length; j++)
            {
                int s0 = Mathf.RoundToInt(j * step * SR);
                float ph = 0;
                for (int i = s0; i < n; i++)
                {
                    float t = (i - s0) / (float)SR;
                    ph += notes[j] / SR;
                    float env = Mathf.Min(1f, t / 0.003f) * Mathf.Exp(-t * 9f);
                    d[i] += Osc(wave, ph) * env * vol;
                }
            }
            var c = AudioClip.Create(name, n, 1, SR, false); c.SetData(d, 0); return c;
        }

        // ───── music ─────
        static void AddNote(float[] buf, int start, float dur, float freq, int wave, float vol, float decay, float attack = 0.005f)
        {
            int n = Mathf.CeilToInt(dur * SR); float ph = 0;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SR;
                ph += freq / SR;
                float env = Mathf.Min(1f, t / attack) * Mathf.Exp(-t * decay) * Mathf.Min(1f, (n - i) / 400f);
                int idx = (start + i) % buf.Length;
                buf[idx] += Osc(wave, ph) * env * vol;
            }
        }

        void AddKick(float[] buf, int start)
        {
            int n = (int)(0.3f * SR); float ph = 0;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SR;
                ph += (45f + 120f * Mathf.Exp(-t * 30f)) / SR;
                buf[(start + i) % buf.Length] += Mathf.Sin(ph * Mathf.PI * 2f) * Mathf.Exp(-t * 9f) * 0.9f;
            }
        }

        void AddNoise(float[] buf, int start, float dur, float vol, float decay, bool high)
        {
            int n = (int)(dur * SR); float prev = 0, lpv = 0;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SR;
                float w = (float)rnd.NextDouble() * 2f - 1f;
                float s;
                if (high) { s = w - prev; prev = w; }
                else { lpv += (w - lpv) * 0.35f; s = lpv; }
                buf[(start + i) % buf.Length] += s * Mathf.Exp(-t * decay) * vol;
            }
        }

        AudioClip Song(string name, float bpm, float[] roots, bool drums, float energy)
        {
            float beat = 60f / bpm;
            int bars = 8;
            int n = Mathf.RoundToInt(bars * 4 * beat * SR);
            var buf = new float[n];
            int[] minorArp = { 0, 3, 7, 12, 7, 3, 10, 7 };
            for (int bar = 0; bar < bars; bar++)
            {
                float root = roots[bar % roots.Length];
                int barStart = Mathf.RoundToInt(bar * 4 * beat * SR);
                // pad chord (minor-ish triad)
                float padVol = drums ? 0.05f : 0.08f;
                AddNote(buf, barStart, 4 * beat, root * 2f, 2, padVol, 0.5f, 0.3f);
                AddNote(buf, barStart, 4 * beat, root * 2f * 1.1892f, 2, padVol * 0.8f, 0.5f, 0.3f);
                AddNote(buf, barStart, 4 * beat, root * 2f * 1.4983f, 2, padVol * 0.8f, 0.5f, 0.3f);
                for (int e = 0; e < 8; e++)
                {
                    int s = barStart + Mathf.RoundToInt(e * beat * 0.5f * SR);
                    // bass on eighths
                    float bf = root * (e == 3 || e == 7 ? 2f : 1f);
                    AddNote(buf, s, beat * 0.45f, bf, 1, 0.16f * energy, 7f);
                    if (drums)
                    {
                        AddNoise(buf, s, 0.05f, 0.08f, 60f, true);                  // hat
                        if (e % 2 == 0) AddKick(buf, s);
                        if (e == 2 || e == 6) AddNoise(buf, s, 0.2f, 0.35f, 18f, false); // snare
                    }
                }
                // lead arpeggio on sixteenths (second half of song gets busier)
                int steps = (drums || bar >= 4) ? 16 : 8;
                for (int st = 0; st < steps; st++)
                {
                    int s = barStart + Mathf.RoundToInt(st * (4f / steps) * beat * SR);
                    int semis = minorArp[(st + bar) % minorArp.Length];
                    float f = root * 4f * Mathf.Pow(2f, semis / 12f);
                    AddNote(buf, s, beat * 0.4f, f, 3, (drums ? 0.07f : 0.06f) * energy, 10f);
                }
            }
            // normalize
            float peak = 0.01f; for (int i = 0; i < n; i++) peak = Mathf.Max(peak, Mathf.Abs(buf[i]));
            float g = 0.85f / peak; for (int i = 0; i < n; i++) buf[i] *= g;
            var c = AudioClip.Create(name, n, 1, SR, false); c.SetData(buf, 0); return c;
        }
    }
}
