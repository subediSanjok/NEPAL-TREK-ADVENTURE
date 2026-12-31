# Nepal Trek Adventure — Babylon.js Web Edition (`babylon-game/`)

Browser-based 3D open-world Himalayan adventure built with **Babylon.js** + **TypeScript**, with a dynamic PostgreSQL backend (`backend/`).

## Features
- Procedural Himalayan mountains, snow ridges, foothills, grass valleys, reflective mountain lake, pine/rhododendron forest, and a lakeside Himalayan village with stupa and swaying prayer flags.
- Controllable third-person player with backpack and procedural locomotion animation.
- Third-person orbit camera with terrain floor clamping, camera styles and FPP/TPP toggle.
- Main Menu over a live 3D mountain vista + Desktop (WASD/Mouse) and Mobile (Virtual Joystick + Sprint/Jump) controls.
- **PUBG-style HUD:** top-left player card (level, name, NPR, stamina), top-center compass strip and current objective, top-right square mini-map, bottom-center health/boost bars, bottom-right vehicle card (speed, gear, fuel), center key prompt and toast.
- Interactive Nepal map with live tiles, from/to trip planner, 3D bus/bike highway trips, live GPS panel, traffic and in-bus music.
- Accounts sign in with email + password through `backend/` by default. XP, NPR, mission and trip rewards are decided and saved on the server.
- **Dynamic content:** the game reads the UI theme, places, missions and rewards from `GET /api/v1/game-config`. Edit the PostgreSQL tables in pgAdmin to change them.

## Run locally

1. Start the server (see `backend/README.md`: run the SQL in pgAdmin, set `DATABASE_URL`):
   ```bash
   cd backend && npm install && npm run dev
   ```
2. In a second terminal:
   ```bash
   cd babylon-game
   npm install
   npm run dev
   ```
3. Open `http://localhost:5173`.

Without `backend/` running, the 3D game still works as a guest, but mission and trip rewards are not granted. Sign in with Cloud Save to earn XP/NPR.

Environment variables in `babylon-game/.env`:
- `VITE_BACKEND_URL` — server URL (default `http://localhost:4000`).
- `VITE_AUTH_MODE` — `backend` (default, accounts on our server) or `supabase` (old Supabase Auth mode).
- `VITE_SUPABASE_URL`, `VITE_SUPABASE_ANON_KEY` — only for `VITE_AUTH_MODE=supabase`.

## Checks

```bash
cd babylon-game
npm run typecheck
npm run build
```

## Deploy to Cloudflare Pages
- **Root directory:** `babylon-game`
- **Build command:** `npm run build`
- **Build output directory:** `dist`
- Add `VITE_BACKEND_URL` (your deployed backend URL) and `VITE_AUTH_MODE=backend` in Cloudflare Pages Environment Variables. Add that Pages URL to `CORS_ALLOWED_ORIGINS` on the backend.
