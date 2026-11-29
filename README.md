# 🦇 BATMAN: GOTHAM CITY — SAVE THE WORLD 📡

<p align="center">
  <img src="docs/gameplay_sonar.png" width="100%" alt="Batman Gotham City — Echo Sonar Infiltration" />
</p>

<p align="center">
  <img src="https://img.shields.io/badge/HERO-THE%20BATMAN-000000?style=for-the-badge&logo=batman&logoColor=f7d070" />
  <img src="https://img.shields.io/badge/MISSION-SAVE%20THE%20WORLD-b8405e?style=for-the-badge" />
  <img src="https://img.shields.io/badge/DIFFICULTY-EASY%20%7C%20MEDIUM%20%7C%20HARD-e88938?style=for-the-badge" />
  <img src="https://img.shields.io/badge/HAZARD-SPECTRAL%20GHOSTS-00e5ff?style=for-the-badge" />
  <img src="https://img.shields.io/badge/ENGINE-UNITY%206%20LTS-222222?style=for-the-badge&logo=unity" />
  <img src="https://img.shields.io/badge/AUDIO-NIRVANA%20INSTRUMENTAL-6b4c6e?style=for-the-badge" />
  <img src="https://img.shields.io/badge/AUTHOR-ANUSHKA%20YERPUDE-bd758f?style=for-the-badge&logo=github" />
</p>

---

## ⚡ MISSION DIRECTIVE: SAVE HUMANITY

> *"Five apocalyptic dirty bombs are armed across Gotham City's blackened shipping docks. Linked to a global detonation grid, they will trigger a planetary chain reaction if not defused in time. The electrical grid has been annihilated. Total blackout. The bomb sites are guarded by floating spectral ghosts whose touch kills instantly. Stand guard over Gotham."*

You play as **The Batman**, descending into pitch-black, rain-slicked Gotham City. With zero natural visibility, you must deploy the acoustic **360° Echo Pulse Sonar Suit** to map the urban environment, stalk through the shadows, evade lethal phantoms, defuse all **5 dirty bombs**, and reach the center of the extraction point to save the world.

---

## 🎬 CINEMATIC PROLOGUE & CREDITS

The infiltration begins with a cinematic, slow-drift widescreen prologue:
- **Slide 1 — Title Screen**: Fullscreen atmospheric opening featuring `BATMAN: GOTHAM CITY` with hand-drawn nudish magenta doodle underlines, bat emblem, and the glowing subtitle `— SAVE THE WORLD —`.
- **Slide 2 — Director & Developer Console**: Credits slide styled after GTA 6 title typography:
  - Directed & Developed by **`anushka yerpude`** (lowercase Phil Hooker font styling).
  - Interactive **`press enter to console ➔`** prompt that holds indefinitely until player confirmation.
  - Linked GitHub profile (`github.com/anushkayerpude`) and Unity project details in signature nudish magenta.
- **Slide 3 — Tactical Mission Briefing**: 3-act Batcomputer teletype briefing covering Crisis Intel, Infiltration Protocol, and All Gadget Controls.

---

## 🎯 THREE MISSION THREAT LEVELS

Following the mission briefing, players choose their operational difficulty. The selection menu features interactive **keyboard arrow navigation (`←` / `→` / `A` / `D`)**, responsive card scaling focus highlights (`▶ SELECT <TIER> ◀`), and **`Enter` confirmation**:

| Parameter | 🟢 EASY (Casual Roaming) | 🟡 MEDIUM (Tactical Stalker) | 🔴 HARD (Corridor Siege) |
| :--- | :--- | :--- | :--- |
| **Ghost Roster** | 5 slow roaming ghosts | 5 active stalking ghosts | **8 aggressive ghosts** (+3 Corridor Hunters) |
| **Ghost Behavior** | Autonomous roaming only — ghosts **never chase or alert** | Chases on sight (11.5m / 120° FOV / 6.5m close sense) | Snap 0.22s aggro (16m / 145° FOV / 8.5m sense); hears footsteps up to 18m |
| **Pursuit Speed** | 1.25 m/s (Roaming only) | 3.25 m/s (Escapable by walking or sprinting) | **4.55 m/s** (Faster than walk! **Must Sprint** or stealth) |
| **Bomb Sanctuary** | 9.0m safe perimeter around bombs | 4.5m safe perimeter around bombs | **0.0m shield** (Ghosts rush right to the bomb) |
| **Defusal Immunity** | ✅ Guaranteed immunity (`1.0s` hold) | ✅ Guaranteed immunity (`1.5s` hold) | ✅ Safe **only while holding `[E]`** (`2.2s` hold) |
| **Sonar Cooldown** | 1.0s fast recharge | 1.6s standard recharge | **2.6s** tactical recharge |
| **Shared Timer** | 10:00 (Relaxed countdown) | 08:00 (Standard countdown) | **05:00** (**-15s penalty** on catch without smoke) |
| **Smoke Pellets** | 4 Auto-Evade Pellets | 3 Auto-Evade Pellets | **1** Auto-Evade Pellet |
| **Win Condition** | Reach middle of Extraction Pad | Reach middle of Extraction Pad | Reach middle of Extraction Pad |

