import type { MissionEvidence, PlaceDef, MissionDef } from '../types/domain';

export type { PlaceDef, MissionDef };

/**
 * Default place catalog used when no PostgreSQL place table is present.
 * With DATABASE_URL set, the backend reads places, missions and rewards
 * from the database instead. Keep names in sync with babylon-game.
 */
export const PLACES: Record<string, PlaceDef> = {
  // Kathmandu -> Pokhara -> Annapurna route
  'Kathmandu (Thamel)': { name: 'Kathmandu (Thamel)', lat: 27.7172, lon: 85.3240, elevationMeters: 1400 },
  'Pokhara (Phewa Lakeside)': { name: 'Pokhara (Phewa Lakeside)', lat: 28.2096, lon: 83.9856, elevationMeters: 822 },
  'Nayapul Trailhead': { name: 'Nayapul Trailhead', lat: 28.3489, lon: 83.7438, elevationMeters: 1540 },
  'Nayapul → Tikhedhunga': { name: 'Nayapul → Tikhedhunga', lat: 28.3489, lon: 83.7438, elevationMeters: 1540, trekOnly: true },
  'Ghorepani Village': { name: 'Ghorepani Village', lat: 28.4025, lon: 83.6994, elevationMeters: 2874, trekOnly: true },
  'Poon Hill Sunrise': { name: 'Poon Hill Sunrise', lat: 28.4002, lon: 83.6894, elevationMeters: 3210, trekOnly: true },
  'Ghandruk Gurung Village': { name: 'Ghandruk Gurung Village', lat: 28.3767, lon: 83.8092, elevationMeters: 1940, trekOnly: true },
  'Pokhara Lakeside': { name: 'Pokhara Lakeside', lat: 28.2096, lon: 83.9856, elevationMeters: 822 },

  // Kathmandu -> Khumbu -> Everest route
  Kathmandu: { name: 'Kathmandu', lat: 27.7172, lon: 85.3240, elevationMeters: 1400 },
  'Lukla → Phakding': { name: 'Lukla → Phakding', lat: 27.6869, lon: 86.7314, elevationMeters: 2860, trekOnly: true },
  'Namche Bazaar': { name: 'Namche Bazaar', lat: 27.8069, lon: 86.7140, elevationMeters: 3440, trekOnly: true },
  'Namche Acclimatization Day': { name: 'Namche Acclimatization Day', lat: 27.8165, lon: 86.7210, elevationMeters: 3880, trekOnly: true },
  'Tengboche Monastery': { name: 'Tengboche Monastery', lat: 27.8364, lon: 86.7639, elevationMeters: 3867, trekOnly: true },
  'Dingboche Valley': { name: 'Dingboche Valley', lat: 27.8925, lon: 86.8315, elevationMeters: 4410, trekOnly: true },
  'Lobuche High Camp': { name: 'Lobuche High Camp', lat: 27.9483, lon: 86.8103, elevationMeters: 4940, trekOnly: true },
  'Everest Base Camp': { name: 'Everest Base Camp', lat: 28.0026, lon: 86.8528, elevationMeters: 5364, trekOnly: true },

  // Pokhara -> Jomsom -> Upper Mustang route
  'Tatopani Hot Springs': { name: 'Tatopani Hot Springs', lat: 28.4981, lon: 83.6525, elevationMeters: 1190 },
  'Marpha & Jomsom': { name: 'Marpha & Jomsom', lat: 28.7806, lon: 83.7231, elevationMeters: 2743 },
  'Kagbeni & Muktinath Temple': { name: 'Kagbeni & Muktinath Temple', lat: 28.8167, lon: 83.8712, elevationMeters: 3800 },
  'Ghami & Tsarang Red Cliffs': { name: 'Ghami & Tsarang Red Cliffs', lat: 29.0642, lon: 83.9631, elevationMeters: 3560 },
  'Lo Manthang': { name: 'Lo Manthang', lat: 29.1833, lon: 83.9583, elevationMeters: 3840 },

  // Extra hubs on the Nepal map
  'Chitwan National Park (Sauraha)': { name: 'Chitwan National Park (Sauraha)', lat: 27.5794, lon: 84.4945, elevationMeters: 170 },
  'Lumbini (Birthplace of Buddha)': { name: 'Lumbini (Birthplace of Buddha)', lat: 27.4698, lon: 83.2757, elevationMeters: 150 },
  'Nagarkot Sunrise Viewpoint': { name: 'Nagarkot Sunrise Viewpoint', lat: 27.7174, lon: 85.5200, elevationMeters: 2175 },

  // In-trip destination picker names (GameApp DEST_PRESETS)
  'Ghandruk Village': { name: 'Ghandruk Village', lat: 28.3767, lon: 83.8092, elevationMeters: 1940, trekOnly: true },
  'Jomsom Mustang': { name: 'Jomsom Mustang', lat: 28.7806, lon: 83.7231, elevationMeters: 2743 },
};

