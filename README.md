# SkyRoads: Turbo Rivals (SkyRoadsRacer)

**University:** Ahleya (National) University (ANU) — Computer Science (CS)  
**Section:** Section 2  
**Engine:** Unity `6000.6.5f1` (Universal Render Pipeline — URP `17.6.0`)  
**Game Type:** 2-Player Local Split-Screen 3D Racing Game  
**Assigned SkyRoads Reference Tracks:** World 1 - Level 2 (`1-2`: Red Heat) & World 10 - Level 2 (`10-2`: Druidia)

---

## Team Members (CS ANU — Section 2)

| # | Student Name | Student ID | Primary Responsibilities |
|---|---|---|---|
| 1 | **Hazem Hassan Abd El-Naim Ahmed** | `2072023027` | Core 2-player vehicle physics (`CarController`), split-screen camera (`CarCameraFollow`), race state machine (`RaceManager`), refactoring & Windows x64 build |
| 2 | **Salma Mostafa Abouelmaaref Madany** | `2072023034` | Level design for Track 1 (World 1-2: Red Heat) & Track 2 (World 10-2: Druidia), 3D prefabs, URP lighting/materials, unified `Checkpoint` & `InteractiveTile` systems |
| 3 | **Doha Mohamed Othman Hassan** | `2072023041` | Main Menu, Track Selection, How to Play guide, Split-Screen HUD & Live Mini-Map (`MainMenuUI`, `RaceHUD`), `AudioManager` & `GameSettings`, 4 Particle VFX, QA & Academic Reports |

---

## Key Gameplay Features
- **Simultaneous 2-Player Local Split-Screen:** Independent left/right yaw-stabilized chase cameras with `Physics.SphereCastAll` obstacle avoidance (`nearClipPlane = 0.15`), tunnel clearance, dynamic Nitro FOV, and live rank tracking (`1ST` / `2ND`).
- **Responsive Arcade Vehicle Physics:** Zero-friction `Mat_Phys_CarSmooth.physicMaterial`, lowered center of mass (`Y = -0.35`), smoothed speed-sensitive steering (`74° → 48°/s`), strong braking, angular-spin stabilization on barrier/car collisions, and 5-point ground detection (`0.78 m`) with touchdown bounce absorption.
- **Two Complete SkyRoads-Inspired 3D Tracks:**
  - **Track 1 — World 1-2 (Red Heat):** Martian solar highway modeled on `skyroads.org` `ROADS.LZS` Road[2] featuring elevated upper shortcut ramp, triple gap chasm with symmetrical red-flank wing islands, split-V hollow void → wide Blue Supply basin, signature 3-lane parallel sky strips with hurdles, twin outer tunnels → hollow arena with central red trap, tall flanking towers + elevated center spine, and wide Finish Goal Tunnel.
  - **Track 2 — World 10-2 (Druidia):** Deep-space neon citadel modeled on `skyroads.org` `ROADS.LZS` Road[29] featuring symmetrical X-diamond opening wings, stepped multi-tier staircase flanked by alternating Half/Full monoliths, wide purple diamond arena with central red burn core, Druidia ribbed multi-height canyon corridor + pre-tunnel Blue Supply tile, flanked split tunnel bridge, and the signature triple-lane Twin-Tunnel Finale with alternating Blue/Red center catwalk spine.
- **Real 3D Assets (Zero Primitive Cars / Zero World-Builder Scripts):** Imported CC0 `.fbx` 3D cars (`race.fbx`, `race-future.fbx`) and modular environments from Kenney (`Car Kit`, `Racing Kit`, `Space Kit`).
- **Power-Ups & Interactive Track Tiles:** Nitro Boost Crystal, Energy Shield Orb, EMP Slow Rival, Green Speed Pad, Gold Jump Pad, Red Slow-Down Hazard Tile, and Blue Supply Nitro Refill Tile.
- **Strict 2-Lap Checkpoints, Independent Finishing & Auto-Respawn:** 8 sequential checkpoints (`0 → 7`) per track with full-height triggers (`22 × 11 × 4.5 m`), strict out-of-order rejection, immediate `FINISHED` lock after Lap 2 while allowing the rival to finish, Winner Screen displaying both finish times, and seamless fall-off respawn preserving lap & checkpoint progress.
- **Audio & 4 Unity Particle Systems (VFX):** Continuous RPM-modulated engine loops, Menu/Race synthwave BGM, 11 gameplay SFX clips, Nitro exhaust flames, drift tire smoke + skid trails, power-up aura, and collision sparks.

---

## Project Structure

