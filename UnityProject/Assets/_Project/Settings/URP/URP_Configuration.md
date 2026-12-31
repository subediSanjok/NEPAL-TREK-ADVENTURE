# URP Pipeline Configuration

When you open `UnityProject/` in **Unity 6 LTS**:

1. Unity Package Manager will automatically install `com.unity.render-pipelines.universal` (URP 17.x) from `Packages/manifest.json`.
2. From the Unity menu bar, click:
   **`Nepal Trek Adventure -> Setup Stage 1 (URP + Build Scenes)`**
3. The Editor script (`NepalStage1SetupTool.cs`) will:
   - Create `Assets/_Project/Settings/URP/NepalURP_Asset.asset` and its `UniversalRendererData`.
   - Configure mobile & WebGL-friendly defaults (SRP Batcher enabled, 2x MSAA, 120m shadow distance, 2 shadow cascades, HDR enabled for PC).
   - Assign the URP asset to `GraphicsSettings.defaultRenderPipeline` and `QualitySettings.renderPipeline`.
   - Ensure `MainMenu.unity` and `Stage1_HimalayanValley.unity` are registered in **Build Settings**.
