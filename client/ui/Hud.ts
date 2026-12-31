import { heightAt, altitudeAt } from '../../shared/terrain';
import { CHECKPOINTS, STONES, trailX, TRAIL_START_Z, TRAIL_END_Z } from '../../shared/trail';
import { WORLD_SIZE, WORLD_HALF, STONE_COUNT, MAX_ACCLIM } from '../../shared/constants';
import { terrainColor } from '../world/Terrain';
import * as THREE from 'three';
import type { LeaderEntry } from '../../shared/protocol';

const $ = <T extends HTMLElement>(id: string) => document.getElementById(id) as T;

export interface HudInfo {
  alt: number; stamina: number; oxygen: number; warmth: number;
  acclim: number; stones: number;
  objective: string; arrowAngle: number;
  prompt: string;
  names: string[];
}

export class Hud {
  private mini = $<HTMLCanvasElement>('minimap');
  private mctx = this.mini.getContext('2d')!;
  private base: HTMLCanvasElement;
  private toastTimer = 0;
  private chat = $('chat');
  private chatlog = $('chatlog');
  private chatinput = $<HTMLInputElement>('chatinput');
  onChatSend: (text: string) => void = () => {};
  onChatToggle: (open: boolean) => void = () => {};
  chatOpen = false;

  constructor() {
    this.base = this.buildBase();
    this.chatinput.addEventListener('keydown', (e) => {
      e.stopPropagation();
      if (e.key === 'Enter') {
        const v = this.chatinput.value.trim();
        if (v) this.onChatSend(v);
        this.closeChat();
      } else if (e.key === 'Escape') this.closeChat();
    });
    this.chatinput.addEventListener('keyup', (e) => e.stopPropagation());
  }

  private buildBase(): HTMLCanvasElement {
    const N = 240;
    const c = document.createElement('canvas');
    c.width = c.height = N;
    const g = c.getContext('2d')!;
    const img = g.createImageData(N, N);
    const col = new THREE.Color();
    for (let j = 0; j < N; j++) {
      for (let i = 0; i < N; i++) {
        const x = (i / N) * WORLD_SIZE - WORLD_HALF, z = (j / N) * WORLD_SIZE - WORLD_HALF;
        const h = heightAt(x, z);
        const hx = heightAt(x + 8, z) - h;
        const ny = 1 / Math.sqrt(1 + (hx / 8) ** 2 * 2);
        terrainColor(altitudeAt(h), ny, 99, 0.5, col);
        const shade = 0.75 + Math.max(-0.3, Math.min(0.3, -hx / 30));
        const k = (j * N + i) * 4;
        img.data[k] = Math.min(255, col.r * 255 * shade);
        img.data[k + 1] = Math.min(255, col.g * 255 * shade);
        img.data[k + 2] = Math.min(255, col.b * 255 * shade);
        img.data[k + 3] = 255;
      }
    }
    g.putImageData(img, 0, 0);
    return c;
  }

  toggleMap(): void { this.mini.classList.toggle('big'); }

  toast(text: string, ms = 3000): void {
    const t = $('toast');
    t.textContent = text;
    t.classList.add('show');
    clearTimeout(this.toastTimer);
    this.toastTimer = window.setTimeout(() => t.classList.remove('show'), ms);
  }

  addChat(from: string, text: string, system = false): void {
    const d = document.createElement('div');
    if (system) d.className = 'sys';
    d.textContent = system ? text : `${from}: ${text}`;
    this.chatlog.appendChild(d);
    while (this.chatlog.children.length > 8) this.chatlog.firstElementChild!.remove();
    setTimeout(() => { if (!this.chatOpen) d.style.opacity = '0.0'; }, 9000);
  }

  openChat(): void {
    this.chatOpen = true;
    this.chat.classList.add('open');
    [...this.chatlog.children].forEach((c) => ((c as HTMLElement).style.opacity = '1'));
    this.chatinput.value = '';
    this.chatinput.focus();
    this.onChatToggle(true);
  }

