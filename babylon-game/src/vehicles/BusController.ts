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
import type { BikeTelemetry } from './MotorcycleController';

/**
 * Realistic Nepal Tourist Deluxe Bus (Sajha / Highway Coach style) with PBR body livery,
 * reflective panoramic windshield & side windows, roof luggage rack, steerable front wheels,
 * dual rear wheels, headlights/taillights, diesel engine synth, and air horn [H].
 */
export class BusController {
  public readonly root: TransformNode;
  public readonly seatAnchor: TransformNode;
  private bodyGroup: TransformNode;
  private frontLeftWheel: TransformNode;
  private frontRightWheel: TransformNode;
  private rearWheels: TransformNode[] = [];

  private speed = 0;
  private maxSpeed = 20; // ~72 km/h highway coach speed
  private fuel = 120;
  private readonly maxFuel = 120;
  private mounted = false;

  private audioCtx: AudioContext | null = null;
  private osc: OscillatorNode | null = null;
  private gain: GainNode | null = null;

  constructor(private scene: Scene, addShadow?: (m: Mesh) => void) {
    this.root = new TransformNode('nepalTouristBusRoot', scene);
    this.bodyGroup = new TransformNode('busBodyGroup', scene);
    this.bodyGroup.parent = this.root;

    const bodyWhite = this.pbr('busWhite', new Color3(0.94, 0.94, 0.92), 0.18, 0.25);
    const nepalGreen = this.pbr('busGreen', new Color3(0.09, 0.36, 0.22), 0.25, 0.28);
    const goldStripe = this.pbr('busGold', new Color3(0.90, 0.70, 0.22), 0.55, 0.25);
    const darkMetal = this.pbr('busMetal', new Color3(0.14, 0.15, 0.17), 0.65, 0.40);
    const glassMat = this.pbr('busGlass', new Color3(0.08, 0.14, 0.18), 0.10, 0.08);
    glassMat.alpha = 0.82;
    const tireMat = this.pbr('busTire', new Color3(0.08, 0.08, 0.09), 0.05, 0.88);
    const rimMat = this.pbr('busRim', new Color3(0.82, 0.84, 0.86), 0.9, 0.2);

    const headMat = new StandardMaterial('busHeadlight', scene);
    headMat.emissiveColor = new Color3(1.0, 0.96, 0.82);
    const tailMat = new StandardMaterial('busTaillight', scene);
    tailMat.emissiveColor = new Color3(0.95, 0.12, 0.10);

    const part = (mesh: Mesh, x: number, y: number, z: number, mat: PBRMaterial | StandardMaterial, parent: TransformNode = this.bodyGroup) => {
      mesh.position.set(x, y, z);
      mesh.parent = parent;
      mesh.material = mat;
      addShadow?.(mesh);
      return mesh;
    };

    // Lower chassis skirt + Main coach body + Roof cap
    part(MeshBuilder.CreateBox('busChassis', { width: 2.52, height: 0.75, depth: 9.8 }, scene), 0, 0.85, 0, nepalGreen);
    part(MeshBuilder.CreateBox('busUpperBody', { width: 2.50, height: 1.95, depth: 9.7 }, scene), 0, 2.15, 0, bodyWhite);
    part(MeshBuilder.CreateBox('busGoldBand', { width: 2.54, height: 0.18, depth: 9.74 }, scene), 0, 1.32, 0, goldStripe);
    part(MeshBuilder.CreateBox('busRoofCap', { width: 2.42, height: 0.24, depth: 9.4 }, scene), 0, 3.22, 0, bodyWhite);

    // Front Bumper, Grille, Headlights & Taillights
    part(MeshBuilder.CreateBox('frontBumper', { width: 2.56, height: 0.42, depth: 0.35 }, scene), 0, 0.68, 4.92, darkMetal);
    part(MeshBuilder.CreateBox('frontGrille', { width: 1.45, height: 0.48, depth: 0.10 }, scene), 0, 1.15, 4.90, darkMetal);
    part(MeshBuilder.CreateBox('headL', { width: 0.42, height: 0.24, depth: 0.12 }, scene), -0.92, 1.08, 4.90, headMat);
    part(MeshBuilder.CreateBox('headR', { width: 0.42, height: 0.24, depth: 0.12 }, scene), 0.92, 1.08, 4.90, headMat);
    part(MeshBuilder.CreateBox('tailL', { width: 0.42, height: 0.26, depth: 0.12 }, scene), -0.95, 1.12, -4.88, tailMat);
    part(MeshBuilder.CreateBox('tailR', { width: 0.42, height: 0.26, depth: 0.12 }, scene), 0.95, 1.12, -4.88, tailMat);

    // Panoramic Front Windshield + Rear Window + Side Passenger Windows
    part(MeshBuilder.CreateBox('windshield', { width: 2.34, height: 1.25, depth: 0.08 }, scene), 0, 2.30, 4.86, glassMat);
    part(MeshBuilder.CreateBox('rearWindow', { width: 2.20, height: 1.05, depth: 0.08 }, scene), 0, 2.32, -4.86, glassMat);
    part(MeshBuilder.CreateBox('sideWinL', { width: 0.08, height: 1.02, depth: 8.6 }, scene), -1.25, 2.32, 0.1, glassMat);
    part(MeshBuilder.CreateBox('sideWinR', { width: 0.08, height: 1.02, depth: 8.6 }, scene), 1.25, 2.32, 0.1, glassMat);

    // Side Wing Mirrors
    part(MeshBuilder.CreateBox('mirrorL', { width: 0.18, height: 0.42, depth: 0.14 }, scene), -1.46, 2.18, 4.65, darkMetal);
    part(MeshBuilder.CreateBox('mirrorR', { width: 0.18, height: 0.42, depth: 0.14 }, scene), 1.46, 2.18, 4.65, darkMetal);

    // Roof Luggage Carrier + Trekker Backpacks (authentic Nepal Tourist Bus detail)
    part(MeshBuilder.CreateBox('roofRack', { width: 2.1, height: 0.18, depth: 5.8 }, scene), 0, 3.42, -0.6, darkMetal);
    const bagMat = this.pbr('roofBag', new Color3(0.75, 0.24, 0.18), 0.05, 0.8);
    part(MeshBuilder.CreateBox('luggage1', { width: 0.85, height: 0.45, depth: 1.2 }, scene), -0.45, 3.68, -1.5, bagMat);
    part(MeshBuilder.CreateBox('luggage2', { width: 0.90, height: 0.42, depth: 1.1 }, scene), 0.48, 3.66, -0.2, nepalGreen);
    part(MeshBuilder.CreateBox('luggage3', { width: 1.1, height: 0.38, depth: 0.9 }, scene), 0.0, 3.64, 1.0, goldStripe);

    // Wheels (Front Steerable + Rear Dual Axle)
    this.frontLeftWheel = this.makeWheel('busFL', -1.24, 3.15, tireMat, rimMat, addShadow);
    this.frontRightWheel = this.makeWheel('busFR', 1.24, 3.15, tireMat, rimMat, addShadow);
    this.rearWheels.push(
      this.makeWheel('busRL', -1.24, -2.75, tireMat, rimMat, addShadow),
      this.makeWheel('busRR', 1.24, -2.75, tireMat, rimMat, addShadow),
    );

    this.seatAnchor = new TransformNode('busSeatAnchor', scene);
    this.seatAnchor.position.set(-0.65, 1.45, 3.6);
    this.seatAnchor.parent = this.bodyGroup;
  }

