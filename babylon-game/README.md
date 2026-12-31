# Nepal Trek Adventure — Babylon.js Cloud Web Edition (`babylon-game/`)

Browser-based 3D open-world Himalayan adventure built with **Babylon.js** + **TypeScript**, designed for **GitHub Codespaces**, **Supabase** (upcoming), and **Cloudflare Pages** deployment.

## Milestone 1 Features
- Procedural Himalayan mountains, snow ridges, foothills, grass valleys, reflective mountain lake, pine/rhododendron forest (GPU instanced), and a fictional lakeside Himalayan village with stupa and swaying prayer flags.
- Controllable third-person player placeholder with backpack and procedural locomotion animation.
- Smooth third-person orbit camera (`ArcRotateCamera`) with terrain floor clamping.
- Main Menu over live 3D mountain vista + responsive Desktop (WASD/Mouse) and Mobile (Virtual Joystick + Sprint/Jump touch buttons) layouts.
- WebGL compatibility baseline with automatic WebGPU upgrade where supported.

## Run in GitHub Codespaces
1. Open this repository in **GitHub Codespaces** (uses `.devcontainer/devcontainer.json` with Node 22).
2. Wait for `postCreateCommand` (`cd babylon-game && npm install`) to finish, or run:
   ```bash
   cd babylon-game
   npm run dev
   ```
3. Codespaces automatically forwards port **5173** — click **Open in Browser** (or the **Ports** tab → globe icon) to play.

## Deploy to Cloudflare Pages
- **Root directory:** `babylon-game`
- **Build command:** `npm run build`
- **Build output directory:** `dist`
- *(Future Milestones: add `VITE_SUPABASE_URL` and `VITE_SUPABASE_ANON_KEY` in Cloudflare Pages Environment Variables.)*
