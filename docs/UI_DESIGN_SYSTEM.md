# Nepal Trek Adventure — UI Design System

## 1. Visual Language & Tokens (`AdventureUITheme.cs`)
- **Style:** Premium realistic open-world Himalayan adventure UI using responsive Unity Canvas (`1920×1080` reference, `ScaleWithScreenSize`, `SafeAreaFitter` for notched phones & varying aspect ratios).
- **Palette:**
  - Dark translucent glass panels: `rgba(14, 21, 32, 0.84)` with subtle `14%` white borders and soft drop shadows
  - Himalayan gold highlights: `#F2B83D` · Primary warm amber action CTA: `#DB612E`
  - Vital bars: Health (`#E04742`), Stamina (`#5CD170`), Hydration (`#47B3F5`), Energy (`#F5A838`)
- **Reusable Components (`AdventureUIFactory.cs`):**
  - `CreateResponsiveCanvas` (with automatic `SafeAreaFitter`)
  - `CreateGlassPanel` (procedural 9-sliced rounded corners + subtle border + drop shadow)
  - `CreateRoundedButton` (consistent hover/press transitions + drop shadow)
  - `CreateStatBar` (rounded horizontal fill track + crisp label)
  - `UIScreenRouter` (unified overlay router across all 10 screens)

---

## 2. Screen Implementation Matrix (10 Screens)

| # | Screen | Status | Script / Notes |
|---|---|---|---|
| 1 | **Main Menu** | **Implemented** | `AdventureMainMenuScreen.cs` (live 3D mountain vista, working Play/Settings/Quit, honest `[PLACEHOLDER]` modals for unbuilt screens) |
| 2 | Character Profile | Queued Next | Placeholder wired in Main Menu |
| 3 | **Gameplay HUD** | **Implemented** | `AdventureGameplayHud.cs` (Profile/Level/NPR, Health/Stamina/Water/Energy, Altitude/Compass/Distance, Mini-Map, Mission, 4-slot Hotbar, Motorcycle Telemetry, Nearby Players & Voice badges, Pause & Backpack overlays) |
| 4 | World Map | Queued Next | Placeholder wired in Main Menu (reads `NepalRegionCatalog`) |
| 5 | Mission System | Queued Next | Active objective already live on Gameplay HUD |
| 6 | Inventory | Partial / Queued | Live 4-slot hotbar + `[I]` overlay in Gameplay HUD; dedicated full screen queued |
| 7 | Motorcycle Garage | Queued Next | Placeholder wired; riding/refuelling already live in-game |
| 8 | Friends & Groups | Queued Next | Local model in `SocialChatManager.cs`; requires PlayFab SDK |
| 9 | Multiplayer Chat | Queued Next | Local model in `SocialChatManager.cs`; requires Photon Fusion 2 |
| 10 | Settings | Partial / Queued | Working Sensitivity & Quality controls inside Main Menu; audio/mobile layout sliders queued |

---

## 3. Unfinished Integrations (Honest Disclosure)
- **Multiplayer Nearby Players:** `AdventureGameplayHud` reads `RegionalInstanceManager.IsConnected` and displays `Offline [Photon SDK Pending]` until Photon Fusion 2 is imported and connected.
- **Proximity Voice Audio:** `AdventureGameplayHud` reflects `VoiceChatManager` push-to-talk (`V`) state; live audio transmission requires importing Photon Voice 2 and configuring your Voice App ID.
- **Unity Play Mode Verification:** Unity 6 LTS is not installed in this environment, so visual spacing and mobile aspect-ratio scaling have been statically validated in C# but **not** yet visually inspected inside Unity 6 Play Mode.