/** Server-decided trip reward. The browser never sends reward amounts. */
export const TRIP_REWARD = { xp: 350, npr: 1500 } as const;

/** Maximum trip rewards a player can earn per rolling hour. */
export const MAX_TRIPS_PER_HOUR = 12;

export function haversineKm(a: PlaceDef, b: PlaceDef): number {
  const R = 6371;
  const dLat = ((b.lat - a.lat) * Math.PI) / 180;
  const dLon = ((b.lon - a.lon) * Math.PI) / 180;
  const lat1 = (a.lat * Math.PI) / 180;
  const lat2 = (b.lat * Math.PI) / 180;
  const h = Math.sin(dLat / 2) ** 2 + Math.cos(lat1) * Math.cos(lat2) * Math.sin(dLon / 2) ** 2;
  return R * 2 * Math.atan2(Math.sqrt(h), Math.sqrt(1 - h));
}

/** Estimated road distance in km (straight-line distance plus a winding-road factor). */
export function tripRoadDistanceKm(from: PlaceDef, to: PlaceDef): number {
  return haversineKm(from, to) * 1.35;
}

/**
 * Minimum real time a trip must take before the server grants a reward.
 * The 3D highway is compressed, so this is a small anti-cheat floor, not real travel time.
 */
export function minTripSeconds(from: PlaceDef, to: PlaceDef): number {
  const km = tripRoadDistanceKm(from, to);
  return Math.min(120, Math.max(20, 15 + km * 0.06));
}

/** Default mission catalog, used when no PostgreSQL mission table is present. */
export const MISSIONS: Record<string, MissionDef> = {
  mount_bike: {
    id: 'mount_bike',
    title: 'Ride the Himalayan 450',
    rewardXp: 150,
    rewardNpr: 600,
    target: null,
    radius: 0,
    requiresMounted: true,
  },
  lakeside_pier: {
    id: 'lakeside_pier',
    title: 'Visit Phewa Lakeside Pier',
    rewardXp: 180,
    rewardNpr: 750,
    target: { x: -2, z: -28 },
    radius: 12,
    requiresMounted: false,
  },
  highland_monastery: {
    id: 'highland_monastery',
    title: 'Climb to Highland Monastery',
    rewardXp: 280,
    rewardNpr: 1200,
    target: { x: 64, z: 74 },
    radius: 16,
    requiresMounted: false,
  },
  summit_pass: {
    id: 'summit_pass',
    title: 'Reach the Snow Ridge Pass',
    rewardXp: 400,
    rewardNpr: 2000,
    target: { x: -32, z: 124 },
    radius: 18,
    requiresMounted: false,
  },
};

/** Same level curve as the game: each level needs level * 300 XP. */
export function applyXpLevel(level: number, xp: number, addXp: number): { level: number; xp: number } {
  let nextLevel = level;
  let nextXp = xp + addXp;
  while (nextXp >= nextLevel * 300) {
    nextXp -= nextLevel * 300;
    nextLevel += 1;
  }
  return { level: nextLevel, xp: nextXp };
}

export type { MissionEvidence };
