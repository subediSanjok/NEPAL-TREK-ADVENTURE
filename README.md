# Nepal Trek Adventure

**Explore Nepal. Ride the Himalayas. Trek Together.**

A 3D open-world Himalayan trekking, motorcycle exploration, and social multiplayer adventure set across Nepal (Kathmandu, Pokhara, Annapurna, Everest, Mustang).

---

## Primary Project — Unity 6 LTS (`UnityProject/`)

- **Engine:** Unity 6 LTS (`6000.0.x`)
- **Language:** C# (modular namespaces under `NepalTrek.*`)
- **Render Pipeline:** Universal Render Pipeline (URP 17)
- **Targets:** Windows PC, WebGL (Browser), Android, iOS
- **Planned Stack:** Blender 3D assets, Photon Fusion 2 (Multiplayer), Photon Voice 2 (Proximity/Group Voice), PlayFab (Backend/Persistence)

### Stage 1 — Project Foundation (Implemented in `UnityProject/`)
- Modular Unity 6 URP folder architecture (`Assets/_Project/`)
- Cross-platform input abstraction (`TrekInputReader`) supporting Unity Input System, Legacy Input, Gamepad, and Mobile touch hooks
- Procedural Nepal Himalayan valley terrain (`HimalayanTerrainGenerator`) with carved trekking trail & URP terrain layers
- Nepal landmarks (`NepalEnvironmentPopulator`): Pokhara-to-Ghandruk teahouse villages, white-and-gold stupa, swaying Tibetan prayer flags, pine & *Lali Gurans* rhododendron forest, cairns, and mountain boulders
- Articulated third-person trekking character (`TrekkerVisualBuilder`, `TrekkerAnimator`, `TrekkerController`) with walking, running, sprinting, jumping, and slope handling
- Smooth third-person orbit camera (`ThirdPersonCameraController`) with zoom and collision avoidance
- Adventure-styled Main Menu (`MainMenuUI` + `MainMenuBootstrap`) and Stage 1 HUD (`Stage1HudUI`)
- One-click Unity Editor setup tool (`NepalStage1SetupTool`) to create URP assets and build scenes

### How to Open & Play Stage 1 in Unity 6 LTS
1. Install **Unity Hub** and **Unity 6 LTS (`6000.0.x`)** (see [docs/SDK_SETUP_GUIDE.md](docs/SDK_SETUP_GUIDE.md)).
2. Open Unity Hub → **Projects** → **Add project from disk** → select `UnityProject/`.
3. Once Unity finishes importing packages, click the top menu:
   **`Nepal Trek Adventure → Setup Stage 1 (URP + Build Scenes)`**
4. Press **Play** to launch the Main Menu, then click **PLAY — STAGE 1 VALLEY**.

### Stage 2 — Trekking & Survival (Implemented in `UnityProject/`)
- Survival vitals (`TrekVitalsSystem`): Stamina, Hydration, Energy, carry weight, slope exertion, and altitude acclimatization
- Backpack inventory (`BackpackInventory`): Spring Water, Dal Bhat Pack, Masala Tea, Yak Cheese Bar, Alpine Tent Kit, and Trekking Poles
- Trekking poles (`P`): Visually attach to the trekker's hands and reduce uphill stamina drain by 25%
- Interactions (`IInteractable`, `TrekInteractionDetector`, `TrekInteractablePoint`): Rest & acclimatize at village teahouses, refill water at Himalayan springs, read trail signposts (`E`)
- Camping (`CampingSystem`): Press `C` to pitch/pack a 3D Alpine Tent and press `E` to sleep
- Mountain Photography (`PhotographySystem`): Press `F` to capture PNG vista photos to persistent storage

### Stages 3–8 — Motorcycle, Online Architecture, Weather, NPCs, Missions & Mobile (Implemented in `UnityProject/`)
- **Motorcycle System (`Scripts/Vehicles/`):** Himalayan 450 adventure bike (`MotorcycleController`, `MotorcycleVisualBuilder`, `MotorcycleAudio`, `FuelStationInteractable`) with raycast suspension, lean steering, fuel, kickstand, and procedural thumper engine sound.
- **Multiplayer & Backend (`Scripts/Networking/`):** `RegionalInstanceManager` (Photon Fusion 2 hook + anti-cheat speed validation) and `PlayFabBackendService` (`IBackendService` for PlayFab & future PostgreSQL).
- **Voice & Social (`Scripts/Social/`):** `VoiceChatManager` (Photon Voice 2 proximity/group voice, push-to-talk `V`, mic permissions, mute/block) and `SocialChatManager` (Nearby/Group/Private chat, friends, moderation).
- **Regions, Weather, NPCs & Missions (`Scripts/World/`, `Scripts/NPC/`, `Scripts/Gameplay/`):** `NepalRegionCatalog`, `DynamicWeatherSystem` (`G` to cycle Clear/Fog/Rain/Snow/Thunderstorm), patrolling Nepali NPCs (`NepalNpcController` with `INpcDialogueProvider` AI hook), and `MissionAndProgressionSystem` (Missions, XP, Level, NPR currency).
- **Mobile & Build Tools (`Scripts/UI/`, `Scripts/Editor/`):** `MobileTouchControlsUI` (virtual joystick + touch buttons) and `PlatformBuildOptimizer` (Android IL2CPP/ARM64, iOS Metal/Mic, WebGL Brotli).

### Controls (PC / Web)
- **WASD / Arrow Keys:** Move / Ride Motorcycle · **Shift:** Sprint · **Left Alt:** Walk/Run · **Space:** Jump
- **Mouse:** Orbit camera (`Tab` toggle cursor lock) · **Scroll Wheel:** Zoom
- **E:** Interact (Ride/Dismount Bike, Refuel, Talk to NPCs, Teahouse Rest, Water Spring, Tent)
- **I:** Backpack Inventory · **1–4:** Quick-use Water / Dal Bhat / Masala Tea / Energy Bar
- **P:** Toggle Trekking Poles · **C:** Pitch/Pack Camp Tent · **F:** Capture Photo · **G:** Cycle Weather · **V:** Push-to-Talk · **Esc:** Pause

### Documentation
- [Development Plan](docs/DEVELOPMENT_PLAN.md)
- [8-Stage Roadmap](docs/ROADMAP.md)
- [SDK & Unity Setup Guide](docs/SDK_SETUP_GUIDE.md)

---

## Preserved Browser Prototype (Root Directory)
An earlier standalone Three.js + Node.js WebSocket prototype remains intact in `client/`, `server/`, `shared/`, and `tests/`.
To run it: `npm install && npm run build && npm start` → http://localhost:3000.
