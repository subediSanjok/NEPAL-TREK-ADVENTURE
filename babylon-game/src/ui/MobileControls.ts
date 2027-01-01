import { GAME_CONFIG } from '../config/gameConfig';
import type { PlayerMoveInput } from '../player/PlayerController';
import type { BikeTelemetry } from '../vehicles/MotorcycleController';
import { distanceToRoad, heightAt } from '../world/heightmap';

export interface HudSnapshot {
  altitudeMeters: number;
  stamina: number;
  level: number;
  npr: number;
  headingDeg: number;
  /** Small line above the objective, for example "PHASE 2 OF 4 · VEHICLE". */
  missionKicker?: string;
  missionTitle: string;
  missionDistMeters: number | null;
  playerX: number;
  playerZ: number;
  missionX: number | null;
  missionZ: number | null;
  fps: number;
  prompt: string;
  canRideToggle: boolean;
  bike: BikeTelemetry;
}

/**
 * Handles Desktop + Mobile touch input, AAA Open-World HUD, Circular Mini-Map,
 * Compass, Mission Tracker, and Contextual Motorcycle Telemetry.
 */
export class MobileControls {
  private keys = new Set<string>();
  private hud = document.getElementById('hud')!;
  private mobileContainer = document.getElementById('mobile-controls')!;
  private joyBase = document.getElementById('joy-base')!;
  private joyKnob = document.getElementById('joy-knob')!;
  private touchRideBtn = document.getElementById('btn-touch-ride')!;

  private altEl = document.getElementById('hud-alt')!;
  private lvlEl = document.getElementById('hud-lvl')!;
  private nprEl = document.getElementById('hud-npr')!;
  private staminaBar = document.getElementById('bar-stamina')!;
  private compassEl = document.getElementById('hud-compass')!;
  private missionKickerEl = document.getElementById('hud-mission-kicker')!;
  private missionTitleEl = document.getElementById('hud-mission-title')!;
  private missionDistEl = document.getElementById('hud-mission-dist')!;
  private phaseCardEl = document.getElementById('phase-card')!;
  private phaseCardTitleEl = document.getElementById('phase-card-title')!;
  private phaseCardSubEl = document.getElementById('phase-card-sub')!;
  private phaseCardTimer = 0;
  private fpsEl = document.getElementById('hud-fps')!;
  private promptEl = document.getElementById('hud-prompt')!;
  private promptTextEl = document.getElementById('hud-prompt-text')!;
  private compassInner = document.getElementById('compass-strip-inner')!;
  private toastEl = document.getElementById('hud-toast')!;
  private bikeHud = document.getElementById('bike-hud')!;
  private bikeSpeedEl = document.getElementById('bike-speed')!;
  private bikeGearEl = document.getElementById('bike-gear')!;
  private fuelBar = document.getElementById('bar-fuel')!;
  private footHint = document.getElementById('foot-hint')!;
  private camModeLbl = document.getElementById('cam-mode-lbl')!;

  private miniCanvas = document.getElementById('minimap') as HTMLCanvasElement;
  private miniCtx = this.miniCanvas.getContext('2d')!;
  private miniBase: HTMLCanvasElement;

  private touchVec = { x: 0, y: 0 };
  private touchSprint = false;
  private touchJumpQueued = false;
  private joyPointerId: number | null = null;
  private jumpKeyQueued = false;
  private interactQueued = false;
  private camCycleQueued = false;
  private mapToggleQueued = false;
  private toastTimer = 0;