---

## 🗺️ THE 5 EXPLOSIVE CHARGE SECTORS

To deactivate the planetary detonation grid, Batman must infiltrate and neutralize all **5 dirty bombs** scattered across the industrial district:

```text
 ┌────────────────────────────────────────────────────────────────────────────────────────┐
 │                           [NORTH EXTRACTION COURTYARD PAD]                             │
 │                                      (Z = +42m)                                        │
 │                                           ▲                                            │
 │                                           │                                            │
 │                         [BOMB 05: NORTH EXTRACTION GATE]                              │
 │                                      (Z = +31m)                                        │
 │                                           ▲                                            │
 │                                           │                                            │
 │                         [BOMB 01: CENTRAL WAREHOUSE CORE]                              │
 │                                      (Z = +14m)                                        │
 │                                      ▲         ▲                                       │
 │                      ┌───────────────┘         └───────────────┐                       │
 │                      │                                         │                       │
 │        [BOMB 03: WEST SHADOW ALLEY]                 [BOMB 02: EAST SHIPPING DOCKS]     │
 │                (X = -26.5m)                                 (X = +23.5m)               │
 │                      ▲                                         ▲                       │
 │                      └───────────────┐         ┌───────────────┘                       │
 │                                      │         │                                       │
 │                         [BOMB 04: MAIN STREET DEPOT]                                   │
 │                                      (Z = -17m)                                        │
 │                                           ▲                                            │
 │                                           │                                            │
 │                                   [BATMAN SPAWN]                                       │
 │                                      (Z = -38m)                                        │
 └────────────────────────────────────────────────────────────────────────────────────────┘
```

| Sector | Designation | Danger Assessment | Haunted Ghost |
| :---: | :--- | :--- | :--- |
| **01** | **Main Street Depot** | Open transit crossroads with barricade crates. | *Main Street Stalker* |
| **02** | **West Shadow Alley** | Claustrophobic urban alleyway under fire escapes. | *Alley Phantom* |
| **03** | **East Shipping Docks** | High-density freight shipping container stacks. | *Docks Specter* |
| **04** | **Central Warehouse Core** | Two-story industrial interior with heavy machinery. | *Warehouse Banshee* |
| **05** | **North Extraction Gate** | Final checkpoint bottleneck before the Skybeam. | *Gate Sentinel* |

---

## 💀 THREAT INTEL: SPECTRAL GHOSTS & COMBAT

> ⚠️ **LETHAL CONTACT RULE**: Direct collision (<1.5m) with any roaming ghost causes defeat! Batman is safely respawned at the nearest sector checkpoint while **all neutralized bombs remain permanently saved**!

```text
 ┌── [SPECTRAL PHANTOM PROFILE] ──────────────────────────────────────────────────────────┐
 │ • IDENTITY     : Floating Ectoplasmic Apparitions haunting active bomb sites           │
 │ • EYES & AURA  : Luminescent Spectral Cyan with eerie floating volumetric glow         │
 │ • BEHAVIOR     : Difficulty-scaled; roaming on Easy, tracking on Medium & Hard         │
 │ • LETHALITY    : 1.5m Instant Touch Defeat (collision triggers checkpoint respawn)     │
 │ • IMMUNITY     : Complete ghost contact immunity guaranteed while actively defusing    │
 │ • CHECKPOINT   : Defused bombs stay permanently saved; respawn safely at nearest sector│
 │ • COUNTERS     : Crouch Stealth [C] • Sprint Dash [Shift] • EMP Defusal Shockwave [E]  │
 └────────────────────────────────────────────────────────────────────────────────────────┘
```

### Infiltration Tactics:
- **Crouch Stealth (<kbd>C</kbd>)**: Lowers footstep decibels to zero; cuts ghost detection radius in half.
- **Tactical Dash (<kbd>Shift</kbd>)**: Sprints at 6.4 m/s to outrun and reposition past pursuing phantoms.
- **Defuse in Peace (<kbd>E</kbd>)**: Complete ghost damage immunity is active during the 1.4s defusal window. Neutralizing a charge triggers an **Acoustic EMP Shockwave**, banishing and disintegrating all surrounding ghosts!
- **Auto-Evade Smoke Pellets**: When cornered, Batman automatically deploys a smoke pellet, blinding ghosts and enabling tactical escape.
- **Permanent Checkpoints**: Getting touched respawns Batman safely at the nearest checkpoint — **previously defused bombs remain defused**.

---

## ⏸️ TOP-RIGHT QUICK PAUSE & IN-GAME MENU

A dedicated **tactical pause button** in signature light nudish magenta (`[⏸ PAUSE]`) is accessible at the top right of the screen at all times:
- Click the top-right button or press <kbd>Esc</kbd> / <kbd>P</kbd> to pause the action.
- The top-right tactical card provides instant access to:
  - **`▶ RESUME`**: Smoothly resumes gameplay and re-engages the camera.
  - **`↺ START OVER`**: Restarts the mission from the beginning.
  - **`✕ QUIT`**: Returns to the desktop.

