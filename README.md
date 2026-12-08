# Formula Racer

An arcade Formula 1-style racing game built from scratch in Unity 6. Every asset in the
game is generated at runtime: the circuit, textures, car models, scenery, UI and audio.
There are no imported models, textures, fonts or sound files. Circuits are generated
from the real-world layouts of all 23 tracks on the 2026 F1 calendar.

## The game

- Ten-car grid, three-lap grand prix on a closed procedural circuit.
- Animated loading screen that opens on a showroom orbit around the player's car.
- Four game modes: Quick Race, Single Race, Championship and Online Duels.
- Arcade hover-style handling with grip, braking, handbrake slides, aero downforce and
  wall collisions.
- Nine AI opponents with corner-speed planning, overtaking avoidance and a light
  catch-up system.
- Ten fictional constructors, each with its own multi-zone livery, rim colour, driver
  name and race number.
- Chase camera with three distances, speed-based FOV, camera shake and a pre-race orbit.
- Built-in-pipeline graphics pass: HDR rendering, ACES tonemap, bloom, light motion blur,
  colour-graded post FX, PBR asphalt (normal + roughness maps) with a wet-weather sheen,
  metallic car paint with clear-coat-style specular and metallic flake noise,
  chain-link catch fencing above the barriers, and particle effects
  (tyre smoke, off-track dust, impact sparks).
- Race HUD: position, lap, race and lap times, speed, gear, rev bar, live minimap,
  wrong-way warning and lap popups.
- Main menu with a showroom-stage hero car, pause menu, results screen and a
  how-to-play overlay.
- Procedural audio: engine, tyre skid, wind, crowd, impacts, start beeps and UI clicks.
- Keyboard and on-screen touch controls (the touch overlay can be toggled in the menu).

## Graphics

The cars use a concept F1 body imported from a Meshy AI-generated model
(`Tools/car_model/FormulaCarBody.glb`), converted to Unity-ready OBJ assets by
`python Tools/import_meshy_car.py`:

- 4.90 m long, ~1.03 m tall, with the four wheels split into their own meshes so
  the runtime can steer and spin them
- Normals generated with a 42-degree crease angle, inconsistent AI winding fixed
  per shell
- Paint / carbon / accent materials assigned per body shell, aero surfaces and
  halo, then remapped to the live livery materials at runtime
- Lowered, darkened tyres and gunmetal rims

Model source: the user's Meshy AI "FormulaCarBody" asset; the raw GLB is kept in
`Tools/car_model` so the OBJ conversion is reproducible.

### Teams

The grid is made up of ten fictional constructors. Each one has a distinct multi-zone
livery (body, nose, sidepods, engine cover), accent colour, rim colour and race number.

| Team | Driver | No. | Look |
| --- | --- | --- | --- |
| Rosso Corse | V. Rossi | 7 | red with cream engine cover, gold rims |
| Silver Arrow | M. Schmidt | 3 | silver with teal nose and engine cover |
| Bluewing | L. Dubois | 16 | navy, yellow nose, red engine cover |
| Papaya GP | K. Tanaka | 11 | papaya orange with blue nose |
| Emerald Racing | A. Silva | 22 | emerald green with lime aero zones |
| Bleu Racing | J. O'Neill | 44 | blue with pink nose and engine cover |
| Grove Motors | R. Mendes | 63 | light blue with white sidepods |
| Faenza Corse | S. Ivanov | 10 | white with navy nose and engine cover |
| Atlas Haas | T. Hartley | 20 | white with red nose, black aero |
| Apex GP | You | 1 | cyan with white sidepods and engine cover |

## Game modes

After the loading screen the main menu parks the player car on a lit showroom mat and
offers four modes:

| Mode | Description |
| --- | --- |
| Quick Race | Straight into a three-lap, ten-car race on the current circuit. |
| Single Race | Pick any of the 23 circuits from a track list, then race three laps. |
| Championship | Three two-lap rounds on Monza, Spa and Suzuka with F1-style points (25-18-15-12-10-8-6-4-2-1) and a standings screen between rounds. |
| Online Duels | Create or join a ten-player Relay room using a shareable join code. Networked car simulation is being integrated separately. |

Online Duels now uses Unity Gaming Services Authentication + Relay and Netcode for GameObjects
for real room connectivity. A host can create a room for up to ten total players and share its
join code; other players can join from the lobby. The current milestone establishes room
connectivity and a real connected-player count. Authoritative car input, vehicle replication,
race start synchronization and online results are not yet complete, so online rooms do not
start a competitive race yet.

Championship rounds rebuild the circuit and the grid in place, so the season runs
without reloading the scene.

Supporting graphics:
- PBR car paint shader with metallic flake noise and clear-coat specular
- Procedural fallback car with multi-element aero wings and 12-spoke wheels,
  used automatically if the imported model is missing
- Collision box scaled to the visual body (+12% overall scale)

Tier 1 enhancements:
- HDR color grading with ACES tone mapping
- Bloom, contrast, saturation, vignette, light motion blur

Tier 2 enhancements:
- Wet/dry asphalt shader with normal maps and roughness control
- Chain-link catch fencing above barriers (rendered triangles matching real-world height)
- Particle effects: tyre smoke, off-track dust, impact sparks

## Controls

### Keyboard

| Key | Action |
| --- | --- |
| W / Up | Accelerate |
| S / Down | Brake / reverse |
| A D / Left Right | Steer |
| Space | Handbrake |
| C | Change camera |
| R | Restart race |
| Esc / P | Pause / resume |

### Touch

| Control | Action |
| --- | --- |
| Left / right pads | Steer |
| GAS / BRAKE | Throttle and brake |
| II | Pause |
| CAM | Change camera |

Touch controls are enabled by default on Android. On desktop they can be enabled from
the main menu, and the game can still be driven with the keyboard.

