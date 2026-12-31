# Nepal Trek Adventure

**Explore Nepal. Ride the Himalayas. Trek Together.**

A 3D open-world Himalayan trekking, motorcycle and bus adventure set in Nepal (Kathmandu, Pokhara, Annapurna, Everest, Mustang).

---

## Active project — Babylon.js web game (`babylon-game/`) + dynamic server (`backend/`)

The main build runs in a web browser and works on desktop and mobile.

```
Nepal Trek Adventure/
├── babylon-game/     # Active game: Babylon.js + TypeScript + Vite (PUBG-style HUD)
├── backend/          # Dynamic game server: Node.js + TypeScript + PostgreSQL (pgAdmin)
├── UnityProject/     # Unity 6 C# scripts (earlier stages, archive) + new PUBG HUD + backend client
├── client/ server/ shared/ tests/  # Preserved Three.js multiplayer prototype (archive)
├── docs/             # Earlier architecture, roadmap and UI notes
└── frontend/         # Earlier per-platform notes (Android, iOS, Web PC)
```

### Game features (`babylon-game/`)
- Procedural Himalayan valley, lake, village, monastery, summit pass, forest and prayer flags.
- Third-person walking, sprinting and jumping; rideable Himalayan 450 motorcycle.
- Nepal map with live tiles, from/to trip planner and day-by-day itineraries.
- 3D highway road trips: auto-driven tourist bus (with driver, conductor, music player) or motorcycle, live GPS panel and highway traffic.
- Missions with XP, NPR currency and levels.
- **PUBG-style HUD:** player card, compass strip, square mini-map, health/boost bars, vehicle card, key prompts.
- **Dynamic backend:** accounts, XP, NPR and trip rewards are handled by `backend/`. The UI theme, places, missions and rewards come from PostgreSQL tables you edit in pgAdmin.

### Run locally

1. Setup the database and server (see `backend/README.md`):
   - In pgAdmin Query Tool, run `backend/sql/002_postgres_backend.sql`.
   - Copy `backend/.env.example` to `backend/.env` and set `DATABASE_URL`.
   ```bash
   cd backend
   npm install
   npm run dev
   ```
2. Start the game in a second terminal:
   ```bash
   cd babylon-game
   npm install
   npm run dev
   ```
3. Open `http://localhost:5173`.

Without `backend/` running, the 3D game still works as a guest. Sign in to Cloud Save to earn XP and NPR.

### Checks

```bash
cd backend && npm test && npm run typecheck
cd babylon-game && npm run typecheck && npm run build
```

### Controls
- **WASD / Arrow Keys:** Move or ride · **Shift:** Sprint · **Space:** Jump
- **Mouse drag / Scroll:** Orbit and zoom camera · **C / V:** Camera style and view
- **E:** Interact (board bus, mount bike, exit vehicle) · **M:** Nepal map and trip planner
- **B / K:** Board bus / mount bike · **H:** Bus horn · **Esc:** Menu

### Unity project (`UnityProject/`)
New scripts added for the same server:
- `Assets/_Project/Scripts/Networking/NepalBackendClient.cs` — sign up, sign in, token restore, profile, trip rewards, mission claims, game config.
- `Assets/_Project/Scripts/UI/Screens/PubgStyleHud.cs` — PUBG-style runtime uGUI HUD with the same public API as `AdventureGameplayHud`.

The Unity project was not compiled here (no Unity Editor on this machine). These scripts are untested.

### Earlier prototype (root scripts)
The preserved Three.js + Node WebSocket prototype in `client/`, `server/`, `shared/` and `tests/` still runs with:
```bash
npm install && npm run build && npm start   # http://localhost:3000
```
