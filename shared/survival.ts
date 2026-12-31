import { MAX_ACCLIM } from './constants';

export interface Vitals {
  stamina: number; // 0..100
  oxygen: number; // 0..100
  warmth: number; // 0..100
}

export function safeAltitude(acclim: number): number {
  return 3400 + Math.min(MAX_ACCLIM, Math.max(0, acclim)) * 400;
}

/** Oxygen change per second given altitude. Negative when above safe altitude. */
export function oxygenRate(alt: number, acclim: number): number {
  const over = alt - safeAltitude(acclim);
  if (over <= 0) return 6;
  return -(over / 1000) * 5;
}

/** Warmth change per second. daylight 0..1. */
export function warmthRate(alt: number, daylight: number, sheltered: boolean): number {
  if (sheltered) return 12;
  const cold = (alt - 2800) / 2600; // 0..1
  const night = 1 - daylight;
  const loss = 0.25 + cold * 1.2 + night * (0.6 + cold * 1.5);
  return -loss + daylight * 0.4;
}

export function staminaRate(sprinting: boolean, moving: boolean, slope: number, oxygen: number): number {
  const lowO2 = oxygen < 40 ? 1.5 : 1;
  if (sprinting && moving) return -(12 + slope * 18) * lowO2;
  if (moving) return (4 - slope * 6) ;
  return 14;
}

export function stepVitals(
  v: Vitals,
  dt: number,
  o: { alt: number; acclim: number; daylight: number; sheltered: boolean; sprinting: boolean; moving: boolean; slope: number },
): Vitals {
  const clamp = (n: number) => Math.min(100, Math.max(0, n));
  return {
    oxygen: clamp(v.oxygen + oxygenRate(o.alt, o.acclim) * dt),
    warmth: clamp(v.warmth + warmthRate(o.alt, o.daylight, o.sheltered) * dt),
    stamina: clamp(v.stamina + staminaRate(o.sprinting, o.moving, o.slope, v.oxygen) * dt),
  };
}

/** Movement speed multiplier from sickness / cold / exhaustion. */
export function speedFactor(v: Vitals): number {
  let f = 1;
  if (v.oxygen < 50) f *= 0.6 + 0.4 * (v.oxygen / 50);
  if (v.warmth < 25) f *= 0.7 + 0.3 * (v.warmth / 25);
  return f;
}

export function isCollapsed(v: Vitals): boolean {
  return v.oxygen <= 0 || v.warmth <= 0;
}

export function daylightAt(timeOfDay01: number): number {
  // 0 = midnight, 0.5 = noon
  const s = -Math.cos(timeOfDay01 * Math.PI * 2); // -1 midnight .. 1 noon
  return Math.min(1, Math.max(0, s * 0.6 + 0.5));
}