## Circuits

All 23 circuits of the 2026 F1 calendar are available as data-driven layouts in
`Assets/Scripts/Runtime/TrackCatalog.cs`, generated from the OpenStreetMap-derived
[f1-circuits](https://github.com/bacinger/f1-circuits) GeoJSON dataset.

- Default circuit: `TrackCatalog.SelectedName` (Monza out of the box).
- Override at start-up: `FormulaRacer.exe -track "Spa"` (case-insensitive).
- Regenerate the catalogue: `python Tools/f1_tracks/build_f1_tracks.py`.

## Builds

| Platform | Output | Notes |
| --- | --- | --- |
| Windows | `Builds/Windows/FormulaRacer.exe` | Run the exe, the `_Data` folder and DLLs must stay together. |
| Linux | `Builds/Linux/FormulaRacer.x86_64` | `chmod +x FormulaRacer.x86_64` if needed, then run it. |
| macOS | `Builds/macOS/FormulaRacer.app` | Unsigned build; right-click > Open the first time. |
| Android | `Builds/Android/FormulaRacer.apk` | Installable APK, ARMv7 + ARM64, Android 8.0 (API 26) minimum. |

Ready-to-ship archives are in `Dist/`:

- `FormulaRacer-Windows.zip`
- `FormulaRacer-Linux.zip`
- `FormulaRacer-macOS.zip`
- `FormulaRacer-Android.apk`

Reference captures from the automated run are in `Dist/Screenshots`, and the captured
trailer is `Dist/Video/FormulaRacer_Trailer.mp4`.

## Project layout

```
Assets/
  Editor/GameBuilder.cs          Scene creation + platform builds
  Scenes/Main.unity              Single scene; the game builds itself at runtime
  Scripts/Runtime/
    GameBootstrap.cs             Entry point, state machine, race director, input
    WorldBuilder.cs              Circuit, barriers, scenery, lighting, materials
    Track.cs                     Catmull-Rom spline, progress queries, minimap
    TrackCatalog.cs              Real F1 circuit layouts (23 tracks, in metres)
    MeshFactory.cs               Generated road ribbons, wedges, cones, quads
    CarFactory.cs                Imported concept car assembly + procedural fallback
    TeamCatalog.cs               Ten constructors: drivers, numbers, liveries
    Car.cs                       Arcade physics, visuals, audio, lap tracking
    AIDriver.cs                  Opponent logic
    ChaseCamera.cs               Race, orbit, menu and asset-shot cameras
    GameUI.cs                    IMGUI menus, HUD and touch layout
    TextureFactory.cs            Asphalt, curbs, gravel, grass, crowd, fence, UI textures
    ProceduralAudio.cs           Synthesised audio clips
    RacePostFX.cs                HDR post-processing: bloom, ACES, grade, motion blur, vignette
    CarEffects.cs                Tyre smoke, off-track dust and impact sparks
    AssetLibrary.cs              PBR materials incl. car-paint and wet-surface shaders
  Resources/Models/              FormulaCarBody*.obj/.mtl and per-corner wheel meshes

Tools/
  import_meshy_car.py            GLB -> OBJ converter, wheels, normals, materials
  make_trailer.py                Frames -> MP4 with a procedural audio bed
  car_model/FormulaCarBody.glb   Source concept-car model
  generate_car.py                Procedural car fallback meshes
```

## Rebuilding

1. Open the project with Unity `6000.6.12f1` (or a compatible Unity 6 editor).
2. Use the **Formula Racer** menu:
   - `Build All Platforms` builds Windows, Linux, macOS and the Android APK.
   - Individual `Build Windows`, `Build Linux`, `Build macOS`, `Build Android APK`
     commands are also available.
3. Or build from the command line:

```powershell
Unity.exe -batchmode -quit -projectPath . `
  -executeMethod FormulaRacer.EditorTools.GameBuilder.BuildAll `
  -logFile build.log
```

Android builds use the installed Android Build Support, SDK/NDK and OpenJDK modules,
Mono scripting, ARMv7 + ARM64 and the Unity debug keystore, so the resulting APK can be
installed directly. Desktop builds use Mono and the built-in render pipeline.

To regenerate the car meshes after editing the converter, run
`python Tools/import_meshy_car.py` before building.

## Automated screenshots and trailer

The Windows player accepts several command-line switches used for verification:

- `-autoshot` starts a race with an autopilot, captures `autoshot_race_1..3.png` next to
  the executable and quits.
- `-menushot` captures `autoshot_menu.png` and quits.
- `-carshot` parks the player car and captures six fixed orbit views (`carshot_0..5.png`)
  for inspecting the vehicle model.
- `-gridshot` captures a wide `gridshot.png` of the full ten-car starting grid.
- `-trailer` renders the loading screen, hero-car menu and a race at a fixed 30 fps and
  writes every frame to `trailer_frames/` next to the executable.
- `-track <name>` (for example `-track Monaco`) can be added to pick a circuit.

Example:

```powershell
FormulaRacer.exe -autoshot -screen-fullscreen 0 -screen-width 1280 -screen-height 720
```

Encode a captured trailer (this also synthesises an engine/ambient audio bed):

```powershell
python Tools/make_trailer.py
```

The result is `Dist/Video/FormulaRacer_Trailer.mp4`.


## Android Bluetooth Duels

An Android-only Bluetooth Classic RFCOMM lobby is available from the Duels screen. Pair phones in Android Settings, host from one phone, then connect from the other phone's paired-device list. The Bluetooth socket layer supports local message exchange and host fan-out; synchronized car simulation, race start, lap timing, and results remain future multiplayer work. See [Android Bluetooth Duels](Docs/ANDROID_BLUETOOTH_DUELS.md).
