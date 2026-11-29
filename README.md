# 🦇 BATMAN: GOTHAM CITY — SAVE THE WORLD 📡

<p align="center">
  <img src="docs/gameplay_sonar.png" width="100%" alt="Batman Gotham City — Echo Sonar Infiltration" />
</p>

<p align="center">
  <img src="https://img.shields.io/badge/HERO-THE%20BATMAN-000000?style=for-the-badge&logo=batman&logoColor=f7d070" />
  <img src="https://img.shields.io/badge/MISSION-SAVE%20THE%20WORLD-b8405e?style=for-the-badge" />
  <img src="https://img.shields.io/badge/BOMBS-5%20DIRTY%20CHARGES-e88938?style=for-the-badge" />
  <img src="https://img.shields.io/badge/HAZARD-INSTANT%20KILL%20GHOSTS-00e5ff?style=for-the-badge" />
  <img src="https://img.shields.io/badge/ENGINE-UNITY%206%20LTS-222222?style=for-the-badge&logo=unity" />
  <img src="https://img.shields.io/badge/AUDIO-NIRVANA%20INSTRUMENTAL-6b4c6e?style=for-the-badge" />
</p>

---

## ⚡ MISSION DIRECTIVE: SAVE HUMANITY

> *"Five apocalyptic dirty bombs are armed across Gotham City's blackened shipping docks. Linked to a global detonation grid, they will trigger a planetary chain reaction in 10 minutes. The electrical grid has been annihilated. Total blackout. The bomb sites are guarded by floating spectral ghosts whose touch kills instantly. Stand guard over Gotham."*

You play as **The Batman**, descending into pitch-black, rain-slicked Gotham City. With zero natural visibility, you must deploy the acoustic **360° Echo Pulse Sonar Suit** to map the urban environment, stalk through the shadows, evade the lethal phantoms, defuse all **5 dirty bombs**, and escape into the emerald skybeam to save the world.

---

## 🗺️ THE 5 EXPLOSIVE CHARGE SECTORS

To deactivate the planetary detonation grid, Batman must infiltrate and neutralize all **5 dirty bombs** scattered across the industrial district:

```text
 ┌────────────────────────────────────────────────────────────────────────────────────────┐
 │                                 [EXTRACTION SKYBEAM]                                  │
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

## 💀 THREAT INTEL: SPECTRAL GHOSTS (INSTANT KILL)

> ⚠️ **LETHAL PASS-BY RULE**: Brushing against or touching any roaming ghost results in **IMMEDIATE DEFEAT**! You are respawned safely at the nearest sector checkpoint while all defused bombs remain permanently saved!

```text
 ┌── [SPECTRAL PHANTOM PROFILE] ──────────────────────────────────────────────────────────┐
 │ • IDENTITY     : Floating Ectoplasmic Apparitions roaming around active bomb sites     │
 │ • EYES & AURA  : Luminescent Spectral Cyan with eerie floating volumetric glow         │
 │ • BEHAVIOR     : Autonomous sector roaming; ghosts do NOT home in or disrupt defusal   │
 │ • LETHALITY    : 1.6m Instant Touch Defeat (touching a roaming ghost triggers respawn) │
 │ • CHECKPOINT   : Defused bombs stay permanently saved; respawn safely at nearest sector│
 │ • COUNTERS     : Crouch Stealth [C] • Sprint Dash [Shift] • EMP Defusal Shockwave [E]  │
 └────────────────────────────────────────────────────────────────────────────────────────┘
```

### Survival Tactics:
- **Crouch Stealth (<kbd>C</kbd>)**: Lowers footstep audio and allows silent movement around roaming phantoms.
- **Tactical Dash (<kbd>Shift</kbd>)**: Sprints at 6.4 m/s to quickly reposition past roaming paths.
- **Defuse in Peace (<kbd>E</kbd>)**: Ghosts roam their perimeter and will **not charge or disrupt your defusal**. Holding <kbd>E</kbd> for 1.4s neutralizes the bomb and detonates an **Acoustic EMP Shockwave**, stunning and banishing all nearby ghosts for 7 seconds!
- **Nearby Checkpoints**: Getting touched by a ghost respawns you safely nearby — **all defused bombs remain permanently saved**!

---

## 🕹️ GADGET ARSENAL & CONTROLS

| Key | Tactical Function | Description |
| :---: | :--- | :--- |
| <kbd>W</kbd> <kbd>A</kbd> <kbd>S</kbd> <kbd>D</kbd> | **Locomotion** | Third-person fluid movement with dynamic obstacle avoidance. |
| <kbd>Q</kbd> | **360° Echo Pulse (Acoustic Sonar)** | Fires a spherical sonic wave that paints the city and reveals bomb beacons. |
| <kbd>E</kbd> *(Hold 1.4s)* | **Defuse Bomb & Trigger EMP** | Neutralizes the dirty bomb and detonates an EMP wave that banishes ghosts. |
| <kbd>C</kbd> / <kbd>Ctrl</kbd> | **Stealth Crouch** | Drops Batman into shadow prowl; allows silent navigation around roaming ghosts. |
| <kbd>Shift</kbd> | **Tactical Sprint (6.4 m/s)** | High-speed dash to quickly traverse sectors. |
| <kbd>F</kbd> | **Silent Takedown** | Stealth attack from behind to eliminate patrolling guards. |
| <kbd>Tab</kbd> / <kbd>M</kbd> | **Tactical Sonar Radar** | Real-time 2D tactical map displaying live objective markers and threats. |
| <kbd>R</kbd> | **Emergency Respawn** | Immediate tactical fallback to safe sector checkpoint. |
| <kbd>Space</kbd> / <kbd>Enter</kbd> | **Re-Deploy** | Instant one-click restart on Victory or Game Over screens. |
| <kbd>Esc</kbd> | **Tactical Pause** | Pause mission and view sector telemetry. |

---

## 🏆 VICTORY

Neutralizing all **5 bombs** unlocks the **Emerald Extraction Skybeam** at the far north end of the district. Entering the skybeam secures the sector and generates your **Vigilante Telemetry Clearance**:

- **S - RANK (PHANTOM KNIGHT)**: All 5 charges defused in under 3:00 without taking ghost damage.
- **A - RANK (DARK DETECTIVE)**: All 5 charges defused with minimal alerts.
- **B - RANK (SHADOW WARDEN)**: All 5 charges neutralized under 10:00.

---

## 🎵 BROODING NIRVANA SOUNDTRACK

To capture the bleak, noir cinematic atmosphere of *The Batman (2022)*, the game features a fingerstyle acoustic guitar and felt piano instrumental rendition of:

> 🎸 **Nirvana — *Something In The Way* (Fingerstyle Acoustic & Felt Piano)**  
> *A melancholic, haunting instrumental designed to immerse players in Gotham's rain-soaked shadows with zero intrusive arcade noises.*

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

<p align="center">
  <sub>BATMAN: GOTHAM CITY • SAVE THE WORLD • DEVELOPED WITH UNITY 6 & URP</sub><br/>
  <b>🦇 "THE CITY NEEDS ME. STAND GUARD OVER GOTHAM." 📡</b>
</p>
