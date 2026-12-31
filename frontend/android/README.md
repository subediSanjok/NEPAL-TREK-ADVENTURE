# Frontend — Android (`frontend/android/`)

Platform-specific configuration, build outputs (`.apk` / `.aab`), AndroidManifest overrides, and mobile touch layout presets for **Nepal Trek Adventure** built from `UnityProject/`.

## Target Configuration
- **Scripting Backend:** IL2CPP (ARM64)
- **Minimum API Level:** Android 7.0 (API 24) · **Target API:** Latest required by Google Play
- **Graphics API:** Vulkan / OpenGL ES 3.2 (URP Mobile Profile)
- **Texture Compression:** ASTC
- **Permissions:** `INTERNET`, `RECORD_AUDIO` (for Proximity Voice), `ACCESS_NETWORK_STATE`
- **Unity Build Target Path:** `frontend/android/builds/` (gitignored)
