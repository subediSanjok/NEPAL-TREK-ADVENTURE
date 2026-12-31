import * as THREE from 'three';
import type { PlayerState } from '../../shared/protocol';
import { createHiker, type Hiker } from '../player/Hiker';
import { textSprite } from '../world/Props';

interface Snap { t: number; x: number; y: number; z: number; ry: number; anim: number }
interface Remote { hiker: Hiker; tag: THREE.Sprite; name: string; buf: Snap[] }

const DELAY = 110;

export class RemotePlayers {
  private map = new Map<number, Remote>();
  constructor(private scene: THREE.Scene) {}

  get count(): number { return this.map.size; }
  names(): string[] { return [...this.map.values()].map((r) => r.name); }

  add(p: PlayerState): void {
    if (this.map.has(p.id)) return;
    const hiker = createHiker(p.color);
    const tag = textSprite([p.name], 0.55);
    tag.position.y = 2.9;
    hiker.group.add(tag);
    hiker.group.position.set(p.x, p.y, p.z);
    this.scene.add(hiker.group);
    this.map.set(p.id, { hiker, tag, name: p.name, buf: [{ t: performance.now(), x: p.x, y: p.y, z: p.z, ry: p.ry, anim: p.anim }] });
  }

  remove(id: number): void {
    const r = this.map.get(id);
    if (!r) return;
    this.scene.remove(r.hiker.group);
    this.map.delete(id);
  }

  positions(): { x: number; z: number }[] {
    return [...this.map.values()].map((r) => ({ x: r.hiker.group.position.x, z: r.hiker.group.position.z }));
  }

  clear(): void { [...this.map.keys()].forEach((id) => this.remove(id)); }

  snapshot(list: { id: number; x: number; y: number; z: number; ry: number; anim: number }[], selfId: number): void {
    const now = performance.now();
    for (const p of list) {
      if (p.id === selfId) continue;
      const r = this.map.get(p.id);
      if (!r) continue;
      r.buf.push({ t: now, x: p.x, y: p.y, z: p.z, ry: p.ry, anim: p.anim });
      if (r.buf.length > 20) r.buf.shift();
    }
  }

  update(time: number): void {
    const rt = performance.now() - DELAY;
    for (const r of this.map.values()) {
      const b = r.buf;
      let a = b[0], c = b[b.length - 1];
      for (let i = 0; i < b.length - 1; i++) {
        if (b[i].t <= rt && b[i + 1].t >= rt) { a = b[i]; c = b[i + 1]; break; }
      }
      const k = c.t === a.t ? 1 : Math.min(1, Math.max(0, (rt - a.t) / (c.t - a.t)));
      const g = r.hiker.group;
      g.position.set(a.x + (c.x - a.x) * k, a.y + (c.y - a.y) * k, a.z + (c.z - a.z) * k);
      let d = c.ry - a.ry;
      d = Math.atan2(Math.sin(d), Math.cos(d));
      g.rotation.y = a.ry + d * k;
      r.hiker.animate(c.anim, time);
    }
  }
}