  closeChat(): void {
    this.chatOpen = false;
    this.chat.classList.remove('open');
    this.chatinput.blur();
    this.onChatToggle(false);
  }

  update(i: HudInfo): void {
    $('alt').textContent = `${Math.round(i.alt).toLocaleString('en-US')} m`;
    $('b-stamina').style.width = `${i.stamina}%`;
    $('b-oxygen').style.width = `${i.oxygen}%`;
    $('b-warmth').style.width = `${i.warmth}%`;
    $('acclim').textContent = `Acclimatisation: ${i.acclim}/${MAX_ACCLIM} · Stones: ${i.stones}/${STONE_COUNT}`;
    $('objective').textContent = i.objective;
    $('arrow').style.transform = `rotate(${i.arrowAngle}rad)`;
    $('prompt').textContent = i.prompt;
    $('players').innerHTML = `<b>Trekkers (${i.names.length})</b><br>${i.names.map((n) => n.replace(/[<>&]/g, '')).join('<br>')}`;
    const bad = Math.max(1 - i.oxygen / 40, 1 - i.warmth / 25, 0);
    $('vignette').style.opacity = String(Math.min(1, bad));
    const blur = Math.max(0, (30 - i.oxygen) / 30) * 3;
    $('game').style.filter = blur > 0.05 ? `blur(${blur.toFixed(1)}px)` : '';
  }

  drawMap(self: { x: number; z: number; ry: number }, others: { x: number; z: number }[], collected: (i: number) => boolean): void {
    const g = this.mctx, W = this.mini.width;
    const m = (x: number, z: number) => [((x + WORLD_HALF) / WORLD_SIZE) * W, ((z + WORLD_HALF) / WORLD_SIZE) * W];
    g.imageSmoothingEnabled = true;
    g.drawImage(this.base, 0, 0, W, W);
    g.strokeStyle = 'rgba(255,220,150,0.9)'; g.lineWidth = 2; g.beginPath();
    for (let z = TRAIL_START_Z; z >= TRAIL_END_Z; z -= 20) {
      const [px, py] = m(trailX(z), z);
      if (z === TRAIL_START_Z) g.moveTo(px, py); else g.lineTo(px, py);
    }
    g.stroke();
    g.font = '18px Segoe UI'; g.textAlign = 'left';
    CHECKPOINTS.forEach((cp) => {
      const [px, py] = m(cp.x, cp.z);
      g.fillStyle = '#e8553a'; g.beginPath(); g.arc(px, py, 7, 0, 7); g.fill();
      g.fillStyle = '#fff'; g.fillText(cp.name, px + 10, py + 5);
    });
    STONES.forEach((s, i) => {
      if (collected(i)) return;
      const [px, py] = m(s.x, s.z);
      g.fillStyle = '#ffd34a'; g.fillRect(px - 3, py - 3, 6, 6);
    });
    g.fillStyle = '#4ad0ff';
    others.forEach((o) => { const [px, py] = m(o.x, o.z); g.beginPath(); g.arc(px, py, 5, 0, 7); g.fill(); });
    const [sx, sy] = m(self.x, self.z);
    g.save(); g.translate(sx, sy); g.rotate(-self.ry + Math.PI);
    g.fillStyle = '#fff'; g.strokeStyle = '#000'; g.lineWidth = 2;
    g.beginPath(); g.moveTo(0, -11); g.lineTo(8, 9); g.lineTo(0, 5); g.lineTo(-8, 9); g.closePath(); g.fill(); g.stroke();
    g.restore();
  }

  showWin(text: string, board: LeaderEntry[]): void {
    $('wintext').textContent = text;
    $('board').innerHTML = board.map((b) => `<li>${b.name.replace(/[<>&]/g, '')} — ${b.stones}/${STONE_COUNT} stones, ${b.time}s</li>`).join('');
    $('win').classList.remove('hidden');
  }
}
