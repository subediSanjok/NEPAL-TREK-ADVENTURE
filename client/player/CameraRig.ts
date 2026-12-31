import * as THREE from 'three';
import { heightAt } from '../../shared/terrain';
import { Input } from './Input';

export class CameraRig {
  yaw = 0;
  pitch = 0.35;
  dist = 9;
  private cur = new THREE.Vector3();
  private init = false;

  constructor(readonly camera: THREE.PerspectiveCamera) {}

  update(dt: number, input: Input, target: THREE.Vector3): void {
    this.yaw -= input.dx * 0.0025;
    this.pitch += input.dy * 0.0025;
    if (input.down('ArrowLeft')) this.yaw += dt * 1.8;
    if (input.down('ArrowRight')) this.yaw -= dt * 1.8;
    if (input.down('ArrowUp')) this.pitch -= dt * 1.2;
    if (input.down('ArrowDown')) this.pitch += dt * 1.2;
    this.pitch = Math.max(-0.1, Math.min(1.25, this.pitch));
    this.dist = Math.max(3, Math.min(22, this.dist + input.wheel * 1.2));
    const head = new THREE.Vector3(target.x, target.y + 1.8, target.z);
    const off = new THREE.Vector3(
      Math.sin(this.yaw) * Math.cos(this.pitch),
      Math.sin(this.pitch),
      Math.cos(this.yaw) * Math.cos(this.pitch),
    ).multiplyScalar(this.dist);
    const desired = head.clone().add(off);
    const floor = heightAt(desired.x, desired.z) + 1.2;
    if (desired.y < floor) desired.y = floor;
    if (!this.init) { this.cur.copy(desired); this.init = true; }
    this.cur.lerp(desired, Math.min(1, dt * 14));
    this.camera.position.copy(this.cur);
    this.camera.lookAt(head);
  }
}
