import { ArcRotateCamera, Scene, Vector3 } from '@babylonjs/core';
import { GAME_CONFIG } from '../config/gameConfig';
import { heightAt } from '../world/heightmap';

/**
 * Smooth third-person orbit camera with mouse/touch drag, wheel/pinch zoom,
 * terrain floor clamping, and scenic Main Menu vista orbit mode.
 */
export class ThirdPersonCamera {
  public readonly camera: ArcRotateCamera;
  private menuMode = true;
  private orbitAngle = 0.6;

  constructor(scene: Scene, canvas: HTMLCanvasElement) {
    const vc = GAME_CONFIG.villageCenter;
    const initialTarget = new Vector3(vc.x, heightAt(vc.x, vc.z) + 4, vc.z);

    this.camera = new ArcRotateCamera('thirdPersonCam', -Math.PI * 0.65, 1.18, 10, initialTarget, scene);
    this.camera.minZ = 0.3;
    this.camera.maxZ = 900;
    this.camera.lowerRadiusLimit = 4;
    this.camera.upperRadiusLimit = 22;
    this.camera.lowerBetaLimit = 0.35;
    this.camera.upperBetaLimit = 1.48;
    this.camera.wheelPrecision = 24;
    this.camera.panningSensibility = 0; // Orbit only
    this.camera.inertia = 0.72;
    this.camera.attachControl(canvas, true);
  }

  public setMenuMode(isMenu: boolean): void {
    this.menuMode = isMenu;
    if (isMenu) {
      this.camera.upperRadiusLimit = 80;
      this.camera.radius = 52;
      this.camera.beta = 1.12;
    } else {
      this.camera.upperRadiusLimit = 22;
      this.camera.radius = 9.5;
      this.camera.beta = 1.18;
    }
  }

  public update(dt: number, playerPosition: Vector3): void {
    if (this.menuMode) {
      this.orbitAngle += dt * 0.08;
      const vc = GAME_CONFIG.villageCenter;
      this.camera.target.set(vc.x - 12, heightAt(vc.x, vc.z) + 6, vc.z);
      this.camera.alpha = this.orbitAngle;
      return;
    }

    const desiredTarget = new Vector3(playerPosition.x, playerPosition.y + 1.65, playerPosition.z);
    Vector3.LerpToRef(this.camera.target, desiredTarget, Math.min(1, dt * 10), this.camera.target);

    // Prevent camera from dipping below terrain surface
    const pos = this.camera.position;
    const minY = heightAt(pos.x, pos.z) + 1.1;
    if (pos.y < minY) {
      const minBeta = this.camera.lowerBetaLimit ?? 0.35;
      this.camera.beta = Math.max(minBeta, this.camera.beta - dt * 1.8);
    }
  }

  public getForwardDirection(): Vector3 {
    return this.camera.getForwardRay().direction;
  }
}
