import { describe, it, expect } from 'vitest';
import { heightAt, altitudeAt, slopeAt } from '../shared/terrain';
import { CHECKPOINTS, STONES, trailX } from '../shared/trail';
import { stepVitals, oxygenRate, safeAltitude, speedFactor, isCollapsed, daylightAt } from '../shared/survival';
import { parseClientMsg, sanitizeName } from '../shared/protocol';

describe('terrain', () => {
  it('is deterministic', () => {
    expect(heightAt(12.3, -45.6)).toBe(heightAt(12.3, -45.6));
  });
  it('rises from Lukla to Base Camp', () => {
    const a = altitudeAt(heightAt(CHECKPOINTS[0].x, CHECKPOINTS[0].z));
    const b = altitudeAt(heightAt(CHECKPOINTS[4].x, CHECKPOINTS[4].z));
    expect(a).toBeGreaterThan(2700);
    expect(a).toBeLessThan(3100);
    expect(b).toBeGreaterThan(5000);
    expect(b).toBeLessThan(5700);
  });
  it('trail is walkable', () => {
    for (let z = 850; z > -850; z -= 10) expect(slopeAt(trailX(z), z)).toBeLessThan(0.8);
  });
  it('has 12 stones', () => expect(STONES.length).toBe(12));
});

describe('survival', () => {
  it('oxygen recovers low, drains high', () => {
    expect(oxygenRate(3000, 0)).toBeGreaterThan(0);
    expect(oxygenRate(5300, 0)).toBeLessThan(0);
    expect(oxygenRate(5300, 5)).toBeLessThan(0.0001 + oxygenRate(5300, 0) * -1);
    expect(safeAltitude(5)).toBeGreaterThan(safeAltitude(0));
  });
  it('steps and clamps vitals', () => {
    const v = stepVitals({ stamina: 100, oxygen: 100, warmth: 100 }, 1, {
      alt: 5000, acclim: 0, daylight: 0, sheltered: false, sprinting: true, moving: true, slope: 0.3,
    });
    expect(v.stamina).toBeLessThan(100);
    expect(v.oxygen).toBeLessThan(100);
    expect(v.warmth).toBeLessThan(100);
  });
  it('slows and collapses', () => {
    expect(speedFactor({ stamina: 50, oxygen: 10, warmth: 90 })).toBeLessThan(1);
    expect(isCollapsed({ stamina: 50, oxygen: 0, warmth: 90 })).toBe(true);
    expect(daylightAt(0.5)).toBe(1);
    expect(daylightAt(0)).toBeLessThan(0.3);
  });
});

describe('protocol', () => {
  it('rejects junk and sanitises', () => {
    expect(parseClientMsg('nope')).toBeNull();
    expect(parseClientMsg('{"t":"state","x":"a"}')).toBeNull();
    expect(parseClientMsg('{"t":"chat","text":"   "}')).toBeNull();
    expect(sanitizeName('<b>Sherpa</b>!!')).toBe('bSherpab');
    expect(sanitizeName('')).toBe('Trekker');
    const m = parseClientMsg('{"t":"chat","text":"' + 'a'.repeat(500) + '"}');
    expect(m && m.t === 'chat' && m.text.length).toBe(200);
  });
});
