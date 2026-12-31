import * as THREE from 'three';
import { heightAt, altitudeAt, slopeAt } from '../../shared/terrain';
import { CHECKPOINTS, STONES, trailX, TRAIL_START_Z, TRAIL_END_Z } from '../../shared/trail';
import { mulberry32 } from '../../shared/rng';
import { WORLD_HALF } from '../../shared/constants';

export function textSprite(lines: string[], scale = 1): THREE.Sprite {
  const c = document.createElement('canvas');
  c.width = 512; c.height = 128;
  const g = c.getContext('2d')!;
  g.fillStyle = 'rgba(10,18,34,0.7)';
  g.beginPath(); g.roundRect(4, 4, 504, 120, 18); g.fill();
  g.textAlign = 'center'; g.fillStyle = '#fff';
  g.font = 'bold 48px Segoe UI, sans-serif';
  g.fillText(lines[0], 256, lines.length > 1 ? 62 : 80);
  if (lines[1]) { g.font = '36px Segoe UI, sans-serif'; g.fillStyle = '#ffb347'; g.fillText(lines[1], 256, 106); }
  const tex = new THREE.CanvasTexture(c);
  const spr = new THREE.Sprite(new THREE.SpriteMaterial({ map: tex, depthTest: false, transparent: true }));
  spr.scale.set(8 * scale, 2 * scale, 1);
  spr.renderOrder = 10;
  return spr;
}

interface Yak { g: THREE.Group; home: THREE.Vector3; target: THREE.Vector3; speed: number }

export class Props {
  readonly group = new THREE.Group();
  private flags: THREE.Mesh[] = [];
  private wheels: THREE.Mesh[] = [];
  private yaks: Yak[] = [];
  private stoneMeshes: THREE.Mesh[] = [];
  private collected = new Set<number>();
  private fires: THREE.Mesh[] = [];

  constructor(scene: THREE.Scene) {
    scene.add(this.group);
    this.makeForest();
    this.makeVillages();
    this.makeFlagLines();
    this.makeYaks();
    this.makeStones();
  }

  private makeForest(): void {
    const rng = mulberry32(777);
    const trunkG = new THREE.CylinderGeometry(0.35, 0.5, 3, 6); trunkG.translate(0, 1.5, 0);
    const coneG = new THREE.ConeGeometry(2.6, 7, 7); coneG.translate(0, 6, 0);
    const cone2G = new THREE.ConeGeometry(1.9, 5, 7); cone2G.translate(0, 9, 0);
    const rockG = new THREE.IcosahedronGeometry(1, 0);
    const trunkM = new THREE.MeshStandardMaterial({ color: 0x5a3d26, roughness: 1 });
    const leafM = new THREE.MeshStandardMaterial({ color: 0x2c5a32, roughness: 1, flatShading: true });
    const rockM = new THREE.MeshStandardMaterial({ color: 0x777470, roughness: 1, flatShading: true });
    const trees: THREE.Matrix4[] = [], rocks: THREE.Matrix4[] = [];
    const m = new THREE.Matrix4(), q = new THREE.Quaternion(), s = new THREE.Vector3(), p = new THREE.Vector3();
    const step = 12;
    for (let x = -WORLD_HALF + 20; x < WORLD_HALF - 20; x += step) {
      for (let z = -WORLD_HALF + 20; z < WORLD_HALF - 20; z += step) {
        const px = x + (rng() - 0.5) * step, pz = z + (rng() - 0.5) * step;
        const d = Math.abs(px - trailX(pz));
        const h = heightAt(px, pz);
        const alt = altitudeAt(h);
        const r = rng();
        if (d < 9) continue;
        const slope = slopeAt(px, pz);
        if (alt < 4300 && slope < 0.7 && r < 0.45 * Math.max(0.1, 1 - (alt - 2800) / 1700)) {
          const sc = 0.7 + rng() * 0.9;
          q.setFromAxisAngle(new THREE.Vector3(0, 1, 0), rng() * 6.28);
          trees.push(m.clone().compose(p.set(px, h - 0.2, pz), q, s.set(sc, sc * (0.9 + rng() * 0.4), sc)));
        } else if (r > 0.93 && slope < 1.4) {
          const sc = 0.6 + rng() * 2.2;
          q.setFromEuler(new THREE.Euler(rng() * 3, rng() * 3, rng() * 3));
          rocks.push(m.clone().compose(p.set(px, h + sc * 0.3, pz), q, s.set(sc * 1.2, sc * 0.8, sc)));
        }
      }
    }
    const mk = (g: THREE.BufferGeometry, mat: THREE.Material, mats: THREE.Matrix4[], shadow: boolean) => {
      const im = new THREE.InstancedMesh(g, mat, mats.length);
      mats.forEach((mm, i) => im.setMatrixAt(i, mm));
      im.castShadow = shadow; im.receiveShadow = true;
      im.instanceMatrix.needsUpdate = true;
      this.group.add(im);
    };
    mk(trunkG, trunkM, trees, true);
    mk(coneG, leafM, trees, true);
    mk(cone2G, leafM, trees, true);
    mk(rockG, rockM, rocks, true);
  }

