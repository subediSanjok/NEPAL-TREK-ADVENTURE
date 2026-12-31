import { AbstractEngine, Engine, Scene, Vector3, WebGPUEngine } from '@babylonjs/core';
import { GAME_CONFIG } from '../config/gameConfig';
import { ThirdPersonCamera } from '../camera/ThirdPersonCamera';
import type { ItineraryStop, NepalRoute } from '../data/nepalRoutes';
import { MissionSystem } from '../gameplay/MissionSystem';
import { PlayerController } from '../player/PlayerController';
import { LiveNavigationMap } from '../ui/LiveNavigationMap';
import { MainMenu } from '../ui/MainMenu';
import { MobileControls } from '../ui/MobileControls';
import { NepalWorldMap, type TripVehicleChoice } from '../ui/NepalWorldMap';
import { BusController } from '../vehicles/BusController';
import { MotorcycleController } from '../vehicles/MotorcycleController';
import { altitudeAtY, heightAt } from '../world/heightmap';
import { HimalayanWorld } from '../world/HimalayanWorld';
import { RealMapGround } from '../world/RealMapGround';

/**
 * Main Babylon.js controller supporting both:
 * 1) 3D Himalayan Mountain Valley exploration
 * 2) Real-Map Kathmandu/Nepal Road Trips (projecting actual OpenStreetMap/Satellite/Topo roads
 *    onto the 3D ground + live street-level GPS map) with realistic Himalayan 450 Bike and Nepal Tourist Bus.
 */
export class GameApp {
  private engine!: AbstractEngine;
  private scene!: Scene;
  private world!: HimalayanWorld;
  private realMapGround!: RealMapGround;
  private player!: PlayerController;
  private bike!: MotorcycleController;
  private bus!: BusController;
  private missions!: MissionSystem;
  private cameraRig!: ThirdPersonCamera;
  private menu!: MainMenu;
  private controls!: MobileControls;
  private nepalMap!: NepalWorldMap;
  private liveGps!: LiveNavigationMap;

  private vehicleNameEl = document.getElementById('vehicle-name')!;
  private isPlaying = false;
  private elapsed = 0;
  private stamina = 100;
  private activeRealStop: ItineraryStop | null = null;

  public async start(canvas: HTMLCanvasElement): Promise<void> {
    const { engine, label } = await this.createBestEngine(canvas);
    this.engine = engine;

    const dpr = Math.min(window.devicePixelRatio || 1, GAME_CONFIG.maxPixelRatio);
    this.engine.setHardwareScalingLevel(1 / dpr);

    this.scene = new Scene(this.engine);
    this.world = new HimalayanWorld(this.scene);
    this.realMapGround = new RealMapGround(this.scene);
    this.player = new PlayerController(this.scene);
    this.bike = new MotorcycleController(this.scene, (m) => this.world.addShadowCaster(m));
    this.bus = new BusController(this.scene, (m) => this.world.addShadowCaster(m));
    this.bus.setVisible(false);

    this.cameraRig = new ThirdPersonCamera(this.scene, canvas);

    this.controls = new MobileControls(() => {
      if (this.nepalMap.isVisible()) this.nepalMap.close();
      else this.openMenu();
    });
    this.missions = new MissionSystem(this.scene, (msg) => this.controls.showToast(msg));

    this.liveGps = new LiveNavigationMap((layer) => {
      this.realMapGround.setLayer(layer);
    });

    this.nepalMap = new NepalWorldMap((route, stop, vehicle) => {
      this.startRealMapTrip(route, stop, vehicle);
    });

    this.menu = new MainMenu(
      () => this.enterMountainValley(),
      () => this.nepalMap.open(),
    );
    this.menu.setRendererInfo(label);

    this.bindVehicleShortcuts();
    window.addEventListener('resize', () => this.engine.resize());

    this.engine.runRenderLoop(() => this.tick());
  }

