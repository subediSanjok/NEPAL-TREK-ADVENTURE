# Nepal Trek Adventure — Development Roadmap

## Stage 1 — Project Foundation (Current)
- [x] Inspect workspace and development tools
- [x] Create Unity 6 LTS folder structure & `Packages/manifest.json`
- [x] Configure URP setup script & cross-platform input abstraction
- [x] Build Nepal-inspired 3D mountain valley terrain & landmarks (village, teahouse, stupa, prayer flags, pine/rhododendron forest)
- [x] Create articulated third-person trekking character (with backpack & poles)
- [x] Implement walking, running, sprinting, jumping, slope handling
- [x] Implement smooth third-person orbit camera with zoom & terrain collision
- [x] Create adventure-styled Main Menu & Stage 1 HUD
- [x] Create `MainMenu.unity`, `Stage1_HimalayanValley.unity`, and one-click Unity Editor setup tool
- [ ] User opens `UnityProject/` in Unity 6 LTS to compile & verify Play Mode

## Stage 2 — Trekking & Survival (Implemented)
- [x] Stamina, hydration, energy, and altitude acclimatization systems (`TrekVitalsSystem`)
- [x] Backpack inventory, food/water consumption, carry weight, trekking poles toggle (`BackpackInventory`)
- [x] Interactive trail waypoints, water springs, resting at teahouses, camping & sleeping (`CampingSystem`, `TrekInteractionDetector`)
- [x] Mountain photography screenshot capture (`PhotographySystem`)

## Stage 3 — Motorcycle System
- [ ] Blender-authored Himalayan adventure motorcycle model (Royal Enfield Himalayan-inspired)
- [ ] Realistic wheel-collider / raycast motorcycle physics (acceleration, braking, lean steering, suspension)
- [ ] Enter/exit bike, parking, fuel & refuelling, procedural/layered engine audio
- [ ] Motorcycle rental & garage customization

## Stage 4 — Multiplayer (Photon Fusion 2)
- [ ] Photon Fusion 2 SDK integration & regional room instances (10–20 concurrent initially)
- [ ] Networked player spawning, state/transform interpolation, animation sync
- [ ] Server-authoritative movement validation & anti-cheat hooks
- [ ] PlayFab authentication, player profiles, friends & group parties

## Stage 5 — Voice & Social (Photon Voice)
- [ ] Proximity spatial voice chat & group voice channels
- [ ] Push-to-talk, microphone permissions, mute/block/report, volume controls
- [ ] Nearby chat, group chat, private messaging
- [ ] Separate WebGL & Mobile audio compatibility verification

## Stage 6 — Nepal World Regions
- [ ] Pokhara (Phewa Lake, Lakeside, adventure & motorcycle shops)
- [ ] Annapurna trail (Ghandruk, Ghorepani, Poon Hill)
- [ ] Connected mountain road & trekking trail streaming

## Stage 7 — Mobile & Web Optimization
- [ ] Android APK/AAB build pipeline & touch HUD (virtual joystick, camera pad, action buttons)
- [ ] iOS Xcode project preparation
- [ ] WebGL build & asset compression (ASTC/ETC2/Brotli)

## Stage 8 — Expansion
- [ ] Kathmandu (Thamel, markets, temples), Everest (Namche Bazaar), Mustang (Jomsom, Marpha, Lo Manthang)
- [ ] Dynamic weather (rain, fog, snow, wind, thunder) & wildlife
- [ ] NPC routines, shops, quests, mountain rescue missions & AI dialogue
- [ ] PostgreSQL backend migration path for massive scale
