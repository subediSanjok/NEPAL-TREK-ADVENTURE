import { Color3, Mesh, MeshBuilder, Scene, StandardMaterial, Vector3 } from '@babylonjs/core';
import { GAME_CONFIG } from '../config/gameConfig';
import { heightAt } from '../world/heightmap';

export interface MissionDef {
  id: string;
  title: string;
  description: string;
  target: Vector3;
  radius: number;
  rewardXp: number;
  rewardNpr: number;
  completed: boolean;
}

/**
 * Open-world Himalayan exploration missions with glowing 3D waypoint beacons,
 * live distance tracking, XP, and NPR currency progression.
 */
export class MissionSystem {
  public readonly missions: MissionDef[];
  public level = 1;
  public xp = 0;
  public npr = 2500;

  private beaconMesh: Mesh;
  private onToast: (msg: string) => void;

  constructor(scene: Scene, onToast: (msg: string) => void) {
    this.onToast = onToast;
    const mkTarget = (pt: { x: number; z: number }) => new Vector3(pt.x, heightAt(pt.x, pt.z), pt.z);

    this.missions = [
      {
        id: 'mount_bike',
        title: 'Ride the Himalayan 450',
        description: 'Walk to the golden motorcycle near the village and press [E] to mount.',
        target: mkTarget(GAME_CONFIG.bikeSpawnPoint),
        radius: 6,
        rewardXp: 150,
        rewardNpr: 600,
        completed: false,
      },
      {
        id: 'lakeside_pier',
        title: 'Visit Phewa Lakeside Pier',
        description: 'Explore down to the wooden pier on the Himalayan lake shore.',
        target: mkTarget(GAME_CONFIG.lakesidePierPoint),
        radius: 12,
        rewardXp: 180,
        rewardNpr: 750,
        completed: false,
      },
      {
        id: 'highland_monastery',
        title: 'Climb to Highland Monastery',
        description: 'Follow the winding mountain road north up to the Monastery Overlook.',
        target: mkTarget(GAME_CONFIG.monasteryPoint),
        radius: 16,
        rewardXp: 280,
        rewardNpr: 1200,
        completed: false,
      },
      {
        id: 'summit_pass',
        title: 'Reach the Snow Ridge Pass',
        description: 'Ascend to the high-altitude Stupa overlooking the entire Himalayan valley.',
        target: mkTarget(GAME_CONFIG.summitPassPoint),
        radius: 18,
        rewardXp: 400,
        rewardNpr: 2000,
        completed: false,
      },
    ];

    this.beaconMesh = MeshBuilder.CreateCylinder('missionBeacon', { diameterTop: 0.4, diameterBottom: 1.4, height: 28, tessellation: 10 }, scene);
    const mat = new StandardMaterial('beaconMat', scene);
    mat.emissiveColor = new Color3(0.95, 0.75, 0.25);
    mat.alpha = 0.35;
    mat.disableLighting = true;
    this.beaconMesh.material = mat;
    this.syncBeacon();
  }

  public getActiveMission(): MissionDef | null {
    return this.missions.find((m) => !m.completed) ?? null;
  }

  public completeById(id: string): void {
    const m = this.missions.find((x) => x.id === id && !x.completed);
    if (!m) return;
    m.completed = true;
    this.npr += m.rewardNpr;
    this.xp += m.rewardXp;
    while (this.xp >= this.level * 300) {
      this.xp -= this.level * 300;
      this.level++;
    }
    this.onToast(`Mission Complete: ${m.title}! (+${m.rewardXp} XP, +NPR ${m.rewardNpr})`);
    this.syncBeacon();
  }

  public update(playerPos: Vector3, isMounted: boolean, elapsed: number): void {
    const active = this.getActiveMission();
    if (!active) {
      this.beaconMesh.setEnabled(false);
      return;
    }

    this.beaconMesh.setEnabled(true);
    this.beaconMesh.rotation.y = elapsed * 1.2;

    if (active.id === 'mount_bike') {
      if (isMounted) this.completeById('mount_bike');
      return;
    }

    const dist = Math.hypot(playerPos.x - active.target.x, playerPos.z - active.target.z);
    if (dist <= active.radius) {
      this.completeById(active.id);
    }
  }

  private syncBeacon(): void {
    const active = this.getActiveMission();
    if (!active) {
      this.beaconMesh.setEnabled(false);
      return;
    }
    this.beaconMesh.position.set(active.target.x, active.target.y + 14, active.target.z);
  }
}