  private makeVillages(): void {
    const wall = new THREE.MeshStandardMaterial({ color: 0xe9e2d0, roughness: 0.9 });
    const stone = new THREE.MeshStandardMaterial({ color: 0x8a857c, roughness: 1 });
    const roofCols = [0xb53a2e, 0x2d6cb5, 0x2f8a52, 0xb58a2d];
    const gold = new THREE.MeshStandardMaterial({ color: 0xe8b73a, metalness: 0.6, roughness: 0.3 });
    const white = new THREE.MeshStandardMaterial({ color: 0xffffff, roughness: 0.7 });
    const fireM = new THREE.MeshStandardMaterial({ color: 0xff7a1a, emissive: 0xff5a00, emissiveIntensity: 2 });
    const wheelM = new THREE.MeshStandardMaterial({ color: 0xb58a2d, metalness: 0.5, roughness: 0.4 });
    CHECKPOINTS.forEach((cp, ci) => {
      const rng = mulberry32(100 + ci);
      const count = ci === 0 ? 4 : 5;
      for (let i = 0; i < count; i++) {
        const side = i % 2 === 0 ? 1 : -1;
        const x = cp.x + side * (17 + (i >> 1) * 14), z = cp.z + (i - 2) * 11 + (rng() - 0.5) * 3;
        const w = 9 + rng() * 3, dpt = 7 + rng() * 2, hgt = 4.5 + rng() * 1.5;
        const base = Math.min(heightAt(x - w / 2, z), heightAt(x + w / 2, z), heightAt(x, z - dpt / 2), heightAt(x, z + dpt / 2));
        const house = new THREE.Group();
        const found = new THREE.Mesh(new THREE.BoxGeometry(w + 1, 4, dpt + 1), stone);
        found.position.y = -1.2;
        const body = new THREE.Mesh(new THREE.BoxGeometry(w, hgt, dpt), wall);
        body.position.y = hgt / 2 + 0.8;
        const roof = new THREE.Mesh(new THREE.ConeGeometry(Math.max(w, dpt) * 0.78, 3.2, 4), new THREE.MeshStandardMaterial({ color: roofCols[(i + ci) % 4], roughness: 0.8, flatShading: true }));
        roof.rotation.y = Math.PI / 4; roof.scale.set(w / Math.max(w, dpt), 1, dpt / Math.max(w, dpt));
        roof.position.y = hgt + 0.8 + 1.6;
        const door = new THREE.Mesh(new THREE.BoxGeometry(1.6, 2.6, 0.2), new THREE.MeshStandardMaterial({ color: 0x4a2c18 }));
        door.position.set(side * -(w / 2 + 0.05) * -1 * -1, 2.1, 0);
        door.rotation.y = Math.PI / 2; door.position.x = -side * (w / 2 + 0.05);
        const win = new THREE.Mesh(new THREE.BoxGeometry(0.2, 1.2, 1.4), new THREE.MeshStandardMaterial({ color: 0xffd98a, emissive: 0xffb84a, emissiveIntensity: 0.6 }));
        win.position.set(-side * (w / 2 + 0.05), 3.8, 2.4);
        [found, body, roof, door, win].forEach((o) => { o.castShadow = true; o.receiveShadow = true; });
        house.add(found, body, roof, door, win);
        house.position.set(x, base, z);
        this.group.add(house);
      }
      // stupa
      const sx = cp.x - 14, sz = cp.z + 24, sh = heightAt(sx, sz);
      const stupa = new THREE.Group();
      const b1 = new THREE.Mesh(new THREE.CylinderGeometry(3, 3.6, 1.6, 8), white);
      b1.position.y = 0.8;
      const dome = new THREE.Mesh(new THREE.SphereGeometry(2.6, 12, 8, 0, Math.PI * 2, 0, Math.PI / 2), white);
      dome.position.y = 1.6;
      const spire = new THREE.Mesh(new THREE.ConeGeometry(1.3, 4.5, 8), gold);
      spire.position.y = 6.2;
      const eyes = new THREE.Mesh(new THREE.BoxGeometry(2.4, 1, 2.4), white);
      eyes.position.y = 4.4;
      [b1, dome, spire, eyes].forEach((o) => { o.castShadow = true; });
      stupa.add(b1, dome, spire, eyes);
      stupa.position.set(sx, sh, sz);
      this.group.add(stupa);
      // prayer wheels
      for (let k = 0; k < 4; k++) {
        const wx = cp.x + 8, wz = cp.z - 6 + k * 2.2, wh = heightAt(wx, wz);
        const wheel = new THREE.Mesh(new THREE.CylinderGeometry(0.5, 0.5, 1.1, 10), wheelM);
        wheel.position.set(wx, wh + 1.1, wz);
        const post = new THREE.Mesh(new THREE.CylinderGeometry(0.06, 0.06, 1.2, 5), stone);
        post.position.set(wx, wh + 0.6, wz);
        this.group.add(wheel, post);
        this.wheels.push(wheel);
      }
      // campfire
      const fx = cp.x - 5, fz = cp.z - 6, fh = heightAt(fx, fz);
      const fire = new THREE.Mesh(new THREE.ConeGeometry(0.6, 1.4, 6), fireM);
      fire.position.set(fx, fh + 0.7, fz);
      const ring = new THREE.Mesh(new THREE.TorusGeometry(0.9, 0.25, 6, 10), stone);
      ring.rotation.x = Math.PI / 2; ring.position.set(fx, fh + 0.2, fz);
      this.group.add(fire, ring);
      this.fires.push(fire);
      // sign
      const alt = Math.round(altitudeAt(heightAt(cp.x, cp.z)) / 10) * 10;
      const sign = textSprite([cp.name, `${alt.toLocaleString('en-US')} m`], 1.4);
      sign.position.set(cp.x, heightAt(cp.x, cp.z) + 12, cp.z);
      this.group.add(sign);
      // beacon pillar (only on future checkpoints, never through Lukla spawn)
      if (ci > 0) {
        const beacon = new THREE.Mesh(new THREE.CylinderGeometry(0.15, 0.15, 60, 6), new THREE.MeshBasicMaterial({ color: 0xffd27a, transparent: true, opacity: 0.35, fog: false }));
        beacon.position.set(cp.x, heightAt(cp.x, cp.z) + 30, cp.z);
        this.group.add(beacon);
      }
    });
  }

