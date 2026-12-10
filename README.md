# Tactical Strike

A first-person arena survival shooter built with Unity 6. This repository has been refocused on the shooter project: racing gameplay, race assets, track data, race tooling, racing screenshots and trailer files have been removed.

## Gameplay
- Single-player survival combat against escalating enemy waves in a military training arena.
- Three selectable weapons: assault rifle, tactical pistol and seven-pellet spread combat shotgun, each with separate magazines, reserves, fire rates and damage.
- Throwable fragmentation grenades, health and ammo pickups, headshots, hit markers, enemy health bars and damage feedback.
- Procedural soldier models and arena scenery, hitscan shooting, recoil, muzzle effects and simple enemy combat roles.
- HUD, pause and mission-failed screens.

## Controls

| Action | Desktop | Mobile (landscape) |
| --- | --- | --- |
| Move | W A S D | Drag the MOVE pad at lower left |
| Aim | Mouse | Swipe on the right side |
| Fire | Left mouse button | Hold FIRE at lower right |
| Reload | R | Tap RELOAD |
| Sprint | Left Shift | Hold SPRINT |
| Switch weapon | 1 / 2 / 3 | Tap WEAPON to cycle |
| Throw grenade | G | Tap GRENADE |
| Pause / resume | Escape | Tap PAUSE / RESUME |
| Restart after defeat | Enter | Tap REDEPLOY |

## Project structure
- Main gameplay and touch controls: `Assets/Scripts/Runtime/ShooterGame.cs`
- Editor build and scene tools: `Assets/Editor/GameBuilder.cs`
- Main scene: `Assets/Scenes/Main.unity`
- Generic environment textures and particle/sky shaders remain available under `Assets/Resources`.

The shooter starts automatically after the first scene loads. The main scene is intentionally empty; runtime initialization creates the game.

## Build
Ready-to-run packages are in `Builds`:
- Windows desktop: unzip `Builds/TacticalStrike-Windows.zip` and launch `TacticalStrike.exe`.
- Android phone: install `Builds/Android/TacticalStrike.apk`. The APK includes ARMv7 and ARM64 builds.

To rebuild, open the project with Unity 6. Use **Tactical Strike > Build Windows** for desktop or **Tactical Strike > Build Android APK** for Android. Android Build Support and a configured JDK/SDK are required.

## Status
This is a single-player prototype. Mobile touch input is supported, but performance and control feel should be checked on target devices before publishing. Online multiplayer, matchmaking, NavMesh navigation, production character and weapon assets, and production-quality art are not included.
