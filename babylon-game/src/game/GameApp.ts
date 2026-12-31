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
import { RealRoadCorridor } from '../world/RealRoadCorridor';

/**
 * Main Babylon.js controller with:
 * 1) 3D Himalayan Mountain Valley exploration
 * 2) Real 3D Kathmandu Bus Park & Highway Trip Mode:
 *    Walk up to the parked Nepal Tourist Bus or Himalayan 450 Bike, press [E] to board/ride,
 *    drive down the 3D Nepal highway synced with the live OpenStreetMap GPS panel,
 *    and arrive at the glowing Destination Welcome Gate!
 */
export class GameApp {
  private engine!: AbstractEngine;
  private scene!: Scene;
  private world!: HimalayanWorld;
  private roadCorridor!: RealRoadCorridor;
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
  private activeStartStop: ItineraryStop | null = null;
  private activeDestStop: ItineraryStop | null = null;
  private destinationReached = false;
  private halfwayAnnounced = false;

  public async start(canvas: HTMLCanvasElement): Promise<void> {
    const { engine, label } = await this.createBestEngine(canvas);
    this.engine = engine;

    const dpr = Math.min(window.devicePixelRatio || 1, GAME_CONFIG.maxPixelRatio);
    this.engine.setHardwareScalingLevel(1 / dpr);

    this.scene = new Scene(this.engine);
    this.world = new HimalayanWorld(this.scene);
    this.roadCorridor = new RealRoadCorridor(this.scene, (m) => this.world.addShadowCaster(m));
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
    this.liveGps = new LiveNavigationMap();

    this.nepalMap = new NepalWorldMap((route, stop, vehicle) => {
      this.startRealRoadTrip(route, stop, vehicle);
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
      if (e.code === 'KeyB') this.boardBus();
      if (e.code === 'KeyK') this.mountBike();
      if (e.code === 'KeyH' && this.bus.isMounted()) this.bus.honkHorn();
    });

    document.getElementById('btn-switch-bike')!.addEventListener('click', () => this.mountBike());
    document.getElementById('btn-switch-bus')!.addEventListener('click', () => this.boardBus());
    document.getElementById('btn-bus-horn')!.addEventListener('click', () => this.bus.honkHorn());
  }

  /**
   * Starts a real 3D road trip from Kathmandu (or selected stop) toward the next destination:
   * Spawns you ON FOOT at the 3D Kathmandu Departure Plaza with BOTH the Realistic Bus and Realistic Bike
   * parked in their glowing boarding bays right in front of you so you can walk up and enter/ride!
   */
  private startRealRoadTrip(route: NepalRoute, startStop: ItineraryStop, preferredVehicle: TripVehicleChoice): void {
    const startIdx = Math.max(0, route.stops.indexOf(startStop));
    const destStop = route.stops[Math.min(route.stops.length - 1, startIdx + 1)] ?? route.stops[route.stops.length - 1];

    this.activeStartStop = startStop;
    this.activeDestStop = destStop;
    this.destinationReached = false;
    this.halfwayAnnounced = false;
    const shortStart = startStop.name.split('—')[0].trim();
    const shortDest = destStop.name.split('—')[0].trim();
    this.bus.setDestinationSign(`${shortStart} — ${shortDest}`);

    this.menu.hide();
    this.world.setValleyVisible(false);
    this.roadCorridor.activate(startStop.lat, startStop.lon, destStop.lat, destStop.lon, destStop.name.split('—')[0].trim());
    this.liveGps.show(route);

    // Dismount both vehicles cleanly and park them at Kathmandu Departure Bays!
    this.bus.setMounted(false);
    this.bike.setMounted(false);
    this.bus.setVisible(true);
    this.bike.setVisible(true);

    // Bus parked in Bay #1 (Right), Bike parked in Bay #2 (Left), Player starts on foot right between them!
    this.bus.root.position.set(6.5, 0, 12);
    this.bus.root.rotation.y = 0;

    this.bike.root.position.set(-5.5, 0, 10);
    this.bike.root.rotation.y = 0;

    this.player.root.parent = null;
    this.player.root.position.set(0, 0, 2);
    this.player.root.rotation.y = 0;

    this.isPlaying = true;
    this.controls.setPlaying(true);

    // Eye-level third-person chase camera looking straight down the Kathmandu street at Bus & Bike!
    this.cameraRig.snapBehind(this.player.root.position, 0, 8.8, 1.28);

    const tip = preferredVehicle === 'bus'
      ? `Walk right to the Nepal Tourist Bus & press [E] to board (or press [B]), then drive north to ${destStop.name}!`
      : `Walk left to the Himalayan 450 Bike & press [E] to ride (or press [K]), then ride north to ${destStop.name}!`;
    this.controls.showToast(tip, 6.0);
  }