  constructor(onMenuRequested: () => void) {
    this.miniBase = this.prerenderMiniMap();
    this.buildCompassStrip();

    window.addEventListener('keydown', (e) => {
      if (e.code === 'Escape') {
        onMenuRequested();
        return;
      }
      if (!e.repeat) {
        if (e.code === 'Space') this.jumpKeyQueued = true;
        if (e.code === 'KeyE') this.interactQueued = true;
        if (e.code === 'KeyC') this.camCycleQueued = true;
        if (e.code === 'KeyM') this.mapToggleQueued = true;
      }
      this.keys.add(e.code);
    });
    window.addEventListener('keyup', (e) => this.keys.delete(e.code));
    window.addEventListener('blur', () => this.keys.clear());

    document.getElementById('btn-menu')!.addEventListener('click', onMenuRequested);
    document.getElementById('btn-cam')!.addEventListener('click', () => (this.camCycleQueued = true));
    document.getElementById('btn-map-hud')!.addEventListener('click', () => (this.mapToggleQueued = true));
    this.touchRideBtn.addEventListener('click', () => (this.interactQueued = true));

    this.setupTouchControls();
  }

  public setPlaying(playing: boolean): void {
    this.hud.classList.toggle('hidden', !playing);
    const isTouch = 'ontouchstart' in window || navigator.maxTouchPoints > 0 || window.innerWidth <= 768;
    this.mobileContainer.classList.toggle('hidden', !playing || !isTouch);
  }

  public setCameraLabel(label: string): void {
    this.camModeLbl.textContent = label;
  }

  public showToast(msg: string, seconds = 3.8): void {
    this.toastEl.textContent = msg;
    this.toastEl.classList.remove('hidden');
    this.toastTimer = seconds;
  }

  /** Shows a short card in the centre of the HUD when a new journey phase starts. */
  public showPhaseCard(title: string, subtitle: string, seconds = 4.5): void {
    this.phaseCardTitleEl.textContent = title;
    this.phaseCardSubEl.textContent = subtitle;
    this.phaseCardEl.classList.remove('hidden');
    this.phaseCardTimer = seconds;
  }

  public consumeInteract(): boolean {
    const v = this.interactQueued;
    this.interactQueued = false;
    return v;
  }

  public consumeCameraCycle(): boolean {
    const v = this.camCycleQueued;
    this.camCycleQueued = false;
    return v;
  }

  public consumeMapToggle(): boolean {
    const v = this.mapToggleQueued;
    this.mapToggleQueued = false;
    return v;
  }

  public readInput(): PlayerMoveInput {
    let x = 0;
    let y = 0;
    if (this.keys.has('KeyD') || this.keys.has('ArrowRight')) x += 1;
    if (this.keys.has('KeyA') || this.keys.has('ArrowLeft')) x -= 1;
    if (this.keys.has('KeyW') || this.keys.has('ArrowUp')) y += 1;
    if (this.keys.has('KeyS') || this.keys.has('ArrowDown')) y -= 1;

    if (Math.hypot(this.touchVec.x, this.touchVec.y) > 0.05) {
      x = this.touchVec.x;
      y = this.touchVec.y;
    }

    const sprint = this.keys.has('ShiftLeft') || this.keys.has('ShiftRight') || this.touchSprint;
    const jump = this.jumpKeyQueued || this.touchJumpQueued;
    this.jumpKeyQueued = false;
    this.touchJumpQueued = false;

    return { x, y, sprint, jump };
  }

