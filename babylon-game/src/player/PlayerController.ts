import {
  Color3,
  MeshBuilder,
  Scene,
  StandardMaterial,
  TransformNode,
  Vector3,
} from '@babylonjs/core';
import { GAME_CONFIG } from '../config/gameConfig';
import { heightAt } from '../world/heightmap';

export interface PlayerMoveInput {
  x: number; // -1..1 right
  y: number; // -1..1 forward
  sprint: boolean;
  jump: boolean;
}

/**
 * Controllable third-person trekking player placeholder with backpack and procedural limb swing.
 */
export class PlayerController {
  public readonly root: TransformNode;
  private leftLeg: TransformNode;
  private rightLeg: TransformNode;
  private leftArm: TransformNode;
  private rightArm: TransformNode;
  private velocityY = 0;
  private grounded = true;
  private cycleTime = 0;

  constructor(private scene: Scene) {
    this.root = new TransformNode('playerRoot', scene);
    const startX = GAME_CONFIG.spawnPoint.x;
    const startZ = GAME_CONFIG.spawnPoint.z;
    this.root.position.set(startX, heightAt(startX, startZ), startZ);

    const jacket = this.mat('playerJacket', new Color3(0.84, 0.30, 0.18));
    const pants = this.mat('playerPants', new Color3(0.16, 0.20, 0.25));
    const skin = this.mat('playerSkin', new Color3(0.86, 0.67, 0.51));
    const pack = this.mat('playerPack', new Color3(0.24, 0.38, 0.26));
    const hat = this.mat('playerHat', new Color3(0.12, 0.15, 0.18));

    const torso = MeshBuilder.CreateBox('torso', { width: 0.54, height: 0.72, depth: 0.32 }, scene);
    torso.position.y = 1.24;
    torso.parent = this.root;
    torso.material = jacket;

    const head = MeshBuilder.CreateSphere('head', { diameter: 0.34, segments: 10 }, scene);
    head.position.y = 1.82;
    head.parent = this.root;
    head.material = skin;

    const beanie = MeshBuilder.CreateSphere('beanie', { diameter: 0.37, slice: 0.55, segments: 10 }, scene);
    beanie.position.y = 1.86;
    beanie.parent = this.root;
    beanie.material = hat;

    const backpack = MeshBuilder.CreateBox('backpack', { width: 0.44, height: 0.62, depth: 0.26 }, scene);
    backpack.position.set(0, 1.28, -0.26);
    backpack.parent = this.root;
    backpack.material = pack;

    this.leftLeg = this.makeLimb('leftLeg', -0.15, 0.88, 0.2, 0.86, pants);
    this.rightLeg = this.makeLimb('rightLeg', 0.15, 0.88, 0.2, 0.86, pants);
    this.leftArm = this.makeLimb('leftArm', -0.37, 1.54, 0.16, 0.68, jacket);
    this.rightArm = this.makeLimb('rightArm', 0.37, 1.54, 0.16, 0.68, jacket);
  }

  public update(dt: number, input: PlayerMoveInput, cameraForward: Vector3, customGroundY?: (x: number, z: number) => number): void {
    const fwd = new Vector3(cameraForward.x, 0, cameraForward.z);
    if (fwd.lengthSquared() < 0.0001) fwd.set(0, 0, 1);
    fwd.normalize();
    const right = Vector3.Cross(Vector3.Up(), fwd).normalize();

    const moveDir = fwd.scale(input.y).add(right.scale(input.x));
    const mag = Math.min(1, moveDir.length());
    const isMoving = mag > 0.05;

    if (isMoving) {
      moveDir.normalize();
      const speed = (input.sprint ? GAME_CONFIG.sprintSpeed : GAME_CONFIG.walkSpeed) * mag;
      this.tryMove(moveDir.x * speed * dt, moveDir.z * speed * dt, customGroundY);

      const targetYaw = Math.atan2(moveDir.x, moveDir.z);
      let diff = targetYaw - this.root.rotation.y;
      diff = Math.atan2(Math.sin(diff), Math.cos(diff));
      this.root.rotation.y += diff * Math.min(1, dt * 12);
    }

    const groundY = customGroundY
      ? customGroundY(this.root.position.x, this.root.position.z)
      : Math.max(GAME_CONFIG.waterLevelY - 0.35, heightAt(this.root.position.x, this.root.position.z));
    if (this.grounded && input.jump) {
      this.velocityY = GAME_CONFIG.jumpSpeed;
      this.grounded = false;
    }

    if (!this.grounded || this.root.position.y > groundY + 0.05) {
      this.velocityY -= GAME_CONFIG.gravity * dt;
      this.root.position.y += this.velocityY * dt;
      this.grounded = false;
    }

    if (this.root.position.y <= groundY) {
      this.root.position.y = groundY;
      this.velocityY = 0;
      this.grounded = true;
    }

    this.animateLimbs(dt, isMoving, input.sprint);
  }

  private tryMove(dx: number, dz: number, customGroundY?: (x: number, z: number) => number): void {
    if (customGroundY) {
      this.root.position.x = Math.max(-180, Math.min(180, this.root.position.x + dx));
      this.root.position.z = Math.max(-30, Math.min(840, this.root.position.z + dz));
      return;
    }
    const half = GAME_CONFIG.worldSize * 0.5 - 6;
    const step = (mx: number, mz: number): boolean => {
      const nx = Math.max(-half, Math.min(half, this.root.position.x + mx));
      const nz = Math.max(-half, Math.min(half, this.root.position.z + mz));
      const dist = Math.hypot(nx - this.root.position.x, nz - this.root.position.z);
      if (dist < 1e-5) return false;

      const rise = heightAt(nx, nz) - heightAt(this.root.position.x, this.root.position.z);
      if (this.grounded && rise / dist > GAME_CONFIG.maxClimbSlope) return false;

      this.root.position.x = nx;
      this.root.position.z = nz;
      return true;
    };

    if (!step(dx, dz)) {
      if (!step(dx, 0)) step(0, dz);
    }
  }

  private animateLimbs(dt: number, isMoving: boolean, sprint: boolean): void {
    const rate = !this.grounded ? 0 : isMoving ? (sprint ? 14 : 9.5) : 2;
    this.cycleTime += dt * rate;
    const amp = !this.grounded ? 0.5 : isMoving ? (sprint ? 0.95 : 0.65) : 0;
    const swing = this.grounded ? Math.sin(this.cycleTime) * amp : 0.45;

    this.leftLeg.rotation.x = swing;
    this.rightLeg.rotation.x = -swing;
    this.leftArm.rotation.x = this.grounded ? -swing * 0.85 : -1.8;
    this.rightArm.rotation.x = this.grounded ? swing * 0.85 : -1.8;
  }

  private makeLimb(name: string, x: number, y: number, w: number, h: number, mat: StandardMaterial): TransformNode {
    const pivot = new TransformNode(name + 'Pivot', this.scene);
    pivot.position.set(x, y, 0);
    pivot.parent = this.root;
    const box = MeshBuilder.CreateBox(name, { width: w, height: h, depth: w }, this.scene);
    box.position.y = -h * 0.5;
    box.parent = pivot;
    box.material = mat;
    return pivot;
  }

  private mat(name: string, color: Color3): StandardMaterial {
    const m = new StandardMaterial(name, this.scene);
    m.diffuseColor = color;
    m.specularColor = new Color3(0.08, 0.08, 0.08);
    return m;
  }
}