  private boardBus(): void {
    if (!this.roadCorridor.isActive()) return;
    if (this.bike.isMounted()) this.bike.setMounted(false);

    this.bus.setVisible(true);
    this.bus.setMounted(true);
    this.player.root.parent = this.bus.seatAnchor;
    this.player.root.position.set(0, -0.75, 0);
    this.player.root.rotation.set(0, 0, 0);
    this.vehicleNameEl.textContent = 'NEPAL TOURIST BUS';
    this.cameraRig.snapBehind(this.bus.root.position, this.bus.root.rotation.y, 16.5, 1.26);
    const destLabel = this.activeDestStop ? this.activeDestStop.name.split('—')[0].trim() : 'Pokhara';
    this.controls.showToast(`Conductor: "Namaste! Door closed — Guruji, let's depart for ${destLabel}!" ([H] Horn · [E] Exit)`, 4.8);
  }

  private mountBike(): void {
    if (this.bus.isMounted()) this.bus.setMounted(false);

    this.bike.setVisible(true);
    this.bike.setMounted(true);
    this.player.root.parent = this.bike.seatAnchor;
    this.player.root.position.set(0, -0.78, 0);
    this.player.root.rotation.set(0, 0, 0);
    this.vehicleNameEl.textContent = 'HIMALAYAN 450 BIKE';
    this.cameraRig.snapBehind(this.bike.root.position, this.bike.root.rotation.y, 9.8, 1.26);
    this.controls.showToast('Mounted Himalayan 450 Bike! W/S Throttle · A/D Lean Steer · [E] Park & Walk', 4.0);
  }

  private exitCurrentVehicle(): void {
    if (this.bus.isMounted()) {
      this.bus.setMounted(false);
      this.player.root.parent = null;
      this.player.root.position.copyFrom(this.bus.getExitPosition());
      this.cameraRig.snapBehind(this.player.root.position, this.bus.root.rotation.y, 8.5, 1.28);
      this.controls.showToast('Stepped off the Nepal Tourist Bus.', 2.5);
    } else if (this.bike.isMounted()) {
      this.bike.setMounted(false);
      this.player.root.parent = null;
      this.player.root.position.copyFrom(this.bike.getDismountPosition());
      this.cameraRig.snapBehind(this.player.root.position, this.bike.root.rotation.y, 8.5, 1.28);
      this.controls.showToast('Parked Himalayan 450 on kickstand.', 2.5);
    }
  }

