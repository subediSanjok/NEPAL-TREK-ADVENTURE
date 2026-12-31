import { createNoise2D } from 'simplex-noise';
import { mulberry32 } from './rng';
import { TERRAIN_SEED, WORLD_HALF, BASE_ALT, ALT_SCALE } from './constants';
import { trailX, trailProgress } from './trail';

const noise = createNoise2D(mulberry32(TERRAIN_SEED));

function smoothstep(a: number, b: number, x: number): number {
  const t = Math.min(1, Math.max(0, (x - a) / (b - a)));
  return t * t * (3 - 2 * t);
}

function fbm(x: number, z: number, oct: number): number {
  let amp = 1, freq = 1, sum = 0, norm = 0;
  for (let i = 0; i < oct; i++) {
    sum += amp * noise(x * freq, z * freq);
    norm += amp;
    amp *= 0.5;
    freq *= 2;
  }
  return sum / norm;
}

/** Height of the trail corridor floor at z (world units). */
export function trailHeight(z: number): number {
  return 640 * trailProgress(z) + 5 * Math.sin(z / 37) + 2 * Math.sin(z / 13 + 2);
}

/** Deterministic terrain height. Identical on client and server. */
export function heightAt(x: number, z: number): number {
  const d = Math.abs(x - trailX(z));
  const th = trailHeight(z);
  const ridge = 0.5 + 0.5 * fbm(x * 0.0035 + 10, z * 0.0035 - 5, 5); // 0..1
  const mountain = smoothstep(30, 420, d) * (120 + 520 * ridge * ridge + 160 * Math.max(0, fbm(x * 0.012, z * 0.012, 3)));
  const rolling = fbm(x * 0.02, z * 0.02, 3) * 14 * smoothstep(0, 80, d);
  let h = th + mountain + rolling;
  // flatten the path itself
  const w = 1 - smoothstep(4, 14, d);
  h = h * (1 - w) + (th + noise(x * 0.3, z * 0.3) * 0.15) * w;
  // world edge wall
  const e = Math.max(Math.abs(x), Math.abs(z));
  h += smoothstep(WORLD_HALF - 80, WORLD_HALF - 10, e) * 500;
  return h;
}

export function altitudeAt(h: number): number {
  return BASE_ALT + h * ALT_SCALE;
}

export function slopeAt(x: number, z: number): number {
  const e = 1.5;
  const dx = (heightAt(x + e, z) - heightAt(x - e, z)) / (2 * e);
  const dz = (heightAt(x, z + e) - heightAt(x, z - e)) / (2 * e);
  return Math.hypot(dx, dz);
}

export function distToTrail(x: number, z: number): number {
  return Math.abs(x - trailX(z));
}
