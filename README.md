# CSC 231 Project 3: Kip - Cavern Conduit (Full 3-Level Platformer)

## Project Information
- **Student Name:** Sean Saba
- **Course:** CSC 231 - Introduction to Game Development
- **Instructor:** Firas El Jerdy
- **Game Title:** Kip: Cavern Conduit (Full 3-Level Edition)
- **Unity Version:** 6000.6.6f1 (Unity 6 - URP 2D)
- **Build Scenes (In Order):**
  1. `Assets/Scenes/WorldMap.unity` *(Startup Title Screen, Interactive 3-Level Overworld Map, Settings, Unlock Animations, Grand Finale Ending)*
  2. `Assets/Scenes/Level1.unity` *(Level 1: Reactor Caves — 20 Crystals, Air Dash, Dread Conduit Overseer 12 HP)*
  3. `Assets/Scenes/Level2.unity` *(Level 2: Gale & Rift Catacombs — 24 Crystals, Wind Zones, 2 Zombie Rift Chambers + Aether Blaster Gun, Double Air Dash, Storm Rift Overseer 18 HP)*
  4. `Assets/Scenes/Level3.unity` *(Level 3: Abyssal Citadel — 28 Crystals, Propeller Flight + Double Dash, Heavy Winds, 2 Zombie Rifts, Omega Abyssal Overseer 24 HP)*
- **Repository:** `csc231-project2-seansaba`
- **Windows Release Build:** [`Builds/KipCavernConduit_Windows.zip`](Builds/KipCavernConduit_Windows.zip)

---

## Interactive World Map & Saved Progress
- **Clickable 3-Level Overworld (`WorldMapController.cs` + `SaveManager.cs`):**
  - Launches on the bespoke steampunk **Title Screen** (`OPEN WORLD MAP`, `SETTINGS (AUDIO)`, `QUIT GAME`).
  - Opens onto the illustrated 3-region subterranean **World Map** (`UI_WorldMapBackdrop.png`) displaying **Level 1 (Reactor Caves)**, **Level 2 (Gale & Rift Catacombs)**, and **Level 3 (Abyssal Citadel)** linked by animated conduit paths.
  - **Progression Locking & Auto-Save:** Level 2 and Level 3 begin sealed with riveted steampunk brass padlocks (`UI_Padlock.png`) and cannot be entered until the preceding level is cleared. Unlocked levels, best times, best crystal counts, and separate Music/SFX audio settings persist automatically across sessions via `PlayerPrefs` (`SaveManager.cs`).
  - **Celebratory Unlock Animation:** Completing Level 1 or Level 2 and entering its Core Reactor Portal returns Kip to the World Map, lights up the glowing cyan conduit nodes across the cavern bridge, animates Mini-Kip hopping across to the newly unlocked node, shakes and shatters the brass padlock, and unlocks the next level! Clearing Level 3 triggers the **Grand Finale Victory** celebration screen on the World Map.

---

## Controls & Escalating Abilities
| Action | Primary Key | Secondary / Alternative | Where Available |
| :--- | :--- | :--- | :--- |
| **Move Left / Right** | `A` / `D` | `Left` / `Right Arrow` | All Levels |
| **Jump** *(Double Jump after Orange Gem)* | `Space` | `W` / `Up Arrow` | All Levels |
| **Air Dash** *(2x Double Air Dash in Levels 2 & 3!)* | `Left Shift` | `Right Shift` / `J` | All Levels (2x in L2 & L3) |
| **Aether Blaster Gun** *(Plasma Bolts)* | `F` | `Left Mouse Click` / `K` | Zombie Rift Chambers & L3 Omega Boss |
| **Propeller Flight** *(Hold Mid-Air)* | `Hold Space` | `Hold W` / `Up Arrow` | **Level 3** (Rechargeable Flight Fuel Gauge) |
| **Pause Menu & Settings** | `Escape` | `P` | All Levels |

---

## Three Escalating Hand-Built Levels

### Level 1 — Reactor Caves (`Assets/Scenes/Level1.unity`)
- **Length & Gems:** 255-unit subterranean cavern, **20 Blue Aether Crystals** + **1 Special Orange Gem**, 3 Gem-Gated Checkpoint Beacons.
- **Core Mechanics:** Baseline platforming, Air Dash chasms, recessed pop-up ambush spikes, 6-frame animated acid pools, tracked sawblades, moving conduit platforms, crumbling ledges, Scrap Crawlers, Buzz Sentries, and ceiling Acid Stalactites.
- **Boss:** **Dread Conduit Overseer** (`bossTier = 1`, **12 HP**) — dark storm lighting, seismic footsteps, 1-shot -> 3-shot angry spread -> 5-shot final fury laser-locked volleys.

### Level 2 — Gale & Rift Catacombs (`Assets/Scenes/Level2.unity`)
- **Length & Gems:** 318-unit storm-violet catacombs (longer & harder), **24 Blue Aether Crystals** + **1 Special Orange Gem**, 3 Gem-Gated Checkpoints.
- **New Ability — Double Air Dash (`2x DASH`):** Kip gains 2 consecutive mid-air dashes to pierce storm headwinds and clear wide chasms.
- **New Hazard — Directional Wind Gale Zones (`WindZone2D.cs`):** Visible cyan wind-streak particles pushing Kip horizontally against headwinds or launching him skyward on cavern updrafts.
- **New Encounter — Dimensional Zombie Rift Portals + Aether Blaster Gun (`RiftPortal.cs`, `ZombieEnemy.cs`, `PlayerBlasterBolt.cs`):** Two swirling purple Dimensional Rifts teleport Kip into sealed underground Zombie Rift Chambers (`Y = -26`), automatically equip Kip's **Aether Blaster Gun**, and lock the Return Rift until all 4 (Rift #1) or 5 (Rift #2) shambling 4-frame **Cavern Zombies** are eliminated!
- **Boss:** **Storm Rift Overseer** (`bossTier = 2`, **18 HP**) — faster movement, 2-shot rapid volleys -> 4-shot angry spreads + **Meteor Sky-Storms** raining molten boulders across the arena -> 6-shot two-wave final fury!

