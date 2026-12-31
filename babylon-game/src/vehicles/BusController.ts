import {
  Color3,
  DynamicTexture,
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
 * Authentic Realistic Nepal Tourist Deluxe Bus featuring:
 * - Visible Driver (Guruji) in Dhaka Topi gripping a turning 3D steering wheel inside the cabin
 * - Visible Conductor (Khalasi) with ticket bag waving at the open boarding door, stepping aboard when departing
 * - Transparent glass windows showing interior passenger seat rows & dashboard marigold garland
 * - Animated sliding boarding door, destination board ("KATHMANDU - POKHARA"), Nepali plate ("BA 2 KHA 4589")
 * - Roof luggage rack with backpacks, rear ladder, headlights, diesel engine synth & dual-tone horn [H].
 */
export class BusController {
  public readonly root: TransformNode;
  public readonly seatAnchor: TransformNode;
  private bodyGroup: TransformNode;
  private frontLeftWheel: TransformNode;
  private frontRightWheel: TransformNode;
  private rearWheels: TransformNode[] = [];

  private steeringWheel: TransformNode;
  private passengerDoor: Mesh;
  private conductorRoot: TransformNode;
  private conductorWaveArm: TransformNode;
  private destBoardMat: StandardMaterial;

  private speed = 0;
  private maxSpeed = 20;
  private fuel = 120;
  private readonly maxFuel = 120;
  private mounted = false;
  private animTime = 0;

  private audioCtx: AudioContext | null = null;
  private osc: OscillatorNode | null = null;
  private gain: GainNode | null = null;

  constructor(private scene: Scene, addShadow?: (m: Mesh) => void) {
    this.root = new TransformNode('nepalTouristBusRoot', scene);
    this.bodyGroup = new TransformNode('busBodyGroup', scene);
    this.bodyGroup.parent = this.root;

    const bodyWhite = this.pbr('busWhite', new Color3(0.95, 0.94, 0.91), 0.16, 0.24);
    const nepalGreen = this.pbr('busGreen', new Color3(0.08, 0.35, 0.22), 0.25, 0.28);
    const nepalRed = this.pbr('busNepalRed', new Color3(0.71, 0.17, 0.21), 0.22, 0.32);
    const goldStripe = this.pbr('busGold', new Color3(0.90, 0.70, 0.22), 0.55, 0.25);
    const darkMetal = this.pbr('busMetal', new Color3(0.14, 0.15, 0.17), 0.65, 0.40);
    const seatBlue = this.pbr('busSeatBlue', new Color3(0.14, 0.26, 0.48), 0.05, 0.85);
    const floorMat = this.pbr('busFloor', new Color3(0.22, 0.23, 0.25), 0.1, 0.9);
    const glassMat = this.pbr('busClearGlass', new Color3(0.65, 0.82, 0.92), 0.10, 0.06);
    glassMat.alpha = 0.28; // Clear enough to see Driver, Conductor & passenger seats inside!
    const tireMat = this.pbr('busTire', new Color3(0.08, 0.08, 0.09), 0.05, 0.88);
    const rimMat = this.pbr('busRim', new Color3(0.84, 0.86, 0.88), 0.9, 0.2);

    const headMat = new StandardMaterial('busHeadlight', scene);
    headMat.emissiveColor = new Color3(1.0, 0.96, 0.82);
    const tailMat = new StandardMaterial('busTaillight', scene);
    tailMat.emissiveColor = new Color3(0.95, 0.12, 0.10);
    const amberMat = new StandardMaterial('busAmber', scene);
    amberMat.emissiveColor = new Color3(1.0, 0.65, 0.10);

    const part = (mesh: Mesh, x: number, y: number, z: number, mat: PBRMaterial | StandardMaterial, parent: TransformNode = this.bodyGroup) => {
      mesh.position.set(x, y, z);
      mesh.parent = parent;
      mesh.material = mat;
      addShadow?.(mesh);
      return mesh;
    };

    // 1. Hollow Coach Body (Floor + Lower Side Panels + Roof + Corner Pillars so Interior is Visible!)
    part(MeshBuilder.CreateBox('busFloor', { width: 2.52, height: 0.25, depth: 9.8 }, scene), 0, 0.88, 0, floorMat);
    part(MeshBuilder.CreateBox('busSkirtL', { width: 0.14, height: 1.05, depth: 9.8 }, scene), -1.22, 1.15, 0, nepalGreen);
    part(MeshBuilder.CreateBox('busSkirtR', { width: 0.14, height: 1.05, depth: 7.8 }, scene), 1.22, 1.15, -1.0, nepalGreen); // Gap at front-right for boarding door!
    part(MeshBuilder.CreateBox('busRedStripeL', { width: 0.16, height: 0.18, depth: 9.82 }, scene), -1.22, 1.56, 0, nepalRed);
    part(MeshBuilder.CreateBox('busRedStripeR', { width: 0.16, height: 0.18, depth: 7.82 }, scene), 1.22, 1.56, -1.0, nepalRed);
    part(MeshBuilder.CreateBox('busGoldStripeL', { width: 0.16, height: 0.12, depth: 9.82 }, scene), -1.22, 1.70, 0, goldStripe);
    part(MeshBuilder.CreateBox('busGoldStripeR', { width: 0.16, height: 0.12, depth: 7.82 }, scene), 1.22, 1.70, -1.0, goldStripe);

    // Front Nose + Rear Wall + Roof
    part(MeshBuilder.CreateBox('busFrontLower', { width: 2.52, height: 1.05, depth: 0.25 }, scene), 0, 1.15, 4.82, bodyWhite);
    part(MeshBuilder.CreateBox('busRearWall', { width: 2.52, height: 2.55, depth: 0.22 }, scene), 0, 2.05, -4.82, bodyWhite);
    part(MeshBuilder.CreateBox('busRoof', { width: 2.54, height: 0.28, depth: 9.8 }, scene), 0, 3.22, 0, bodyWhite);

    // Window Pillars (left & right)
    for (let pz = -4.6; pz <= 4.7; pz += 2.3) {
      part(MeshBuilder.CreateBox(`pillarL_${pz}`, { width: 0.14, height: 1.55, depth: 0.18 }, scene), -1.22, 2.42, pz, bodyWhite);
      if (pz < 3.4) {
        part(MeshBuilder.CreateBox(`pillarR_${pz}`, { width: 0.14, height: 1.55, depth: 0.18 }, scene), 1.22, 2.42, pz, bodyWhite);
      }
    }

    // Transparent Panoramic Windshield & Side Windows
    part(MeshBuilder.CreateBox('windshield', { width: 2.36, height: 1.38, depth: 0.05 }, scene), 0, 2.38, 4.86, glassMat);
    part(MeshBuilder.CreateBox('sideWinL', { width: 0.04, height: 1.25, depth: 9.2 }, scene), -1.25, 2.42, 0, glassMat);
    part(MeshBuilder.CreateBox('sideWinR', { width: 0.04, height: 1.25, depth: 7.4 }, scene), 1.25, 2.42, -0.9, glassMat);

    // Animated Front-Right Folding Passenger Door
    this.passengerDoor = part(MeshBuilder.CreateBox('passengerDoor', { width: 0.12, height: 2.15, depth: 1.45 }, scene), 1.24, 2.02, 3.9, nepalGreen);

    // 2. Authentic Nepali Destination Signboard + License Plate ("BA 2 KHA 4589")
    this.destBoardMat = new StandardMaterial('busDestBoardMat', scene);
    this.destBoardMat.emissiveColor = new Color3(0.95, 0.95, 0.95);
    this.setDestinationSign('KATHMANDU — POKHARA');
    part(MeshBuilder.CreateBox('destSign', { width: 2.05, height: 0.34, depth: 0.08 }, scene), 0, 3.06, 4.92, this.destBoardMat);

    const plateMat = new StandardMaterial('nepalPlateMat', scene);
    plateMat.diffuseTexture = this.makePlateTexture('BA 2 KHA 4589');
    part(MeshBuilder.CreateBox('plateFront', { width: 0.82, height: 0.24, depth: 0.06 }, scene), 0, 0.72, 4.98, plateMat);
    part(MeshBuilder.CreateBox('plateRear', { width: 0.82, height: 0.24, depth: 0.06 }, scene), 0, 0.95, -4.96, plateMat);

    // Bumpers, Headlights, Roof Clearance Lights, Mirrors
    part(MeshBuilder.CreateBox('frontBumper', { width: 2.58, height: 0.32, depth: 0.32 }, scene), 0, 0.65, 4.94, darkMetal);
    part(MeshBuilder.CreateBox('headL', { width: 0.42, height: 0.24, depth: 0.10 }, scene), -0.92, 1.02, 4.94, headMat);
    part(MeshBuilder.CreateBox('headR', { width: 0.42, height: 0.24, depth: 0.10 }, scene), 0.92, 1.02, 4.94, headMat);
    part(MeshBuilder.CreateBox('tailL', { width: 0.42, height: 0.28, depth: 0.10 }, scene), -0.95, 1.15, -4.94, tailMat);
    part(MeshBuilder.CreateBox('tailR', { width: 0.42, height: 0.28, depth: 0.10 }, scene), 0.95, 1.15, -4.94, tailMat);
    part(MeshBuilder.CreateSphere('roofLightL', { diameter: 0.18, segments: 6 }, scene), -1.05, 3.36, 4.82, amberMat);
    part(MeshBuilder.CreateSphere('roofLightR', { diameter: 0.18, segments: 6 }, scene), 1.05, 3.36, 4.82, amberMat);
    part(MeshBuilder.CreateBox('mirrorL', { width: 0.18, height: 0.44, depth: 0.14 }, scene), -1.48, 2.22, 4.70, darkMetal);
    part(MeshBuilder.CreateBox('mirrorR', { width: 0.18, height: 0.44, depth: 0.14 }, scene), 1.48, 2.22, 4.70, darkMetal);

    // 3. Interior Passenger Seat Rows + Dashboard + Turning Steering Wheel + Marigold Garland
    for (let row = 0; row < 5; row++) {
      const sz = 2.0 - row * 1.45;
      part(MeshBuilder.CreateBox(`seatL_${row}`, { width: 0.85, height: 0.95, depth: 0.55 }, scene), -0.72, 1.48, sz, seatBlue);
      part(MeshBuilder.CreateBox(`seatR_${row}`, { width: 0.85, height: 0.95, depth: 0.55 }, scene), 0.72, 1.48, sz, seatBlue);
    }

    part(MeshBuilder.CreateBox('dashboard', { width: 2.30, height: 0.55, depth: 0.65 }, scene), 0, 1.42, 4.35, darkMetal);
    // Dashboard orange marigold garland (authentic Nepali bus touch!)
    part(MeshBuilder.CreateTorus('marigoldGarland', { diameter: 0.42, thickness: 0.08, tessellation: 12 }, scene), 0.0, 2.82, 4.65, amberMat);

    this.steeringWheel = new TransformNode('busSteeringWheel', scene);
    this.steeringWheel.position.set(-0.68, 1.78, 4.02);
    this.steeringWheel.rotation.x = 0.55;
    this.steeringWheel.parent = this.bodyGroup;
    const wheelRim = MeshBuilder.CreateTorus('steerRim', { diameter: 0.52, thickness: 0.05, tessellation: 14 }, scene);
    wheelRim.parent = this.steeringWheel;
    wheelRim.material = darkMetal;

    // 4. THE DRIVER (Guruji — seated behind steering wheel wearing Nepali Dhaka Topi)
    this.buildDriver(this.bodyGroup);

    // 5. THE CONDUCTOR (Khalasi — standing by front door waving passengers aboard!)
    const { root: cRoot, waveArm } = this.buildConductor(this.bodyGroup);
    this.conductorRoot = cRoot;
    this.conductorWaveArm = waveArm;
    this.conductorRoot.position.set(2.05, 0.0, 3.85); // Standing outside door welcoming you!
    this.conductorRoot.rotation.y = Math.PI * 0.5;

    // 6. Roof Luggage Rack + Trekker Backpacks + Rear Ladder
    part(MeshBuilder.CreateBox('roofRack', { width: 2.15, height: 0.18, depth: 5.8 }, scene), 0, 3.44, -0.6, darkMetal);
    part(MeshBuilder.CreateBox('luggage1', { width: 0.85, height: 0.48, depth: 1.2 }, scene), -0.45, 3.70, -1.5, nepalRed);
    part(MeshBuilder.CreateBox('luggage2', { width: 0.90, height: 0.44, depth: 1.1 }, scene), 0.48, 3.68, -0.2, nepalGreen);
    part(MeshBuilder.CreateBox('luggage3', { width: 1.10, height: 0.40, depth: 0.9 }, scene), 0.0, 3.66, 1.0, goldStripe);
    part(MeshBuilder.CreateBox('rearLadder', { width: 0.48, height: 2.6, depth: 0.12 }, scene), 0.72, 2.25, -4.96, darkMetal);

    // 7. Wheels
    this.frontLeftWheel = this.makeWheel('busFL', -1.24, 3.15, tireMat, rimMat, addShadow);
    this.frontRightWheel = this.makeWheel('busFR', 1.24, 3.15, tireMat, rimMat, addShadow);
    this.rearWheels.push(
      this.makeWheel('busRL', -1.24, -2.75, tireMat, rimMat, addShadow),
      this.makeWheel('busRR', 1.24, -2.75, tireMat, rimMat, addShadow),
    );

    // Passenger seat anchor inside bus
    this.seatAnchor = new TransformNode('busSeatAnchor', scene);
    this.seatAnchor.position.set(0.68, 1.48, 2.0);
    this.seatAnchor.parent = this.bodyGroup;
  }

  public setDestinationSign(text: string): void {
    const tex = new DynamicTexture('busDestTex', { width: 512, height: 64 }, this.scene, false);
    const ctx = tex.getContext();
    ctx.fillStyle = '#101713';
    ctx.fillRect(0, 0, 512, 64);
    tex.drawText(text.toUpperCase(), null, 44, 'bold 28px Segoe UI, sans-serif', '#e5b44b', null, true);
    this.destBoardMat.diffuseTexture = tex;
  }

  private buildDriver(parent: TransformNode): void {
    const drv = new TransformNode('busDriverGuruji', this.scene);
    drv.position.set(-0.68, 1.32, 3.55);
    drv.parent = parent;

    const skin = this.pbr('drvSkin', new Color3(0.76, 0.54, 0.39), 0.05, 0.75);
    const shirt = this.pbr('drvShirt', new Color3(0.18, 0.24, 0.32), 0.05, 0.85);
    const topi = this.pbr('dhakaTopi', new Color3(0.74, 0.18, 0.22), 0.05, 0.8);

    const torso = MeshBuilder.CreateBox('drvTorso', { width: 0.48, height: 0.62, depth: 0.30 }, this.scene);
    torso.position.y = 0.45;
    torso.parent = drv;
    torso.material = shirt;

    const head = MeshBuilder.CreateSphere('drvHead', { diameter: 0.32, segments: 10 }, this.scene);
    head.position.y = 0.94;
    head.parent = drv;
    head.material = skin;

    // Traditional Nepali Dhaka Topi cap
    const cap = MeshBuilder.CreateCylinder('drvDhakaTopi', { diameterTop: 0.28, diameterBottom: 0.33, height: 0.16, tessellation: 8 }, this.scene);
    cap.position.set(0, 1.12, -0.02);
    cap.rotation.z = 0.12;
    cap.parent = drv;
    cap.material = topi;

    // Arms reaching forward to steering wheel
    for (const side of [-1, 1]) {
      const arm = MeshBuilder.CreateBox(`drvArm_${side}`, { width: 0.14, height: 0.14, depth: 0.48 }, this.scene);
      arm.position.set(side * 0.26, 0.56, 0.24);
      arm.parent = drv;
      arm.material = shirt;
    }
  }

  private buildConductor(parent: TransformNode): { root: TransformNode; waveArm: TransformNode } {
    const cond = new TransformNode('busConductorKhalasi', this.scene);
    cond.parent = parent;

    const skin = this.pbr('condSkin', new Color3(0.74, 0.52, 0.38), 0.05, 0.75);
    const vest = this.pbr('condVest', new Color3(0.14, 0.48, 0.78), 0.05, 0.8);
    const pants = this.pbr('condPants', new Color3(0.14, 0.16, 0.20), 0.05, 0.9);
    const bagMat = this.pbr('ticketBag', new Color3(0.32, 0.20, 0.12), 0.1, 0.7);
    const topi = this.pbr('condTopi', new Color3(0.86, 0.62, 0.18), 0.05, 0.8);

    const legs = MeshBuilder.CreateBox('condLegs', { width: 0.40, height: 0.86, depth: 0.26 }, this.scene);
    legs.position.y = 0.43;
    legs.parent = cond;
    legs.material = pants;

    const torso = MeshBuilder.CreateBox('condTorso', { width: 0.48, height: 0.68, depth: 0.30 }, this.scene);
    torso.position.y = 1.20;
    torso.parent = cond;
    torso.material = vest;

    const bag = MeshBuilder.CreateBox('condTicketBag', { width: 0.14, height: 0.28, depth: 0.32 }, this.scene);
    bag.position.set(0.28, 1.02, 0.08);
    bag.parent = cond;
    bag.material = bagMat;

    const head = MeshBuilder.CreateSphere('condHead', { diameter: 0.32, segments: 10 }, this.scene);
    head.position.y = 1.72;
    head.parent = cond;
    head.material = skin;

    const cap = MeshBuilder.CreateCylinder('condCap', { diameterTop: 0.28, diameterBottom: 0.33, height: 0.15, tessellation: 8 }, this.scene);
    cap.position.y = 1.88;
    cap.parent = cond;
    cap.material = topi;

    // Waving right arm
    const waveArm = new TransformNode('condWaveArm', this.scene);
    waveArm.position.set(-0.30, 1.48, 0);
    waveArm.parent = cond;
    const armMesh = MeshBuilder.CreateBox('condArmMesh', { width: 0.14, height: 0.56, depth: 0.14 }, this.scene);
    armMesh.position.y = 0.24;
    armMesh.parent = waveArm;
    armMesh.material = vest;

    return { root: cond, waveArm };
  }

  public isMounted(): boolean {
    return this.mounted;
  }

  public distanceTo(pos: Vector3): number {
    return Vector3.Distance(this.root.position, pos);
  }

  public getExitPosition(): Vector3 {
    const side = new Vector3(Math.cos(this.root.rotation.y) * 2.8, 0, -Math.sin(this.root.rotation.y) * 2.8);
    const p = this.root.position.add(side);
    p.y = this.root.position.y;
    return p;
  }

  public setMounted(mount: boolean): void {
    this.mounted = mount;
    if (mount) {
      // Conductor steps inside the bus & passenger door closes!
      this.conductorRoot.position.set(0.68, 0.96, 3.65);
      this.conductorRoot.rotation.y = Math.PI;
      this.startDieselAudio();
    } else {
      // Conductor steps back outside the door waving passengers!
      this.conductorRoot.position.set(2.05, 0.0, 3.85);
      this.conductorRoot.rotation.y = Math.PI * 0.5;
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

  /**
   * Autonomous Driver (Guruji) mode: smoothly drives the Nepal Tourist Bus along the right lane
   * of the curved highway without player steering input, turning the steering wheel and braking
   * smoothly to a stop at the Destination Arrival Plaza.
   */
  public updateAutoDrive(dt: number, roadCenterX: (z: number) => number, destinationZ: number): BikeTelemetry {
    this.animTime += dt;
    const targetDoorZ = this.mounted ? 3.9 : 2.75;
    this.passengerDoor.position.z += (targetDoorZ - this.passengerDoor.position.z) * Math.min(1, dt * 6);
    this.conductorWaveArm.rotation.z = this.mounted ? 0.1 : 0.45 + Math.sin(this.animTime * 5.2) * 0.42;

    if (this.mounted) {
      const distLeft = destinationZ - this.root.position.z;
      const cruiseSpeed = distLeft > 55 ? 14.5 : distLeft > 6 ? Math.max(3.2, (distLeft / 55) * 14.5) : 0;

      if (this.speed < cruiseSpeed) this.speed = Math.min(cruiseSpeed, this.speed + 5.5 * dt);
      else this.speed = Math.max(cruiseSpeed, this.speed - 9.0 * dt);

      const lookAheadZ = Math.min(destinationZ + 5, this.root.position.z + 14);
      const laneTargetX = distLeft < 28 ? 0 : roadCenterX(lookAheadZ) + 3.0;
      const dx = laneTargetX - this.root.position.x;
      const dz = Math.max(2, lookAheadZ - this.root.position.z);
      const desiredYaw = Math.atan2(dx, dz);

      let yawDiff = desiredYaw - this.root.rotation.y;
      yawDiff = Math.atan2(Math.sin(yawDiff), Math.cos(yawDiff));
      const steerAmt = Math.max(-1, Math.min(1, yawDiff * 2.2));

      if (this.speed > 0.1) {
        this.root.rotation.y += yawDiff * Math.min(1, dt * 2.8);
        this.root.position.x += Math.sin(this.root.rotation.y) * this.speed * dt;
        this.root.position.z += Math.cos(this.root.rotation.y) * this.speed * dt;
        this.root.position.y = 0;
        this.fuel = Math.max(0, this.fuel - this.speed * dt * 0.0022);
      }

      this.bodyGroup.rotation.z += (-steerAmt * 0.045 - this.bodyGroup.rotation.z) * Math.min(1, dt * 6);
      this.frontLeftWheel.rotation.y = steerAmt * 0.42;
      this.frontRightWheel.rotation.y = steerAmt * 0.42;
      this.steeringWheel.rotation.y = -steerAmt * 1.4;

      const spin = (this.speed / 0.52) * dt;
      this.frontLeftWheel.getChildMeshes().forEach((m) => (m.rotation.x += spin));
      this.frontRightWheel.getChildMeshes().forEach((m) => (m.rotation.x += spin));
      this.rearWheels.forEach((w) => w.getChildMeshes().forEach((m) => (m.rotation.x += spin)));

      if (this.osc && this.gain && this.audioCtx) {
        const r = Math.min(1, this.speed / this.maxSpeed);
        this.osc.frequency.setTargetAtTime(34 + r * 52, this.audioCtx.currentTime, 0.1);
        this.gain.gain.setTargetAtTime(0.055 + r * 0.06, this.audioCtx.currentTime, 0.12);
      }
    }

    const speedKmh = Math.abs(this.speed) * 3.6;
    const gear = speedKmh < 2 ? 'P' : String(Math.min(6, Math.ceil(speedKmh / 12)));
    return {
      mounted: this.mounted,
      speedKmh,
      gear,
      fuelLiters: this.fuel,
      maxFuelLiters: this.maxFuel,
    };
  }

  public update(dt: number, throttle: number, steer: number, sampleGroundY: (x: number, z: number) => number): BikeTelemetry {
    this.animTime += dt;

    // Animate door (slides forward/open when parked, closes flush when riding)
    const targetDoorZ = this.mounted ? 3.9 : 2.75;
    this.passengerDoor.position.z += (targetDoorZ - this.passengerDoor.position.z) * Math.min(1, dt * 6);

    // Conductor waving animation when parked outside
    if (!this.mounted) {
      this.conductorWaveArm.rotation.z = 0.45 + Math.sin(this.animTime * 5.2) * 0.42;
    } else {
      this.conductorWaveArm.rotation.z = 0.1;
    }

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

      const targetRoll = -steer * 0.06 * steerAuth;
      this.bodyGroup.rotation.z += (targetRoll - this.bodyGroup.rotation.z) * Math.min(1, dt * 6);
      this.frontLeftWheel.rotation.y = steer * 0.45;
      this.frontRightWheel.rotation.y = steer * 0.45;
      this.steeringWheel.rotation.y = -steer * 1.4; // Driver's steering wheel turns visibly!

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

  private makePlateTexture(plate: string): DynamicTexture {
    const tex = new DynamicTexture('plateTex', { width: 256, height: 64 }, this.scene, false);
    const ctx = tex.getContext();
    ctx.fillStyle = '#b52c36'; // Authentic Nepal commercial bus red plate
    ctx.fillRect(0, 0, 256, 64);
    tex.drawText(plate, null, 44, 'bold 28px Segoe UI, sans-serif', '#ffffff', null, true);
    return tex;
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
