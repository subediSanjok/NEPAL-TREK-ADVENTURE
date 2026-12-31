import {
  Color3,
  Mesh,
  MeshBuilder,
  PBRMaterial,
  Scene,
  StandardMaterial,
  TransformNode,
  Vector3,
} from '@babylonjs/core';
import { GAME_CONFIG } from '../config/gameConfig';
import { heightAt } from '../world/heightmap';

export interface BikeTelemetry {
  mounted: boolean;
  speedKmh: number;
  gear: string;
  fuelLiters: number;
  maxFuelLiters: number;
}

/**
 * Rideable Himalayan 450 Adventure Motorcycle with PBR metallic visuals, lean steering,
 * suspension pitch over terrain, fuel consumption, kickstand parking, and WebAudio thumper sound.
 */
export class MotorcycleController {
  public readonly root: TransformNode;
  public readonly seatAnchor: TransformNode;
  private chassisTilt: TransformNode;
  private frontWheel: TransformNode;
  private rearWheel: TransformNode;
  private handlebar: TransformNode;

  private speed = 0;
  private leanAngle = 0.18; // Kickstand lean when parked
  private fuel: number = GAME_CONFIG.bikeMaxFuel;
  private mounted = false;

  // WebAudio procedural engine
  private audioCtx: AudioContext | null = null;
  private osc: OscillatorNode | null = null;
  private engineGain: GainNode | null = null;

  constructor(private scene: Scene, addShadowCaster?: (m: Mesh) => void) {
    this.root = new TransformNode('himalayanBikeRoot', scene);
    const sx = GAME_CONFIG.bikeSpawnPoint.x;
    const sz = GAME_CONFIG.bikeSpawnPoint.z;
    this.root.position.set(sx, heightAt(sx, sz), sz);
    this.root.rotation.y = 0.35;

    this.chassisTilt = new TransformNode('bikeChassisTilt', scene);
    this.chassisTilt.parent = this.root;

    const frameMat = this.pbr('bikeFrame', new Color3(0.12, 0.13, 0.15), 0.7, 0.35);
    const tankMat = this.pbr('bikeTank', new Color3(0.88, 0.62, 0.16), 0.45, 0.25); // Himalayan Gold tank
    const chromeMat = this.pbr('bikeChrome', new Color3(0.85, 0.87, 0.90), 0.95, 0.15);
    const pannierMat = this.pbr('bikePannier', new Color3(0.68, 0.70, 0.72), 0.8, 0.32);
    const tireMat = this.pbr('bikeTire', new Color3(0.08, 0.08, 0.09), 0.05, 0.85);
    const seatMat = this.pbr('bikeSeat', new Color3(0.16, 0.12, 0.10), 0.05, 0.8);

    const headMat = new StandardMaterial('bikeHeadlight', scene);
    headMat.emissiveColor = new Color3(1.0, 0.96, 0.82);

    const part = (mesh: Mesh, x: number, y: number, z: number, mat: PBRMaterial | StandardMaterial, parent: TransformNode = this.chassisTilt) => {
      mesh.position.set(x, y, z);
      mesh.parent = parent;
      mesh.material = mat;
      addShadowCaster?.(mesh);
      return mesh;
    };

    part(MeshBuilder.CreateBox('engine', { width: 0.40, height: 0.46, depth: 0.66 }, scene), 0, 0.56, 0.04, frameMat);
    part(MeshBuilder.CreateBox('tank', { width: 0.38, height: 0.30, depth: 0.62 }, scene), 0, 0.96, 0.26, tankMat);
    part(MeshBuilder.CreateBox('seat', { width: 0.34, height: 0.18, depth: 0.72 }, scene), 0, 0.86, -0.34, seatMat);
    part(MeshBuilder.CreateBox('panL', { width: 0.22, height: 0.36, depth: 0.46 }, scene), -0.35, 0.74, -0.64, pannierMat);
    part(MeshBuilder.CreateBox('panR', { width: 0.22, height: 0.36, depth: 0.46 }, scene), 0.35, 0.74, -0.64, pannierMat);

    const exhaust = part(MeshBuilder.CreateCylinder('exhaust', { diameter: 0.11, height: 0.9, tessellation: 8 }, scene), 0.24, 0.46, -0.45, chromeMat);
    exhaust.rotation.x = Math.PI / 2 - 0.12;

    this.handlebar = new TransformNode('bikeHandlebar', scene);
    this.handlebar.position.set(0, 1.06, 0.62);
    this.handlebar.parent = this.chassisTilt;

    const bar = part(MeshBuilder.CreateCylinder('bar', { diameter: 0.05, height: 0.82, tessellation: 8 }, scene), 0, 0.10, 0, frameMat, this.handlebar);
    bar.rotation.z = Math.PI / 2;
    part(MeshBuilder.CreateSphere('headlight', { diameter: 0.24, segments: 10 }, scene), 0, -0.06, 0.22, headMat, this.handlebar);
    const forkL = part(MeshBuilder.CreateCylinder('forkL', { diameter: 0.06, height: 0.86, tessellation: 8 }, scene), -0.14, -0.36, 0.14, chromeMat, this.handlebar);
    forkL.rotation.x = 0.35;
    const forkR = part(MeshBuilder.CreateCylinder('forkR', { diameter: 0.06, height: 0.86, tessellation: 8 }, scene), 0.14, -0.36, 0.14, chromeMat, this.handlebar);
    forkR.rotation.x = 0.35;

    this.frontWheel = this.buildWheel('frontWheel', 0.90, tireMat, chromeMat, addShadowCaster);
    this.rearWheel = this.buildWheel('rearWheel', -0.78, tireMat, chromeMat, addShadowCaster);

    this.seatAnchor = new TransformNode('bikeSeatAnchor', scene);
    this.seatAnchor.position.set(0, 0.88, -0.24);
    this.seatAnchor.parent = this.chassisTilt;
  }

