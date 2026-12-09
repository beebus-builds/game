# Tactical Strike

A first-person arena survival shooter built with Unity 6. The project now launches as a shooter rather than a racing game. The arena, cover, lighting, player weapon and enemies are assembled procedurally at runtime, so the playable prototype does not depend on imported art assets.

## Current playable loop

- First-person movement and mouse-look aiming.
- WASD movement, mouse aim, left-click automatic fire, R to reload, Shift to sprint, Esc to pause.
- Assault rifle with a 30-round magazine, reserve ammunition and timed reloads.
- Hitscan shooting, enemy hit detection, impact markers and elimination tracking.
- Hostile AI that pursues the player and attacks at close range.
- Escalating survival waves, increasing enemy counts and enemy speed.
- Health, ammo, wave and elimination HUD, damage feedback, pause and mission-failed screens.
- Procedurally assembled arena with perimeter walls, central sightline blockers, cover lanes, towers and lighting.
- Runtime startup; no manual scene wiring required.

## Controls

| Action | Keyboard / Mouse |
| --- | --- |
| Move | W A S D |
| Aim | Mouse |
| Fire | Left mouse button |
| Reload | R |
| Sprint | Left Shift |
| Pause / resume | Escape |

## Project

- Unity 6 project.
- Main shooter implementation: `Assets/Scripts/Runtime/ShooterGame.cs`.
- Runtime launcher creates the shooter automatically after the first scene loads.
- Legacy Formula Racer scripts and art files remain in the repository as archived source material, but the old race director is disabled and does not start the racing game.

## Important status

This is the first playable shooter conversion pass. It is a single-player survival prototype; online multiplayer, matchmaking, weapon selection, enemy navigation around cover, animations, sound design, mobile touch controls, and production-quality character/weapon art are not implemented yet. Build and play-test in the Unity Editor before publishing.