  private bindVehicleShortcuts(): void {
    window.addEventListener('keydown', (e) => {
      if (!this.isPlaying || this.nepalMap.isVisible() || e.repeat) return;
      if (e.code === 'KeyB') this.switchToVehicle('bus');
      if (e.code === 'KeyK') this.switchToVehicle('bike');
      if (e.code === 'KeyH' && this.bus.isMounted()) this.bus.honkHorn();
    });

    document.getElementById('btn-switch-bike')!.addEventListener('click', () => this.switchToVehicle('bike'));
    document.getElementById('btn-switch-bus')!.addEventListener('click', () => this.switchToVehicle('bus'));
    document.getElementById('btn-bus-horn')!.addEventListener('click', () => this.bus.honkHorn());
  }

  /**
   * Starts a trip directly on the ACTUAL real road map of Kathmandu (or any chosen Nepal city)
   * with the chosen realistic Bus or Bike.
   */
  private startRealMapTrip(route: NepalRoute, stop: ItineraryStop, vehicle: TripVehicleChoice): void {
    this.activeRealStop = stop;
    this.menu.hide();
    this.world.setValleyVisible(false);
    this.realMapGround.activateAt(stop.lat, stop.lon, 'streets');
    this.liveGps.show(route);

    // Position both vehicles at origin (0, 0, 0) = exact GPS of Kathmandu / chosen stop
    this.bike.root.position.set(0, 0, 0);
    this.bike.root.rotation.y = 0;
    this.bus.root.position.set(0, 0, 0);
    this.bus.root.rotation.y = 0;

    this.isPlaying = true;
    this.cameraRig.setMenuMode(false);
    this.controls.setPlaying(true);
    this.switchToVehicle(vehicle);

    const vName = vehicle === 'bus' ? 'Nepal Tourist Deluxe Bus' : 'Himalayan 450 Motorcycle';
    this.controls.showToast(`Live Real-Road Map Loaded: ${stop.name} · Driving ${vName}`, 5.0);
  }

  private switchToVehicle(choice: TripVehicleChoice): void {
    const pos = this.bus.isMounted()
      ? this.bus.root.position.clone()
      : this.bike.isMounted()
        ? this.bike.root.position.clone()
        : this.player.root.position.clone();

    const groundY = this.realMapGround.isActive() ? 0 : heightAt(pos.x, pos.z);
    pos.y = groundY;

    if (choice === 'bus') {
      this.bike.setMounted(false);
      this.bike.setVisible(false);
      this.bus.setVisible(true);
      this.bus.root.position.copyFrom(pos);
      this.bus.setMounted(true);
      this.player.root.parent = this.bus.seatAnchor;
      this.player.root.position.set(0, -0.75, 0);
      this.vehicleNameEl.textContent = 'NEPAL TOURIST BUS';
      this.controls.showToast('Driving Nepal Tourist Bus · Press [H] for Horn · [K] for Bike', 3.0);
    } else {
      this.bus.setMounted(false);
      this.bus.setVisible(false);
      this.bike.setVisible(true);
      this.bike.root.position.copyFrom(pos);
      this.bike.setMounted(true);
      this.player.root.parent = this.bike.seatAnchor;
      this.player.root.position.set(0, -0.78, 0);
      this.vehicleNameEl.textContent = 'HIMALAYAN 450 BIKE';
      this.controls.showToast('Riding Himalayan 450 Bike · Press [B] for Tourist Bus', 3.0);
    }
  }

  private enterMountainValley(): void {
    this.activeRealStop = null;
    this.realMapGround.deactivate();
    this.liveGps.hide();
    this.world.setValleyVisible(true);
    this.bus.setMounted(false);
    this.bus.setVisible(false);
    this.bike.setVisible(true);
    this.isPlaying = true;
    this.cameraRig.setMenuMode(false);
    this.controls.setPlaying(true);
    this.controls.showToast('Press [M] anytime to open the Real Nepal Map & start a Kathmandu Bus or Bike trip!', 4.5);
  }

  private openMenu(): void {
    this.isPlaying = false;
    this.cameraRig.setMenuMode(true);
    this.controls.setPlaying(false);
    this.menu.show();
  }

