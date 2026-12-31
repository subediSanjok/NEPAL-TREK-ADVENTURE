# Nepal Trek Adventure — Development Plan

**Tagline:** *Explore Nepal. Ride the Himalayas. Trek Together.*  
**Engine:** Unity 6 LTS (`6000.0.x`) · **Language:** C# · **Render Pipeline:** Universal Render Pipeline (URP)  
**Target Platforms:** Windows PC, WebGL (Browser), Android, iOS

---

## 1. Environment Inspection Summary

| Component | Status | Notes |
|---|---|---|
| Workspace | `c:\Users\HP\Desktop\Nepal Trek Adventure` | Preserved existing Three.js web prototype at root; Unity project lives in `UnityProject/` |
| Unity Hub / Unity 6 LTS | **Not Installed** | Must be installed by the user to open, compile, and run `UnityProject/` |
| .NET SDK (`dotnet` / `csc`) | **Not Installed** | .NET Host 6.0.16 present, no SDKs |
| Blender | **Installed** | Blender 4.1 & 4.3 at `C:\Program Files\Blender Foundation\` |
| Git & VS Code | **Installed** | Git 2.50.0, VS Code |
| Node.js & Python | **Installed** | Node 24.22.0, Python 3.15.0 |

---

## 2. Repository Layout

```
Nepal Trek Adventure/
├── UnityProject/                     # Primary Unity 6 LTS (URP) project
│   ├── Assets/
│   │   └── _Project/
│   │       ├── Art/                  # Materials, Models (Blender FBX/glTF), Textures, Animations
│   │       ├── Audio/                # Ambient wind/rivers, footsteps, motorcycle SFX
│   │       ├── Prefabs/              # Character, Environment, UI, Vehicles
│   │       ├── Scenes/               # MainMenu.unity, Stage1_HimalayanValley.unity
│   │       ├── Settings/URP/         # URP Pipeline & Renderer assets
│   │       └── Scripts/
│   │           ├── Core/             # GameManager, SceneLoader, Stage1WorldBootstrap
│   │           ├── Input/            # Cross-platform TrekInputReader (PC/Web/Mobile)
│   │           ├── Character/        # TrekkerController, TrekkerAnimator, TrekkerVisualBuilder
│   │           ├── Camera/           # ThirdPersonCameraController
│   │           ├── World/            # HimalayanTerrainGenerator, NepalEnvironmentPopulator, DayNightAtmosphere
│   │           ├── UI/               # MainMenuUI, Stage1HudUI
│   │           └── Editor/           # NepalStage1SetupTool (URP & Scene builder)
│   ├── Packages/manifest.json        # Unity 6 URP + Input System + uGUI + Navigation
│   └── ProjectSettings/              # ProjectVersion, EditorBuildSettings, TagManager
├── docs/
│   ├── DEVELOPMENT_PLAN.md           # This file
│   ├── ROADMAP.md                    # 8-stage milestone roadmap
│   └── SDK_SETUP_GUIDE.md            # Unity 6, Photon Fusion 2, Photon Voice, PlayFab setup
├── client/, server/, shared/, tests/ # Preserved earlier browser prototype (untouched)
└── README.md                         # Project overview & quickstart
```

---

## 3. Architecture Principles

1. **Modular C# Systems:** Every system (Input, Character, Camera, World, UI, Networking, Survival, Vehicle) is isolated in its own namespace (`NepalTrek.<System>`) and script so features can be added without breaking earlier stages.
2. **Cross-Platform Input Abstraction:** `TrekInputReader` exposes clean movement, look, sprint, jump, and interact values independent of whether input comes from Keyboard/Mouse, Gamepad, or Mobile touch controls.
3. **URP First (PC + Mobile + WebGL):** All shaders and generated materials target `Universal Render Pipeline/Lit` and `Universal Render Pipeline/Simple Lit`, with a scalable shadow distance and SRP Batcher enabled.
4. **Hybrid Streamed World (Future Stages):** Regions (Kathmandu, Pokhara, Annapurna, Everest, Mustang) will load additively as Unity Addressables scenes connected by travel gates and mountain roads.
5. **No Fake Multiplayer / No Hardcoded Secrets:** Networking (Photon Fusion 2), Voice (Photon Voice), and Backend (PlayFab) will be integrated via clean interfaces and ScriptableObject configs excluded from Git.
