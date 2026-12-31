# Nepal Trek Adventure — Technical Architecture & Platform Evaluation

## 1. System Architecture Overview

```mermaid
flowchart LR
  subgraph FE["Frontend Clients (Unity 6 LTS · C# · URP · uGUI · Input System)"]
    AND["frontend/android (IL2CPP ARM64 · Vulkan/GLES3)"]
    IOS["frontend/ios (IL2CPP · Metal · Xcode)"]
    WPC["frontend/web-pc (Windows x64 + WebGL 2.0 Brotli)"]
    CORE["UnityProject/ (Shared C# Gameplay & UI Core)"]
    CORE --> AND
    CORE --> IOS
    CORE --> WPC
  end

  subgraph BE["Single Backend Folder (backend/ · Node.js + TypeScript)"]
    API["REST API (/api/v1/*) · Auth · Validation · Economy"]
    SVC["Authoritative Services (Progression, Inventory, Friends, Missions)"]
    DB[(PostgreSQL Database)]
    API --> SVC --> DB
  end

  subgraph RT["Real-Time Services"]
    MP["Multiplayer (Photon Fusion 2 Regional Shards · WSS/UDP)"]
    VC["Proximity Voice (Photon Voice 2 / LiveKit WebRTC)"]
  end

  FE -- "HTTPS REST + JWT (No DB Secrets in Client)" --> API
  FE -- "Real-Time State Sync (Movement, Vehicles, Groups)" --> MP
  FE -- "Spatial / Group Audio" --> VC
  MP -. "Server-to-Server Validation Webhook (Future)" .-> API
```

### Clean Separation of Concerns
1. **Frontend (`UnityProject/` + `frontend/{android,ios,web-pc}/`):** Strictly C# rendering, physics, local input, interpolation, and UI. Contains **zero** database credentials, JWT secrets, or authoritative currency/XP mutation logic.
2. **Backend (`backend/` — Single Self-Contained Folder):** Node.js + TypeScript REST API + PostgreSQL. Owns authentication, player profiles, authoritative NPR currency, inventory transactions, mission rewards, friends, achievements, and anti-cheat validation.
3. **Real-Time Networking & Voice:** Dedicated low-latency transport for 15–30 Hz player/motorcycle synchronization and spatial proximity voice, separated from REST persistence so a chat or DB query never stalls movement sync.

---

## 2. Repository Folder Structure

```
Nepal Trek Adventure/
├── UnityProject/                 # Shared Unity 6 LTS (URP, C#, uGUI, Input System)
├── frontend/                     # Platform-specific frontend configs, templates & build outputs
│   ├── android/                  # AndroidManifest overrides, ASTC/IL2CPP configs, APK/AAB builds
│   ├── ios/                      # Xcode export, Info.plist mic/photo permissions, Metal configs
│   └── web-pc/                   # WebGL Brotli template + Windows PC x64 configs & builds
├── backend/                      # SINGLE backend folder (Node.js + TypeScript + PostgreSQL)
│   ├── .env.example              # Secret template (real .env is gitignored)
│   ├── .gitignore
│   ├── sql/                      # PostgreSQL schema & migrations
│   ├── src/
│   │   ├── config/               # Environment & security config
│   │   ├── db/                   # PostgreSQL connection pool & repositories
│   │   ├── middleware/           # JWT auth, Zod validation, rate limiter, error handler
│   │   ├── routes/               # /api/v1/auth, /players, /inventory, /missions, /friends
│   │   ├── controllers/          # HTTP request/response handlers
│   │   ├── services/             # Authoritative business & game-validation logic
│   │   ├── validation/           # Strict schemas (never trust client payloads)
│   │   └── types/                # TypeScript DTOs & domain interfaces
│   └── tests/                    # Automated unit & API integration tests
└── docs/                         # Architecture, Roadmap, World & UI Guides
```

---

## 3. Multiplayer Solution Evaluation (Android, iOS, PC, WebGL)

| Solution | Android | iOS | Windows PC | WebGL (Browser) | Notes for Nepal Trek Adventure |
|---|---|---|---|---|---|
| **Photon Fusion 2 (Shared Mode)** *(Recommended Initial)* | Yes (UDP/WSS) | Yes (UDP/WSS) | Yes (UDP/WSS) | **Yes (WSS)** | Best cross-platform match including WebGL. Built-in Area-of-Interest (AOI) for open-world nearby visibility, lag compensation, and managed regional cloud rooms (10–20 concurrent initially, scalable via regional shards). |
| **Photon Fusion 2 (Dedicated Server Mode)** *(Long-Term Competitive)* | Yes | Yes | Yes | Yes (WSS via proxy) | Required if you later want 100% authoritative real-time physics/movement on your own Linux headless servers (adds server hosting cost). |
| **Unity Netcode for GameObjects (NGO) + UTP** | Yes | Yes | Yes | Partial (WebSocket transport required) | Requires self-hosting or Multiplay dedicated servers; less turnkey for WebGL + mobile than Fusion 2 Shared Mode. |
| **Fish-Networking (Tugboat/Bayou)** | Yes | Yes | Yes | Yes (Bayou WSS) | Strong open-source alternative if self-hosting dedicated Unity Linux servers, but requires managing your own server fleet & DDoS protection. |