  private tick(): void {
    const dt = Math.min(0.05, this.engine.getDeltaTime() / 1000);
    this.elapsed += dt;

    if (this.controls.consumeMapToggle()) {
      if (this.nepalMap.isVisible()) this.nepalMap.close();
      else this.nepalMap.open();
    }

    let speedRatio = 0;
    let focusPos = this.player.root.position;
    let prompt = '';
    let canRideToggle = false;

    if (this.isPlaying && !this.nepalMap.isVisible()) {
      if (this.controls.consumeCameraCycle()) {
        const mode = this.cameraRig.cycleStyle();
        this.controls.setCameraLabel(mode);
        this.controls.showToast(`Camera Style: ${mode}`, 1.8);
      }

      const moveInput = this.controls.readInput();
      const isRealMap = this.realMapGround.isActive();
      const groundSampler = isRealMap ? () => 0 : heightAt;

      const nearBike = !this.bus.isMounted() && this.bike.distanceTo(this.player.root.position) < 4.5;
      canRideToggle = this.bike.isMounted() || nearBike;

      if (this.controls.consumeInteract() && canRideToggle && !isRealMap) {
        this.toggleValleyBikeMount();
      }

      const activeTelemetry = this.bus.isMounted()
        ? this.bus.update(dt, moveInput.y, moveInput.x, groundSampler)
        : this.bike.update(dt, moveInput.y, moveInput.x, isRealMap ? groundSampler : undefined);

      if (this.bus.isMounted()) {
        focusPos = this.bus.root.position;
        speedRatio = Math.min(1, activeTelemetry.speedKmh / 75);
      } else if (this.bike.isMounted()) {
        focusPos = this.bike.root.position;
        speedRatio = Math.min(1, activeTelemetry.speedKmh / 85);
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

      if (isRealMap) {
        this.realMapGround.updateAroundPlayer(focusPos.x, focusPos.z);
        const gps = this.realMapGround.worldToLatLon(focusPos.x, focusPos.z);
        const vehHeading = this.bus.isMounted()
          ? ((this.bus.root.rotation.y * 180) / Math.PI + 360) % 360
          : ((this.bike.root.rotation.y * 180) / Math.PI + 360) % 360;
        this.liveGps.update(gps.lat, gps.lon, vehHeading, this.bus.isMounted() ? 'Tourist Bus' : 'Himalayan Bike');
      } else {
        this.missions.update(focusPos, this.bike.isMounted(), this.elapsed);
      }

      const activeMission = this.missions.getActiveMission();
      const mDist = !isRealMap && activeMission ? Vector3.Distance(focusPos, activeMission.target) : null;

      this.controls.updateHud(dt, {
        altitudeMeters: isRealMap && this.activeRealStop ? this.activeRealStop.elevationMeters : altitudeAtY(focusPos.y),
        stamina: this.stamina,
        level: this.missions.level,
        npr: this.missions.npr,
        headingDeg: this.cameraRig.getHeadingDegrees(),
        missionTitle: isRealMap && this.activeRealStop
          ? `Real Road Trip: ${this.activeRealStop.name.split('—')[0].trim()}`
          : (activeMission ? activeMission.title : 'All Valley Missions Complete!'),
        missionDistMeters: mDist,
        playerX: focusPos.x,
        playerZ: focusPos.z,
        missionX: !isRealMap && activeMission ? activeMission.target.x : null,
        missionZ: !isRealMap && activeMission ? activeMission.target.z : null,
        fps: this.engine.getFps(),
        prompt,
        canRideToggle,
        bike: activeTelemetry,
      });
    }

    this.world.update(this.elapsed);
    this.cameraRig.update(dt, focusPos, speedRatio);
    this.scene.render();
  }

  private toggleValleyBikeMount(): void {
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
      this.vehicleNameEl.textContent = 'HIMALAYAN 450 BIKE';
      this.controls.showToast('Riding Himalayan 450! W/S Throttle · A/D Steer · B Switch to Bus', 3.2);
    }
  }

  private async createBestEngine(canvas: HTMLCanvasElement): Promise<{ engine: AbstractEngine; label: string }> {
    try {
      if (await WebGPUEngine.IsSupportedAsync) {
        const webgpu = new WebGPUEngine(canvas, { antialias: true, adaptToDeviceRatio: true });
        await webgpu.initAsync();
        return { engine: webgpu, label: 'Renderer: WebGPU' };
      }
    } catch {
      // Fallback to WebGL
    }
    const webgl = new Engine(canvas, true, { preserveDrawingBuffer: false, stencil: true, powerPreference: 'high-performance' });
    return { engine: webgl, label: 'Renderer: WebGL' };
  }
}