---

## 🕹️ GADGET ARSENAL & CONTROLS

| Key | Tactical Function | Description |
| :---: | :--- | :--- |
| <kbd>W</kbd> <kbd>A</kbd> <kbd>S</kbd> <kbd>D</kbd> | **Locomotion** | Third-person fluid movement with dynamic auto-camera. |
| <kbd>Q</kbd> | **360° Echo Pulse (Acoustic Sonar)** | Emits a spherical LiDAR acoustic wave revealing geometry and bomb markers. |
| <kbd>E</kbd> *(Hold 1.4s)* | **Defuse Bomb & Trigger EMP** | Neutralizes the dirty charge and triggers an EMP wave that banishes ghosts. |
| <kbd>C</kbd> / <kbd>Ctrl</kbd> | **Stealth Crouch** | Drops Batman into silent prowl; halves phantom detection range. |
| <kbd>Shift</kbd> | **Tactical Sprint (6.4 m/s)** | High-speed dash to outrun pursuing ghosts. |
| <kbd>F</kbd> | **Silent Takedown** | Stealth attack from behind to eliminate patrolling targets. |
| <kbd>Tab</kbd> / <kbd>M</kbd> | **Tactical Sonar Radar** | Real-time 2D minimap displaying live objective markers and threats. |
| <kbd>R</kbd> | **Emergency Respawn** | Immediate tactical fallback to safe sector checkpoint. |
| <kbd>Esc</kbd> / <kbd>P</kbd> | **Tactical Pause Menu** | Toggles top-right pause menu (Resume, Start Over, Quit). |
| <kbd>Space</kbd> / <kbd>Enter</kbd> | **Re-Deploy / Confirm** | Instant restart on Victory/Game Over; advances cinematic dialogs. |

---

## 🏆 VICTORY & EXTRACTION

Neutralizing all **5 bombs** powers up the **Emerald Extraction Skybeam** at the North Courtyard:
- **Pad Stepping Rule**: Batman must physically step onto and reach the center of the extraction pad to complete the mission.
- **Clearance Telemetry**: Upon extraction, your tactical performance is evaluated:
  - **S - RANK (PHANTOM KNIGHT)**: All 5 charges defused in under 3:00 without taking ghost damage.
  - **A - RANK (DARK DETECTIVE)**: All 5 charges defused with minimal alerts.
  - **B - RANK (SHADOW WARDEN)**: All 5 charges neutralized under time limit.
- **Quick Re-Deploy**: Selecting **`↺ RE-DEPLOY`** (or pressing <kbd>Space</kbd> / <kbd>Enter</kbd>) on Victory or Game Over skips the intro slides and drops directly onto the **Difficulty Selection** screen.

---

## 🎵 ATMOSPHERIC NIRVANA SOUNDTRACK

To reflect the bleak, noir tone of *The Batman (2022)*, the game features a fingerstyle acoustic guitar and felt piano instrumental rendition of:

> 🎸 **Nirvana — *Something In The Way* (Fingerstyle Acoustic & Felt Piano)**  
> *Haunting, beautifully melancholic instrumental mixed at an ambient, non-intrusive volume level that subtly underscores the rain without masking sonar pings or ghost audio cues.*

---

## 🚀 QUICKSTART & INSTALLATION

### System Requirements
- **Unity 6 LTS** (`6000.6.11f1` or newer) with Universal Render Pipeline (URP).
- **Git** with Git LFS enabled (`git lfs install`).
- **macOS** (Apple Silicon M1/M2/M3/M4 optimized) or **Windows 10/11** (64-bit).

### Launching the Game
```bash
# 1. Clone the repository
git clone https://github.com/anushkayerpude/SLAM-game.git
cd SLAM-game

# 2. Open in Unity Hub
# Click 'Add' -> Select the SLAM-game folder -> Launch with Unity 6000.6.11f1 LTS

# 3. Play as Batman
# In Project Window, open: Assets/Scenes/NightWardenLevel.unity
# Press Play (Cmd+P on Mac / Ctrl+P on Windows)
```

---

## 👩‍💻 CREDITS & AUTHOR

- **Directed & Developed by**: [Anushka Yerpude](https://github.com/anushkayerpude)
- **Engine**: Unity 6 LTS (`6000.6.11f1`) Universal Render Pipeline (URP)
- **Language**: C# (.NET Standard)
- **Theme Palette**: Signature Gotham Velvet-Plum & Nudish Magenta (`#bd758f`)

<p align="center">
  <sub>BATMAN: GOTHAM CITY • SAVE THE WORLD • DEVELOPED WITH UNITY 6 & URP</sub><br/>
  <b>🦇 "THE CITY NEEDS ME. STAND GUARD OVER GOTHAM." 📡</b>
</p>
