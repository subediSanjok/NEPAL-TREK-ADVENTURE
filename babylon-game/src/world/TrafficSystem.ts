import {
  Color3,
  Mesh,
  MeshBuilder,
  PBRMaterial,
  Scene,
  StandardMaterial,
  TransformNode,
} from '@babylonjs/core';

interface TrafficCar {
  root: TransformNode;
  z: number;
  laneOffset: number; // negative = oncoming left lane, positive = same direction
  speed: number; // signed m/s along Z
}

/**
 * Spawns and animates realistic Nepali highway traffic (Tata Cargo Trucks, Mountain Jeeps,
 * Local Microbuses) along the 3D highway corridor so the road feels alive.
 */
export class TrafficSystem {
  public readonly root: TransformNode;
  private vehicles: TrafficCar[] = [];
  private active = false;

  constructor(private scene: Scene) {
    this.root = new TransformNode('highwayTrafficRoot', scene);
    this.buildTraffic();
    this.root.setEnabled(false);
  }

  public setActive(visible: boolean): void {
    this.active = visible;
    this.root.setEnabled(visible);
  }

  public update(dt: number, roadCenterX: (z: number) => number, maxZ: number): void {
    if (!this.active) return;

    for (const v of this.vehicles) {
      v.z += v.speed * dt;
      if (v.z < 50) v.z = maxZ - 35;
      if (v.z > maxZ - 30) v.z = 55;

      const x0 = roadCenterX(v.z) + v.laneOffset;
      const aheadZ = v.z + (v.speed >= 0 ? 3 : -3);
      const x1 = roadCenterX(aheadZ) + v.laneOffset;
      const yaw = Math.atan2(x1 - x0, aheadZ - v.z);

      v.root.position.set(x0, 0, v.z);
      v.root.rotation.y = yaw;
    }
  }

  private buildTraffic(): void {
    const truckOrange = this.pbr('tataTruckOrange', new Color3(0.88, 0.42, 0.12), 0.25, 0.35);
    const truckWood = this.pbr('tataTruckWood', new Color3(0.46, 0.28, 0.14), 0.05, 0.8);
    const jeepSilver = this.pbr('jeepSilver', new Color3(0.76, 0.78, 0.80), 0.55, 0.28);
    const microWhite = this.pbr('microWhite', new Color3(0.92, 0.92, 0.90), 0.2, 0.3);
    const tireMat = this.pbr('trafficTire', new Color3(0.08, 0.08, 0.09), 0.05, 0.9);
    const headMat = new StandardMaterial('trafficHead', this.scene);
    headMat.emissiveColor = new Color3(1.0, 0.95, 0.78);

    const spawns: { kind: 'truck' | 'jeep' | 'micro'; z: number; lane: number; speed: number }[] = [
      { kind: 'truck', z: 140, lane: -3.4, speed: -10.5 },
      { kind: 'jeep', z: 260, lane: -3.4, speed: -14.5 },
      { kind: 'micro', z: 390, lane: -3.4, speed: -12.5 },
      { kind: 'truck', z: 540, lane: -3.4, speed: -9.8 },
      { kind: 'jeep', z: 660, lane: -3.4, speed: -15.0 },
      { kind: 'micro', z: 210, lane: 3.4, speed: 9.5 },
      { kind: 'jeep', z: 480, lane: 3.4, speed: 11.2 },
    ];

    spawns.forEach((sp, i) => {
      const node = new TransformNode(`traffic_${sp.kind}_${i}`, this.scene);
      node.parent = this.root;

      const add = (m: Mesh, x: number, y: number, z: number, mat: PBRMaterial | StandardMaterial) => {
        m.position.set(x, y, z);
        m.parent = node;
        m.material = mat;
      };

      if (sp.kind === 'truck') {
        // Classic Nepali Tata Highway Cargo Truck
        add(MeshBuilder.CreateBox(`tcab_${i}`, { width: 2.2, height: 2.1, depth: 2.0 }, this.scene), 0, 1.55, 2.2, truckOrange);
        add(MeshBuilder.CreateBox(`tbed_${i}`, { width: 2.35, height: 2.0, depth: 4.8 }, this.scene), 0, 1.75, -1.3, truckWood);
        add(MeshBuilder.CreateBox(`thl_${i}`, { width: 1.8, height: 0.22, depth: 0.1 }, this.scene), 0, 0.95, 3.22, headMat);
        this.addSimpleWheels(node, 2.2, -2.2, 1.15, tireMat, i);
      } else if (sp.kind === 'jeep') {
        // Himalayan Scorpio/Bolero Mountain Jeep
        add(MeshBuilder.CreateBox(`jbody_${i}`, { width: 1.85, height: 1.25, depth: 4.2 }, this.scene), 0, 1.15, 0, jeepSilver);
        add(MeshBuilder.CreateBox(`jhl_${i}`, { width: 1.5, height: 0.2, depth: 0.1 }, this.scene), 0, 0.88, 2.12, headMat);
        this.addSimpleWheels(node, 1.35, -1.35, 0.92, tireMat, i);
      } else {
        // Local Nepali HiAce Microbus
        add(MeshBuilder.CreateBox(`mbody_${i}`, { width: 1.9, height: 1.85, depth: 5.0 }, this.scene), 0, 1.35, 0, microWhite);
        add(MeshBuilder.CreateBox(`mhl_${i}`, { width: 1.55, height: 0.22, depth: 0.1 }, this.scene), 0, 0.92, 2.52, headMat);
        this.addSimpleWheels(node, 1.6, -1.6, 0.94, tireMat, i);
      }

      this.vehicles.push({ root: node, z: sp.z, laneOffset: sp.lane, speed: sp.speed });
    });
  }

  private addSimpleWheels(parent: TransformNode, frontZ: number, rearZ: number, halfW: number, mat: PBRMaterial, idx: number): void {
    [
      [-halfW, frontZ],
      [halfW, frontZ],
      [-halfW, rearZ],
      [halfW, rearZ],
    ].forEach(([wx, wz], k) => {
      const w = MeshBuilder.CreateCylinder(`tw_${idx}_${k}`, { diameter: 0.82, height: 0.26, tessellation: 10 }, this.scene);
      w.rotation.z = Math.PI / 2;
      w.position.set(wx, 0.41, wz);
      w.parent = parent;
      w.material = mat;
    });
  }

  private pbr(name: string, color: Color3, metallic: number, roughness: number): PBRMaterial {
    const m = new PBRMaterial(name, this.scene);
    m.albedoColor = color;
    m.metallic = metallic;
    m.roughness = roughness;
    return m;
  }
}
