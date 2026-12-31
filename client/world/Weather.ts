import * as THREE from 'three';

export class Weather {
  private pts: THREE.Points;
  private pos: Float32Array;
  private readonly N = 2500;
  private readonly R = 60;

  constructor(scene: THREE.Scene) {
    this.pos = new Float32Array(this.N * 3);
    for (let i = 0; i < this.N; i++) {
      this.pos[i * 3] = (Math.random() - 0.5) * this.R * 2;
      this.pos[i * 3 + 1] = Math.random() * 40;
      this.pos[i * 3 + 2] = (Math.random() - 0.5) * this.R * 2;
    }
    const g = new THREE.BufferGeometry();
    g.setAttribute('position', new THREE.BufferAttribute(this.pos, 3));
    this.pts = new THREE.Points(g, new THREE.PointsMaterial({ color: 0xffffff, size: 0.25, transparent: true, opacity: 0, depthWrite: false }));
    this.pts.frustumCulled = false;
    scene.add(this.pts);
  }

  update(dt: number, center: THREE.Vector3, altitude: number): void {
    const intensity = Math.min(1, Math.max(0, (altitude - 3800) / 800));
    (this.pts.material as THREE.PointsMaterial).opacity = intensity * 0.9;
    this.pts.visible = intensity > 0.01;
    if (!this.pts.visible) return;
    const p = this.pos;
    for (let i = 0; i < this.N; i++) {
      p[i * 3 + 1] -= dt * (3 + (i % 5) * 0.5);
      p[i * 3] += dt * (1.5 + Math.sin(i) * 0.5);
      if (p[i * 3 + 1] < 0) p[i * 3 + 1] += 40;
      if (p[i * 3] > this.R) p[i * 3] -= this.R * 2;
    }
    (this.pts.geometry.attributes.position as THREE.BufferAttribute).needsUpdate = true;
    this.pts.position.set(center.x, center.y - 10, center.z);
  }
}
