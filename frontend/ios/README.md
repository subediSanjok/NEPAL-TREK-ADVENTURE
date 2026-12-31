# Frontend — iOS (`frontend/ios/`)

Platform-specific configuration, Xcode project export outputs, `Info.plist` permission keys, and iPhone/iPad safe-area presets for **Nepal Trek Adventure** built from `UnityProject/`.

## Target Configuration
- **Scripting Backend:** IL2CPP · **Graphics API:** Metal (URP Mobile Profile)
- **Minimum iOS Version:** iOS 14.0
- **Texture Compression:** ASTC
- **Required `Info.plist` Keys:**
  - `NSMicrophoneUsageDescription` (for Proximity & Group Voice Chat)
  - `NSPhotoLibraryAddUsageDescription` (optional, for saving Himalayan vista photos)
- **Unity Xcode Export Path:** `frontend/ios/xcode-export/` (gitignored)
