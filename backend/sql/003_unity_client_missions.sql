-- =====================================================================
-- Nepal Trek Adventure - Unity client missions
--
-- Run this file once in pgAdmin Query Tool AFTER 002_postgres_backend.sql.
-- It adds a `client` column to `missions` and inserts the four missions
-- used by the Unity project (Stage1WorldBootstrap / MissionAndProgressionSystem).
--
-- Targets are in Unity terrain world units (600 x 600, origin at a corner):
--   trailhead spawn  ~ (300, 75)   -> mission "first_photo", "pitch_camp"
--   Ghandruk village ~ (305, 430)  -> mission "reach_ghandruk"
-- first_photo and pitch_camp can be done anywhere in the valley, so their
-- target is the terrain centre (300, 300) with a radius of 500.
--
-- The web game keeps the four original missions (client = 'web').
-- Safe to re-run.
-- =====================================================================

alter table public.missions add column if not exists client text not null default 'web';

insert into public.missions
  (id, title, reward_xp, reward_npr, target_x, target_z, radius, requires_mounted, sort_order, client)
values
  ('ride_moto',      'Ride the Himalayas',           150,  600,  null, null,   0, true,  110, 'unity'),
  ('reach_ghandruk', 'Climb to Ghandruk Overlook',   250, 1000,   305,  430,  30, false, 120, 'unity'),
  ('first_photo',    'Himalayan Photographer',       100,  400,   300,  300, 500, false, 130, 'unity'),
  ('pitch_camp',     'Alpine Camper',                120,  500,   300,  300, 500, false, 140, 'unity')
on conflict (id) do nothing;

create index if not exists idx_missions_client on public.missions (client) where enabled = true;