  private enterMountainValley(): void {
    this.activeStartStop = null;
    this.activeDestStop = null;
    this.roadCorridor.deactivate();
    this.liveGps.hide();
    this.world.setValleyVisible(true);

    this.bus.setMounted(false);
    this.bus.setVisible(false);
    this.bike.setMounted(false);
    this.bike.setVisible(true);
    const bx = GAME_CONFIG.bikeSpawnPoint.x;
    const bz = GAME_CONFIG.bikeSpawnPoint.z;
    this.bike.root.position.set(bx, heightAt(bx, bz), bz);

    const sx = GAME_CONFIG.spawnPoint.x;
    const sz = GAME_CONFIG.spawnPoint.z;
    this.player.root.parent = null;
    this.player.root.position.set(sx, heightAt(sx, sz), sz);

    this.isPlaying = true;
    this.controls.setPlaying(true);
    this.cameraRig.snapBehind(this.player.root.position, 0, 9.5, 1.22);
    this.controls.showToast('Press [M] to open the Real Nepal Map & start a Kathmandu Bus/Bike road trip!', 4.5);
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

    const isRoadTrip = this.roadCorridor.isActive();
    const groundSampler = isRoadTrip ? () => 0 : heightAt;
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
      const onFoot = !this.bus.isMounted() && !this.bike.isMounted();
      const nearBus = isRoadTrip && onFoot && this.bus.distanceTo(this.player.root.position) < 6.5;
      const nearBike = onFoot && this.bike.distanceTo(this.player.root.position) < 4.5;
      canRideToggle = !onFoot || nearBus || nearBike;

      if (this.controls.consumeInteract() && canRideToggle) {
        if (!onFoot) this.exitCurrentVehicle();
        else if (nearBus) this.boardBus();
        else if (nearBike) this.mountBike();
      }

      const bikeTelemetry = this.bike.update(dt, moveInput.y, moveInput.x, isRoadTrip ? groundSampler : undefined);
      const busTelemetry = this.bus.update(dt, moveInput.y, moveInput.x, groundSampler);
      const activeTelemetry = this.bus.isMounted() ? busTelemetry : bikeTelemetry;

      if (this.bus.isMounted()) {
        focusPos = this.bus.root.position;
        speedRatio = Math.min(1, busTelemetry.speedKmh / 72);
      } else if (this.bike.isMounted()) {
        focusPos = this.bike.root.position;
        speedRatio = Math.min(1, bikeTelemetry.speedKmh / 85);
      } else {
        const isMoving = Math.hypot(moveInput.x, moveInput.y) > 0.05;
        const canSprint = moveInput.sprint && this.stamina > 5;
        if (canSprint && isMoving) this.stamina = Math.max(0, this.stamina - dt * 16);
        else this.stamina = Math.min(100, this.stamina + dt * (isMoving ? 6 : 16));

        this.player.update(dt, { ...moveInput, sprint: canSprint }, this.cameraRig.getForwardDirection(), isRoadTrip ? groundSampler : undefined);
        focusPos = this.player.root.position;
        speedRatio = canSprint && isMoving ? 0.55 : 0;

        if (nearBus) prompt = '[E] Board Nepal Tourist Bus';
        else if (nearBike) prompt = '[E] Ride Himalayan 450 Motorcycle';
      }

      if (isRoadTrip && this.activeStartStop && this.activeDestStop) {
        const gps = this.roadCorridor.worldToTripGps(focusPos.x, focusPos.z);
        const vehLabel = this.bus.isMounted() ? 'Tourist Bus' : this.bike.isMounted() ? 'Himalayan Bike' : 'On Foot';
        const vehHeading = this.bus.isMounted()
          ? ((this.bus.root.rotation.y * 180) / Math.PI + 360) % 360
          : this.bike.isMounted()
            ? ((this.bike.root.rotation.y * 180) / Math.PI + 360) % 360
            : this.cameraRig.getHeadingDegrees();
        this.liveGps.update(gps.lat, gps.lon, vehHeading, vehLabel);

        const distDest = this.roadCorridor.distanceToDestination(focusPos);
        if (!this.halfwayAnnounced && this.bus.isMounted() && gps.progress01 >= 0.48) {
          this.halfwayAnnounced = true;
          this.controls.showToast('Conductor: "Halfway to destination! Enjoy the Himalayan views ahead!"', 4.5);
        }
        if (!this.destinationReached && distDest < 18) {
          this.destinationReached = true;
          this.missions.npr += 1500;
          this.missions.xp += 350;
          const msg = this.bus.isMounted()
            ? `Conductor: "Welcome to ${this.activeDestStop.name}! Please collect your bags from the roof rack!" (+350 XP, +NPR 1,500)`
            : `DESTINATION REACHED: ${this.activeDestStop.name}! (+350 XP, +NPR 1,500) · Press [M] for next leg!`;
          this.controls.showToast(msg, 7.0);
        }

        const curAlt = Math.round(
          this.activeStartStop.elevationMeters + (this.activeDestStop.elevationMeters - this.activeStartStop.elevationMeters) * gps.progress01,
        );

        this.controls.updateHud(dt, {
          altitudeMeters: curAlt,
          stamina: this.stamina,
          level: this.missions.level,
          npr: this.missions.npr,
          headingDeg: this.cameraRig.getHeadingDegrees(),
          missionTitle: this.destinationReached
            ? `Arrived at ${this.activeDestStop.name.split('—')[0].trim()}!`
            : `Drive to ${this.activeDestStop.name.split('—')[0].trim()}`,
          missionDistMeters: this.destinationReached ? 0 : distDest,
          playerX: focusPos.x,
          playerZ: focusPos.z,
          missionX: null,
          missionZ: null,
          fps: this.engine.getFps(),
          prompt,
          canRideToggle,
          bike: activeTelemetry,
        });
      } else {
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
          bike: activeTelemetry,
        });
      }
    }

    this.world.update(this.elapsed);
    this.cameraRig.update(dt, focusPos, speedRatio, groundSampler);
    this.scene.render();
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
