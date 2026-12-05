# BLOCK BRAWL LEGENDS

A 3D brawler with blocky fighters, made for Unity 6 (URP). Every model, world, sound and song is built by code, so no extra art files are needed.

## How to start it (about 5 minutes)

1. Open **Unity Hub** and sign in. The free **Unity Personal** license is enough.
2. Click **New project**, choose Editor **6000.6.9f1**, and pick the **Universal 3D** template (URP).
   Name it `BlockBrawlLegends` and click **Create project**.
3. When Unity opens, drag this whole **`BlockBrawl`** folder into the **Project** window, onto `Assets`.
   (Or copy it into `BlockBrawlLegends/Assets/` in File Explorer.)
4. Wait for Unity to finish compiling (the spinner in the bottom-right corner).
5. Press **▶ Play**. The game builds itself in any scene. Click inside the Game view so it captures the mouse.

> Tip: In the Game view's top bar, set the aspect to **Full HD (1920x1080)** and turn on **Play Maximized**.

**To make a real .exe:** File → Build Profiles → Windows → **Build**.

### If something goes wrong
- *Red errors about `InputSystem`*: Edit → Project Settings → Player → **Active Input Handling** → **Both**, then restart Unity.
- *Pink or white objects*: you didn't use the **Universal 3D** template. Create the project again with it.
- *Missing materials in a build*: click the menu **Block Brawl → Rebuild Materials** once, then build again.

## Controls
| Action | Keyboard / Mouse | Gamepad |
|---|---|---|
| Move / Look | WASD / Mouse | Left stick / Right stick |
| Punch combo (3 hits) | Left click (hold to keep going) | X |
| Kick, or ground slam in the air | Right click | Y |
| Special power | Q | RB |
| RAGE mode (when the bar is full) | R | LB |
| Dash (dodges hits) | Shift or E | B |
| Block | F or Ctrl (hold) | LT |
| Jump / Double jump | Space | A |
| Zoom camera | Mouse wheel | |
| Pause | Esc or P | Start |

## What's inside
- **8 fighters**, each with its own look and special power: Rookie, Kenji the ninja, Bruno the tank, Blaze, Volt, Aurora, Reaper and Titan. You unlock them with coins and player level.
- **5 worlds** of 10 waves, each ending in a boss: Green Valley, Sandstorm Canyon, Frozen Peaks, Lava Core and Neon City. Bosses telegraph slams, charge at you, summon minions and get enraged.
- **Endless mode**, which unlocks once you reach world 3.
- **4 difficulties** (Easy, Normal, Hard, Insane). Harder ones pay more coins.
- **13 upgrades** with up to 25 levels each: Power, Vitality, Agility, Critical, Crusher, Regen, Vampire, Focus, Fury, Greed, Magnet, Armor and Air Jump.
- **Player levels and XP**, **20 achievements** with coin rewards, and a **daily gift** that grows with your streak.
- Combo counter, RAGE mode, crits, hit-stop, screen shake, damage numbers, fighters that break into blocks when knocked out, jump pads, bloom glow and synthesized music.
- **Settings:** volumes, mouse sensitivity, invert Y, FOV, camera distance, auto-aim, quality preset, render resolution, shadows, bloom, vignette, particles, V-Sync, FPS limit, fullscreen, difficulty, shake strength, hit-stop, damage numbers, enemy health bars, FPS counter, interface size, restore defaults and reset progress.

Progress saves automatically in PlayerPrefs.
