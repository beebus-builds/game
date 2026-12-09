# Tactical Strike

A first-person arena survival shooter built with Unity 6. This repository has been refocused on the shooter project: racing gameplay, race assets, track data, race tooling, racing screenshots and trailer files have been removed.

## Gameplay
- First-person WASD movement, mouse aiming and sprinting.
- Three selectable weapons: assault rifle, tactical pistol and seven-pellet spread combat shotgun, each with separate magazines, reserves, fire rates and damage.
- Animated reload sequence with magazine movement and weapon tilt.
- Throwable fragmentation grenades with a timed fuse, bouncing, blast radius and area damage.
- Procedurally assembled soldier models with helmets, armor, limbs and animated movement.
- Hitscan shooting with recoil, weapon sway, muzzle flash, procedural gunfire, bullet tracers and impact feedback.
- Headshot multipliers, hit markers, enemy health bars and headshot tracking.
- Hostile enemies with three combat roles: flankers, ranged support and assault units.
- Enemies pursue, strafe, reposition, fire when they have line of sight and use simple obstacle steering.
- Armored heavy enemies with increased health and damage, plus collectible supply crates that restore health and ammunition.
- Escalating survival waves with increasing enemy counts and movement speed.
- Health, ammunition, wave, elimination and headshot HUD, damage feedback, pause and mission-failed screens.
- Upgraded military training-ground arena with concrete panel seams, reinforced perimeter structures, guard towers, industrial supply crates, fuel drums, sandbag cover, warning stripes and floodlights.
- Improved directional sunlight, soft shadows, tri-light ambient setup, atmospheric distance fog, reflective material response and emissive blue/orange status and muzzle lighting.

## Controls
| Action | Keyboard / Mouse |
| --- | --- |
| Move | W A S D |
| Aim | Mouse |
| Fire | Left mouse button |
| Reload | R |
| Sprint | Left Shift |
| Switch weapon | 1 / 2 / 3 |
| Throw grenade | G |
| Pause / resume | Escape |
| Restart after defeat | Enter |

## Project structure
- Main gameplay: `Assets/Scripts/Runtime/ShooterGame.cs`
- Editor build and scene tools: `Assets/Editor/GameBuilder.cs`
- Main scene: `Assets/Scenes/Main.unity`
- Generic environment textures and particle/sky shaders remain available under `Assets/Resources`.

The shooter starts automatically after the first scene loads; the main scene is intentionally empty and no racing bootstrap is required.

## Status
This is a single-player survival prototype, not a production-ready release. Online multiplayer, matchmaking, NavMesh-based navigation, imported production character/weapon assets, full reload animation rigging, spatial audio, mobile touch controls and production-quality art still need implementation. The current soldier models and reload motion are procedural prototypes. Open the project in Unity 6, allow package import/compilation, then play-test before publishing.
