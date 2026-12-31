import * as THREE from 'three';
import { daylightAt } from '../../shared/survival';

export class Sky {
  readonly sun = new THREE.DirectionalLight(0xffffff, 1);
  readonly hemi = new THREE.HemisphereLight(0xbcd8ff, 0x4a3f2f, 0.6);
  readonly stars: THREE.Points;
  readonly fog: THREE.Fog;
  daylight = 1;
  private sunDisc: THREE.Mesh;
  private moonDisc: THREE.Mesh;
  private dayCol = new THREE.Color(0x8ec5ff);
  private duskCol = new THREE.Color(0xff9a5a);
  private nightCol = new THREE.Color(0x070c1c);

  constructor(private scene: THREE.Scene) {
    this.fog = new THREE.Fog(0x8ec5ff, 150, 1400);
    scene.fog = this.fog;
    scene.add(this.hemi, this.sun, this.sun.target);
    this.sun.castShadow = true;
    this.sun.shadow.mapSize.set(2048, 2048);
    const s = 90;
    Object.assign(this.sun.shadow.camera, { left: -s, right: s, top: s, bottom: -s, near: 1, far: 600 });
    this.sun.shadow.bias = -0.0005;
    this.sun.shadow.normalBias = 0.4;

    const n = 1500;
    const arr = new Float32Array(n * 3);
    for (let i = 0; i < n; i++) {
      const u = Math.random() * 2 - 1, th = Math.random() * Math.PI * 2, r = Math.sqrt(1 - u * u);
      arr.set([r * Math.cos(th) * 1800, Math.abs(u) * 1800, r * Math.sin(th) * 1800], i * 3);
    }
    const g = new THREE.BufferGeometry();
    g.setAttribute('position', new THREE.BufferAttribute(arr, 3));
    this.stars = new THREE.Points(g, new THREE.PointsMaterial({ color: 0xffffff, size: 4, sizeAttenuation: false, transparent: true, fog: false, depthWrite: false }));
    scene.add(this.stars);
    this.sunDisc = new THREE.Mesh(new THREE.SphereGeometry(40, 16, 16), new THREE.MeshBasicMaterial({ color: 0xfff1c0, fog: false }));
    this.moonDisc = new THREE.Mesh(new THREE.SphereGeometry(28, 16, 16), new THREE.MeshBasicMaterial({ color: 0xdde6ff, fog: false }));
    scene.add(this.sunDisc, this.moonDisc);
    scene.background = new THREE.Color(0x8ec5ff);
  }

  /** t01: 0 midnight, 0.5 noon. */
  update(t01: number, focus: THREE.Vector3): void {
    const ang = (t01 - 0.25) * Math.PI * 2; // 0.25 = sunrise
    const dir = new THREE.Vector3(Math.cos(ang) * 0.8, Math.sin(ang), 0.35).normalize();
    this.daylight = daylightAt(t01);
    const dl = this.daylight;
    const above = dir.y > 0;
    const light = above ? dir : dir.clone().multiplyScalar(-1);
    this.sun.position.copy(focus).addScaledVector(light, 300);
    this.sun.target.position.copy(focus);
    this.sun.intensity = above ? 0.55 + 1.65 * Math.min(1, dir.y * 2) : 0.25;
    this.sun.color.set(above ? 0xfff4e2 : 0x8aa0ff);
    this.hemi.intensity = 0.35 + 0.75 * dl;
    const sky = this.nightCol.clone().lerp(this.dayCol, dl);
    const dusk = Math.max(0, 1 - Math.abs(dl - 0.4) * 4);
    sky.lerp(this.duskCol, dusk * 0.6);
    (this.scene.background as THREE.Color).copy(sky);
    this.fog.color.copy(sky);
    this.sunDisc.position.copy(focus).addScaledVector(dir, 1500);
    this.moonDisc.position.copy(focus).addScaledVector(dir, -1500);
    this.stars.position.copy(focus);
    (this.stars.material as THREE.PointsMaterial).opacity = Math.max(0, 1 - dl * 2.2);
  }
}