  public updateHud(dt: number, s: HudSnapshot): void {
    this.altEl.textContent = `${Math.round(s.altitudeMeters).toLocaleString('en-US')} m`;
    this.lvlEl.textContent = `LVL ${s.level}`;
    this.nprEl.textContent = `NPR ${s.npr.toLocaleString('en-US')}`;
    this.staminaBar.style.width = `${Math.max(0, Math.min(100, s.stamina))}%`;
    this.fpsEl.textContent = `${Math.round(s.fps)} FPS`;

    const dirs = ['N', 'NE', 'E', 'SE', 'S', 'SW', 'W', 'NW'];
    const card = dirs[Math.round(s.headingDeg / 45) % 8];
    this.compassEl.textContent = `${card} · ${String(Math.round(s.headingDeg)).padStart(3, '0')}°`;

    if (s.missionKicker) this.missionKickerEl.textContent = s.missionKicker;
    this.missionTitleEl.textContent = s.missionTitle;
    this.missionDistEl.textContent =
      s.missionDistMeters === null
        ? 'Free 360° Exploration'
        : `Distance: ${Math.round(s.missionDistMeters)} m`;

    this.promptTextEl.textContent = s.prompt;
    this.promptEl.classList.toggle('hidden', !s.prompt);

    // Shift the compass strip so the current heading sits under the center needle.
    const PX_PER_DEG = 4;
    const heading = ((s.headingDeg % 360) + 360) % 360;
    this.compassInner.style.transform = `translateX(${-heading * PX_PER_DEG}px)`;

    this.touchRideBtn.classList.toggle('hidden', !s.canRideToggle);
    this.touchRideBtn.textContent = s.bike.mounted ? 'PARK' : 'RIDE';

    this.bikeHud.classList.toggle('hidden', !s.bike.mounted);
    this.footHint.classList.toggle('hidden', s.bike.mounted);
    if (s.bike.mounted) {
      this.bikeSpeedEl.textContent = `${Math.round(s.bike.speedKmh)}`;
      this.bikeGearEl.textContent = `GEAR ${s.bike.gear}`;
      this.fuelBar.style.width = `${(s.bike.fuelLiters / s.bike.maxFuelLiters) * 100}%`;
    }

    if (this.toastTimer > 0) {
      this.toastTimer -= dt;
      if (this.toastTimer <= 0) this.toastEl.classList.add('hidden');
    }

    if (this.phaseCardTimer > 0) {
      this.phaseCardTimer -= dt;
      if (this.phaseCardTimer <= 0) this.phaseCardEl.classList.add('hidden');
    }

    this.drawMiniMap(s.playerX, s.playerZ, s.headingDeg, s.missionX, s.missionZ);
  }

  private buildCompassStrip(): void {
    const PX_PER_DEG = 4;
    const labels: Record<number, string> = { 0: 'N', 45: 'NE', 90: 'E', 135: 'SE', 180: 'S', 225: 'SW', 270: 'W', 315: 'NW' };
    const frag = document.createDocumentFragment();
    // Three copies so the strip wraps smoothly for any heading.
    for (let copy = -1; copy <= 1; copy++) {
      for (let deg = 0; deg < 360; deg += 5) {
        const x = copy * 360 * PX_PER_DEG + deg * PX_PER_DEG;
        const tick = document.createElement('span');
        tick.className = deg % 15 === 0 ? 'compass-tick major' : 'compass-tick';
        tick.style.left = `${x}px`;
        frag.appendChild(tick);
        const label = labels[deg] ?? (deg % 30 === 0 ? String(deg) : null);
        if (label) {
          const lbl = document.createElement('span');
          lbl.className = labels[deg] ? 'compass-tick-label cardinal' : 'compass-tick-label';
          lbl.style.left = `${x}px`;
          lbl.textContent = label;
          frag.appendChild(lbl);
        }
      }
    }
    this.compassInner.appendChild(frag);
  }

  private prerenderMiniMap(): HTMLCanvasElement {
    const N = 164;
    const c = document.createElement('canvas');
    c.width = N;
    c.height = N;
    const ctx = c.getContext('2d')!;
    const img = ctx.createImageData(N, N);
    const half = GAME_CONFIG.worldSize * 0.5;

    for (let j = 0; j < N; j++) {
      const z = half - (j / (N - 1)) * GAME_CONFIG.worldSize;
      for (let i = 0; i < N; i++) {
        const x = (i / (N - 1)) * GAME_CONFIG.worldSize - half;
        const y = heightAt(x, z);
        const k = (j * N + i) * 4;
        if (y <= GAME_CONFIG.waterLevelY + 0.1) {
          img.data[k] = 26;
          img.data[k + 1] = 86;
          img.data[k + 2] = 132;
        } else if (distanceToRoad(x, z) < 4.5) {
          img.data[k] = 229;
          img.data[k + 1] = 180;
          img.data[k + 2] = 75;
        } else if (y > 46) {
          img.data[k] = 230;
          img.data[k + 1] = 236;
          img.data[k + 2] = 244;
        } else {
          const shade = Math.min(1, y / 45);
          img.data[k] = Math.floor(38 + shade * 65);
          img.data[k + 1] = Math.floor(72 + shade * 55);
          img.data[k + 2] = Math.floor(42 + shade * 45);
        }
        img.data[k + 3] = 255;
      }
    }
    ctx.putImageData(img, 0, 0);
    return c;
  }

