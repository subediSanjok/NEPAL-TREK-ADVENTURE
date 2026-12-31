import { AbstractEngine, Engine, Scene, WebGPUEngine } from '@babylonjs/core';
import { GAME_CONFIG } from '../config/gameConfig';
import { ThirdPersonCamera } from '../camera/ThirdPersonCamera';
import { PlayerController } from '../player/PlayerController';
import { MainMenu } from '../ui/MainMenu';
import { MobileControls } from '../ui/MobileControls';
import { altitudeAtY } from '../world/heightmap';
import { HimalayanWorld } from '../world/HimalayanWorld';

/**
 * Main Babylon.js application controller using WebGL as baseline (with optional WebGPU when supported),
 * mobile-friendly hardware scaling, and clean modular subsystems.
 */
export class GameApp {
  private engine!: AbstractEngine;
  private scene!: Scene;
  private world!: HimalayanWorld;
  private player!: PlayerController;
  private cameraRig!: ThirdPersonCamera;
  private menu!: MainMenu;
  private controls!: MobileControls;
  private isPlaying = false;
  private elapsed = 0;
  private hudTimer = 0;

  public async start(canvas: HTMLCanvasElement): Promise<void> {
    const { engine, label } = await this.createBestEngine(canvas);
    this.engine = engine;

    // Mobile GPU optimization: cap pixel ratio
    const dpr = Math.min(window.devicePixelRatio || 1, GAME_CONFIG.maxPixelRatio);
    this.engine.setHardwareScalingLevel(1 / dpr);

    this.scene = new Scene(this.engine);
    this.world = new HimalayanWorld(this.scene);
    this.player = new PlayerController(this.scene);
    this.cameraRig = new ThirdPersonCamera(this.scene, canvas);

    this.controls = new MobileControls(() => this.openMenu());
    this.menu = new MainMenu(() => this.enterWorld());
    this.menu.setRendererInfo(label);

    window.addEventListener('resize', () => this.engine.resize());

    this.engine.runRenderLoop(() => {
      const dt = Math.min(0.05, this.engine.getDeltaTime() / 1000);
      this.elapsed += dt;

      if (this.isPlaying) {
        const moveInput = this.controls.readInput();
        this.player.update(dt, moveInput, this.cameraRig.getForwardDirection());
      }

      this.world.update(this.elapsed);
      this.cameraRig.update(dt, this.player.root.position);
      this.scene.render();

      this.hudTimer += dt;
      if (this.isPlaying && this.hudTimer >= 0.2) {
        this.hudTimer = 0;
        this.controls.updateHud(altitudeAtY(this.player.root.position.y), this.engine.getFps());
      }
    });
  }

  private enterWorld(): void {
    this.isPlaying = true;
    this.cameraRig.setMenuMode(false);
    this.controls.setPlaying(true);
  }

  private openMenu(): void {
    this.isPlaying = false;
    this.cameraRig.setMenuMode(true);
    this.controls.setPlaying(false);
    this.menu.show();
  }

  private async createBestEngine(canvas: HTMLCanvasElement): Promise<{ engine: AbstractEngine; label: string }> {
    // WebGL is the compatibility baseline; opt into WebGPU only when fully supported
    try {
      if (await WebGPUEngine.IsSupportedAsync) {
        const webgpu = new WebGPUEngine(canvas, { antialias: true, adaptToDeviceRatio: true });
        await webgpu.initAsync();
        return { engine: webgpu, label: 'Renderer: WebGPU' };
      }
    } catch {
      // Fall back cleanly to WebGL baseline
    }

    const webgl = new Engine(canvas, true, { preserveDrawingBuffer: false, stencil: true, powerPreference: 'high-performance' });
    return { engine: webgl, label: 'Renderer: WebGL' };
  }
}