  private makeFlagLines(): void {
    const cols = [0x2d6cb5, 0xf2f2f2, 0xc2392b, 0x2f8a52, 0xf2c230];
    const pole = new THREE.MeshStandardMaterial({ color: 0x6b4a2b });
    const planeG = new THREE.PlaneGeometry(1.1, 0.8);
    const lines: { x: number; z: number }[] = [];
    for (let z = TRAIL_START_Z - 40; z > TRAIL_END_Z; z -= 110) lines.push({ x: trailX(z), z });
    lines.forEach((l) => {
      const ax = l.x - 10, bx = l.x + 10;
      const ah = heightAt(ax, l.z), bh = heightAt(bx, l.z);
      for (const [px, ph] of [[ax, ah], [bx, bh]]) {
        const p = new THREE.Mesh(new THREE.CylinderGeometry(0.1, 0.14, 7, 5), pole);
        p.position.set(px, ph + 3.2, l.z); p.castShadow = true;
        this.group.add(p);
      }
      const n = 15;
      for (let i = 0; i < n; i++) {
        const t = (i + 0.5) / n;
        const x = ax + (bx - ax) * t;
        const yBase = ah + (bh - ah) * t + 6.6 - Math.sin(t * Math.PI) * 1.2;
        const f = new THREE.Mesh(planeG, new THREE.MeshStandardMaterial({ color: cols[i % 5], side: THREE.DoubleSide, roughness: 0.9 }));
        f.position.set(x, yBase - 0.4, l.z);
        f.rotation.y = Math.PI / 2;
        f.userData.phase = i * 0.7 + l.z * 0.01;
        this.group.add(f);
        this.flags.push(f);
      }
    });
  }

