-- =====================================================================
-- Nepal Trek Adventure - PostgreSQL backend schema (pgAdmin ready)
--
-- Run this file once in pgAdmin Query Tool on your database.
-- It works on ANY PostgreSQL 13+ database (no Supabase needed).
-- After this, the backend reads places, missions, rewards and UI theme
-- from the tables below. Edit rows in pgAdmin and reload the game.
-- =====================================================================

-- 1. Players, sessions and server-owned reward data --------------------

create table if not exists public.players (
  id uuid primary key default gen_random_uuid(),
  email text,
  username text not null default 'Himalayan Trekker',
  password_hash text,
  level integer not null default 1 check (level >= 1),
  xp integer not null default 0 check (xp >= 0),
  npr_balance integer not null default 2500 check (npr_balance >= 0),
  last_location text not null default 'Kathmandu (Thamel)',
  created_at timestamptz not null default now(),
  updated_at timestamptz not null default now()
);

create unique index if not exists idx_players_email_lower
  on public.players (lower(email));

create table if not exists public.player_sessions (
  token_hash text primary key,
  user_id uuid not null references public.players(id) on delete cascade,
  created_at timestamptz not null default now(),
  expires_at timestamptz not null
);

create index if not exists idx_player_sessions_user
  on public.player_sessions (user_id);

create table if not exists public.player_trips (
  id uuid primary key default gen_random_uuid(),
  user_id uuid not null references public.players(id) on delete cascade,
  from_place text not null,
  to_place text,
  vehicle text check (vehicle in ('bike', 'bus', 'trek')),
  status text not null default 'active' check (status in ('active', 'completed')),
  started_at timestamptz not null default now(),
  completed_at timestamptz
);

create index if not exists idx_player_trips_user_started
  on public.player_trips (user_id, started_at desc);

create table if not exists public.trip_logs (
  id uuid primary key default gen_random_uuid(),
  user_id uuid not null references public.players(id) on delete cascade,
  from_place text not null,
  to_place text not null,
  vehicle text not null check (vehicle in ('bike', 'bus', 'trek')),
  reward_xp integer not null default 0,
  reward_npr integer not null default 0,
  completed_at timestamptz not null default now()
);

create table if not exists public.reward_claims (
  id uuid primary key default gen_random_uuid(),
  user_id uuid not null references public.players(id) on delete cascade,
  ref_type text not null check (ref_type in ('mission', 'trip')),
  ref_id text not null,
  reward_xp integer not null check (reward_xp >= 0),
  reward_npr integer not null check (reward_npr >= 0),
  created_at timestamptz not null default now(),
  unique (user_id, ref_type, ref_id)
);

-- 2. Dynamic game content (edit in pgAdmin, no code change needed) -----

create table if not exists public.places (
  name text primary key,
  lat double precision not null,
  lon double precision not null,
  elevation_meters integer not null,
  sort_order integer not null default 100,
  enabled boolean not null default true
);

create table if not exists public.missions (
  id text primary key,
  title text not null,
  reward_xp integer not null default 0 check (reward_xp >= 0),
  reward_npr integer not null default 0 check (reward_npr >= 0),
  target_x double precision,
  target_z double precision,
  radius double precision not null default 12,
  requires_mounted boolean not null default false,
  sort_order integer not null default 100,
  enabled boolean not null default true
);

create table if not exists public.game_config (
  key text primary key,
  value jsonb not null,
  updated_at timestamptz not null default now()
);

-- 3. Seed data (safe to re-run) ----------------------------------------