### Level 3 — Abyssal Obsidian Citadel (`Assets/Scenes/Level3.unity`)
- **Length & Gems:** 376-unit molten crimson-obsidian fortress (longest & hardest), **28 Blue Aether Crystals** + **1 Special Orange Gem**, 3 Gem-Gated Checkpoints.
- **New Ability — Propeller Flight (`FLIGHT` Fuel Bar):** Hold `SPACE / W` mid-air to activate Kip's steampunk backpack propeller to cross massive vertical sawblade chasms and sky-towers, paired with Double Air Dash!
- **Combined Mechanics:** Combines every hazard and encounter across the entire game — Heavy Gale Winds, 2 Armored Zombie Rift Chambers (5 & 6 Cavern Zombies), Magma-Acid Rivers, Aerial Sawblade Shafts, Moving Conduits, Crumbling Bridges, Pop-Up Spikes, Stalactites, Crawlers, and Sentries.
- **Final Boss:** **Omega Abyssal Overseer** (`bossTier = 3`, **24 HP**) — towering 1.38× scale war-golem firing 3-shot fans + sky meteors -> 5-shot angry spreads + meteor storms + **summons Cavern Zombie minions directly into the boss arena** (auto-equipping Kip's Aether Blaster!) -> 7-shot meltdown barrage + 5-meteor storm!

---

## Menus, Separate Audio Settings & Polish
- **Settings Menu (Title, World Map & Pause Menu):** Separate persisted **Music Volume** and **SFX Volume** sliders (`SaveManager.MusicVolume` & `SaveManager.SfxVolume`), Mute/Unmute toggle, and a `RESET SAVE` option on the World Map Settings panel.
- **Complete Navigation on Every End Screen:** Every screen (Win Screen, Game Over `OUT OF LIVES` Screen, Pause Menu, and Grand Finale Ending) provides clear **Continue / World Map**, **Restart / Play Again**, and **Quit** controls.
- **Dynamic Themed Music & Peace Audio (`AudioManager.cs`):** Four unique, original stereo soundtracks — a warm, adventurous overworld theme for the **World Map** (`music_worldmap.wav`), apocalyptic Reactor Caves music for **Level 1** (`music_loop.wav`), eerie wind-synth & rift arpeggios for **Level 2: Gale & Rift Catacombs** (`music_level2_gale.wav`), and volcanic war-drums & scorching brass for **Level 3: Abyssal Obsidian Citadel** (`music_level3_abyssal.wav`) — each crossfading smoothly into F-Major **Peace & Freedom** music (`music_peace_loop.wav`) upon slaying its Boss, plus 7 new synthesized Project 3 SFX clips (`sfx_gun_shoot`, `sfx_zombie_groan`, `sfx_zombie_die`, `sfx_rift_warp`, `sfx_wind_whoosh`, `sfx_flight_hum`, `sfx_map_unlock`).

---

## Building for Windows & WebGL (itch.io)
- **Windows 64-bit Build:** Run `Tools -> Build Full Project 3 (All 4 Scenes + Windows Exe)` in Unity (`LevelBuilder.PerformBuild()`), outputting `Builds/KipCavernConduit_Windows/KipCavernConduit.exe`.
- **WebGL Build (itch.io):** All scripts are WebGL-safe (`#if UNITY_WEBGL`, `PlayerPrefs` saving, user-gesture audio). To export for itch.io:
  1. In **Unity Hub**, click **Installs -> 6000.6.6f1 -> Add Modules** and install **WebGL Build Support**.
  2. In Unity, click **`Tools -> Build WebGL (itch.io)`** (`LevelBuilder.PerformWebGLBuild()`), which builds `Builds/KipCavernConduit_WebGL` with Gzip + decompression fallback ready to zip and upload to itch.io!

---

## Tools & Credits (AI & Outside Assets Disclosure)
In full accordance with CSC 231 course policy:
- **Game Engine & Tooling:** Unity 6 (`6000.6.6f1`, URP 2D), Unity CLI, Git / GitHub, PowerShell / .NET (`System.Drawing` for sprite slicing & alpha matting; `System.Speech` for base spoken TTS phrase), FFmpeg.
- **AI Tools Used:**
  - **Google Antigravity (AI Coding Assistant):** Collaborative C# gameplay architecture (`WorldMapController`, `SaveManager`, `WindZone2D`, `RiftPortal`, `ZombieEnemy`, `PlayerBlasterBolt`, escalated `FinalBoss`, `PlayerController`), Unity Editor scene builders (`LevelBuilder.cs`, `Project3SceneBuilder.cs`), procedural 16-bit PCM audio synthesis, and build/smoke verification.
  - **Gemini / Imagen Image Generation:** Original, style-matched 16-bit pixel-art sprites for Kip, Cavern Zombies, Aether Blaster, Dimensional Rift Portals, World Map Overworld (`UI_WorldMapBackdrop.png`), Steampunk Padlock (`UI_Padlock.png`), enemies, tileset, bosses, and the entire steampunk UI suite.
- **Outside Assets & Licenses:** All sprites, animations, C# scripts, and audio clips were created specifically for this project. Zero third-party asset packs were used.