  private makeYaks(): void {
    const rng = mulberry32(55);
    const bodyM = new THREE.MeshStandardMaterial({ color: 0x2b2118, roughness: 1 });
    const hornM = new THREE.MeshStandardMaterial({ color: 0xe6dcc0 });
    for (let i = 0; i < 14; i++) {
      const z = 800 - i * 115 + rng() * 40;
      const x = trailX(z) + (rng() - 0.5) * 50;
      const g = new THREE.Group();
      const body = new THREE.Mesh(new THREE.BoxGeometry(1.1, 1.2, 2.4), bodyM);
      body.position.y = 1.3;
      const head = new THREE.Mesh(new THREE.BoxGeometry(0.6, 0.6, 0.8), bodyM);
      head.position.set(0, 1.5, 1.5);
      const hl = new THREE.Mesh(new THREE.ConeGeometry(0.08, 0.8, 5), hornM); hl.position.set(0.4, 1.95, 1.5); hl.rotation.z = -0.9;
      const hr = hl.clone(); hr.position.x = -0.4; hr.rotation.z = 0.9;
      const skirt = new THREE.Mesh(new THREE.BoxGeometry(1.2, 0.7, 2.2), bodyM); skirt.position.y = 0.7;
      g.add(body, head, hl, hr, skirt);
      g.children.forEach((c) => { c.castShadow = true; });
      g.position.set(x, heightAt(x, z), z);
      this.group.add(g);
      const home = new THREE.Vector3(x, 0, z);
      this.yaks.push({ g, home, target: home.clone(), speed: 1 + rng() });
    }
  }

  private makeStones(): void {
    const geo = new THREE.OctahedronGeometry(0.7, 0);
    STONES.forEach((s) => {
      const m = new THREE.Mesh(geo, new THREE.MeshStandardMaterial({ color: 0xffd34a, emissive: 0xffa500, emissiveIntensity: 1.2, flatShading: true }));
      m.position.set(s.x, heightAt(s.x, s.z) + 1.3, s.z);
      m.scale.y = 1.5;
      this.group.add(m);
      this.stoneMeshes.push(m);
    });
  }

  isCollected(i: number): boolean { return this.collected.has(i); }

  collectStone(i: number): void {
    this.collected.add(i);
    this.stoneMeshes[i].visible = false;
  }

  resetStones(): void {
    this.collected.clear();
    this.stoneMeshes.forEach((m) => (m.visible = true));
  }

  update(t: number, dt: number): void {
    for (const f of this.flags) f.rotation.z = Math.sin(t * 3 + f.userData.phase) * 0.25 + Math.sin(t * 5.3 + f.userData.phase * 2) * 0.1;
    for (const w of this.wheels) w.rotation.y += dt * 1.5;
    this.stoneMeshes.forEach((m, i) => { m.rotation.y = t * 1.5 + i; m.position.y += Math.sin(t * 2 + i) * 0.004; });
    this.fires.forEach((f, i) => { f.scale.y = 1 + Math.sin(t * 12 + i) * 0.2; });
    for (const y of this.yaks) {
      const g = y.g;
      const dx = y.target.x - g.position.x, dz = y.target.z - g.position.z;
      const dist = Math.hypot(dx, dz);
      if (dist < 1.5) {
        y.target.set(y.home.x + (Math.random() - 0.5) * 60, 0, y.home.z + (Math.random() - 0.5) * 60);
      } else {
        const nx = g.position.x + (dx / dist) * y.speed * dt, nz = g.position.z + (dz / dist) * y.speed * dt;
        if (slopeAt(nx, nz) < 0.8) {
          g.position.set(nx, heightAt(nx, nz), nz);
          g.rotation.y = Math.atan2(dx, dz);
        } else {
          y.target.copy(y.home);
        }
      }
    }
  }
}
