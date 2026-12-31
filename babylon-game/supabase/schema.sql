-- =====================================================================
-- Nepal Trek Adventure — Supabase PostgreSQL Schema (with RLS)
-- Project: hgdsbnrexjrytwgoxkax
-- Run this script once in the Supabase Dashboard -> SQL Editor.
-- =====================================================================

-- 1. Player Profiles (linked 1:1 with Supabase Auth users)
create table if not exists public.profiles (
  id uuid primary key references auth.users(id) on delete cascade,
  username text not null default 'Himalayan Trekker',
  level integer not null default 1 check (level >= 1),
  xp integer not null default 0 check (xp >= 0),
  npr_balance integer not null default 2500 check (npr_balance >= 0),
  last_location text not null default 'Kathmandu (Thamel)',
  updated_at timestamptz not null default now()
);

-- 2. Completed Nepal Trips Log (Bus / Bike / Trek journeys)
create table if not exists public.trip_logs (
  id uuid primary key default gen_random_uuid(),
  user_id uuid not null references auth.users(id) on delete cascade,
  from_place text not null,
  to_place text not null,
  vehicle text not null check (vehicle in ('bike', 'bus', 'trek')),
  reward_xp integer not null default 0,
  reward_npr integer not null default 0,
  completed_at timestamptz not null default now()
);

-- 3. Enable Row Level Security (RLS)
alter table public.profiles enable row level security;
alter table public.trip_logs enable row level security;

-- Profiles policies: players can only read/update their own profile
drop policy if exists "Users can view own profile" on public.profiles;
create policy "Users can view own profile"
  on public.profiles for select
  using (auth.uid() = id);

drop policy if exists "Users can insert own profile" on public.profiles;
create policy "Users can insert own profile"
  on public.profiles for insert
  with check (auth.uid() = id);

drop policy if exists "Users can update own profile" on public.profiles;
create policy "Users can update own profile"
  on public.profiles for update
  using (auth.uid() = id);

-- Trip logs policies: players can only view/insert their own trips
drop policy if exists "Users can view own trips" on public.trip_logs;
create policy "Users can view own trips"
  on public.trip_logs for select
  using (auth.uid() = user_id);

drop policy if exists "Users can insert own trips" on public.trip_logs;
create policy "Users can insert own trips"
  on public.trip_logs for insert
  with check (auth.uid() = user_id);

-- 4. Automatically create a profile row whenever a new user signs up
create or replace function public.handle_new_user()
returns trigger
language plpgsql
security definer
as $$
begin
  insert into public.profiles (id, username)
  values (
    new.id,
    coalesce(new.raw_user_meta_data->>'username', split_part(new.email, '@', 1), 'Himalayan Trekker')
  )
  on conflict (id) do nothing;
  return new;
end;
$$;

drop trigger if exists on_auth_user_created on auth.users;
create trigger on_auth_user_created
  after insert on auth.users
  for each row execute procedure public.handle_new_user();
