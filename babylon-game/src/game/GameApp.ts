import { AbstractEngine, Engine, Scene, Vector3, WebGPUEngine } from '@babylonjs/core';
import { GAME_CONFIG } from '../config/gameConfig';
import { ThirdPersonCamera } from '../camera/ThirdPersonCamera';
import { MissionSystem } from '../gameplay/MissionSystem';
import { PlayerController } from '../player/PlayerController';
import { MainMenu } from '../ui/MainMenu';
import { MobileControls } from '../ui/MobileControls';
import { NepalWorldMap } from '../ui/NepalWorldMap';
import { MotorcycleController } from '../vehicles/MotorcycleController';
import { altitudeAtY } from '../world/heightmap';
import { HimalayanWorld } from '../world/HimalayanWorld';

/**
 * Main Babylon.js Open-World Adventure controller:
 * PBR Himalayan valley, rideable Himalayan 450 motorcycle, 360° multi-view camera,
 * exploration missions, circular minimap, compass, and responsive desktop/mobile HUD.
 */
export class GameApp {
  private engine!: AbstractEngine;
  private scene!: Scene;
  private world!: HimalayanWorld;
  private player!: PlayerController;
  private bike!: MotorcycleController;
  private missions!: MissionSystem;
  private cameraRig!: ThirdPersonCamera;
  private menu!: MainMenu;
  private controls!: MobileControls;
  private nepalMap!: NepalWorldMap;

  private isPlaying = false;
  private elapsed = 0;
  private stamina = 100;

  public async start(canvas: HTMLCanvasElement): Promise<void> {
    const { engine, label } = await this.createBestEngine(canvas);
    this.engine = engine;

    const dpr = Math.min(window.devicePixelRatio || 1, GAME_CONFIG.maxPixelRatio);
    this.engine.setHardwareScalingLevel(1 / dpr);

    this.scene = new Scene(this.engine);
    this.world = new HimalayanWorld(this.scene);
    this.player = new PlayerController(this.scene);
    this.bike = new MotorcycleController(this.scene, (m) => this.world.addShadowCaster(m));
    this.cameraRig = new ThirdPersonCamera(this.scene, canvas);

    this.controls = new MobileControls(() => {
      if (this.nepalMap.isVisible()) this.nepalMap.close();
      else this.openMenu();
    });
    this.missions = new MissionSystem(this.scene, (msg) => this.controls.showToast(msg));
    this.nepalMap = new NepalWorldMap((route, stop) => {
      this.menu.hide();
      this.enterWorld();
      this.controls.showToast(`Expedition: ${route.title} — Starting at ${stop.name} (${stop.elevationMeters} m)`, 5.0);
    });
    this.menu = new MainMenu(
      () => this.enterWorld(),
      () => this.nepalMap.open(),
    );
    this.menu.setRendererInfo(label);

    window.addEventListener('resize', () => this.engine.resize());

    this.engine.runRenderLoop(() => {
      const dt = Math.min(0.05, this.engine.getDeltaTime() / 1000);
      this.elapsed += dt;

      let speedRatio = 0;
      let focusPos = this.player.root.position;
      let prompt = '';
      let canRideToggle = false;

      if (this.controls.consumeMapToggle()) {
        if (this.nepalMap.isVisible()) this.nepalMap.close();
        else this.nepalMap.open();
      }

      if (this.isPlaying && !this.nepalMap.isVisible()) {
        if (this.controls.consumeCameraCycle()) {
          const mode = this.cameraRig.cycleStyle();
          this.controls.setCameraLabel(mode);
          this.controls.showToast(`Camera Style: ${mode}`, 1.8);
        }

        const moveInput = this.controls.readInput();
        const nearBike = this.bike.distanceTo(this.player.root.position) < 4.5;
        canRideToggle = this.bike.isMounted() || nearBike;

        if (this.controls.consumeInteract() && canRideToggle) {
          this.toggleMotorcycleMount();
        }

        const bikeState = this.bike.update(dt, moveInput.y, moveInput.x);

        if (this.bike.isMounted()) {
          focusPos = this.bike.root.position;
          speedRatio = Math.min(1, bikeState.speedKmh / 85);
          this.stamina = Math.min(100, this.stamina + dt * 15);
          prompt = '';
        } else {
          const isMoving = Math.hypot(moveInput.x, moveInput.y) > 0.05;
          const canSprint = moveInput.sprint && this.stamina > 5;
          if (canSprint && isMoving) this.stamina = Math.max(0, this.stamina - dt * 16);
          else this.stamina = Math.min(100, this.stamina + dt * (isMoving ? 6 : 16));

          this.player.update(dt, { ...moveInput, sprint: canSprint }, this.cameraRig.getForwardDirection());
          focusPos = this.player.root.position;
          speedRatio = canSprint && isMoving ? 0.55 : 0;
          if (nearBike) prompt = '[E] Ride Himalayan 450 Motorcycle';
        }

        this.missions.update(focusPos, this.bike.isMounted(), this.elapsed);

        const activeMission = this.missions.getActiveMission();
        const mDist = activeMission ? Vector3.Distance(focusPos, activeMission.target) : null;

        this.controls.updateHud(dt, {
          altitudeMeters: altitudeAtY(focusPos.y),
          stamina: this.stamina,
          level: this.missions.level,
          npr: this.missions.npr,
          headingDeg: this.cameraRig.getHeadingDegrees(),
          missionTitle: activeMission ? activeMission.title : 'All Valley Missions Complete!',
          missionDistMeters: mDist,
          playerX: focusPos.x,
          playerZ: focusPos.z,
          missionX: activeMission ? activeMission.target.x : null,
          missionZ: activeMission ? activeMission.target.z : null,
          fps: this.engine.getFps(),
          prompt,
          canRideToggle,
          bike: bikeState,
        });
      }

      this.world.update(this.elapsed);
      this.cameraRig.update(dt, focusPos, speedRatio);
      this.scene.render();
    });
  }

