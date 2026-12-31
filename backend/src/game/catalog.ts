import type { GameCatalog, PlaceDef, MissionDef, UiConfig } from '../types/domain';
import { MISSIONS, PLACES, TRIP_REWARD, MAX_TRIPS_PER_HOUR } from './rules';

export interface CatalogProvider {
  load(): Promise<GameCatalog>;
}

/**
 * Default UI theme. Every key is sent to the game and becomes a CSS variable
 * (for example accent -> --accent). Edit the `game_config` row `ui` in
 * pgAdmin to change the game look without a new build.
 */
export const DEFAULT_UI: UiConfig = {
  title: 'NEPAL TREK ADVENTURE',
  tagline: 'Explore Nepal. Ride the Himalayas. Trek Together.',
  playLabel: 'PLAY — ENTER HIMALAYAN VALLEY',
  accent: '#f2a900',
  accentText: '#101214',
  panel: 'rgba(12, 15, 18, 0.78)',
  panelBorder: 'rgba(255, 255, 255, 0.16)',
  text: '#f4f5f6',
  textMuted: '#a9b0b8',
  danger: '#d64541',
  success: '#5ec46a',
  fontFamily: "'Bahnschrift', 'Segoe UI', system-ui, sans-serif",
};

export const DEFAULT_VEHICLES = [
  { id: 'bike', label: 'Himalayan 450 Bike', maxSpeedKmh: 85 },
  { id: 'bus', label: 'Nepal Tourist Bus', maxSpeedKmh: 72 },
];

export function staticCatalog(): GameCatalog {
  return {
    places: PLACES as Record<string, PlaceDef>,
    missions: MISSIONS as Record<string, MissionDef>,
    trip: {
      rewardXp: TRIP_REWARD.xp,
      rewardNpr: TRIP_REWARD.npr,
      maxTripsPerHour: MAX_TRIPS_PER_HOUR,
    },
    vehicles: DEFAULT_VEHICLES,
    ui: DEFAULT_UI,
  };
}

/** Catalog from code. Used when no database is connected (tests, Supabase mode). */
export class StaticCatalog implements CatalogProvider {
  async load(): Promise<GameCatalog> {
    return staticCatalog();
  }
}
