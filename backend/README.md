# Backend (`backend/`) — Dynamic Game Server (PostgreSQL)

The Node.js + TypeScript server for the game in `babylon-game/` and `UnityProject/`.
It handles accounts, XP, NPR, mission rewards, trip rewards, and it serves the
dynamic UI theme and game content (places, missions, rewards) from PostgreSQL.

## How it works

- **Database:** plain PostgreSQL. Open the same database in pgAdmin.
- **Login:** email + password. Passwords are salted scrypt hashes. The browser gets a
  random session token and sends it as `Authorization: Bearer <token>`.
- **Saving:** awards are written inside a database transaction. The unique key
  `(user_id, ref_type, ref_id)` in `reward_claims` stops double rewards.
- **Dynamic data:** `places`, `missions` and `game_config` tables hold all game
  content and UI theme values. Edit a row in pgAdmin, then reload the game.
  Changes reach the game in about 3 seconds (server cache).
- **Old Supabase mode:** still works when `DATABASE_URL` is empty and the three
  `SUPABASE_*` variables are set. See `sql/001_server_authoritative_rewards.sql`.

## Setup (pgAdmin + PostgreSQL)

1. Open pgAdmin and connect to your database (for example `nepal_trek`).
2. Open **Query Tool**, then open and run `backend/sql/002_postgres_backend.sql`.
   It creates the tables and adds the default places, missions, rewards and UI theme.
   Then run `backend/sql/003_unity_client_missions.sql`. It adds the `client` column
   to `missions` and the four missions used by the Unity project (`client = 'unity'`).
   Then run `backend/sql/004_journey_phases.sql`. It adds the road end
   (`Nayapul Trailhead`), the `trek_only` place flag, the `phase` column on `missions`,
   the `car` vehicle and the vehicle list entry.
3. Copy `backend/.env.example` to `backend/.env`. Set:
   - `DATABASE_URL` — same host, port, database, user and password as pgAdmin, for example
     `postgresql://postgres:YOUR_PASSWORD@localhost:5432/nepal_trek`
   - `DATABASE_SSL=true` only if your database needs SSL.
   - `CORS_ALLOWED_ORIGINS` — game origins (default `http://localhost:5173,http://127.0.0.1:5173`)
4. Install and run:
   ```bash
   cd backend
   npm install
   npm run dev
   ```
   The server listens on `http://127.0.0.1:4000` and logs `(mode: PostgreSQL)`.
5. In `babylon-game/.env`, keep `VITE_AUTH_MODE=backend` and set `VITE_BACKEND_URL`
   if the server is not on `http://localhost:4000`.

## Dynamic tables (edit in pgAdmin)

| Table | What it controls |
|---|---|
| `places` | Place names, lat/lon, elevation. Trips must use names from this table. Set `enabled = false` to hide a place. `trek_only = true` means the road does not reach the place: in the Unity journey a vehicle cannot end a trip there. |
| `missions` | Mission id, title, XP/NPR reward, target `x`/`z`, radius, `requires_mounted`, `enabled`, `sort_order`, `client` (`web` or `unity`), `phase` (`vehicle`, `trek`, `arrival` or `any`). `GET /api/v1/game-config` returns only the missions of the asked client (default `web`). |
| `game_config` key `trip` | `{ "rewardXp": 350, "rewardNpr": 1500, "maxTripsPerHour": 12 }` |
| `game_config` key `ui` | Theme colours and text: `accent`, `accentText`, `panel`, `panelBorder`, `text`, `textMuted`, `danger`, `success`, `fontFamily`, `title`, `tagline`, `playLabel`. Each colour becomes a CSS variable in the game. |
| `game_config` key `vehicles` | Vehicle list `[{ "id": "bike", "label": "...", "maxSpeedKmh": 85 }]` |
| `players` / `player_sessions` | Accounts and login tokens (created by the server). |
| `player_trips` / `trip_logs` / `reward_claims` | Trip records and granted rewards. |
| `player_overview` (view) | One row per player: level, XP, NPR, trip count, reward count. |