  public isMounted(): boolean {
    return this.mounted;
  }

  public distanceTo(pos: Vector3): number {
    return Vector3.Distance(this.root.position, pos);
  }

  public getExitPosition(): Vector3 {
    const side = new Vector3(-Math.cos(this.root.rotation.y) * 2.6, 0, Math.sin(this.root.rotation.y) * 2.6);
    const p = this.root.position.add(side);
    p.y = this.root.position.y;
    return p;
  }

  public setMounted(mount: boolean): void {
    this.mounted = mount;
    if (mount) {
      this.startDieselAudio();
    } else {
      this.speed = 0;
      if (this.gain && this.audioCtx) {
        this.gain.gain.setTargetAtTime(0, this.audioCtx.currentTime, 0.15);
      }
    }
  }

  public setVisible(visible: boolean): void {
    this.root.setEnabled(visible);
  }

  public honkHorn(): void {
    try {
      if (!this.audioCtx) this.audioCtx = new AudioContext();
      const ctx = this.audioCtx;
      void ctx.resume();
      [310, 390].forEach((freq) => {
        const o = ctx.createOscillator();
        const g = ctx.createGain();
        o.type = 'sawtooth';
        o.frequency.value = freq;
        g.gain.setValueAtTime(0.08, ctx.currentTime);
        g.gain.exponentialRampToValueAtTime(0.001, ctx.currentTime + 0.45);
        o.connect(g).connect(ctx.destination);
        o.start();
        o.stop(ctx.currentTime + 0.46);
      });
    } catch {
      // ignore audio errors
    }
  }

