# External Tools & SDK Setup Guide

This project never hardcodes API keys or credentials. Follow these steps when setting up your local environment and later stages.

## 1. Unity 6 LTS (Required for Stage 1)
1. Download and install **Unity Hub** from https://unity.com/download.
2. In Unity Hub → **Installs** → **Install Editor**, choose **Unity 6 LTS (`6000.0.x`)**.
3. Include these build modules during installation (or add them later):
   - **Windows Build Support (IL2CPP)**
   - **Web Build Support (WebGL)**
   - **Android Build Support** (with OpenJDK & Android SDK/NDK)
   - **iOS Build Support** (for Xcode export)
   - **Microsoft Visual Studio Community** (or VS Code with C# Dev Kit)
4. In Unity Hub → **Projects** → **Add** → **Add project from disk**, select:
   `c:\Users\HP\Desktop\Nepal Trek Adventure\UnityProject`

## 2. Blender (Already Installed — 4.1 & 4.3)
- Use Blender to author realistic character, motorcycle, building, and prop meshes.
- Export to `UnityProject/Assets/_Project/Art/Models/` as `.fbx` (Scale: `1.0`, Apply Transform, Forward: `-Z`, Up: `Y`).

## 3. Photon Fusion 2 (Required in Stage 4)
1. Create a free account at https://dashboard.photonengine.com.
2. Create a new **Fusion** application and copy the **App ID**.
3. Import the Photon Fusion 2 SDK `.unitypackage` from the Photon website or Unity Asset Store.
4. Paste your App ID into `PhotonAppSettings` (keep private keys out of public Git repos).

## 4. Photon Voice 2 (Required in Stage 5)
1. In the Photon Dashboard, create a **Voice** application and copy the **Voice App ID**.
2. Import **Photon Voice 2** from the Unity Asset Store and configure `VoiceAppId`.

## 5. PlayFab (Required in Stage 4)
1. Create a free studio account at https://developer.playfab.com.
2. Create a new Title ("Nepal Trek Adventure") and note the **Title ID**.
3. Import the **PlayFab Unity Editor Extensions** and **PlayFab Unity SDK**.
4. Configure the Title ID in `PlayFabSharedSettings` (never commit Secret Keys to client builds).
