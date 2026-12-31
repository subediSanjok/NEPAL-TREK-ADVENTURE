# Nepal Trek Adventure

A 3D multiplayer trekking adventure in the browser. Walk the Everest Base Camp trail from Lukla (2,800 m) to Base Camp (5,364 m) with friends.

## Run

```
npm install
npm run build
npm start          # http://localhost:3000  (game + multiplayer server)
```
Development with hot reload: `npm run dev` then open http://localhost:5173 (WebSocket proxied to :3000).
Tests: `npm test` · Typecheck: `npm run typecheck`. Open several tabs to play multiplayer. If the server is unreachable the game falls back to offline single-player.

## Controls
WASD move · Shift sprint · Space jump · Mouse look (click to capture, Esc release) · Arrow keys also turn the camera · Wheel zoom · E hold to rest · T chat · M map · F3 FPS

## Gameplay
- Reach Lukla → Namche Bazaar → Tengboche → Dingboche → Everest Base Camp in order.
- Stamina drains when sprinting/climbing; oxygen drains above your safe altitude; warmth drops at night and altitude.
- Hold **E** at each village to rest and acclimatise, which raises your safe altitude. Collapsing sends you back to the last village.
- Collect the 12 golden prayer stones. Finishing times are posted to the server leaderboard.

## Architecture
- `shared/` deterministic terrain (`heightAt`), trail/checkpoints, survival maths, network protocol (used by client and server).
- `server/` Express static host + `ws` room: 15 Hz snapshots, speed validation, chat rate limit, checkpoint/finish validation, leaderboard.
- `client/` Three.js: terrain, sky/day-night, snow, instanced forest, villages, yaks, player/camera, HUD, minimap, WebAudio.
- `tests/` vitest unit and server integration tests.

## Known limitations
Procedural low-poly art (no external assets), in-memory leaderboard, no accounts or persistence.