  public update(dt: number, throttle: number, steer: number, sampleGroundY: (x: number, z: number) => number): BikeTelemetry {
    if (this.mounted) {
      if (throttle > 0.05 && this.fuel > 0) {
        this.speed = Math.min(this.maxSpeed, this.speed + throttle * 9.5 * dt);
        this.fuel = Math.max(0, this.fuel - Math.abs(this.speed) * dt * 0.003);
      } else if (throttle < -0.05) {
        if (this.speed > 0.4) this.speed = Math.max(0, this.speed + throttle * 18 * dt);
        else this.speed = Math.max(-4.5, this.speed + throttle * 6 * dt);
      } else {
        this.speed *= Math.pow(0.55, dt);
        if (Math.abs(this.speed) < 0.06) this.speed = 0;
      }

      const steerAuth = Math.min(1, Math.abs(this.speed) / 3.0);
      const dirSign = this.speed >= -0.05 ? 1 : -1;
      this.root.rotation.y += steer * 1.05 * steerAuth * dirSign * dt;

      const fwdX = Math.sin(this.root.rotation.y);
      const fwdZ = Math.cos(this.root.rotation.y);
      const nx = this.root.position.x + fwdX * this.speed * dt;
      const nz = this.root.position.z + fwdZ * this.speed * dt;
      const ny = sampleGroundY(nx, nz);
      this.root.position.set(nx, ny, nz);

      // Subtle heavy bus body roll & wheel spin
      const targetRoll = -steer * 0.06 * steerAuth;
      this.bodyGroup.rotation.z += (targetRoll - this.bodyGroup.rotation.z) * Math.min(1, dt * 6);
      this.frontLeftWheel.rotation.y = steer * 0.45;
      this.frontRightWheel.rotation.y = steer * 0.45;

      const spin = (this.speed / 0.52) * dt;
      this.frontLeftWheel.getChildMeshes().forEach((m) => (m.rotation.x += spin));
      this.frontRightWheel.getChildMeshes().forEach((m) => (m.rotation.x += spin));
      this.rearWheels.forEach((w) => w.getChildMeshes().forEach((m) => (m.rotation.x += spin)));

      if (this.osc && this.gain && this.audioCtx) {
        const r = Math.min(1, Math.abs(this.speed) / this.maxSpeed);
        this.osc.frequency.setTargetAtTime(34 + r * 58 + Math.max(0, throttle) * 10, this.audioCtx.currentTime, 0.1);
        this.gain.gain.setTargetAtTime(0.07 + r * 0.07, this.audioCtx.currentTime, 0.12);
      }
    }

    const speedKmh = Math.abs(this.speed) * 3.6;
    const gear = speedKmh < 2 ? 'N' : String(Math.min(6, Math.ceil(speedKmh / 12)));
    return {
      mounted: this.mounted,
      speedKmh,
      gear,
      fuelLiters: this.fuel,
      maxFuelLiters: this.maxFuel,
    };
  }

  private makeWheel(name: string, x: number, z: number, tireMat: PBRMaterial, rimMat: PBRMaterial, addShadow?: (m: Mesh) => void): TransformNode {
    const pivot = new TransformNode(name, this.scene);
    pivot.position.set(x, 0.52, z);
    pivot.parent = this.root;

    const tire = MeshBuilder.CreateCylinder(name + '_t', { diameter: 1.04, height: 0.34, tessellation: 16 }, this.scene);
    tire.rotation.z = Math.PI / 2;
    tire.parent = pivot;
    tire.material = tireMat;
    addShadow?.(tire);

    const rim = MeshBuilder.CreateCylinder(name + '_r', { diameter: 0.62, height: 0.36, tessellation: 12 }, this.scene);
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

  private startDieselAudio(): void {
    if (this.audioCtx) {
      void this.audioCtx.resume();
      return;
    }
    try {
      const ctx = new AudioContext();
      const osc = ctx.createOscillator();
      osc.type = 'triangle';
      osc.frequency.value = 36;
      const lp = ctx.createBiquadFilter();
      lp.type = 'lowpass';
      lp.frequency.value = 140;
      const gain = ctx.createGain();
      gain.gain.value = 0.06;
      osc.connect(lp).connect(gain).connect(ctx.destination);
      osc.start();
      this.audioCtx = ctx;
      this.osc = osc;
      this.gain = gain;
    } catch {
      // blocked until gesture
    }
  }
}