```text
SkyRoadsRacer/
├── Assets/
│   ├── Art/Models/Kenney/     # Imported CC0 3D FBX models (CarKit, RacingKit, SpaceKit)
│   ├── Audio/                 # 14 WAV files (engine loop, Menu/Race BGM, gameplay SFX)
│   ├── Materials/             # 23 URP materials, procedural skyboxes, particle texture, post-processing volume
│   ├── Prefabs/               # 30 reusable prefabs (Vehicles, Gameplay, Environment, UI, Core)
│   ├── Scenes/                # MainMenu.unity, Track1_World1_2.unity, Track2_World10_2.unity
│   ├── Scripts/               # 8 clean, simplified, Arabic-commented C# scripts
│   │   ├── Core/              # AudioManager.cs (incl. GameSettings), RaceManager.cs
│   │   ├── Track/             # Checkpoint.cs (incl. FinishLine & KillZone), InteractiveTile.cs (incl. Pickups)
│   │   ├── UI/                # MainMenuUI.cs, RaceHUD.cs
│   │   └── Vehicle/           # CarController.cs, CarCameraFollow.cs
│   └── Settings/              # URP Pipeline & Renderer assets
├── Docs/
│   ├── Screenshots/           # 6 real in-game PlayMode screenshots
│   ├── Final_Audit_Report/    # Final Audit Report & SkyRoads Reference Compliance Report (PDF & Markdown)
│   ├── Full_Academic_Technical_Report.pdf
│   └── Technical_Mini_Report_1Page.pdf
├── Packages/                  # manifest.json & packages-lock.json (official Unity registry packages only)
├── ProjectSettings/           # Unity 6000.6.5f1 settings & Build Settings (all 3 scenes registered)
├── README.md
└── .gitignore
```

---

## Final C# Architecture (8 Scripts — Refactored from 12)

| Script | Responsibility |
|---|---|
| `Assets/Scripts/Core/AudioManager.cs` | Singleton BGM/SFX manager + merged `GameSettings` static class (`PlayerPrefs` volume persistence). |
| `Assets/Scripts/Core/RaceManager.cs` | 3-2-1-GO countdown, real-time 1st/2nd standings, independent 2-player 2-lap finishing, pause/resume, winner detection, and scene navigation. |
| `Assets/Scripts/Vehicle/CarController.cs` | Smooth 2-player keyboard controls, zero-friction arcade physics, speed-sensitive steering, 5-point ground check & jumping, drifting, power-ups, 4 VFX systems, RPM engine audio, strict sequential laps, and auto-respawn. |
| `Assets/Scripts/Vehicle/CarCameraFollow.cs` | Yaw-stabilized split-screen chase camera with `Physics.SphereCastAll` obstacle avoidance, tunnel clearance, look-ahead, and dynamic Nitro FOV boost. |
| `Assets/Scripts/Track/Checkpoint.cs` | Unified track zones (`Checkpoint`, `FinishLine`, `KillZone`) handling sequential checkpoints, lap finish validation, and fall-off respawn. |
| `Assets/Scripts/Track/InteractiveTile.cs` | Unified track pads (`SpeedBoostPad`, `JumpPad`, `SlowDownTrap`, `SupplyRefill`) and floating rotating pickups (`NitroPickup`, `ShieldPickup`, `EmpPickup`). |
| `Assets/Scripts/UI/MainMenuUI.cs` | Controls Home, Track Selection, How to Play / Controls screen, audio settings sliders, and 3D showroom turntable. |
| `Assets/Scripts/UI/RaceHUD.cs` | Split-screen HUD (speedometers, nitro bars, laps, 1st/2nd badges, toasts, live mini-map), Pause Menu, and Winner Screen. |

---

## Two-Player Shared Keyboard Controls

| Action | Player 1 — Crimson Racer (Left) | Player 2 — Cyan Racer (Right) |
|---|---|---|
| Accelerate / Brake & Reverse | `W` / `S` | `Up Arrow` / `Down Arrow` |
| Steer Left / Right | `A` / `D` | `Left Arrow` / `Right Arrow` |
| Jump (SkyRoads Gaps) | `Space` | `Right Ctrl` / `/` / `Numpad 0` |
| Nitro Boost / Fire EMP Power-Up | `Left Shift` / `E` | `Right Shift` / `Enter` |
| Drift (Faster Nitro Regen) | `Q` / `Left Ctrl` | `M` / `.` |
| Manual Checkpoint Respawn | `R` | `Backspace` |
| Pause / Resume | `Esc` | `Esc` |

---

## How to Open & Run in Unity
1. Install **Unity `6000.6.5f1`** via Unity Hub.
2. Clone this repository and open the `SkyRoadsRacer/` folder in Unity Hub.
3. Unity automatically resolves all official packages declared in `Packages/manifest.json` (`URP 17.6.0`, `uGUI / TextMeshPro 2.6.0`, `Input System 1.19.0`). **No Unity MCP, CoplayDev package, or background server is required.**
4. Open `Assets/Scenes/MainMenu.unity` and press **Play**.

## How to Build the Windows x64 Executable
1. Open **File → Build Profiles** (or **Build Settings**) and select **Windows (x86_64)**.
2. Confirm all 3 scenes are enabled in order (`MainMenu`, `Track1_World1_2`, `Track2_World10_2`).
3. Click **Build**, choose an output folder (e.g., `Builds/Windows/SkyRoadsRacer.exe`), and run `SkyRoadsRacer.exe`.

## Asset Licenses (CC0 1.0 Public Domain)
- [Kenney Car Kit](https://kenney.nl/assets/car-kit)
- [Kenney Racing Kit](https://kenney.nl/assets/racing-kit)
- [Kenney Space Kit](https://kenney.nl/assets/space-kit)