  private toggleMotorcycleMount(): void {
    if (this.bike.isMounted()) {
      this.bike.setMounted(false);
      this.player.root.parent = null;
      this.player.root.position.copyFrom(this.bike.getDismountPosition());
      this.controls.showToast('Parked Himalayan 450 on kickstand.', 2.0);
    } else {
      this.bike.setMounted(true);
      this.player.root.parent = this.bike.seatAnchor;
      this.player.root.position.set(0, -0.78, 0);
      this.player.root.rotation.set(0, 0, 0);
      this.controls.showToast('Riding Himalayan 450! W/S Throttle · A/D Lean Steer · E Park', 3.2);
    }
  }

  private enterWorld(): void {
    this.isPlaying = true;
    this.cameraRig.setMenuMode(false);
    this.controls.setPlaying(true);
    this.controls.showToast('Explore freely! Find the golden Himalayan 450 motorcycle near the village.', 4.0);
  }

  private openMenu(): void {
    this.isPlaying = false;
    this.cameraRig.setMenuMode(true);
    this.controls.setPlaying(false);
    this.menu.show();
  }

  private async createBestEngine(canvas: HTMLCanvasElement): Promise<{ engine: AbstractEngine; label: string }> {
    try {
      if (await WebGPUEngine.IsSupportedAsync) {
        const webgpu = new WebGPUEngine(canvas, { antialias: true, adaptToDeviceRatio: true });
        await webgpu.initAsync();
        return { engine: webgpu, label: 'Renderer: WebGPU' };
      }
    } catch {
      // Fallback to WebGL baseline
    }

    const webgl = new Engine(canvas, true, { preserveDrawingBuffer: false, stencil: true, powerPreference: 'high-performance' });
    return { engine: webgl, label: 'Renderer: WebGL' };
  }
}
