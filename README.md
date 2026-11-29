# Night Warden: Echo Protocol 🦇📡

<p align="center">
  <img src="https://img.shields.io/badge/Unity-6000.6.11f1%20LTS-black?style=for-the-badge&logo=unity" />
  <img src="https://img.shields.io/badge/Render%20Pipeline-URP-blue?style=for-the-badge" />
  <img src="https://img.shields.io/badge/Language-100%25%20C%23-239120?style=for-the-badge&logo=csharp" />
  <img src="https://img.shields.io/badge/Platform-macOS%20(Apple%20Silicon)%20%7C%20Windows-lightgrey?style=for-the-badge" />
  <img src="https://img.shields.io/badge/Theme-Nude%20Magenta%20Noir-d85583?style=for-the-badge" />
</p>

> **A 3rd-person stealth vigilante thriller demonstrating Simultaneous Localization and Mapping (SLAM).**  
> Shrouded in total Gotham darkness, you must navigate using 360° acoustic LiDAR sweeps, evade spectral ghosts guarding active bombs, and extract into the shadows.

---

## 🎮 Game Highlights

| Feature | Description |
| :--- | :--- |
| 🦇 **Tactical SLAM Echolocation** | Pitch-black industrial district mapped in real-time via 1,500-ray spherical acoustic pulses into a persistent GPU 3D point cloud and 2D radar. |
| 👻 **Spectral Bomb-Haunting Ghosts** | Eerie floating ghosts with ectoplasmic trails and hollow eyes guard active bombs, stalking intruders who dare attempt defusal. |
| 🌧️ **Nudish-Magenta Rain & Splashes** | Cinematic atmospheric downpour with camera-tracking rain streaks and localized ground splash particles. |
| 🎸 **Nirvana Instrumental Soundtrack** | Pure acoustic fingerstyle guitar, warm electric bass, and felt piano rendition of *"Something In The Way"*. |
| 📜 **Doodly Nude-Magenta Victory HUD** | Hand-drawn comic sketchbook aesthetic with wobbly double-inked borders, bat emblem doodle, and Gotham P.D. clearance stamp. |

---

## 🕹️ Controls

| Key | Action | Details |
| :---: | :--- | :--- |
| <kbd>W</kbd> <kbd>A</kbd> <kbd>S</kbd> <kbd>D</kbd> | **Movement** | Smooth third-person movement with smart auto-follow camera. |
| <kbd>Q</kbd> | **Echo Pulse (SLAM)** | 360° LiDAR sweep mapping architecture, threats, and bombs. |
| <kbd>E</kbd> *(Hold)* | **Defuse Bomb** | Hold for 2.2s within range. Defusing triggers an EMP blast that stuns nearby ghosts! |
| <kbd>C</kbd> / <kbd>Ctrl</kbd> | **Crouch** | Reduces footsteps noise and cuts ghost detection buildup by **55%**. |
| <kbd>Shift</kbd> | **Sprint** | Tactical dash (6.4 m/s) to outrun pursuing ghosts. |
| <kbd>F</kbd> | **Silent Takedown** | Stealth elimination when sneaking directly behind unaware guards. |
| <kbd>Tab</kbd> / <kbd>M</kbd> | **MiniMap Radar** | Real-time top-down 2D SLAM slice projected from 3D voxel data. |
| <kbd>R</kbd> | **Respawn** | Emergency return to starting district spawn point. |
| <kbd>Space</kbd> / <kbd>Enter</kbd> | **Re-Deploy** | Quick restart on Victory or Game Over screens. |
| <kbd>Esc</kbd> | **Pause** | Tactical pause menu. |

---

## 🎯 Mission Objectives

```
[1] INFILTRATE DISTRICT ──▶ [2] EVADE BOMB GHOSTS ──▶ [3] EXTRACT TO SKYBEAM
  (Pitch-Black Gotham)       (Defuse 3 Active Sites)      (Green Beacon / S-Rank)
```

1. **Map the Sector**: Pulse with <kbd>Q</kbd> to reveal crates, alleyways, and the 3 un-defused bomb locations tagged on your HUD.
2. **Defuse Under Pressure**: Each bomb is actively haunted by a spectral ghost. Sneak past its orbit, bait it away, or deploy smoke pellets to secure the 2.2-second defusal window.
   > ⚠️ *If a ghost catches you without smoke pellets, you are defeated and banished back to the starting point!*
3. **Extraction**: Once all 3 bombs are neutralized, follow the glowing green beacon and celebration sky beam to clear the mission.

---

## 🔬 SLAM Robotics Architecture

Under the hood, Night Warden implements core robotics and perception algorithms directly in native C#:

- **Fibonacci Sphere Raycasting (`EchoPulse.cs`)**: Uniform 1,500-ray spherical distribution with zero polar distortion.
- **GPU Point Cloud Ring Buffer (`PointCloudBuffer.cs`)**: High-throughput 200,000-point buffer with semantic color classification (cyan ledges, red hostiles, yellow bombs, slate architecture).
- **3D-DDA Voxel Occupancy Grid (`VoxelMap.cs`)**: Volumetric discretization tracking `Free` vs `Occupied` space with raymarching log-odds updates.
- **Acoustic Noise Propagation (`NoiseSystem.cs`)**: Dynamic quadratic inverse-square sound falloff alerting NavMesh AI agents.

---

## 🚀 Quickstart

1. **Clone the Repository**:
   ```bash
   git clone https://github.com/anushkayerpude/SLAM-game.git
   ```
2. **Open in Unity Hub**:
   - Add project from disk: `SLAM-game`
   - Select **Unity 6 LTS (6000.6.11f1)** or newer (Universal Render Pipeline).
3. **Play**:
   - Open `Assets/Scenes/NightWardenLevel.unity` and click **Play** (▶️).

---

<p align="center">
  <sub>Built with Unity 6 & Universal Render Pipeline • Gotham Vigilante SLAM Experience</sub>
</p>
