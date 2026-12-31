import * as THREE from 'three';
import { heightAt } from '../../shared/terrain';
import { WALK_SPEED, SPRINT_SPEED, JUMP_SPEED, GRAVITY, MAX_SLOPE, WORLD_HALF } from '../../shared/constants';
import { createHiker, type Hiker } from './Hiker';
import { Input } from './Input';

export class Player {
  readonly hiker: Hiker;
  readonly pos = new THREE.Vector3();
  vy = 0;
  ry = 0;
  anim = 0;
  grounded = true;
  moving = false;
  sprinting = false;
  moved = 0;

  constructor(color: string, scene: THREE.Scene) {
    this.hiker = createHiker(color);
    scene.add(this.hiker.group);
  }

  teleport(x: number, z: number): void {
    this.pos.set(x, heightAt(x, z), z);
    this.vy = 0;
  }

  /** speedMul from vitals; wantSprint only honoured if canSprint. */
  update(dt: number, input: Input, camYaw: number, speedMul: number, canSprint: boolean, t: number): void {
    let fx = 0, fz = 0;
    if (input.down('KeyW')) fz += 1;
    if (input.down('KeyS')) fz -= 1;
    if (input.down('KeyD')) fx += 1;
    if (input.down('KeyA')) fx -= 1;
    const len = Math.hypot(fx, fz);
    this.moving = len > 0;
    this.sprinting = this.moving && canSprint && (input.down('ShiftLeft') || input.down('ShiftRight'));
    this.moved = 0;
    if (this.moving) {
      fx /= len; fz /= len;
      const sy = Math.sin(camYaw), cy = Math.cos(camYaw);
      // camera forward = (-sin, -cos), right = (cos, -sin)
      const dx = -sy * fz + cy * fx;
      const dz = -cy * fz - sy * fx;
      const speed = (this.sprinting ? SPRINT_SPEED : WALK_SPEED) * speedMul;
      const step = speed * dt;
      this.tryMove(dx * step, dz * step);
      const target = Math.atan2(dx, dz);
      let diff = target - this.ry;
      diff = Math.atan2(Math.sin(diff), Math.cos(diff));
      this.ry += diff * Math.min(1, dt * 12);
    }
    // vertical
    const ground = heightAt(this.pos.x, this.pos.z);
    if (this.grounded && input.consume('Space')) {
      this.vy = JUMP_SPEED;
      this.grounded = false;
    }
    if (!this.grounded || this.pos.y > ground + 0.05) {
      this.vy -= GRAVITY * dt;
      this.pos.y += this.vy * dt;
      this.grounded = false;
    }
    if (this.pos.y <= ground) {
      this.pos.y = ground;
      this.vy = 0;
      this.grounded = true;
    }
    this.anim = !this.grounded ? 3 : !this.moving ? 0 : this.sprinting ? 2 : 1;
    this.hiker.group.position.copy(this.pos);
    this.hiker.group.rotation.y = this.ry;
    this.hiker.animate(this.anim, t);
  }

  private tryMove(dx: number, dz: number): void {
    const attempt = (mx: number, mz: number): boolean => {
      const nx = Math.max(-WORLD_HALF + 4, Math.min(WORLD_HALF - 4, this.pos.x + mx));
      const nz = Math.max(-WORLD_HALF + 4, Math.min(WORLD_HALF - 4, this.pos.z + mz));
      const dist = Math.hypot(nx - this.pos.x, nz - this.pos.z);
      if (dist < 1e-6) return false;
      const rise = heightAt(nx, nz) - heightAt(this.pos.x, this.pos.z);
      if (this.grounded && rise / dist > MAX_SLOPE) return false;
      this.pos.x = nx; this.pos.z = nz;
      this.moved += dist;
      return true;
    };
    if (!attempt(dx, dz)) {
      if (!attempt(dx, 0)) attempt(0, dz);
    }
  }
}
