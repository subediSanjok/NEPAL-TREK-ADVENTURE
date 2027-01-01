-- =====================================================================
-- Nepal Trek Adventure - journey phases (start -> vehicle -> trek -> arrival)
--
-- Run this file once in pgAdmin Query Tool AFTER 003_unity_client_missions.sql.
-- Safe to re-run.
--
-- 1. places.trek_only : the road does not reach this place. A vehicle
--    stops at "Nayapul Trailhead" and the last leg is on foot.
-- 2. missions.phase   : journey phase that unlocks a mission
--    ('vehicle', 'trek', 'arrival' or 'any').
-- 3. 'car' is added to the allowed trip vehicles.
-- 4. The 'vehicles' game-config row gets the 'car' entry.
-- =====================================================================

-- 1. Places and the road end -------------------------------------------

alter table public.places add column if not exists trek_only boolean not null default false;

insert into public.places (name, lat, lon, elevation_meters, sort_order, trek_only) values
  ('Nayapul Trailhead', 28.3489, 83.7438, 1540, 35, false)
on conflict (name) do update set trek_only = excluded.trek_only;

-- Places that need the last (or whole) leg on foot.
update public.places set trek_only = true where name in (
  'Nayapul → Tikhedhunga',
  'Ghandruk Village',
  'Ghandruk Gurung Village',
  'Ghorepani Village',
  'Poon Hill Sunrise',
  'Lukla → Phakding',
  'Namche Bazaar',
  'Namche Acclimatization Day',
  'Tengboche Monastery',
  'Dingboche Valley',
  'Lobuche High Camp',
  'Everest Base Camp'
);

-- Road places stay open for vehicles.
update public.places set trek_only = false where name in (
  'Kathmandu (Thamel)',
  'Kathmandu',
  'Nayapul Trailhead',
  'Pokhara (Phewa Lakeside)',
  'Pokhara Lakeside'
);

-- 2. Mission phase -----------------------------------------------------

alter table public.missions add column if not exists phase text not null default 'any';

update public.missions set phase = 'vehicle' where id = 'ride_moto';
update public.missions set phase = 'trek' where id in ('first_photo', 'pitch_camp', 'reach_ghandruk');

-- 3. 'car' as a trip vehicle ------------------------------------------

alter table public.player_trips drop constraint if exists player_trips_vehicle_check;
alter table public.player_trips
  add constraint player_trips_vehicle_check check (vehicle in ('bike', 'bus', 'car', 'trek'));

alter table public.trip_logs drop constraint if exists trip_logs_vehicle_check;
alter table public.trip_logs
  add constraint trip_logs_vehicle_check check (vehicle in ('bike', 'bus', 'car', 'trek'));

-- 4. Vehicle list in the game-config ----------------------------------

update public.game_config
   set value = '[
     {"id": "bike", "label": "Himalayan 450 Bike", "maxSpeedKmh": 85},
     {"id": "bus", "label": "Nepal Tourist Bus", "maxSpeedKmh": 72},
     {"id": "car", "label": "Himalayan Cab", "maxSpeedKmh": 70}
   ]'::jsonb,
       updated_at = now()
 where key = 'vehicles';
