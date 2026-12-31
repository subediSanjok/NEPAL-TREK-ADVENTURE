import { GAME_CONFIG } from '../config/gameConfig';

function hash2(x: number, z: number): number {
  const s = Math.sin(x * 127.1 + z * 311.7) * 43758.5453123;
  return s - Math.floor(s);
}

function valueNoise(x: number, z: number): number {
  const ix = Math.floor(x);
  const iz = Math.floor(z);
  const fx = x - ix;
  const fz = z - iz;
  const ux = fx * fx * (3 - 2 * fx);
  const uz = fz * fz * (3 - 2 * fz);
  const a = hash2(ix, iz);
  const b = hash2(ix + 1, iz);
  const c = hash2(ix, iz + 1);
  const d = hash2(ix + 1, iz + 1);
  return a + (b - a) * ux + (c - a) * uz + (a - b - c + d) * ux * uz;
}

function smoothstep(edge0: number, edge1: number, x: number): number {
  const t = Math.min(1, Math.max(0, (x - edge0) / (edge1 - edge0)));
  return t * t * (3 - 2 * t);
}

function ridgedFbm(x: number, z: number): number {
  let sum = 0;
  let amp = 0.55;
  let freq = 0.011;
  for (let i = 0; i < 4; i++) {
    const n = valueNoise(x * freq + i * 31.7, z * freq + i * 47.3);
    const r = 1 - Math.abs(n * 2 - 1);
    sum += r * r * amp;
    freq *= 2.1;
    amp *= 0.48;
  }
  return sum;
}

/**
 * Deterministic Himalayan heightfield (world units) with snow peaks, foothills,
 * a natural mountain lake basin, and a flattened lakeside village terrace.
 */
export function heightAt(x: number, z: number): number {
  const distFromCenter = Math.hypot(x, z);
  const valleyWall = smoothstep(32, 165, distFromCenter);

  // Towering snow-covered Himalayan range toward +Z (North)
  const northRange = smoothstep(20, 155, z) * 0.72;
  const ridges = ridgedFbm(x + 42, z - 19);
  const hills = valueNoise(x * 0.028 + 5, z * 0.028 - 9) * 10;

  let h = 9.5 + hills * (0.35 + 0.65 * valleyWall) + (valleyWall + northRange) * ridges * GAME_CONFIG.maxMountainHeight * 0.72;

  // Carve mountain lake basin
  const { lakeCenter, waterLevelY, villageCenter } = GAME_CONFIG;
  const dLake = Math.hypot(x - lakeCenter.x, z - lakeCenter.z);
  const lakeMask = 1 - smoothstep(lakeCenter.radius * 0.45, lakeCenter.radius * 1.25, dLake);
  h = h * (1 - lakeMask) + (waterLevelY - 4.2) * lakeMask;

  // Flatten village plateau slightly above lake level
  const dVillage = Math.hypot(x - villageCenter.x, z - villageCenter.z);
  const villageMask = 1 - smoothstep(villageCenter.flatRadius * 0.65, villageCenter.flatRadius * 1.45, dVillage);
  const villageTargetH = waterLevelY + 3.4;
  h = h * (1 - villageMask * 0.92) + villageTargetH * (villageMask * 0.92);

  return h;
}

export function altitudeAtY(y: number): number {
  return GAME_CONFIG.baseAltitudeMeters + Math.max(0, y - GAME_CONFIG.waterLevelY) * GAME_CONFIG.altitudeMetersPerUnit;
}

export function slopeAt(x: number, z: number): number {
  const e = 0.8;
  const dx = (heightAt(x + e, z) - heightAt(x - e, z)) / (2 * e);
  const dz = (heightAt(x, z + e) - heightAt(x, z - e)) / (2 * e);
  return Math.hypot(dx, dz);
}
