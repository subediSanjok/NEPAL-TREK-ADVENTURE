import { WORLD_HALF, STONE_COUNT } from './constants';

export interface Checkpoint {
  name: string;
  z: number;
  x: number;
  blurb: string;
}

export const TRAIL_START_Z = 900;
export const TRAIL_END_Z = -900;

/** Centre line of the trail (x as a function of z). */
export function trailX(z: number): number {
  return 150 * Math.sin(z / 260) + 80 * Math.sin(z / 110 + 1);
}

/** 0 at Lukla, 1 at Base Camp. */
export function trailProgress(z: number): number {
  const t = (TRAIL_START_Z - z) / (TRAIL_START_Z - TRAIL_END_Z);
  return Math.min(1, Math.max(0, t));
}

const cpZ: [string, number, string][] = [
  ['Lukla', 860, 'Gateway to the Khumbu. Your trek begins here.'],
  ['Namche Bazaar', 480, 'Sherpa trading town. Rest to acclimatise.'],
  ['Tengboche', 80, 'Famous monastery beneath Ama Dablam.'],
  ['Dingboche', -330, 'Windswept village of stone-walled fields.'],
  ['Everest Base Camp', -840, 'The foot of the world\'s highest peak!'],
];

export const CHECKPOINTS: Checkpoint[] = cpZ.map(([name, z, blurb]) => ({ name, z, x: trailX(z), blurb }));

/** Prayer stone positions, deterministic along the trail. */
export const STONES: { x: number; z: number }[] = Array.from({ length: STONE_COUNT }, (_, i) => {
  const z = 780 - (i * 1560) / (STONE_COUNT - 1);
  const side = i % 2 === 0 ? 1 : -1;
  const off = 14 + ((i * 7) % 11);
  return { x: trailX(z) + side * off, z };
});

export function clampWorld(v: number): number {
  return Math.max(-WORLD_HALF + 4, Math.min(WORLD_HALF - 4, v));
}
