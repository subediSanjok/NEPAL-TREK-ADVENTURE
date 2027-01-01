import { AbstractEngine, Engine, Scene, Vector3, WebGPUEngine } from '@babylonjs/core';
import { BusMusicPlayer } from '../audio/BusMusicPlayer';
import { GAME_CONFIG } from '../config/gameConfig';
import { ThirdPersonCamera } from '../camera/ThirdPersonCamera';
import { NEPAL_ROUTES, type ItineraryStop, type NepalRoute } from '../data/nepalRoutes';
import { JOURNEY_PLACES, JourneySystem, type JourneyVehicleChoice } from '../gameplay/JourneySystem';
import { MissionSystem } from '../gameplay/MissionSystem';
import { PlayerController } from '../player/PlayerController';
import { PlayerDataService } from '../services/PlayerDataService';
import { LiveNavigationMap } from '../ui/LiveNavigationMap';
import { MainMenu } from '../ui/MainMenu';
import { applyUiConfig, loadGameConfig } from '../ui/UiConfig';
import { MobileControls } from '../ui/MobileControls';
import { NepalWorldMap, type TripVehicleChoice } from '../ui/NepalWorldMap';
import { BusController } from '../vehicles/BusController';
import { MotorcycleController } from '../vehicles/MotorcycleController';
import { altitudeAtY, heightAt } from '../world/heightmap';
import { HimalayanWorld } from '../world/HimalayanWorld';
import { HERITAGE_SITES } from '../world/KathmanduHeritage';
import { RealCity } from '../world/RealCity';
import { RealRoadCorridor } from '../world/RealRoadCorridor';
import { TrafficSystem } from '../world/TrafficSystem';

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
  private traffic!: TrafficSystem;
  private busMusic = new BusMusicPlayer();
  private cloudData = new PlayerDataService();
  private player!: PlayerController;
  private bike!: MotorcycleController;
  private bus!: BusController;
  private missions!: MissionSystem;
  private cameraRig!: ThirdPersonCamera;
  private menu!: MainMenu;
  private journey = new JourneySystem();
  private journeyOverlayEl = document.getElementById('journey-overlay')!;
  private controls!: MobileControls;

  // Kathmandu Valley free-roam exploration (heritage sites discovered in this browser)
  private discovered = new Set<string>();
  private readonly discoveredKey = 'nta_discovered_sites';
  private discoveryCardEl = document.getElementById('discovery-card')!;
  private discoveryNameEl = document.getElementById('discovery-name')!;
  private discoveryNepaliEl = document.getElementById('discovery-nepali')!;
  private discoveryInfoEl = document.getElementById('discovery-info')!;
  private discoveryTimer = 0;
  private explorerOverlayEl = document.getElementById('explorer-overlay')!;
  private explorerListEl = document.getElementById('explorer-list')!;
  private explorerProgressEl = document.getElementById('explorer-progress')!;
  private explorerCountEl = document.getElementById('explorer-count')!;

  // Hyperhoods-style city mode: real streets from OpenStreetMap around Kathmandu.
  private city!: RealCity;
  private cityActive = false;
  private cityToken = 0;
  private cityLoaderEl = document.getElementById('city-loader')!;
  private cityLoaderTitleEl = document.getElementById('city-loader-title')!;
  private cityLoaderFillEl = document.getElementById('city-loader-fill')!;
  private cityLoaderPctEl = document.getElementById('city-loader-pct')!;
  private nepalMap!: NepalWorldMap;
  private liveGps!: LiveNavigationMap;

  private vehicleNameEl = document.getElementById('vehicle-name')!;
  private busDeckEl = document.getElementById('bus-passenger-deck')!;
  private vehicleHintEl = document.getElementById('vehicle-hint')!;
  private fppBtnEl = document.getElementById('btn-fpp-tpp')!;
  private musicTitleEl = document.getElementById('music-track-title')!;
  private musicPlayBtn = document.getElementById('btn-music-play')!;
  private destSelectEl = document.getElementById('live-dest-select') as HTMLSelectElement;
  private isPlaying = false;
  private elapsed = 0;
  private stamina = 100;
  private activeStartStop: ItineraryStop | null = null;
  private activeDestStop: ItineraryStop | null = null;
  private destinationReached = false;
  private halfwayAnnounced = false;
  private activeTripId: string | null = null;

  public async start(canvas: HTMLCanvasElement): Promise<void> {
    const { engine, label } = await this.createBestEngine(canvas);
    this.engine = engine;

    const dpr = Math.min(window.devicePixelRatio || 1, GAME_CONFIG.maxPixelRatio);
    this.engine.setHardwareScalingLevel(1 / dpr);

    this.scene = new Scene(this.engine);
    this.world = new HimalayanWorld(this.scene);
    this.city = new RealCity(this.scene);
    this.roadCorridor = new RealRoadCorridor(this.scene, (m) => this.world.addShadowCaster(m));
    this.traffic = new TrafficSystem(this.scene);
    this.player = new PlayerController(this.scene);
    this.bike = new MotorcycleController(this.scene, (m) => this.world.addShadowCaster(m));
    this.bus = new BusController(this.scene, (m) => this.world.addShadowCaster(m));
    this.bus.setVisible(false);

    this.cameraRig = new ThirdPersonCamera(this.scene, canvas);

    this.controls = new MobileControls(() => {
      if (this.nepalMap.isVisible()) this.nepalMap.close();
      else this.openMenu();
    });
    this.missions = new MissionSystem(
      this.scene,
      (msg) => this.controls.showToast(msg),
      (missionId, evidence) => this.claimMissionReward(missionId, evidence),
    );
    this.liveGps = new LiveNavigationMap();

    this.nepalMap = new NepalWorldMap((route, startStop, destStop, vehicle) => {
      this.startRealRoadTrip(route, startStop, destStop, vehicle);
    });

    this.menu = new MainMenu(
      () => this.openJourneySelect(),
      () => this.nepalMap.open(),
      () => this.enterValleyFreeRoam(),
      () => void this.enterCityMode(),
    );
    this.menu.setRendererInfo(label);

    // Kathmandu Valley Explorer journal (free roam)
    document.getElementById('btn-explorer-journal')!.addEventListener('click', () => this.toggleExplorerJournal());
    document.getElementById('btn-explorer-close')!.addEventListener('click', () => this.toggleExplorerJournal(false));
    try {
      const saved: unknown = JSON.parse(localStorage.getItem(this.discoveredKey) ?? '[]');
      if (Array.isArray(saved)) {
        for (const id of saved) if (typeof id === 'string') this.discovered.add(id);
      }
    } catch {
      // Saved progress is optional.
    }
    this.renderExplorerJournal();

    // Journey start overlay: bike, bus or trek only.
    document.getElementById('btn-journey-bike')!.addEventListener('click', () => this.chooseJourney('bike'));
    document.getElementById('btn-journey-bus')!.addEventListener('click', () => this.chooseJourney('bus'));
    document.getElementById('btn-journey-trek')!.addEventListener('click', () => this.chooseJourney('trek'));

    // Dynamic data from the backend: UI theme, places, missions and rewards.
    void loadGameConfig().then((catalog) => {
      if (!catalog) return;
      applyUiConfig(catalog.ui);
      this.missions.applyServerMissions(catalog.missions);
    });

    this.bindVehicleShortcuts();
    this.bindSupabaseAuthUI();
    window.addEventListener('resize', () => this.engine.resize());

    this.engine.runRenderLoop(() => this.tick());
  }

  private bindSupabaseAuthUI(): void {
    const panel = document.getElementById('account-panel')!;
    const statusEl = document.getElementById('sb-status')!;
    const formEl = document.getElementById('sb-auth-form')!;
    const signedEl = document.getElementById('sb-signed-in')!;
    const userLbl = document.getElementById('sb-user-lbl')!;
    const emailEl = document.getElementById('sb-email') as HTMLInputElement;
    const passEl = document.getElementById('sb-pass') as HTMLInputElement;

    document.getElementById('btn-account-toggle')!.addEventListener('click', () => {
      panel.classList.toggle('hidden');
      refreshStatus();
    });

    const refreshStatus = (msg?: string) => {
      if (!this.cloudData.isConfigured()) {
        statusEl.textContent = 'Cloud Save: paste VITE_SUPABASE_ANON_KEY in babylon-game/.env';
        formEl.classList.add('hidden');
        signedEl.classList.add('hidden');
        return;
      }
      if (this.cloudData.isSignedIn()) {
        statusEl.textContent = msg ?? 'Cloud Save Connected · Progress saved on server';
        userLbl.textContent = this.cloudData.getEmail() ?? 'Signed In';
        formEl.classList.add('hidden');
        signedEl.classList.remove('hidden');
      } else {
        statusEl.textContent = msg ?? 'Sign in to save XP, NPR & Trips on the server';
        formEl.classList.remove('hidden');
        signedEl.classList.add('hidden');
      }
    };

    void this.cloudData.restoreSession().then((profile) => {
      this.applyCloudProfile(profile);
      refreshStatus();
    });

    document.getElementById('btn-sb-signin')!.addEventListener('click', async () => {
      const res = await this.cloudData.signIn(emailEl.value.trim(), passEl.value);
      this.applyCloudProfile(res.profile);
      refreshStatus(res.message);
    });

    document.getElementById('btn-sb-signup')!.addEventListener('click', async () => {
      const res = await this.cloudData.signUp(emailEl.value.trim(), passEl.value, emailEl.value.split('@')[0] || 'Trekker');
      this.applyCloudProfile(res.profile);
      refreshStatus(res.message);
    });

    document.getElementById('btn-sb-signout')!.addEventListener('click', async () => {
      await this.cloudData.signOut();
      refreshStatus('Signed out · Playing as Guest');
    });
  }

  private applyCloudProfile(profile: { level: number; xp: number; npr_balance: number } | null | undefined): void {
    if (!profile) return;
    this.missions.level = profile.level;
    this.missions.xp = profile.xp;
    this.missions.npr = profile.npr_balance;
  }

  private async claimMissionReward(missionId: string, evidence: { x: number; z: number; mounted: boolean }): Promise<{ ok: boolean; message?: string }> {
    if (!this.cloudData.isSignedIn()) {
      return { ok: false, message: 'Sign in to Cloud Save to earn XP and NPR.' };
    }
    try {
      const res = await this.cloudData.rewards.claimMission(missionId, evidence);
      this.applyCloudProfile(res.profile);
      return { ok: true };
    } catch (err) {
      return { ok: false, message: err instanceof Error ? err.message : 'Reward claim failed.' };
    }
  }

  private async beginServerTrip(fromPlace: string): Promise<void> {
    if (!this.cloudData.isSignedIn()) return;
    try {
      const res = await this.cloudData.rewards.startTrip(fromPlace);
      this.activeTripId = res.trip.id;
    } catch (err) {
      const msg = err instanceof Error ? err.message : 'Cloud trip sync failed.';
      this.controls.showToast(`Cloud trip sync failed: ${msg}`, 4.0);
    }
  }

  private async finishServerTrip(vehicle: 'bike' | 'bus' | 'trek'): Promise<void> {
    if (!this.activeDestStop) return;
    const destName = this.activeDestStop.name.split('—')[0].trim();
    if (!this.cloudData.isSignedIn()) {
      this.controls.showToast(`You arrived at ${destName}. Sign in to Cloud Save to earn XP and NPR.`, 6.0);
      return;
    }
    const tripId = this.activeTripId;
    this.activeTripId = null;
    if (!tripId) {
      this.controls.showToast(`You arrived at ${destName}, but the server did not record this trip. Start again to earn rewards.`, 6.0);
      return;
    }
    try {
      const res = await this.cloudData.rewards.completeTrip(tripId, destName, vehicle);
      this.applyCloudProfile(res.profile);
      const rewardText = `(+${res.rewardXp} XP, +NPR ${res.rewardNpr.toLocaleString('en-US')})`;
      const msg = this.bus.isMounted()
        ? `Conductor: "Welcome to ${destName}! Please collect your bags from the roof rack!" ${rewardText}`
        : `DESTINATION REACHED: ${destName}! ${rewardText} · Press [M] for next leg!`;
      this.controls.showToast(msg, 7.0);
    } catch (err) {
      const msg = err instanceof Error ? err.message : 'Reward not saved.';
      this.controls.showToast(`Reward not saved: ${msg}`, 6.0);
    }
  }

  private bindVehicleShortcuts(): void {
    window.addEventListener('keydown', (e) => {
      if (!this.isPlaying || this.nepalMap.isVisible() || e.repeat) return;
      if (e.code === 'KeyB') this.boardBus();
      if (e.code === 'KeyK') this.mountBike();
      if (e.code === 'KeyV') this.toggleFppTpp();
      if (e.code === 'KeyH' && this.bus.isMounted()) this.bus.honkHorn();
    });

    this.fppBtnEl.addEventListener('click', () => this.toggleFppTpp());
    document.getElementById('btn-switch-bike')!.addEventListener('click', () => this.mountBike());
    document.getElementById('btn-switch-bus')!.addEventListener('click', () => this.boardBus());
    document.getElementById('btn-bus-horn')!.addEventListener('click', () => this.bus.honkHorn());

    // In-Bus Music Player controls
    const syncMusicUI = () => {
      this.musicTitleEl.textContent = this.busMusic.getTrackLabel();
      this.musicPlayBtn.textContent = this.busMusic.getIsPlaying() ? '⏸ Pause' : '▶ Play';
    };
    this.musicPlayBtn.addEventListener('click', () => {
      this.busMusic.togglePlay();
      syncMusicUI();
    });
    document.getElementById('btn-music-next')!.addEventListener('click', () => {
      this.busMusic.nextTrack();
      syncMusicUI();
    });
    document.getElementById('btn-music-prev')!.addEventListener('click', () => {
      this.busMusic.prevTrack();
      syncMusicUI();
    });
    document.getElementById('music-vol')!.addEventListener('input', (e) => {
      this.busMusic.setVolume(Number((e.target as HTMLInputElement).value));
    });
    document.getElementById('input-custom-audio')!.addEventListener('change', (e) => {
      const file = (e.target as HTMLInputElement).files?.[0];
      if (file) {
        this.busMusic.loadCustomFile(file);
        syncMusicUI();
        this.controls.showToast(`Now playing in bus: ${file.name}`, 3.0);
      }
    });

    // Live Destination Change While Travelling!
    const DEST_PRESETS: Record<string, { name: string; lat: number; lon: number; elev: number }> = {
      pokhara: { name: 'Pokhara Lakeside', lat: 28.2096, lon: 83.9856, elev: 822 },
      ghandruk: { name: 'Ghandruk Village', lat: 28.3767, lon: 83.8092, elev: 1940 },
      namche: { name: 'Namche Bazaar', lat: 27.8069, lon: 86.7140, elev: 3440 },
      jomsom: { name: 'Jomsom Mustang', lat: 28.7806, lon: 83.7231, elev: 2743 },
      lomanthang: { name: 'Lo Manthang', lat: 29.1833, lon: 83.9583, elev: 3840 },
    };
    this.destSelectEl.addEventListener('change', () => {
      const chosen = DEST_PRESETS[this.destSelectEl.value];
      if (!chosen || !this.activeStartStop) return;
      this.activeDestStop = {
        ...this.activeStartStop,
        name: chosen.name,
        lat: chosen.lat,
        lon: chosen.lon,
        elevationMeters: chosen.elev,
      };
      this.destinationReached = false;
      this.halfwayAnnounced = false;
      const startShort = this.activeStartStop.name.split('—')[0].trim();
      this.bus.setDestinationSign(`${startShort} — ${chosen.name}`);
      this.roadCorridor.activate(this.activeStartStop.lat, this.activeStartStop.lon, chosen.lat, chosen.lon, chosen.name);
      if (this.bus.root.position.z > this.roadCorridor.destinationZ - 60) {
        this.bus.root.position.set(3, 0, 20);
      }
      this.controls.showToast(`Destination updated to ${chosen.name}! Guruji is driving you there.`, 4.0);
    });
  }

  private toggleFppTpp(): void {
    const mode = this.cameraRig.togglePerspective();
    this.fppBtnEl.textContent = `${mode} [V]`;
    this.controls.showToast(mode === 'FPP' ? 'First-Person View (FPP) — Drag mouse to look around' : 'Third-Person View (TPP)', 2.2);
  }

  // ---------- City Mode: real streets in 3D (Hyperhoods-style) ----------

  /** Turns the real-city layer on or off and keeps the body class in sync. */
  private setCityMode(active: boolean): void {
    if (this.cityActive === active) return;
    this.cityActive = active;
    if (this.city) this.city.setActive(active);
    document.body.classList.toggle('city-active', active);
  }

  private setCityLoader(show: boolean, title: string, pct: number): void {
    this.cityLoaderEl.classList.toggle('hidden', !show);
    if (title) this.cityLoaderTitleEl.textContent = title;
    const clamped = Math.max(0, Math.min(100, Math.round(pct)));
    this.cityLoaderFillEl.style.width = `${clamped}%`;
    this.cityLoaderPctEl.textContent = `${clamped}%`;
  }

  /**
   * City Mode: load real streets and buildings for Thapathali, Kathmandu
   * (27.70170, 85.32056) from OpenStreetMap and let the player walk / ride there.
   */
  private async enterCityMode(): Promise<void> {
    const token = ++this.cityToken;
    this.menu.hide();
    this.journeyOverlayEl.classList.add('hidden');
    this.explorerOverlayEl.classList.add('hidden');
    this.journey.reset();

    this.isPlaying = false;
    this.controls.setPlaying(false);
    this.activeStartStop = null;
    this.activeDestStop = null;
    this.activeTripId = null;
    this.destinationReached = false;
    this.halfwayAnnounced = false;
    this.roadCorridor.deactivate();
    this.traffic.setActive(false);
    this.busMusic.pause();
    this.busDeckEl.classList.add('hidden');
    this.liveGps.hide();
    this.world.setValleyVisible(false);
    this.bus.setMounted(false);
    this.bus.setVisible(false);
    this.bike.setMounted(false);
    this.bike.setVisible(false);
    this.player.root.parent = null;

    this.setCityMode(true);
    this.setCityLoader(true, 'Building Kathmandu…', 0);

    try {
      const result = await this.city.build(27.7017, 85.32056, 320, (pct, label) => {
        if (token !== this.cityToken) return;
        this.setCityLoader(true, `Building ${label}…`, pct);
      });
      if (token !== this.cityToken) return;

      const sp = this.city.getSpawnPoint();
      this.player.root.parent = null;
      this.player.root.position.set(sp.x, 0, sp.z);
      this.player.root.rotation.y = sp.yaw;
      this.bike.root.position.set(sp.x + 4, 0, sp.z + 2);
      this.bike.root.rotation.y = 0;
      this.bike.setVisible(true);

      this.isPlaying = true;
      this.controls.setPlaying(true);
      this.cameraRig.snapBehind(this.player.root.position, sp.yaw, 9.0, 1.22);
      this.setCityLoader(false, '', 0);
      const src = result.source === 'map' ? 'real map' : 'offline streets';
      this.controls.showToast(
        `Real Kathmandu is ready (${src})! ${result.roads} streets and ${result.buildings} buildings around ${result.place}. Walk or press [E] near the bike to ride.`,
        6.0,
      );
    } catch {
      if (token !== this.cityToken) return;
      this.setCityLoader(false, '', 0);
      this.controls.showToast('Could not build the city map. Check your internet connection and try again.', 5.0);
    }
  }

  // ---------- Kathmandu Valley free roam (Gauley-style exploration) ----------

  /** Free roam in the Himalayan valley. Walk to heritage sites to discover them. */
  private enterValleyFreeRoam(): void {
    this.cityToken++;
    this.setCityMode(false);
    this.setCityLoader(false, '', 0);
    this.journey.reset();
    this.journeyOverlayEl.classList.add('hidden');
    this.activeStartStop = null;
    this.activeDestStop = null;
    this.activeTripId = null;
    this.destinationReached = false;
    this.halfwayAnnounced = false;

    this.roadCorridor.deactivate();
    this.traffic.setActive(false);
    this.busMusic.pause();
    this.busDeckEl.classList.add('hidden');
    this.liveGps.hide();
    this.world.setValleyVisible(true);

    this.bus.setMounted(false);
    this.bus.setVisible(false);
    this.bike.setMounted(false);
    this.bike.setVisible(true);
    const bx = GAME_CONFIG.bikeSpawnPoint.x;
    const bz = GAME_CONFIG.bikeSpawnPoint.z;
    this.bike.root.position.set(bx, heightAt(bx, bz), bz);
    this.bike.root.rotation.y = 0;

    // Start in the open field north of the village, facing Durbar Square pagoda.
    const vc = GAME_CONFIG.villageCenter;
    const sx = vc.x - 2;
    const sz = vc.z + 36;
    this.player.root.parent = null;
    this.player.root.position.set(sx, heightAt(sx, sz), sz);
    this.player.root.rotation.y = Math.PI;

    this.isPlaying = true;
    this.controls.setPlaying(true);
    this.cameraRig.snapBehind(this.player.root.position, Math.PI, 9.5, 1.22);
    this.controls.showToast(
      `Explore Kathmandu Valley! Walk to a golden lantern to discover a heritage site. (${this.discovered.size}/${HERITAGE_SITES.length} found)`,
      5.5,
    );
  }

  private toggleExplorerJournal(force?: boolean): void {
    const show = force ?? this.explorerOverlayEl.classList.contains('hidden');
    if (show) this.renderExplorerJournal();
    this.explorerOverlayEl.classList.toggle('hidden', !show);
  }

  private renderExplorerJournal(): void {
    const total = HERITAGE_SITES.length;
    const found = HERITAGE_SITES.filter((s) => this.discovered.has(s.id)).length;
    this.explorerProgressEl.textContent = `${found} of ${total} heritage sites discovered`;
    this.explorerCountEl.textContent = `${found}/${total}`;
    this.explorerListEl.innerHTML = '';
    for (const site of HERITAGE_SITES) {
      const known = this.discovered.has(site.id);
      const item = document.createElement('div');
      item.className = known ? 'explorer-item found' : 'explorer-item';
      const badge = document.createElement('span');
      badge.className = 'explorer-item-badge';
      badge.textContent = known ? '✓' : '?';
      const body = document.createElement('div');
      body.className = 'explorer-item-body';
      const title = document.createElement('div');
      title.className = 'explorer-item-title';
      title.textContent = known ? site.name : 'Undiscovered site';
      const sub = document.createElement('div');
      sub.className = 'explorer-item-sub';
      sub.textContent = known
        ? `${site.nepali} — ${site.info}`
        : 'Walk near this place in the valley to discover it.';
      body.append(title, sub);
      item.append(badge, body);
      this.explorerListEl.append(item);
    }
  }

  private updateHeritageDiscovery(pos: Vector3): void {
    for (const site of HERITAGE_SITES) {
      if (this.discovered.has(site.id)) continue;
      if (Math.hypot(pos.x - site.x, pos.z - site.z) > site.radius) continue;

      this.discovered.add(site.id);
      try {
        localStorage.setItem(this.discoveredKey, JSON.stringify([...this.discovered]));
      } catch {
        // Saved progress is optional.
      }
      this.renderExplorerJournal();

      this.discoveryNameEl.textContent = site.name;
      this.discoveryNepaliEl.textContent = site.nepali;
      this.discoveryInfoEl.textContent = site.info;
      this.discoveryCardEl.classList.remove('hidden');
      this.discoveryTimer = 6;
      this.controls.showToast(`Heritage discovered: ${site.name}!`, 4.0);
    }
  }

  // ---------- journey phases (start -> vehicle -> trek -> arrival) ----------

  /** The main menu PLAY button opens the journey start overlay. */
  private openJourneySelect(): void {
    this.cityToken++;
    this.setCityMode(false);
    this.setCityLoader(false, '', 0);
    this.isPlaying = false;
    this.controls.setPlaying(false);
    this.journey.reset();
    this.journeyOverlayEl.classList.remove('hidden');
  }

  /** The player picked a bike, a bus or "trek only" in the journey overlay. */
  private chooseJourney(choice: JourneyVehicleChoice): void {
    this.journeyOverlayEl.classList.add('hidden');

    if (choice === 'trek') {
      // Trek only: no vehicle. Walk from Kathmandu (Thamel) to Ghandruk Village.
      this.journey.beginTrek('trek');
      this.enterValleyTrekLeg(JOURNEY_PLACES.start);
      this.controls.showPhaseCard(
        'PHASE 3 OF 4 · TREKKING',
        'No vehicle this time. Walk to Ghandruk Village at your own pace.',
        4.5,
      );
      return;
    }

    this.journey.beginVehicle(choice);
    this.startVehicleLeg(choice);
  }

  /** Phase 2: vehicle road trip from Kathmandu (Thamel) to Nayapul Trailhead. */
  private startVehicleLeg(choice: 'bike' | 'bus'): void {
    const baseRoute = NEPAL_ROUTES[0];
    const startStop: ItineraryStop = {
      day: 1,
      name: JOURNEY_PLACES.start,
      lat: 27.7172,
      lon: 85.324,
      elevationMeters: 1400,
      mode: 'Motorcycle',
      distanceKm: 0,
      durationHours: 'Start',
      highlights: 'Start of the journey at Kathmandu (Thamel).',
    };
    const trailheadStop: ItineraryStop = {
      day: 2,
      name: JOURNEY_PLACES.trailhead,
      lat: 28.3489,
      lon: 83.7438,
      elevationMeters: 1540,
      mode: 'Motorcycle',
      distanceKm: 200,
      durationHours: 'Road end',
      highlights: 'The road ends here. Park the vehicle and continue on foot.',
    };
    const journeyRoute: NepalRoute = {
      ...baseRoute,
      id: 'journey-kathmandu-nayapul',
      title: 'Journey · Kathmandu to Nayapul Trailhead',
      summary: 'Ride from Kathmandu (Thamel) to Nayapul Trailhead. The road ends there.',
      stops: [startStop, trailheadStop],
    };
    this.startRealRoadTrip(journeyRoute, startStop, trailheadStop, choice);
    this.controls.showPhaseCard(
      'PHASE 2 OF 4 · VEHICLE',
      choice === 'bike'
        ? 'Ride the Himalayan 450 to Nayapul Trailhead. The road ends there.'
        : 'Guruji drives the tourist bus to Nayapul Trailhead. The road ends there.',
      4.5,
    );
  }

  private journeyVillageStop(): ItineraryStop {
    return {
      day: 3,
      name: JOURNEY_PLACES.village,
      lat: 28.3767,
      lon: 83.8092,
      elevationMeters: 1940,
      mode: 'Trek',
      distanceKm: 0,
      durationHours: '',
      highlights: 'Ghandruk Gurung village.',
    };
  }

  /** A walkable start point in the valley, south of Ghandruk village (the trailhead). */
  private journeyTrailheadValleyPoint(): { x: number; z: number } {
    return { x: GAME_CONFIG.villageCenter.x + 2, z: GAME_CONFIG.villageCenter.z + 68 };
  }

  /** The vehicle leg ended at the road end. Switch to the valley and start the trek phase. */
  private onRoadTripArrived(): void {
    if (this.journey.phase !== 'vehicle') {
      // Normal trip from the Nepal map (not a journey): keep the old behaviour.
      const vehType = this.bus.isMounted() ? 'bus' : this.bike.isMounted() ? 'bike' : 'trek';
      void this.finishServerTrip(vehType);
      return;
    }

    const vehType = this.bus.isMounted() ? 'bus' : this.bike.isMounted() ? 'bike' : 'trek';
    void this.finishServerTrip(vehType);
    this.controls.showPhaseCard(
      'PHASE 2 DONE · ROAD ENDS AT NAYAPUL TRAILHEAD',
      'Park the vehicle here. From this point the journey goes on foot to Ghandruk Village.',
      4.5,
    );
    this.journey.beginTrek();
    this.enterValleyTrekLeg(JOURNEY_PLACES.trailhead);
  }

  /** Phase 3: walk on foot in the valley. The vehicle stays parked at the trailhead. */
  private enterValleyTrekLeg(fromPlace: string): void {
    this.cityToken++;
    this.setCityMode(false);
    this.setCityLoader(false, '', 0);
    this.activeStartStop = null;
    this.activeDestStop = this.journeyVillageStop();
    this.activeTripId = null;
    this.destinationReached = false;
    this.halfwayAnnounced = false;

    this.roadCorridor.deactivate();
    this.traffic.setActive(false);
    this.busMusic.pause();
    this.busDeckEl.classList.add('hidden');
    this.liveGps.hide();
    this.world.setValleyVisible(true);

    this.bus.setMounted(false);
    this.bus.setVisible(false);
    this.bike.setMounted(false);
    this.bike.setVisible(false); // the vehicle stays parked at Nayapul Trailhead

    const start = this.journeyTrailheadValleyPoint();
    this.player.root.parent = null;
    this.player.root.position.set(start.x, heightAt(start.x, start.z), start.z);
    this.player.root.rotation.y = Math.PI; // face the village to the north

    this.isPlaying = true;
    this.controls.setPlaying(true);
    this.cameraRig.snapBehind(this.player.root.position, Math.PI, 9.0, 1.22);
    this.controls.showToast('Nayapul Trailhead. The road ends here — trek north to Ghandruk Village.', 4.5);
    void this.beginServerTrip(fromPlace);
  }

  /** Phase 4: arrived in Ghandruk Village. Trip reward is saved on the server; free roam opens. */
  private onJourneyArrived(): void {
    this.controls.showPhaseCard(
      'PHASE 4 OF 4 · ARRIVED IN GHANDRUK VILLAGE',
      'Journey complete. Your trip reward is saved on the server. Free exploration is open.',
      5,
    );
    // Free roam: bring the bike back to the village so the valley can be explored again.
    const bx = GAME_CONFIG.bikeSpawnPoint.x;
    const bz = GAME_CONFIG.bikeSpawnPoint.z;
    this.bike.root.position.set(bx, heightAt(bx, bz), bz);
    this.bike.root.rotation.y = 0;
    this.bike.setVisible(true);
  }

  /**
   * Starts a real 3D road trip from Kathmandu (or selected stop) toward the next destination:
   * Spawns you ON FOOT at the 3D Kathmandu Departure Plaza with BOTH the Realistic Bus and Realistic Bike
   * parked in their glowing boarding bays right in front of you so you can walk up and enter/ride!
   */
  private startRealRoadTrip(route: NepalRoute, startStop: ItineraryStop, destStop: ItineraryStop, preferredVehicle: TripVehicleChoice): void {
    this.activeStartStop = startStop;
    this.activeDestStop = destStop;
    this.destinationReached = false;
    this.halfwayAnnounced = false;
    this.activeTripId = null;
    const shortStart = startStop.name.split('—')[0].trim();
    const shortDest = destStop.name.split('—')[0].trim();
    this.bus.setDestinationSign(`${shortStart} — ${shortDest}`);

    this.menu.hide();
    this.cityToken++;
    this.setCityMode(false);
    this.setCityLoader(false, '', 0);
    this.world.setValleyVisible(false);
    this.roadCorridor.activate(startStop.lat, startStop.lon, destStop.lat, destStop.lon, destStop.name.split('—')[0].trim());
    this.traffic.setActive(true);
    this.liveGps.show(route);

    // Dismount both vehicles cleanly and park them at Kathmandu Departure Bays!
    this.bus.setMounted(false);
    this.bike.setMounted(false);
    // In a journey only the picked vehicle is there. Normal map trips show both.
    const journeyVehicle = this.journey.phase === 'vehicle' ? this.journey.vehicle : null;
    this.bus.setVisible(journeyVehicle === null || journeyVehicle === 'bus');
    this.bike.setVisible(journeyVehicle === null || journeyVehicle === 'bike');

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
    void this.beginServerTrip(shortStart);
  }

  private boardBus(): void {
    if (!this.roadCorridor.isActive()) return;
    if (this.journey.phase === 'vehicle' && this.journey.vehicle !== 'bus') return;
    if (this.bike.isMounted()) this.bike.setMounted(false);

    this.bus.setVisible(true);
    this.bus.setMounted(true);
    this.player.root.parent = this.bus.seatAnchor;
    this.player.root.position.set(0, -0.75, 0);
    this.player.root.rotation.set(0, 0, 0);
    this.vehicleNameEl.textContent = 'NEPAL TOURIST BUS (AUTO)';
    this.busDeckEl.classList.remove('hidden');
    this.vehicleHintEl.textContent = '[V] FPP/TPP · Drag Mouse Look Around · [H] Horn · [E] Exit Bus';
    this.busMusic.play();
    this.musicTitleEl.textContent = this.busMusic.getTrackLabel();
    this.musicPlayBtn.textContent = '⏸ Pause';
    this.cameraRig.snapBehind(this.bus.root.position, this.bus.root.rotation.y, 16.5, 1.26);
    const destLabel = this.activeDestStop ? this.activeDestStop.name.split('—')[0].trim() : 'Pokhara';
    this.controls.showToast(`Conductor: "Namaste! Guruji is driving to ${destLabel} — relax, play music, press [V] for FPP inside the bus!"`, 5.2);
  }

  private mountBike(): void {
    if (this.journey.phase === 'vehicle' && this.journey.vehicle !== 'bike') return;
    if (this.journey.phase === 'trek') {
      this.controls.showToast('The vehicle stays parked at the trailhead. Continue on foot to Ghandruk Village.', 3.5);
      return;
    }
    if (this.bus.isMounted()) this.bus.setMounted(false);

    this.bike.setVisible(true);
    this.bike.setMounted(true);
    this.player.root.parent = this.bike.seatAnchor;
    this.player.root.position.set(0, -0.78, 0);
    this.player.root.rotation.set(0, 0, 0);
    this.vehicleNameEl.textContent = 'HIMALAYAN 450 BIKE';
    this.busDeckEl.classList.add('hidden');
    this.busMusic.pause();
    this.vehicleHintEl.textContent = '[W/S] Throttle/Brake · [A/D] Lean Steer · [V] FPP/TPP · [E] Park';
    this.cameraRig.snapBehind(this.bike.root.position, this.bike.root.rotation.y, 9.8, 1.26);
    this.controls.showToast('Mounted Himalayan 450 Bike! W/S Throttle · A/D Lean Steer · [E] Park & Walk', 4.0);
  }

  private exitCurrentVehicle(): void {
    if (this.bus.isMounted()) {
      this.bus.setMounted(false);
      this.busDeckEl.classList.add('hidden');
      this.busMusic.pause();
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

  private openMenu(): void {
    this.isPlaying = false;
    if (this.cityActive) {
      // Leave city mode and show the valley again behind the main menu.
      this.cityToken++;
      this.setCityMode(false);
      this.setCityLoader(false, '', 0);
      this.world.setValleyVisible(true);
      this.bike.setVisible(true);
    }
    this.cameraRig.setMenuMode(true);
    this.controls.setPlaying(false);
    this.menu.show();
  }

  private tick(): void {
    const dt = Math.min(0.05, this.engine.getDeltaTime() / 1000);
    this.elapsed += dt;

    if (this.discoveryTimer > 0) {
      this.discoveryTimer -= dt;
      if (this.discoveryTimer <= 0) this.discoveryCardEl.classList.add('hidden');
    }

    if (this.controls.consumeMapToggle()) {
      if (this.nepalMap.isVisible()) this.nepalMap.close();
      else this.nepalMap.open();
    }

    const isRoadTrip = this.roadCorridor.isActive();
    const flatGround = isRoadTrip || this.cityActive;
    const groundSampler = flatGround ? () => 0 : heightAt;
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
      const busAllowed = this.journey.phase !== 'vehicle' || this.journey.vehicle === 'bus';
      const bikeAllowed = this.journey.phase !== 'trek';
      const nearBus = isRoadTrip && onFoot && busAllowed && this.bus.distanceTo(this.player.root.position) < 6.5;
      const nearBike = onFoot && bikeAllowed && this.bike.distanceTo(this.player.root.position) < 4.5;
      canRideToggle = !onFoot || nearBus || nearBike;

      if (this.controls.consumeInteract() && canRideToggle) {
        if (!onFoot) this.exitCurrentVehicle();
        else if (nearBus) this.boardBus();
        else if (nearBike) this.mountBike();
      }

      const bikeTelemetry = this.bike.update(dt, moveInput.y, moveInput.x, flatGround ? groundSampler : undefined);
      // Driver (Guruji) drives the bus AUTOMATICALLY — player relaxes as passenger!
      const busTelemetry = this.bus.updateAutoDrive(dt, (z) => this.roadCorridor.roadCenterX(z), this.roadCorridor.destinationZ);
      const activeTelemetry = this.bus.isMounted() ? busTelemetry : bikeTelemetry;

      if (isRoadTrip) {
        this.roadCorridor.updateVibes(dt, this.elapsed);
        this.traffic.update(dt, (z) => this.roadCorridor.roadCenterX(z), this.roadCorridor.destinationZ);
      }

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

        this.player.update(dt, { ...moveInput, sprint: canSprint }, this.cameraRig.getForwardDirection(), flatGround ? groundSampler : undefined);
        focusPos = this.player.root.position;
        speedRatio = canSprint && isMoving ? 0.55 : 0;

        if (nearBus) prompt = '[E] Board Nepal Tourist Bus';
        else if (nearBike) prompt = '[E] Ride Himalayan 450 Motorcycle';
      }

      if (!isRoadTrip && !this.cityActive) this.updateHeritageDiscovery(focusPos);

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
          this.onRoadTripArrived();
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
          missionKicker: this.journey.phase === 'vehicle' ? JourneySystem.kicker('vehicle') : 'CURRENT ADVENTURE',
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
      } else if (this.cityActive) {
        // City Mode HUD: real streets of Kathmandu.
        this.controls.updateHud(dt, {
          altitudeMeters: 1350,
          stamina: this.stamina,
          level: this.missions.level,
          npr: this.missions.npr,
          headingDeg: this.cameraRig.getHeadingDegrees(),
          missionKicker: 'CITY MODE · REAL MAP · THAPATHALI, KATHMANDU',
          missionTitle: 'Walk or ride the real streets',
          missionDistMeters: null,
          playerX: focusPos.x,
          playerZ: focusPos.z,
          missionX: null,
          missionZ: null,
          fps: this.engine.getFps(),
          prompt,
          canRideToggle,
          bike: activeTelemetry,
        });
      } else if (this.journey.phase === 'trek' || this.journey.phase === 'arrival') {
        // Journey on foot: walk from Nayapul Trailhead to Ghandruk Village.
        const village = GAME_CONFIG.villageCenter;
        const target = new Vector3(village.x, heightAt(village.x, village.z), village.z);
        const dist = Vector3.Distance(focusPos, target);
        if (this.journey.phase === 'trek' && dist < 14) {
          this.journey.complete();
          void this.finishServerTrip('trek');
          this.onJourneyArrived();
        }
        const arrived = this.journey.phase === 'arrival';
        this.controls.updateHud(dt, {
          altitudeMeters: altitudeAtY(focusPos.y),
          stamina: this.stamina,
          level: this.missions.level,
          npr: this.missions.npr,
          headingDeg: this.cameraRig.getHeadingDegrees(),
          missionKicker: JourneySystem.kicker(this.journey.phase),
          missionTitle: arrived ? 'Arrived at Ghandruk Village' : 'Trek to Ghandruk Village',
          missionDistMeters: arrived ? 0 : dist,
          playerX: focusPos.x,
          playerZ: focusPos.z,
          missionX: village.x,
          missionZ: village.z,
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
    // FPP Eye Offset: inside Bus passenger seat looking past Guruji, or over Bike handlebars
    const fppOffset = this.bus.isMounted()
      ? new Vector3(
          Math.sin(this.bus.root.rotation.y) * 1.9 + Math.cos(this.bus.root.rotation.y) * 0.55,
          2.28,
          Math.cos(this.bus.root.rotation.y) * 1.9 - Math.sin(this.bus.root.rotation.y) * 0.55,
        )
      : this.bike.isMounted()
        ? new Vector3(0, 1.55, 0)
        : new Vector3(0, 1.72, 0);
    this.cameraRig.update(dt, focusPos, speedRatio, groundSampler, fppOffset);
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
