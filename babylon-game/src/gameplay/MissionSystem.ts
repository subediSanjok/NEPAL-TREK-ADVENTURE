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
  requiresMounted?: boolean;
}

export interface ServerMissionDef {
  id: string;
  title: string;
  rewardXp: number;
  rewardNpr: number;
  target: { x: number; z: number } | null;
  radius: number;
  requiresMounted: boolean;
}

export interface MissionClaimEvidence {
  x: number;
  z: number;
  mounted: boolean;
}

export interface MissionClaimResult {
  ok: boolean;
  message?: string;
}

export type MissionClaimHandler = (missionId: string, evidence: MissionClaimEvidence) => Promise<MissionClaimResult>;

/**
 * Open-world Himalayan exploration missions with glowing 3D waypoint beacons,
 * live distance tracking, XP, and NPR currency progression.
 * Rewards are granted by the backend reward server, never by this class.
 * level / xp / npr are read-only mirrors of the last server response.
 */
export class MissionSystem {
  public missions: MissionDef[];
  public level = 1;
  public xp = 0;
  public npr = 2500;

  private beaconMesh: Mesh;
  private onToast: (msg: string) => void;
  private onClaim?: MissionClaimHandler;
  private claimInFlight: string | null = null;
  private retryAt = 0;

  constructor(scene: Scene, onToast: (msg: string) => void, onClaim?: MissionClaimHandler) {
    this.onToast = onToast;
    this.onClaim = onClaim;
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
        requiresMounted: true,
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

  /** Replaces the mission list with server data (from /api/v1/game-config). */
  public applyServerMissions(defs: ServerMissionDef[] | undefined): void {
    if (!defs || defs.length === 0) return;
    const done = new Set(this.missions.filter((m) => m.completed).map((m) => m.id));
    this.missions = defs.map((d) => {
      const tx = d.target ? d.target.x : 0;
      const tz = d.target ? d.target.z : 0;
      return {
        id: d.id,
        title: d.title,
        description: d.requiresMounted
          ? 'Walk to the golden motorcycle near the village and press [E] to mount.'
          : 'Follow the marker on your mini-map to reach this place.',
        target: new Vector3(tx, heightAt(tx, tz), tz),
        radius: d.radius,
        rewardXp: d.rewardXp,
        rewardNpr: d.rewardNpr,
        completed: done.has(d.id),
        requiresMounted: d.requiresMounted,
      };
    });
    this.syncBeacon();
  }

  public getActiveMission(): MissionDef | null {
    return this.missions.find((m) => !m.completed) ?? null;
  }

  private async requestClaim(missionId: string, evidence: MissionClaimEvidence): Promise<void> {
    if (!this.onClaim || this.claimInFlight === missionId) return;
    if (Date.now() < this.retryAt) return;
    this.claimInFlight = missionId;
    try {
      const res = await this.onClaim(missionId, evidence);
      if (res.ok) {
        const mission = this.missions.find((m) => m.id === missionId && !m.completed);
        if (mission) {
          mission.completed = true;
          this.onToast(`Mission Complete: ${mission.title}! Reward saved on server.`);
          this.syncBeacon();
        }
      } else {
        if (res.message) this.onToast(res.message);
        this.retryAt = Date.now() + 15000;
      }
    } catch {
      this.retryAt = Date.now() + 5000;
    } finally {
      if (this.claimInFlight === missionId) this.claimInFlight = null;
    }
  }

  public update(playerPos: Vector3, isMounted: boolean, elapsed: number): void {
    const active = this.getActiveMission();
    if (!active) {
      this.beaconMesh.setEnabled(false);
      return;
    }

    this.beaconMesh.setEnabled(true);
    this.beaconMesh.rotation.y = elapsed * 1.2;

    const evidence: MissionClaimEvidence = { x: playerPos.x, z: playerPos.z, mounted: isMounted };

    if (active.requiresMounted) {
      if (isMounted) void this.requestClaim(active.id, evidence);
      return;
    }

    const dist = Math.hypot(playerPos.x - active.target.x, playerPos.z - active.target.z);
    if (dist <= active.radius) {
      void this.requestClaim(active.id, evidence);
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
