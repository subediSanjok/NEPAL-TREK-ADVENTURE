# Frontend — Web & PC (`frontend/web-pc/`)

Platform-specific WebGL templates, Windows PC build configs, and desktop/browser output paths for **Nepal Trek Adventure** built from `UnityProject/`.

## Target Configuration
- **Windows PC:** IL2CPP x64, DirectX 11 / 12 (URP Desktop Profile), Keyboard + Mouse + Gamepad
- **WebGL (Browser):** WebAssembly + Brotli compression (`decompressionFallback = true`), WebGL 2.0, HTTPS required for WebSockets (`WSS`) and browser Microphone/WebRTC Voice
- **Output Paths (gitignored):**
  - `frontend/web-pc/builds/windows/`
  - `frontend/web-pc/builds/webgl/`
