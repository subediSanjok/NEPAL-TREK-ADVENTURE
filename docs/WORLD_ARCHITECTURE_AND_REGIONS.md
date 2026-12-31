# Open-World Architecture & Guide to Adding Regions

This guide documents the open-world technical foundation for **Nepal Trek Adventure** in Unity 6 LTS (URP).

---

## 1. World Folder Architecture

```
UnityProject/Assets/_Project/
├── Scripts/World/Architecture/
│   ├── RegionData.cs                   # ScriptableObject defining one region
│   ├── RegionRegistry.cs               # ScriptableObject registry & spatial lookup
│   ├── WorldTerrainSettings.cs         # Shared URP + Unity Terrain LOD settings
│   ├── WorldManager.cs                 # Runtime additive scene streaming & region lifecycle
│   └── WorldFoundationTestBootstrap.cs # Playable test scene harness
├── Scripts/Editor/
│   └── WorldFoundationSetupTool.cs     # One-click URP, assets & test scene generator
└── World/
    ├── Data/                           # RegionRegistry.asset, WorldTerrainSettings.asset, Region_*.asset
    ├── Scenes/                         # Persistent master scenes (e.g., WorldFoundationTest.unity)
    └── Regions/
        └── <RegionName>/               # Self-contained terrain sub-scenes, TerrainData & region props
```

---

## 2. Core Components

1. **`RegionData` (ScriptableObject):**
   - **Identity:** Unique lowercase `regionId` (e.g., `pokhara_lakeside`) and `displayName`.
   - **Boundaries:** World-space `Bounds` (`ContainsXZ` and `DistanceToBoundsXZ`).
   - **Terrain Scene References:** `terrainSceneNames` (synced automatically from `editorTerrainScenes` in the Unity Inspector).
   - **Neighbors:** `neighborRegionIds` used by `WorldManager` to preload adjacent regions seamlessly.
   - **Spawn Locations:** Named `RegionSpawnPoint` entries (`spawnId`, `worldPosition`, `yawDegrees`, `isDefaultSpawn`).
   - **Streaming Settings:** `loadDistance`, `unloadDistance` (enforced hysteresis of at least +25 m to prevent boundary thrashing), `loadPriority`, and `keepAlwaysLoaded`.
2. **`RegionRegistry` (ScriptableObject):**
   - Holds all `RegionData` assets, builds an `O(1)` lookup dictionary by `regionId`, resolves `FindRegionContaining(pos)` and `FindNearestRegion(pos)`, and validates against duplicate IDs or dangling neighbor IDs via `ValidateRegistry()`.
3. **`WorldTerrainSettings` (ScriptableObject):**
   - Applies consistent URP Terrain settings (`drawInstanced`, `heightmapPixelError`, `basemapDistance`, `treeDistance`, `Universal Render Pipeline/Terrain/Lit`) to every newly streamed terrain tile.
4. **`WorldManager` (MonoBehaviour):**
   - Polls the tracked player transform at a low fixed interval (`0.5s` default).
   - Fires `OnActiveRegionChanged`, `OnRegionLoaded`, and `OnRegionUnloaded`.
   - Additively loads (`SceneManager.LoadSceneAsync(..., LoadSceneMode.Additive)`) active, neighbor, and in-range regions, and unloads distant regions cleanly.
   - Draws color-coded region bounds and spawn pins in the Unity Scene View (`OnDrawGizmos`).

---

## 3. How to Create an Additional Region

Follow these steps whenever you add a new fictional Nepal-inspired region:

1. **Create a Region Folder:**
   Create `Assets/_Project/World/Regions/<YourRegionName>/` to keep its `TerrainData`, terrain scenes, and unique props self-contained.
2. **Create the Terrain Sub-Scene(s):**
   - Create an empty scene (e.g., `<YourRegionName>_Terrain.unity`) containing only the region's `Terrain`, village architecture, foliage, and local lighting probes (do **not** duplicate the `Main Camera`, `EventSystem`, or `WorldManager`).
   - Position the terrain so its world coordinates match the region's intended `Bounds` adjacent to its neighboring regions.
   - Add the scene to **File → Build Profiles / Build Settings**.
3. **Create the `RegionData` Asset:**
   - Right-click in `Assets/_Project/World/Data/` → **Create → Nepal Trek → World → Region Data**.
   - Name it `Region_<YourRegionName>.asset`.
   - Fill in `regionId` (unique, lowercase with underscores), `displayName`, and world-space `regionBounds`.
   - Drag your terrain sub-scene(s) into `Editor Terrain Scenes` (this auto-populates `Terrain Scene Names`).
   - Add adjacent `neighborRegionIds` (and reciprocally add your new `regionId` to those neighbors).
   - Add at least one `RegionSpawnPoint` marked `isDefaultSpawn = true`.
   - Tune `loadDistance` and `unloadDistance` (keep `unloadDistance >= loadDistance + 50m` for smooth streaming).
4. **Register in `RegionRegistry`:**
   - Open `Assets/_Project/World/Data/RegionRegistry.asset` and drag your new `RegionData` asset into the `Regions` list.
5. **Verify in Scene View & Play Mode:**
   - Open `WorldFoundationTest.unity` (or your main world scene) and confirm the new region's wireframe bounds appear cleanly next to its neighbors with no unintended overlap.
   - Enter Play Mode and walk or teleport across the boundary to confirm `WorldManager` logs the region transition and streams the terrain sub-scene cleanly.