  private drawMiniMap(px: number, pz: number, headingDeg: number, mx: number | null, mz: number | null): void {
    const ctx = this.miniCtx;
    const N = this.miniCanvas.width;
    const half = GAME_CONFIG.worldSize * 0.5;
    const toPx = (wx: number, wz: number): [number, number] => [
      ((wx + half) / GAME_CONFIG.worldSize) * N,
      ((half - wz) / GAME_CONFIG.worldSize) * N,
    ];

    ctx.drawImage(this.miniBase, 0, 0);

    if (mx !== null && mz !== null) {
      const [qx, qy] = toPx(mx, mz);
      ctx.fillStyle = '#e5b44b';
      ctx.beginPath();
      ctx.arc(qx, qy, 5, 0, Math.PI * 2);
      ctx.fill();
      ctx.strokeStyle = '#101713';
      ctx.lineWidth = 1.5;
      ctx.stroke();
    }

    const [ux, uy] = toPx(px, pz);
    ctx.save();
    ctx.translate(ux, uy);
    ctx.rotate((headingDeg * Math.PI) / 180);
    ctx.fillStyle = '#ffffff';
    ctx.strokeStyle = '#101713';
    ctx.lineWidth = 1.5;
    ctx.beginPath();
    ctx.moveTo(0, -7);
    ctx.lineTo(5, 6);
    ctx.lineTo(0, 3);
    ctx.lineTo(-5, 6);
    ctx.closePath();
    ctx.fill();
    ctx.stroke();
    ctx.restore();
  }

  private setupTouchControls(): void {
    const updateJoy = (clientX: number, clientY: number) => {
      const rect = this.joyBase.getBoundingClientRect();
      const cx = rect.left + rect.width * 0.5;
      const cy = rect.top + rect.height * 0.5;
      const maxR = rect.width * 0.38;
      let dx = clientX - cx;
      let dy = clientY - cy;
      const dist = Math.hypot(dx, dy);
      if (dist > maxR) {
        dx = (dx / dist) * maxR;
        dy = (dy / dist) * maxR;
      }
      this.joyKnob.style.transform = `translate(${dx}px, ${dy}px)`;
      this.touchVec.x = dx / maxR;
      this.touchVec.y = -dy / maxR;
    };

    this.joyBase.addEventListener('pointerdown', (e) => {
      this.joyPointerId = e.pointerId;
      this.joyBase.setPointerCapture(e.pointerId);
      updateJoy(e.clientX, e.clientY);
    });
    this.joyBase.addEventListener('pointermove', (e) => {
      if (e.pointerId === this.joyPointerId) updateJoy(e.clientX, e.clientY);
    });
    const resetJoy = (e: PointerEvent) => {
      if (e.pointerId !== this.joyPointerId) return;
      this.joyPointerId = null;
      this.touchVec.x = 0;
      this.touchVec.y = 0;
      this.joyKnob.style.transform = 'translate(0px, 0px)';
    };
    this.joyBase.addEventListener('pointerup', resetJoy);
    this.joyBase.addEventListener('pointercancel', resetJoy);

    const sprintBtn = document.getElementById('btn-touch-sprint')!;
    sprintBtn.addEventListener('pointerdown', () => (this.touchSprint = true));
    sprintBtn.addEventListener('pointerup', () => (this.touchSprint = false));
    sprintBtn.addEventListener('pointercancel', () => (this.touchSprint = false));

    const jumpBtn = document.getElementById('btn-touch-jump')!;
    jumpBtn.addEventListener('pointerdown', () => (this.touchJumpQueued = true));
  }
}