  public isMounted(): boolean {
    return this.mounted;
  }

  public distanceTo(pos: Vector3): number {
    return Vector3.Distance(this.root.position, pos);
  }

  public setMounted(mount: boolean): void {
    this.mounted = mount;
    if (mount) {
      this.startAudio();
    } else {
      this.speed = 0;
      if (this.engineGain && this.audioCtx) {
        this.engineGain.gain.setTargetAtTime(0.0, this.audioCtx.currentTime, 0.15);
      }
    }
  }

  public getDismountPosition(): Vector3 {
    const side = new Vector3(-Math.cos(this.root.rotation.y) * 1.6, 0, Math.sin(this.root.rotation.y) * 1.6);
    const p = this.root.position.add(side);
    p.y = heightAt(p.x, p.z);
    return p;
  }

  public setVisible(visible: boolean): void {
    this.root.setEnabled(visible);
  }

  public update(dt: number, throttle: number, steer: number, customGroundY?: (x: number, z: number) => number): BikeTelemetry {
    if (this.mounted) {
      if (throttle > 0.05 && this.fuel > 0) {
        this.speed = Math.min(GAME_CONFIG.bikeMaxSpeed, this.speed + throttle * GAME_CONFIG.bikeAccel * dt);
        this.fuel = Math.max(0, this.fuel - Math.abs(this.speed) * dt * 0.0025);
      } else if (throttle < -0.05) {
        if (this.speed > 0.5) {
          this.speed = Math.max(0, this.speed + throttle * GAME_CONFIG.bikeBrake * dt);
        } else {
          this.speed = Math.max(-4.5, this.speed + throttle * 8 * dt);
        }
      } else {
        this.speed *= Math.pow(0.42, dt);
        if (Math.abs(this.speed) < 0.08) this.speed = 0;
      }

      const steerAuth = Math.min(1, Math.abs(this.speed) / 3.5);
      const dirSign = this.speed >= -0.05 ? 1 : -1;
      this.root.rotation.y += steer * 1.65 * steerAuth * dirSign * dt;

      const fwdX = Math.sin(this.root.rotation.y);
      const fwdZ = Math.cos(this.root.rotation.y);
      let nx = this.root.position.x + fwdX * this.speed * dt;
      let nz = this.root.position.z + fwdZ * this.speed * dt;
      if (!customGroundY) {
        const half = GAME_CONFIG.worldSize * 0.5 - 8;
        nx = Math.max(-half, Math.min(half, nx));
        nz = Math.max(-half, Math.min(half, nz));
      }
      const sampleY = customGroundY ?? heightAt;
      const ny = sampleY(nx, nz);

      if (customGroundY || ny >= GAME_CONFIG.waterLevelY - 0.1) {
        this.root.position.set(nx, ny, nz);
      } else {
        this.speed *= 0.2;
      }

      const aheadY = sampleY(nx + fwdX * 1.2, nz + fwdZ * 1.2);
      const pitch = Math.atan2(ny - aheadY, 1.2);
      this.chassisTilt.rotation.x += (pitch - this.chassisTilt.rotation.x) * Math.min(1, dt * 8);

      const targetLean = -steer * 0.44 * steerAuth;
      this.leanAngle += (targetLean - this.leanAngle) * Math.min(1, dt * 7);
      this.handlebar.rotation.y = steer * 0.42;

      const wheelSpin = (this.speed / 0.38) * dt;
      this.frontWheel.rotation.x += wheelSpin;
      this.rearWheel.rotation.x += wheelSpin;

      if (this.osc && this.engineGain && this.audioCtx) {
        const ratio = Math.min(1, Math.abs(this.speed) / GAME_CONFIG.bikeMaxSpeed);
        this.osc.frequency.setTargetAtTime(52 + ratio * 115 + Math.max(0, throttle) * 18, this.audioCtx.currentTime, 0.08);
        this.engineGain.gain.setTargetAtTime(0.06 + ratio * 0.08, this.audioCtx.currentTime, 0.1);
      }
    } else {
      this.leanAngle += (0.18 - this.leanAngle) * Math.min(1, dt * 5);
    }

    this.chassisTilt.rotation.z = this.leanAngle;

    const speedKmh = Math.abs(this.speed) * 3.6;
    const gear = speedKmh < 2 ? 'N' : String(Math.min(5, Math.ceil(speedKmh / 17)));
    return {
      mounted: this.mounted,
      speedKmh,
      gear,
      fuelLiters: this.fuel,
      maxFuelLiters: GAME_CONFIG.bikeMaxFuel,
    };
  }

