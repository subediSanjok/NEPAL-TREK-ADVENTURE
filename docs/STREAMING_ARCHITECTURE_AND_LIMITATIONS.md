# Open-World Streaming Architecture, Build Settings & Limitations

## 1. Architecture Overview
- **`ISceneStreamProvider`:** Decouples streaming logic from the loading backend. Ships with `BuildSettingsSceneStreamProvider` (standard Unity `SceneManager.LoadSceneAsync(..., LoadSceneMode.Additive)`) and is ready for a Unity Addressables adapter (`com.unity.addressables`) when moving to remote/CDN region packs.
- **`WorldStreamingController`:** Polls the player position (`0.4s` default), preserves player world coordinates and velocity across boundaries, preloads adjacent regions listed in `RegionData.NeighborRegionIds`, enforces load/unload distance hysteresis, prevents duplicate scene loads, throttles `Resources.UnloadUnusedAssets()` for mobile RAM safety, and fires `OnMultiplayerRegionInstanceChanged(regionId)` for Photon Fusion 2 regional sharding.
- **Seamless Tile Continuity:** `HimalayanHeightfieldSampler` evaluates continuous world-space `(worldX, worldZ)` coordinates and runs `Terrain.SetNeighbors(...)`, ensuring adjacent tiles share identical border elevations.

---

## 2. Required Build Settings
Before testing `TwoRegionStreamingTest.unity` or any custom region:
1. Open **File → Build Profiles / Build Settings** and ensure the persistent master scene AND every additive terrain sub-scene referenced in `RegionData.TerrainSceneNames` are checked and included.
2. For **Android / iOS / WebGL**, run the presets under **`Nepal Trek Adventure → Prepare Build Settings`**.
3. If migrating to **Unity Addressables**, install `com.unity.addressables` via Package Manager, mark each region sub-scene as Addressable using its `sceneName` as the key, and pass an `AddressablesSceneStreamProvider` to `WorldStreamingController.Initialize(...)`.

---

## 3. Profiling & Testing Status (Honest Report)
> **IMPORTANT:** Unity 6 LTS is not installed in the automated build environment. Therefore:
> - **Seamless streaming has NOT yet been runtime-verified in Unity Play Mode.**
> - **No Unity Profiler frame-time, draw-call, or memory-footprint metrics have been recorded yet.**

### Manual Verification Checklist in Unity 6 LTS
1. Run **`Nepal Trek Adventure → World Foundation → Create Two-Region Connected Streaming Test`**.
2. Open `TwoRegionStreamingTest.unity`, press **Play**, and walk or ride across the `z = 512` boundary between `PokharaLakeside_Tile00` and `AnnapurnaFoothills_Tile01`.
3. Open **Window → Analysis → Profiler** and record:
   - Frame spike (ms) during `LoadSceneAsync` / `UnloadSceneAsync`
   - Peak Terrain + Texture memory on Mobile (`MobileBalanced_257` target: < 350 MB)
   - Visual seam check along `z = 512` and road continuity across the border.

---

## 4. Known Limitations
- **Placeholder Art:** All 20 environment kit prefabs in `HimalayanKitFactory` are explicitly tagged `[PLACEHOLDER]` with `PlaceholderAssetTag.isFinalArt = false` and must be replaced with Blender FBX models before production release.
- **Floating Origin:** Worlds exceeding ~10 km from `(0, 0, 0)` will eventually need a floating-origin shift hook to avoid floating-point jitter.
- **Terrain Splatmap Blending Across Sub-Scenes:** Neighboring `Terrain` components in separate additive scenes should call `HimalayanHeightfieldSampler.StitchNeighbors` once both scenes are loaded to eliminate minor normal seams at LOD transitions.
