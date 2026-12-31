# Nepal Trek Adventure — Development Roadmap

## Stage 1 — Project Foundation (Implemented)
- [x] Inspect workspace and development tools
- [x] Create Unity 6 LTS folder structure & `Packages/manifest.json`
- [x] Configure URP setup script (`NepalStage1SetupTool`) & cross-platform input abstraction
- [x] Build Nepal-inspired 3D mountain valley terrain & landmarks (villages, teahouses, stupas, prayer flags, pine/rhododendron forest)
- [x] Create articulated third-person trekking character (with backpack & poles)
- [x] Implement walking, running, sprinting, jumping, slope handling
- [x] Implement smooth third-person orbit camera with zoom & terrain collision
- [x] Create adventure-styled Main Menu & HUD

## Stage 2 — Trekking & Survival (Implemented)
- [x] Stamina, hydration, energy, and altitude acclimatization (`TrekVitalsSystem`)
- [x] Backpack inventory, food/water consumption, carry weight, trekking poles (`BackpackInventory`)
- [x] Interactive trail waypoints, water springs, teahouse resting, camping & sleeping (`CampingSystem`, `TrekInteractionDetector`)
- [x] Mountain photography screenshot capture (`PhotographySystem`)

## Stage 3 — Motorcycle System (Implemented)
- [x] Procedural Himalayan adventure motorcycle (`MotorcycleVisualBuilder`) ready for Blender FBX replacement
- [x] Raycast suspension, lean steering, throttle/braking, fuel & kickstand (`MotorcycleController`)
- [x] Procedural single-cylinder thumper engine audio (`MotorcycleAudio`)
- [x] Trailhead refuelling station (`FuelStationInteractable`)

## Stage 4 — Multiplayer & Backend (Architecture Ready — External SDKs Required)
- [x] Scalable regional instance manager & server-side anti-cheat speed validation (`RegionalInstanceManager`)
- [x] Modular `IBackendService` + PlayFab adapter (`PlayFabBackendService`) ready for PostgreSQL migration
- [ ] User imports Photon Fusion 2 & PlayFab SDKs and enters App ID / Title ID (see `docs/SDK_SETUP_GUIDE.md`)

## Stage 5 — Voice & Social (Architecture Ready — External SDK Required)
- [x] Spatial proximity & group voice manager, PTT (`V`), mic permissions, mute/block (`VoiceChatManager`)
- [x] Nearby/Group/Private chat, Friends list, Friend requests & Report moderation (`SocialChatManager`)
- [ ] User imports Photon Voice 2 SDK and verifies browser/mobile microphone permissions

## Stage 6 — Nepal World Regions (Catalog & Weather Implemented)
- [x] Region catalog for Kathmandu, Pokhara, Annapurna, Everest, Mustang + future regions (`NepalRegionCatalog`)
- [x] Dynamic Himalayan weather: Clear, Mountain Fog, Monsoon Rain, Alpine Snow, Thunderstorm (`DynamicWeatherSystem`)
- [ ] Author high-detail Blender assets & additive streamed scenes for each region inside Unity 6

## Stage 7 — Mobile & Web Optimization (Controls & Build Prep Implemented)
- [x] Mobile touch HUD with virtual joystick & action buttons (`MobileTouchControlsUI`)
- [x] Editor build preparation tools for Android (IL2CPP/ARM64), iOS (Metal/Mic), and WebGL (Brotli) (`PlatformBuildOptimizer`)
- [ ] Compile & test actual Android, iOS, and WebGL builds in Unity 6 LTS

## Stage 8 — NPCs, Missions & Expansion (Core Systems Implemented)
- [x] Modular Nepali NPCs (Sherpa Guide, Teahouse Owner, Mechanic, Shopkeeper, Mountain Rescuer) with patrol routines & `INpcDialogueProvider` AI hook (`NepalNpcController`)
- [x] Missions, XP, Leveling & NPR currency (`MissionAndProgressionSystem`)
- [ ] Connect online AI dialogue backend & expand regional quests