Example: give more NPR for a trip in pgAdmin:
```sql
update game_config
   set value = jsonb_set(value, '{rewardNpr}', '2500'), updated_at = now()
 where key = 'trip';
```
The reward value always comes from the server. The client cannot send amounts.

## Rules

| Rule | Value |
|---|---|
| Trip reward | `game_config.trip` (default +350 XP, +1,500 NPR) |
| Mission rewards | `missions` table (defaults: 150/600, 180/750, 280/1200, 400/2000) |
| Level curve | each level needs `level * 300` XP |
| Trip time check | a trip must last at least 20–120 seconds (from distance) before the server pays |
| Trip rate limit | `game_config.trip.maxTripsPerHour` (default 12 per hour) |
| Mission location check | server compares reported `{x, z}` with the mission target and radius, or `mounted` for bike missions |
| Road end (Unity journey) | with `client: "unity"`, a vehicle (`bike`, `car`, `bus`) cannot complete a trip to a `trek_only` place; answer `400 vehicle_not_allowed` |

**Known limit:** the client reports positions and "arrived" events. The server checks
places, time, vehicle, duplicates, rate limits and reward values. It does not run the
3D game, so a modified client can still fake position or wait out the timer.

## API

| Method | Route | Auth | Body | Result |
|---|---|---|---|---|
| GET | `/health` | no | — | `{ ok, authMode }` |
| GET | `/api/v1/game-config` | no | `?client=unity` (optional) | `{ catalog: { ui, places, missions, trip, vehicles } }` |
| POST | `/api/v1/auth/signup` | no | `{ email, password, username? }` | `{ token, user, profile }` |
| POST | `/api/v1/auth/login` | no | `{ email, password }` | `{ token, user, profile }` |
| GET | `/api/v1/auth/session` | yes | — | `{ token, user, profile }` |
| POST | `/api/v1/auth/logout` | yes | `{}` | `{ ok: true }` |
| GET | `/api/v1/me` | yes | — | `{ profile: { level, xp, npr_balance, last_location } }` |
| POST | `/api/v1/trips/start` | yes | `{ fromPlace }` | `{ trip: { id, fromPlace, startedAt } }` |
| POST | `/api/v1/trips/:tripId/complete` | yes | `{ toPlace, vehicle, client? }` | `{ profile, rewardXp, rewardNpr }` |
| POST | `/api/v1/missions/claim` | yes | `{ missionId, evidence: { x, z, mounted } }` | `{ profile, rewardXp, rewardNpr }` |

Errors use `{ error: { code, message } }` with status 400, 401, 404, 409, 429 or 500.
`vehicle` is `bike`, `bus`, `car` or `trek`. `client` is `web` (default) or `unity`.
Unity journey legs: Kathmandu (Thamel) → Nayapul Trailhead by `bike`/`car`, then
Nayapul Trailhead → Ghandruk Village by `trek`. Auth routes exist only in PostgreSQL mode.

## Tests

```bash
cd backend
npm test        # API tests with an in-memory repository
npm run typecheck
```

Tests cover auth (sign up, login, logout, session), dynamic config, client mission
filter, unknown places, early-trip rejection, duplicate claims, mission location
checks, rate limits and the level curve. The SQL scripts and the API routes were also
checked against a live PostgreSQL 18 database (schema, auth, claim, trip, config).

## Files

```
backend/
├── sql/002_postgres_backend.sql   # PostgreSQL tables, seed data, player view
├── sql/003_unity_client_missions.sql  # `client` column + Unity missions
├── sql/001_server_authoritative_rewards.sql  # Legacy Supabase migration
├── src/app.ts            # Express routes and checks
├── src/index.ts          # Entry: PostgreSQL mode (default) or Supabase mode
├── src/auth/             # Email + password auth (scrypt hashes, session tokens)
├── src/game/catalog.ts   # Catalog contract + default UI theme and vehicles
├── src/game/rules.ts     # Default places, missions, level curve, trip time
├── src/db/               # Postgres repository + catalog, Supabase adapter, in-memory test adapter
├── src/config/env.ts     # Environment loading
├── src/types/domain.ts   # Shared types
└── tests/                # API tests
```
