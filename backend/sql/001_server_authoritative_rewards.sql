-- =====================================================================
-- Nepal Trek Adventure - Server Authoritative Rewards
-- Run after babylon-game/supabase/schema.sql
-- Run once in Supabase Dashboard -> SQL Editor.
--
-- After this migration:
--   * The browser can only READ its own profile and trips.
--   * Only the backend (service role key) can grant XP/NPR, claim missions,
--     and save trips. It uses the SQL functions below.
-- =====================================================================

-- 1. Tables owned by the server --------------------------------------

-- One row per granted reward. The unique key stops double claims.
create table if not exists public.reward_claims (
  id uuid primary key default gen_random_uuid(),
  user_id uuid not null references auth.users(id) on delete cascade,
  ref_type text not null check (ref_type in ('mission', 'trip')),
  ref_id text not null,
  reward_xp integer not null check (reward_xp >= 0),
  reward_npr integer not null check (reward_npr >= 0),
  created_at timestamptz not null default now(),
  unique (user_id, ref_type, ref_id)
);

-- A trip is opened on the server when the player starts driving.
create table if not exists public.player_trips (
  id uuid primary key default gen_random_uuid(),
  user_id uuid not null references auth.users(id) on delete cascade,
  from_place text not null,
  to_place text,
  vehicle text check (vehicle in ('bike', 'bus', 'trek')),
  status text not null default 'active' check (status in ('active', 'completed')),
  started_at timestamptz not null default now(),
  completed_at timestamptz
);

create index if not exists idx_player_trips_user_started
  on public.player_trips (user_id, started_at desc);

alter table public.reward_claims enable row level security;
alter table public.player_trips enable row level security;
-- No policies on purpose: only the service role (backend) can use these tables.

-- 2. Remove direct browser writes ------------------------------------

-- The browser must not be able to set its own XP, NPR or level.
drop policy if exists "Users can insert own profile" on public.profiles;
drop policy if exists "Users can update own profile" on public.profiles;

-- The browser must not be able to insert its own trip rewards.
drop policy if exists "Users can insert own trips" on public.trip_logs;

-- Read policies stay so players can still view their own data.

-- 3. Server functions -------------------------------------------------

-- Create a profile if missing, then return it.
create or replace function public.server_get_or_create_profile(p_user_id uuid)
returns jsonb
language plpgsql
security definer
set search_path = public
as $$
declare
  r public.profiles;
begin
  insert into public.profiles (id) values (p_user_id)
  on conflict (id) do nothing;

  select * into r from public.profiles where id = p_user_id;

  return jsonb_build_object(
    'level', r.level,
    'xp', r.xp,
    'npr_balance', r.npr_balance,
    'last_location', r.last_location
  );
end;
$$;

-- Add XP and NPR, apply the level curve, and return the new profile.
create or replace function public.server_grant_reward(
  p_user_id uuid,
  p_reward_xp integer,
  p_reward_npr integer,
  p_last_location text
)
returns jsonb
language plpgsql
security definer
set search_path = public
as $$
declare
  v_level integer;
  v_xp integer;
  v_npr integer;
  v_last text;
begin
  insert into public.profiles (id) values (p_user_id)
  on conflict (id) do nothing;

  select level, xp, npr_balance, last_location
    into v_level, v_xp, v_npr, v_last
    from public.profiles
   where id = p_user_id
   for update;

  v_xp := v_xp + greatest(0, p_reward_xp);
  v_npr := v_npr + greatest(0, p_reward_npr);
  if p_last_location is not null then
    v_last := p_last_location;
  end if;

  while v_xp >= v_level * 300 loop
    v_xp := v_xp - v_level * 300;
    v_level := v_level + 1;
  end loop;

  update public.profiles
     set level = v_level,
         xp = v_xp,
         npr_balance = v_npr,
         last_location = v_last,
         updated_at = now()
   where id = p_user_id;

  return jsonb_build_object(
    'level', v_level,
    'xp', v_xp,
    'npr_balance', v_npr,
    'last_location', v_last
  );
end;
$$;

-- Finish a trip and grant its reward exactly once.
create or replace function public.server_complete_trip(
  p_user_id uuid,
  p_trip_id uuid,
  p_to_place text,
  p_vehicle text,
  p_reward_xp integer,
  p_reward_npr integer
)
returns jsonb
language plpgsql
security definer
set search_path = public
as $$
declare
  t public.player_trips;
  v_profile jsonb;
begin
  select * into t
    from public.player_trips
   where id = p_trip_id and user_id = p_user_id
   for update;

  if not found then
    return jsonb_build_object('ok', false, 'code', 'not_found');
  end if;

  if t.status <> 'active' then
    return jsonb_build_object('ok', false, 'code', 'not_active');
  end if;

  insert into public.reward_claims (user_id, ref_type, ref_id, reward_xp, reward_npr)
  values (p_user_id, 'trip', p_trip_id::text, p_reward_xp, p_reward_npr)
  on conflict (user_id, ref_type, ref_id) do nothing;

  if not found then
    return jsonb_build_object('ok', false, 'code', 'already_claimed');
  end if;

  insert into public.trip_logs (user_id, from_place, to_place, vehicle, reward_xp, reward_npr)
  values (p_user_id, t.from_place, p_to_place, p_vehicle, p_reward_xp, p_reward_npr);

  update public.player_trips
     set status = 'completed',
         to_place = p_to_place,
         vehicle = p_vehicle,
         completed_at = now()
   where id = p_trip_id;

  v_profile := public.server_grant_reward(p_user_id, p_reward_xp, p_reward_npr, p_to_place);

  return jsonb_build_object(
    'ok', true,
    'profile', v_profile,
    'reward_xp', p_reward_xp,
    'reward_npr', p_reward_npr
  );
end;
$$;

-- Claim a valley mission exactly once.
create or replace function public.server_claim_mission(
  p_user_id uuid,
  p_mission_id text,
  p_reward_xp integer,
  p_reward_npr integer
)
returns jsonb
language plpgsql
security definer
set search_path = public
as $$
declare
  v_profile jsonb;
begin
  insert into public.reward_claims (user_id, ref_type, ref_id, reward_xp, reward_npr)
  values (p_user_id, 'mission', p_mission_id, p_reward_xp, p_reward_npr)
  on conflict (user_id, ref_type, ref_id) do nothing;

  if not found then
    return jsonb_build_object('ok', false, 'code', 'already_claimed');
  end if;

  v_profile := public.server_grant_reward(p_user_id, p_reward_xp, p_reward_npr, null);

  return jsonb_build_object(
    'ok', true,
    'profile', v_profile,
    'reward_xp', p_reward_xp,
    'reward_npr', p_reward_npr
  );
end;
$$;

-- 4. Only the service role may call these functions --------------------

revoke all on function public.server_get_or_create_profile(uuid) from public, anon, authenticated;
revoke all on function public.server_grant_reward(uuid, integer, integer, text) from public, anon, authenticated;
revoke all on function public.server_complete_trip(uuid, uuid, text, text, integer, integer) from public, anon, authenticated;
revoke all on function public.server_claim_mission(uuid, text, integer, integer) from public, anon, authenticated;

grant execute on function public.server_get_or_create_profile(uuid) to service_role;
grant execute on function public.server_grant_reward(uuid, integer, integer, text) to service_role;
grant execute on function public.server_complete_trip(uuid, uuid, text, text, integer, integer) to service_role;
grant execute on function public.server_claim_mission(uuid, text, integer, integer) to service_role;
