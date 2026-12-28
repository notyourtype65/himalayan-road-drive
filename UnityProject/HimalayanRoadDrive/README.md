# Himalayan Road Drive 3D (Unity 6 LTS)

A standalone, ready-to-open **Unity 6 LTS (`6000.0.32f1`)** starter project for **Himalayan Road Drive 3D**, modeling the **NH-5 Shimla -> Dhalli Tunnel -> Kufri -> Fagu -> Theog -> Matiana -> Narkanda** hill route using **only built-in Unity packages, primitives, procedural textures, and synthesized audio** (zero Asset Store dependencies, zero external image/audio downloads, zero pink shaders).

> **Build note:** This project was generated and **syntax-checked via Roslyn (`dotnet build`) against lightweight Unity API stubs** in a headless Linux environment without Unity Editor installed. It has **not** yet been opened, compiled inside Unity Editor, or play-tested in Unity.

---

## Quick Start (Unity Hub)

1. Install **Unity Hub** and **Unity 6 LTS** (`6000.0.32f1` or any newer `6000.0.x` LTS).
2. In Unity Hub click **Add -> Add project from disk**.
3. Select the folder:
   ```
   UnityProject/HimalayanRoadDrive
   ```
4. Open the project. (Unity will automatically generate `Library/` and `.meta` files on first open — this takes ~1–2 minutes.)

### Which Scene / Script to Run First

You have **two** easy ways to start driving:

- **Option A — Instant Play (no setup needed):** Open any blank scene (Unity's default `SampleScene`) and press **Play**. `Assets/Scripts/Core/GameBootstrap.cs` uses `[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]` to automatically spawn the NH-5 mountain road, Dhalli Tunnel, HP-style petrol station, physics cannon mini-game, HRTC hill bus, sky/weather system, procedural audio, HUD, and mobile touch controls.
- **Option B — Save a Dedicated Scene First (recommended):** In the top menu bar click:
  ```
  Himalayan Road Drive -> Build NH-5 Scene & Save
  ```
  This executes `Assets/Editor/HimalayanSceneBuilder.cs`, bakes the procedural NH-5 world into `Assets/Scenes/NH5_HimalayanDrive.unity` with genuine Unity GUIDs, registers it in `EditorBuildSettings`, and prints a confirmation in the Console. Then press **Play**.

---

## Controls

### Keyboard (PC / Editor)
| Action | Key |
| :--- | :--- |
| Accelerate | `W` / `Up Arrow` |
| Reverse / Brake | `S` / `Down Arrow` |
| Steer Left / Right | `A` / `D` or `Left` / `Right Arrow` |
| Handbrake (drift grip) | `Space` |
| Horn (dual-tone HRTC) | `H` |
| Switch Camera (`Chase` / `Driver` / `Top`) | `C` |
| Reset Bus to Road | `R` |
| Open / Close Left Bus Door | `E` |
| Left / Right Turn Indicator | `Z` / `X` |
| Cycle Time of Day (`Dusk`/`Night`/`Dawn`/`Day`/`Auto`) | `T` |
| Cycle Weather (`Clear`/`Cloudy`/`Fog`/`Rain`) | `Y` |
| Fire Physics Cannon Mini-Game | `F` |

### Mobile / Touch On-Screen Controls
Built automatically by `MobileTouchControls.cs` (visible by default so you can also test with mouse in Editor):
- **Bottom-left:** `<` / `>` holdable steering pads
- **Bottom-right:** `GAS`, `BRAKE` (handbrake), `REV`, and `HORN`
- **Top-right HUD bar:** `CAM`, time-of-day toggle, weather toggle, `RESET`, `< IND`, `IND >`, `DOOR`, `FIRE`, and `TARGETS` reset

---

## Features Included

- **NH-5 Procedural Mountain World (`ProceduralWorldBuilder.cs`, `RouteSpline.cs`):**
  - Catmull-Rom hill road with cracked/striped asphalt `MeshCollider`
  - Steep rock cliff & valley forest skirts, distant snow peaks
  - Stone parapets, steel guardrails, black-and-yellow hazard stripes
  - **Dhalli Tunnel** with interior warm lights
  - Tiered pine/deodar trees and town gantries (`Shimla` to `Narkanda`)
  - **HP-style Petrol Station** terrace with concrete apron, retaining foundation, canopy, dispensers, price totem, barrels, and crate props
- **HRTC-Style Hill Bus (`VehicleVisualBuilder.cs`, `ArcadeVehicleController.cs`):**
  - Cream/green/navy livery, roof luggage tarp, rear ladder, panoramic glass
  - `Rigidbody` arcade hill physics with downforce, speed-sensitive steering, handbrake drift grip, suspension pitch/roll, rotating wheels + front steer pivots, animated hinged left door, interior dash + steering wheel, headlights/brake lights/indicators, and crash damage + camera shake
- **Camera Modes (`CameraRigController.cs`):**
  - `Chase` view, first-person `Driver` POV (using `driverEyeAnchor` looking over the steering wheel), and `Top` overview
- **Day/Night & Weather (`DayNightWeatherController.cs`):**
  - `Dusk`, `Night`, `Dawn`, `Day`, and `Auto` cycle
  - `Clear`, `Cloudy`, `Fog`, and `Rain` (dynamic `ParticleSystem` rain streaks, wet asphalt smoothness increase, fog density, street lamps & headlight boost)
- **Physics Cannon Mini-Game (`PhysicsCannonMiniGame.cs`):**
  - Roadside primitive iron cannon + stacked crate & barrel pyramid at the petrol pump forecourt
  - Press `F` or tap `FIRE` to launch heavy steel cannonballs, knock down targets, and track score (`CANNON: X / 6`), with `TARGETS` button to restack
- **Procedural Audio (`SimpleAudioFeedback.cs`):**
  - Runtime-generated `AudioClip.Create` engine hum, rain noise loop, dual-tone HRTC horn, crash bonk, and cannon boom (zero external `.wav`/`.mp3`)

---

## Project Structure

```
UnityProject/HimalayanRoadDrive/
├── .gitignore
├── README.md
├── Packages/
│   └── manifest.json
├── ProjectSettings/
│   ├── EditorBuildSettings.asset
│   ├── ProjectSettings.asset
│   ├── ProjectVersion.txt
│   └── TagManager.asset
└── Assets/
    ├── Editor/
    │   └── HimalayanSceneBuilder.cs
    ├── Materials/.gitkeep
    ├── Prefabs/.gitkeep
    ├── Scenes/.gitkeep
    └── Scripts/
        ├── Audio/
        │   └── SimpleAudioFeedback.cs
        ├── Camera/
        │   └── CameraRigController.cs
        ├── Core/
        │   ├── GameBootstrap.cs
        │   ├── MaterialFactory.cs
        │   ├── ProceduralWorldBuilder.cs
        │   └── RouteSpline.cs
        ├── Environment/
        │   └── DayNightWeatherController.cs
        ├── MiniGame/
        │   └── PhysicsCannonMiniGame.cs
        ├── UI/
        │   ├── GameHudController.cs
        │   └── MobileTouchControls.cs
        └── Vehicle/
            ├── ArcadeVehicleController.cs
            ├── VehicleInput.cs
            └── VehicleVisualBuilder.cs
```

## Notes for Unity Upgrade / Export

- `ProjectSettings/ProjectSettings.asset` uses `activeInputHandler: 2` (**Both**), so legacy `UnityEngine.Input` works out of the box without needing Input System re-binding.
- `MaterialFactory.cs` automatically selects `Universal Render Pipeline/Lit` if URP is ever installed, otherwise falls back to Built-in `Standard` or `Diffuse`.
- `ArcadeVehicleController.cs` guards Unity 6 `Rigidbody.linearVelocity` / `linearDamping` APIs with `#if UNITY_6000_0_OR_NEWER` for compatibility.
