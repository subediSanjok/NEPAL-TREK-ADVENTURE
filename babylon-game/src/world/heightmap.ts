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
  let freq = 0.0095;
  for (let i = 0; i < 4; i++) {
    const n = valueNoise(x * freq + i * 31.7, z * freq + i * 47.3);
    const r = 1 - Math.abs(n * 2 - 1);
    sum += r * r * amp;
    freq *= 2.1;
    amp *= 0.48;
  }
  return sum;
}

/** Winding scenic Himalayan mountain road X(z) connecting Lakeside Village -> Monastery -> Summit Pass. */
export function roadCenterX(z: number): number {
  return 24 + Math.sin((z + 30) * 0.028) * 34 + Math.sin((z + 30) * 0.012) * 18;
}

export function distanceToRoad(x: number, z: number): number {
  if (z < -42 || z > 132) return 999;
  return Math.abs(x - roadCenterX(z));
}

/**
 * Deterministic Himalayan heightfield with snow peaks, foothills, mountain lake,
 * village plateau, monastery overlook, and a smooth motorcycle-rideable mountain road.
 */
export function heightAt(x: number, z: number): number {
  const distFromCenter = Math.hypot(x, z);
  const valleyWall = smoothstep(38, 195, distFromCenter);

  const northRange = smoothstep(35, 190, z) * 0.85;
  const ridges = ridgedFbm(x + 42, z - 19);
  const hills = valueNoise(x * 0.025 + 5, z * 0.025 - 9) * 11;

  let h = 10.0 + hills * (0.35 + 0.65 * valleyWall) + (valleyWall + northRange) * ridges * GAME_CONFIG.maxMountainHeight * 0.72;

  // Carve mountain lake basin
  const { lakeCenter, waterLevelY, villageCenter, monasteryPoint, summitPassPoint } = GAME_CONFIG;
  const dLake = Math.hypot(x - lakeCenter.x, z - lakeCenter.z);
  const lakeMask = 1 - smoothstep(lakeCenter.radius * 0.45, lakeCenter.radius * 1.25, dLake);
  h = h * (1 - lakeMask) + (waterLevelY - 4.8) * lakeMask;

  // Flatten Lakeside Village plateau
  const dVillage = Math.hypot(x - villageCenter.x, z - villageCenter.z);
  const villageMask = 1 - smoothstep(villageCenter.flatRadius * 0.65, villageCenter.flatRadius * 1.45, dVillage);
  const villageH = waterLevelY + 3.6;
  h = h * (1 - villageMask * 0.94) + villageH * (villageMask * 0.94);

  // Smooth motorcycle-compatible mountain road rising gently from village toward north ridge
  const dRoad = distanceToRoad(x, z);
  if (dRoad < 12) {
    const roadMask = 1 - smoothstep(3.2, 11.5, dRoad);
    const tClimb = smoothstep(-35, 130, z);
    const targetRoadH = villageH + tClimb * 34 + Math.sin(z * 0.04) * 1.2;
    h = h * (1 - roadMask * 0.92) + targetRoadH * (roadMask * 0.92);
  }

  // Flatten Monastery Overlook & Summit Pass terraces
  const dMon = Math.hypot(x - monasteryPoint.x, z - monasteryPoint.z);
  if (dMon < 24) {
    const mMask = 1 - smoothstep(10, 24, dMon);
    h = h * (1 - mMask * 0.9) + (villageH + 22) * (mMask * 0.9);
  }

  const dSum = Math.hypot(x - summitPassPoint.x, z - summitPassPoint.z);
  if (dSum < 24) {
    const sMask = 1 - smoothstep(10, 24, dSum);
    h = h * (1 - sMask * 0.85) + (villageH + 38) * (sMask * 0.85);
  }

  return h;
}

export function altitudeAtY(y: number): number {
  return GAME_CONFIG.baseAltitudeMeters + Math.max(0, y - GAME_CONFIG.waterLevelY) * GAME_CONFIG.altitudeMetersPerUnit;
}

export function slopeAt(x: number, z: number): number {
  const e = 0.9;
  const dx = (heightAt(x + e, z) - heightAt(x - e, z)) / (2 * e);
  const dz = (heightAt(x, z + e) - heightAt(x, z - e)) / (2 * e);
  return Math.hypot(dx, dz);
}
