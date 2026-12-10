<div align="center">

# 🎯 Tactical Strike

[![Unity 6](https://img.shields.io/badge/Unity-6-000000?style=flat&logo=unity&logoColor=white)](https://unity.com)
[![Platform](https://img.shields.io/badge/Platform-Windows%20%7C%20Android-blue?style=flat)]()
[![Status](https://img.shields.io/badge/Status-Prototype-orange?style=flat)]()
[![License](https://img.shields.io/badge/License-MIT-green?style=flat)]()

*A high-octane first-person arena survival shooter built from scratch in Unity 6.*

</div>

---

## 🎮 Overview

**Tactical Strike** is a fast-paced single-player survival shooter set in a military training arena. Face escalating waves of enemies, master an arsenal of dynamic weapons, and survive against the odds with responsive desktop and mobile touch controls.

---

## ✨ Key Features

- **Dynamic Combat Arena:** Single-player survival combat against waves of procedurally spawned enemy soldiers.
- **Weapon Arsenal:** 
  - 🔫 **Assault Rifle:** Rapid-fire versatile medium-range rifle.
  - 🥋 **Tactical Pistol:** Reliable sidearm with quick handling.
  - 💥 **Combat Shotgun:** Devastating 7-pellet spread close-quarters powerhouse.
- **Tactical Utility:** Throwable fragmentation grenades, health & ammo pickups, headshots, hit markers, and dynamic enemy health bars.
- **Immersive Feedback:** Hitscan shooting, realistic recoil, muzzle flash effects, and clear damage feedback.
- **Cross-Platform Input:** Fully playable on Windows desktop (Mouse & Keyboard) and Android mobile devices (virtual analog thumbsticks & touch buttons).

---

## 🕹️ Controls Reference

| Action | Desktop (PC) | Mobile (Landscape) |
| :--- | :--- | :--- |
| **Move** | `W` `A` `S` `D` | Drag `MOVE` pad (Lower Left) |
| **Aim** | Mouse | Swipe right screen area |
| **Fire** | Left Mouse Button | Hold `FIRE` button (Lower Right) |
| **Reload** | `R` | Tap `RELOAD` |
| **Sprint** | Left `Shift` | Hold `SPRINT` |
| **Switch Weapon** | `1` / `2` / `3` | Tap `WEAPON` to cycle |
| **Throw Grenade** | `G` | Tap `GRENADE` |
| **Pause / Resume** | `Escape` | Tap `PAUSE` / `RESUME` |
| **Redeploy / Restart** | `Enter` | Tap `REDEPLOY` |

---

## 🛠️ Project Structure

```text
game/
├── Assets/
│   ├── Editor/         # Custom Unity editor build tools (GameBuilder.cs)
│   ├── Plugins/        # Android plugins & manifest
│   ├── Resources/      # Shaders, textures, and procedural models (.fbx)
│   ├── Scenes/         # Main gameplay scene (Main.unity)
│   └── Scripts/        # Runtime core gameplay & UI (ShooterGame.cs)
├── Builds/             # Pre-built Windows & Android packages
├── ProjectSettings/    # Unity project configurations
└── tools/              # Blender procedural model generation scripts
```

> **Note:** The gameplay initializes automatically at runtime upon loading the main scene.

---

## 📦 Builds & Installation

Pre-built packages are available in the `Builds/` directory:

- **Windows Desktop:** Extract `Builds/TacticalStrike-Windows.zip` and run `TacticalStrike.exe`.
- **Android Mobile:** Install `Builds/Android/TacticalStrike.apk` (supports ARMv7 & ARM64).

### Rebuilding from Source
1. Open the project in **Unity 6**.
2. Use the top menu **Tactical Strike** to build:
   - **Build Windows** for desktop executable.
   - **Build Android APK** for mobile release (requires Android SDK/JDK setup).

---

## 🔧 Procedural Assets & Tools

This repository includes Python-based Blender scripts under `tools/blender/` for procedurally generating weapon and prop models (`.blend` $\rightarrow$ `.fbx`):
```bash
python tools/blender/generate_models.py
```

---

## 📄 License

Distributed under the MIT License. See `LICENSE` for more information.