insert into public.places (name, lat, lon, elevation_meters, sort_order) values
  ('Kathmandu (Thamel)', 27.7172, 85.3240, 1400, 10),
  ('Kathmandu', 27.7172, 85.3240, 1400, 11),
  ('Pokhara (Phewa Lakeside)', 28.2096, 83.9856, 822, 20),
  ('Pokhara Lakeside', 28.2096, 83.9856, 822, 21),
  ('Nayapul → Tikhedhunga', 28.3489, 83.7438, 1540, 30),
  ('Ghorepani Village', 28.4025, 83.6994, 2874, 31),
  ('Poon Hill Sunrise', 28.4002, 83.6894, 3210, 32),
  ('Ghandruk Gurung Village', 28.3767, 83.8092, 1940, 33),
  ('Ghandruk Village', 28.3767, 83.8092, 1940, 34),
  ('Lukla → Phakding', 27.6869, 86.7314, 2860, 40),
  ('Namche Bazaar', 27.8069, 86.7140, 3440, 41),
  ('Namche Acclimatization Day', 27.8165, 86.7210, 3880, 42),
  ('Tengboche Monastery', 27.8364, 86.7639, 3867, 43),
  ('Dingboche Valley', 27.8925, 86.8315, 4410, 44),
  ('Lobuche High Camp', 27.9483, 86.8103, 4940, 45),
  ('Everest Base Camp', 28.0026, 86.8528, 5364, 46),
  ('Tatopani Hot Springs', 28.4981, 83.6525, 1190, 50),
  ('Marpha & Jomsom', 28.7806, 83.7231, 2743, 51),
  ('Jomsom Mustang', 28.7806, 83.7231, 2743, 52),
  ('Kagbeni & Muktinath Temple', 28.8167, 83.8712, 3800, 53),
  ('Ghami & Tsarang Red Cliffs', 29.0642, 83.9631, 3560, 54),
  ('Lo Manthang', 29.1833, 83.9583, 3840, 55),
  ('Chitwan National Park (Sauraha)', 27.5794, 84.4945, 170, 60),
  ('Lumbini (Birthplace of Buddha)', 27.4698, 83.2757, 150, 61),
  ('Nagarkot Sunrise Viewpoint', 27.7174, 85.5200, 2175, 62)
on conflict (name) do nothing;

insert into public.missions (id, title, reward_xp, reward_npr, target_x, target_z, radius, requires_mounted, sort_order) values
  ('mount_bike', 'Ride the Himalayan 450', 150, 600, null, null, 0, true, 10),
  ('lakeside_pier', 'Visit Phewa Lakeside Pier', 180, 750, -2, -28, 12, false, 20),
  ('highland_monastery', 'Climb to Highland Monastery', 280, 1200, 64, 74, 16, false, 30),
  ('summit_pass', 'Reach the Snow Ridge Pass', 400, 2000, -32, 124, 18, false, 40)
on conflict (id) do nothing;

insert into public.game_config (key, value) values
  ('trip', '{"rewardXp": 350, "rewardNpr": 1500, "maxTripsPerHour": 12}'::jsonb),
  ('ui', '{
    "title": "NEPAL TREK ADVENTURE",
    "tagline": "Explore Nepal. Ride the Himalayas. Trek Together.",
    "playLabel": "PLAY — ENTER HIMALAYAN VALLEY",
    "accent": "#f2a900",
    "accentText": "#101214",
    "panel": "rgba(12, 15, 18, 0.78)",
    "panelBorder": "rgba(255, 255, 255, 0.16)",
    "text": "#f4f5f6",
    "textMuted": "#a9b0b8",
    "danger": "#d64541",
    "success": "#5ec46a",
    "fontFamily": "''Bahnschrift'', ''Segoe UI'', system-ui, sans-serif"
  }'::jsonb),
  ('vehicles', '[
    {"id": "bike", "label": "Himalayan 450 Bike", "maxSpeedKmh": 85},
    {"id": "bus", "label": "Nepal Tourist Bus", "maxSpeedKmh": 72}
  ]'::jsonb)
on conflict (key) do nothing;

-- 4. Handy view for pgAdmin: one row per player -------------------------

create or replace view public.player_overview as
select p.id,
       p.email,
       p.username,
       p.level,
       p.xp,
       (p.level * 300) as xp_for_next_level,
       p.npr_balance,
       p.last_location,
       (select count(*) from public.trip_logs t where t.user_id = p.id) as trips_completed,
       (select count(*) from public.reward_claims c where c.user_id = p.id) as rewards_claimed,
       p.updated_at
  from public.players p;
