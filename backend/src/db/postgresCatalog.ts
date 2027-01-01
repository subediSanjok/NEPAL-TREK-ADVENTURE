import type { Pool } from 'pg';
import { DEFAULT_UI, DEFAULT_VEHICLES, staticCatalog, type CatalogProvider } from '../game/catalog';
import type { GameCatalog, MissionDef, PlaceDef, TripConfig, UiConfig, VehicleDef } from '../types/domain';

const CACHE_MS = 3000;

function mergeConfig(base: GameCatalog, rows: { key: string; value: unknown }[]): GameCatalog {
  const out: GameCatalog = {
    places: base.places,
    missions: base.missions,
    trip: base.trip,
    vehicles: base.vehicles,
    ui: base.ui,
  };
  for (const row of rows) {
    if (row.key === 'ui' && row.value && typeof row.value === 'object') {
      out.ui = { ...DEFAULT_UI, ...(row.value as UiConfig) };
    } else if (row.key === 'trip' && row.value && typeof row.value === 'object') {
      const v = row.value as Partial<TripConfig>;
      out.trip = {
        rewardXp: Number(v.rewardXp ?? out.trip.rewardXp),
        rewardNpr: Number(v.rewardNpr ?? out.trip.rewardNpr),
        maxTripsPerHour: Number(v.maxTripsPerHour ?? out.trip.maxTripsPerHour),
      };
    } else if (row.key === 'vehicles' && Array.isArray(row.value)) {
      out.vehicles = (row.value as VehicleDef[]).filter((x) => x && typeof x.id === 'string');
    }
  }
  return out;
}

/**
 * Dynamic catalog stored in PostgreSQL tables `places`, `missions` and
 * `game_config`. Edit rows in pgAdmin and the game changes within 3 seconds.
 * If a table is empty or missing, the built-in defaults are used.
 */
export class PostgresCatalog implements CatalogProvider {
  private cache: { at: number; value: GameCatalog } | null = null;

  constructor(private pool: Pool, private cacheMs = CACHE_MS) {}

  async load(): Promise<GameCatalog> {
    if (this.cache && Date.now() - this.cache.at < this.cacheMs) return this.cache.value;
    const base = staticCatalog();
    const catalog: GameCatalog = { ...base };

    try {
      // The `trek_only` column (road ends before this place) is added by sql/004_journey_phases.sql.
      const loadPlaces = (withTrekOnly: boolean) =>
        this.pool.query(
          'select name, lat, lon, elevation_meters' +
            (withTrekOnly ? ', trek_only' : '') +
            ' from places where enabled = true order by sort_order, name',
        );
      let placesRes;
      try {
        placesRes = await loadPlaces(true);
      } catch {
        placesRes = await loadPlaces(false);
      }
      if (placesRes.rows.length > 0) {
        const places: Record<string, PlaceDef> = {};
        for (const r of placesRes.rows) {
          const name = String(r.name);
          places[name] = {
            name,
            lat: Number(r.lat),
            lon: Number(r.lon),
            elevationMeters: Number(r.elevation_meters),
            trekOnly: Boolean(r.trek_only),
          };
        }
        // Places that are not in the table keep their code defaults (for example the trailhead).
        for (const [name, def] of Object.entries(base.places)) {
          if (!places[name]) places[name] = def;
        }
        catalog.places = places;
      }
    } catch {
      // Table missing: keep code defaults.
    }

    try {
      // The `client` column (web / unity) is added by sql/003_unity_client_missions.sql.
      // The `phase` column (vehicle / trek / arrival / any) is added by sql/004_journey_phases.sql.
      const loadMissions = (withClient: boolean, withPhase: boolean) =>
        this.pool.query(
          'select id, title, reward_xp, reward_npr, target_x, target_z, radius, requires_mounted' +
            (withClient ? ', client' : '') +
            (withPhase ? ', phase' : '') +
            ' from missions where enabled = true order by sort_order, id',
        );
      let missionsRes;
      try {
        missionsRes = await loadMissions(true, true);
      } catch {
        try {
          missionsRes = await loadMissions(true, false);
        } catch {
          missionsRes = await loadMissions(false, false);
        }
      }
      if (missionsRes.rows.length > 0) {
        const missions: Record<string, MissionDef> = {};
        for (const r of missionsRes.rows) {
          const id = String(r.id);
          const hasTarget = r.target_x !== null && r.target_z !== null;
          missions[id] = {
            id,
            title: String(r.title),
            rewardXp: Number(r.reward_xp),
            rewardNpr: Number(r.reward_npr),
            target: hasTarget ? { x: Number(r.target_x), z: Number(r.target_z) } : null,
            radius: Number(r.radius),
            requiresMounted: Boolean(r.requires_mounted),
            client: r.client ? String(r.client) : 'web',
            phase: r.phase ? String(r.phase) : 'any',
          };
        }
        catalog.missions = missions;
      }
    } catch {
      // Table missing: keep code defaults.
    }

    try {
      const configRes = await this.pool.query('select key, value from game_config');
      catalog.ui = { ...DEFAULT_UI };
      catalog.vehicles = DEFAULT_VEHICLES;
      const merged = mergeConfig({ ...catalog, ui: {} as UiConfig, vehicles: [] }, configRes.rows);
      catalog.ui = merged.ui;
      if (merged.vehicles.length > 0) catalog.vehicles = merged.vehicles;
      catalog.trip = merged.trip;
    } catch {
      // Table missing: keep code defaults.
    }

    this.cache = { at: Date.now(), value: catalog };
    return catalog;
  }
}
