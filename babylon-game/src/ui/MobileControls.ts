import type { PlayerMoveInput } from '../player/PlayerController';

/**
 * Handles both Desktop (Keyboard) and Mobile (Responsive Touch Virtual Joystick + Buttons) input,
 * plus the lightweight Milestone 1 Gameplay HUD (altitude & FPS).
 */
export class MobileControls {
  private keys = new Set<string>();
  private hud = document.getElementById('hud')!;
  private mobileContainer = document.getElementById('mobile-controls')!;
  private altEl = document.getElementById('hud-alt')!;
  private fpsEl = document.getElementById('hud-fps')!;
  private joyBase = document.getElementById('joy-base')!;
  private joyKnob = document.getElementById('joy-knob')!;

  private touchVec = { x: 0, y: 0 };
  private touchSprint = false;
  private touchJumpQueued = false;
  private joyPointerId: number | null = null;
  private jumpKeyQueued = false;

  constructor(onMenuRequested: () => void) {
    window.addEventListener('keydown', (e) => {
      if (e.code === 'Escape') {
        onMenuRequested();
        return;
      }
      if (e.code === 'Space' && !e.repeat) this.jumpKeyQueued = true;
      this.keys.add(e.code);
    });
    window.addEventListener('keyup', (e) => this.keys.delete(e.code));
    window.addEventListener('blur', () => this.keys.clear());

    document.getElementById('btn-menu')!.addEventListener('click', onMenuRequested);
    this.setupTouchControls();
  }

  public setPlaying(playing: boolean): void {
    this.hud.classList.toggle('hidden', !playing);
    const isTouch = 'ontouchstart' in window || navigator.maxTouchPoints > 0 || window.innerWidth <= 768;
    this.mobileContainer.classList.toggle('hidden', !playing || !isTouch);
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

  public updateHud(altitudeMeters: number, fps: number): void {
    this.altEl.textContent = `${Math.round(altitudeMeters).toLocaleString('en-US')} m`;
    this.fpsEl.textContent = `${Math.round(fps)} FPS`;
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