**Recommendation:** Use **Photon Fusion 2 (Shared Mode)** for cross-platform real-time movement/groups across Android, iOS, PC, and WebGL, paired with our **authoritative `backend/` Node.js + PostgreSQL server** for all economy, inventory, mission rewards, and progression validation.

---

## 4. Proximity Voice Evaluation (Browser & Mobile Limitations)

| Solution | Android | iOS | Windows PC | WebGL (Browser) | Platform Limitations |
|---|---|---|---|---|---|
| **Photon Voice 2** *(Recommended for Native)* | Yes | Yes | Yes | **Limited** (requires WebRTC/JS bridge; no native UDP) | Tight integration with Photon Fusion 2; spatial 3D `AudioSource` falloff works natively on Android/iOS/PC. |
| **LiveKit (WebRTC)** *(Best if WebGL Voice is Mandatory)* | Yes | Yes | Yes | **Full Native WebRTC** | Works in Chrome/Safari/Firefox over HTTPS; spatialization on WebGL requires Web Audio API panner nodes; requires self-hosted or LiveKit Cloud token minting from `backend/`. |
| **Unity Vivox** | Yes | Yes | Yes | **Not Supported** | Excellent mobile/PC positional audio, but disqualifies browser WebGL builds. |

**Critical Platform Limitations to Plan For:**
- **WebGL Browsers:** Require **HTTPS** (`https://`) for microphone access, an explicit **user gesture** (button click) before `AudioContext` / mic capture starts, and cannot use raw UDP sockets.
- **Android:** Requires runtime `RECORD_AUDIO` permission and handling Bluetooth SCO / audio focus interruptions (phone calls).
- **iOS:** Requires `NSMicrophoneUsageDescription` in `Info.plist` and `AVAudioSession` PlayAndRecord category configuration to avoid low speaker volume.

---

## 5. PostgreSQL Data Model (Authoritative Schema Overview)

All persistent game state lives in PostgreSQL inside `backend/sql/`:
- `players` (`id UUID PK`, `username UNIQUE`, `email UNIQUE`, `password_hash`, `display_name`, `avatar_id`, `created_at`, `last_login_at`)
- `player_progression` (`player_id FK`, `level`, `xp`, `currency_npr`, `acclimatization_level`, `current_region_id`, `last_pos_x/y/z`)
- `player_inventory` (`id`, `player_id FK`, `item_code`, `quantity`, `updated_at`) — server validates item codes & max stacks
- `player_missions` (`player_id FK`, `mission_code`, `status`, `completed_at`) — prevents duplicate reward claims
- `player_achievements` (`player_id FK`, `achievement_code`, `unlocked_at`)
- `friendships` (`requester_id`, `addressee_id`, `status [pending|accepted|blocked]`, `created_at`)
- `economy_audit_log` (`id`, `player_id`, `delta_npr`, `reason`, `created_at`) — tamper-evident ledger for anti-cheat auditing

---

## 6. Security & Anti-Cheat Rules
1. **Zero Client Trust:** The Unity client **never** sends `"add 1000 NPR"` or `"set level = 50"`. Instead, it sends `"claim mission reach_ghandruk"` or `"purchase item water_bottle x2"`, and `backend/` verifies eligibility, deducts cost atomically inside a PostgreSQL transaction, and returns the authoritative updated state.
2. **No Secrets in Unity:** Unity only stores the public backend URL (`https://api.yourdomain.com`) and the player's runtime JWT access token in memory/secure storage. Database credentials and JWT signing keys live strictly in `backend/.env`.
3. **Auth Hardening:** Passwords hashed with Argon2id/scrypt; short-lived JWT access tokens (15 min) + HTTP-only/rotated refresh tokens; per-IP and per-account rate limiting on login and economy endpoints.

---

## 7. Development Requirements Before Implementing `backend/`

Before we write Stage 1 of `backend/`, verify these local prerequisites:
1. **Node.js 22+ / 24 LTS & npm:** Already installed (`Node v24.22.0`, `npm 11.12.1`).
2. **PostgreSQL 16+ (Local or Docker):** Required to run live database migrations and integration tests. *(Note: we can build and unit-test `backend/` with an injectable repository/mock layer right away, and run live PostgreSQL migrations as soon as PostgreSQL is running locally or via Docker.)*
3. **Unity 6 LTS (`6000.0.x`):** Required on your machine to open `UnityProject/` and build into `frontend/android`, `frontend/ios`, and `frontend/web-pc`.
4. **External Service Accounts (Only when enabling live online multiplayer/voice):**
   - Photon Engine account (App ID for Fusion 2 & Voice 2)
   - Optional LiveKit account/server if full WebGL browser voice is required.