  private buildWheel(name: string, zPos: number, tireMat: PBRMaterial, rimMat: PBRMaterial, addShadow?: (m: Mesh) => void): TransformNode {
    const pivot = new TransformNode(name, this.scene);
    pivot.position.set(0, 0.38, zPos);
    pivot.parent = this.chassisTilt;

    const tire = MeshBuilder.CreateCylinder(name + 'Tire', { diameter: 0.76, height: 0.16, tessellation: 16 }, this.scene);
    tire.rotation.z = Math.PI / 2;
    tire.parent = pivot;
    tire.material = tireMat;
    addShadow?.(tire);

    const rim = MeshBuilder.CreateCylinder(name + 'Rim', { diameter: 0.48, height: 0.18, tessellation: 12 }, this.scene);
    rim.rotation.z = Math.PI / 2;
    rim.parent = pivot;
    rim.material = rimMat;

    return pivot;
  }

  private pbr(name: string, color: Color3, metallic: number, roughness: number): PBRMaterial {
    const m = new PBRMaterial(name, this.scene);
    m.albedoColor = color;
    m.metallic = metallic;
    m.roughness = roughness;
    return m;
  }

  private startAudio(): void {
    if (this.audioCtx) {
      void this.audioCtx.resume();
      return;
    }
    try {
      const ctx = new AudioContext();
      const osc = ctx.createOscillator();
      osc.type = 'sawtooth';
      osc.frequency.value = 54;
      const filter = ctx.createBiquadFilter();
      filter.type = 'lowpass';
      filter.frequency.value = 220;
      const gain = ctx.createGain();
      gain.gain.value = 0.05;
      osc.connect(filter).connect(gain).connect(ctx.destination);
      osc.start();
      this.audioCtx = ctx;
      this.osc = osc;
      this.engineGain = gain;
    } catch {
      // Audio blocked until gesture
    }
  }
}
