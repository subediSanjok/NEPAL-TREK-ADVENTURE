import { ArcRotateCamera, Scene, Vector3 } from '@babylonjs/core';
import { GAME_CONFIG } from '../config/gameConfig';
import { heightAt } from '../world/heightmap';

export type CameraStyle = 'Follow' | 'Close' | 'Cinematic';
export type ViewPerspective = 'TPP' | 'FPP';

const STYLE_PRESETS: Record<CameraStyle, { radius: number; beta: number; fov: number; heightOffset: number }> = {
  Follow: { radius: 9.2, beta: 1.20, fov: 0.92, heightOffset: 1.75 },
  Close: { radius: 5.0, beta: 1.32, fov: 0.84, heightOffset: 1.85 },
  Cinematic: { radius: 15.5, beta: 1.12, fov: 1.02, heightOffset: 2.4 },
};

/**
 * Free 360° Action-Adventure Camera supporting mouse-drag orbit, wheel/pinch zoom,
 * 3 switchable camera styles [C], dynamic speed FOV, and terrain floor collision.
 */
export class ThirdPersonCamera {
  public readonly camera: ArcRotateCamera;
  private menuMode = true;
  private orbitAngle = 0.7;
  private style: CameraStyle = 'Follow';
  private perspective: ViewPerspective = 'TPP';

  constructor(scene: Scene, canvas: HTMLCanvasElement) {
    const vc = GAME_CONFIG.villageCenter;
    const initialTarget = new Vector3(vc.x, heightAt(vc.x, vc.z) + 4, vc.z);

    this.camera = new ArcRotateCamera('adventureCam', -Math.PI * 0.65, 1.16, 48, initialTarget, scene);
    this.camera.minZ = 0.3;
    this.camera.maxZ = 1000;
    this.camera.lowerRadiusLimit = 3.6;
    this.camera.upperRadiusLimit = 26;
    this.camera.lowerBetaLimit = 0.25;
    this.camera.upperBetaLimit = 1.50;
    this.camera.wheelPrecision = 24;
    this.camera.panningSensibility = 0;
    this.camera.inertia = 0.74;
    this.camera.attachControl(canvas, true);
  }

  public getStyle(): CameraStyle {
    return this.style;
  }

  public cycleStyle(): CameraStyle {
    const order: CameraStyle[] = ['Follow', 'Close', 'Cinematic'];
    this.style = order[(order.indexOf(this.style) + 1) % order.length];
    if (!this.menuMode) {
      const p = STYLE_PRESETS[this.style];
      this.camera.radius = p.radius;
      this.camera.beta = p.beta;
    }
    return this.style;
  }

  public setMenuMode(isMenu: boolean): void {
    this.menuMode = isMenu;
    if (isMenu) {
      this.camera.upperRadiusLimit = 85;
      this.camera.radius = 58;
      this.camera.beta = 1.10;
    } else {
      const p = STYLE_PRESETS[this.style];
      this.camera.upperRadiusLimit = 26;
      this.camera.radius = p.radius;
      this.camera.beta = p.beta;
    }
  }

  public getPerspective(): ViewPerspective {
    return this.perspective;
  }

  public togglePerspective(): ViewPerspective {
    this.perspective = this.perspective === 'TPP' ? 'FPP' : 'TPP';
    if (!this.menuMode) {
      if (this.perspective === 'FPP') {
        this.camera.lowerRadiusLimit = 0.05;
        this.camera.radius = 0.12;
        this.camera.beta = Math.PI * 0.5;
      } else {
        this.camera.lowerRadiusLimit = 3.6;
        const p = STYLE_PRESETS[this.style];
        this.camera.radius = p.radius;
        this.camera.beta = p.beta;
      }
    }
    return this.perspective;
  }

  public setPerspective(mode: ViewPerspective): void {
    if (this.perspective !== mode) this.togglePerspective();
  }

  public snapBehind(targetPos: Vector3, facingYawRad: number, radius = 9.5, beta = 1.24): void {
    this.menuMode = false;
    this.camera.upperRadiusLimit = 28;
    this.camera.alpha = -Math.PI * 0.5 - facingYawRad;
    if (this.perspective === 'FPP') {
      this.camera.lowerRadiusLimit = 0.05;
      this.camera.target.set(targetPos.x, targetPos.y + 2.25, targetPos.z);
      this.camera.radius = 0.12;
      this.camera.beta = Math.PI * 0.5;
    } else {
      this.camera.lowerRadiusLimit = 3.6;
      this.camera.target.set(targetPos.x, targetPos.y + 1.8, targetPos.z);
      this.camera.beta = beta;
      this.camera.radius = radius;
    }
  }

  public update(dt: number, targetPos: Vector3, speedRatio01 = 0, sampleGroundY?: (x: number, z: number) => number, fppEyeOffset?: Vector3): void {
    if (this.menuMode) {
      this.orbitAngle += dt * 0.07;
      const vc = GAME_CONFIG.villageCenter;
      this.camera.target.set(vc.x - 16, heightAt(vc.x, vc.z) + 6, vc.z);
      this.camera.alpha = this.orbitAngle;
      return;
    }

    if (this.perspective === 'FPP') {
      const eye = fppEyeOffset
        ? targetPos.add(fppEyeOffset)
        : new Vector3(targetPos.x, targetPos.y + 1.85, targetPos.z);
      Vector3.LerpToRef(this.camera.target, eye, Math.min(1, dt * 18), this.camera.target);
      this.camera.radius = 0.12;
      this.camera.fov = 1.05 + speedRatio01 * 0.08;
      return;
    }

    const preset = STYLE_PRESETS[this.style];
    const desiredTarget = new Vector3(targetPos.x, targetPos.y + preset.heightOffset, targetPos.z);
    Vector3.LerpToRef(this.camera.target, desiredTarget, Math.min(1, dt * 11), this.camera.target);

    const targetFov = preset.fov + speedRatio01 * 0.14;
    this.camera.fov += (targetFov - this.camera.fov) * Math.min(1, dt * 5);

    const pos = this.camera.position;
    const groundFn = sampleGroundY ?? heightAt;
    const minY = groundFn(pos.x, pos.z) + 1.1;
    if (pos.y < minY) {
      const minBeta = this.camera.lowerBetaLimit ?? 0.25;
      this.camera.beta = Math.max(minBeta, this.camera.beta - dt * 1.8);
    }
  }

  public getForwardDirection(): Vector3 {
    return this.camera.getForwardRay().direction;
  }

  public getHeadingDegrees(): number {
    const fwd = this.getForwardDirection();
    const rad = Math.atan2(fwd.x, fwd.z);
    return ((rad * 180) / Math.PI + 360) % 360;
  }
}
