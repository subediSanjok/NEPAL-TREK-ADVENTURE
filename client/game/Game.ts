import * as THREE from 'three';
import { heightAt, altitudeAt, slopeAt } from '../../shared/terrain';
import { CHECKPOINTS, STONES } from '../../shared/trail';
import { DAY_LENGTH_S, STONE_COUNT, MAX_ACCLIM, TICK_RATE } from '../../shared/constants';
import { stepVitals, speedFactor, isCollapsed, type Vitals } from '../../shared/survival';
import type { LeaderEntry, ServerMsg } from '../../shared/protocol';
import { createTerrain } from '../world/Terrain';
import { Sky } from '../world/Sky';
import { Weather } from '../world/Weather';
import { Props } from '../world/Props';
import { Player } from '../player/Player';
import { CameraRig } from '../player/CameraRig';
import { Input } from '../player/Input';
import { NetClient } from '../net/NetClient';
import { RemotePlayers } from '../net/RemotePlayers';
import { Hud } from '../ui/Hud';
import { GameAudio } from '../audio/Audio';

type Phase = 'menu' | 'play' | 'won';

export class Game {
  private renderer: THREE.WebGLRenderer;
  private scene = new THREE.Scene();
  private camera = new THREE.PerspectiveCamera(65, 1, 0.3, 3500);
  private sky: Sky;
  private weather: Weather;
  private props: Props;
  private input: Input;
  private rig: CameraRig;
  private hud = new Hud();
  private audio = new GameAudio();
  private net = new NetClient();
  private remotes: RemotePlayers;
  private player: Player | null = null;
  private phase: Phase = 'menu';
  private clock = new THREE.Clock();
  private time = 0;
  private selfId = -1;
  private timeOffset = 0;
  private vitals: Vitals = { stamina: 100, oxygen: 100, warmth: 100 };
  private exhausted = false;
  private acclim = 0;
  private rested = new Set<number>();
  private restHold = 0;
  private nextCp = 1;
  private lastCp = 0;
  private stones = 0;
  private startAt = 0;
  private sendAcc = 0;
  private leaderboard: LeaderEntry[] = [];
  private fpsFrames = 0;
  private fpsT = 0;
  private fpsEl = document.getElementById('fps')!;
  private promptText = '';

  constructor(canvas: HTMLCanvasElement) {
    this.renderer = new THREE.WebGLRenderer({ canvas, antialias: true, powerPreference: 'high-performance' });
    this.renderer.setPixelRatio(Math.min(devicePixelRatio, 2));
    this.renderer.shadowMap.enabled = true;
    this.renderer.shadowMap.type = THREE.PCFSoftShadowMap;
    this.renderer.toneMapping = THREE.ACESFilmicToneMapping;
    this.sky = new Sky(this.scene);
    this.scene.add(createTerrain());
    this.props = new Props(this.scene);
    this.weather = new Weather(this.scene);
    this.input = new Input(canvas);
    this.rig = new CameraRig(this.camera);
    this.remotes = new RemotePlayers(this.scene);
    this.hud.onChatSend = (t) => this.net.send({ t: 'chat', text: t });
    this.hud.onChatToggle = (open) => {
      this.input.enabled = !open;
      if (open) { this.input.keys.clear(); this.input.release(); }
    };
    window.addEventListener('resize', () => this.resize());
    this.resize();
    // menu backdrop camera
    const cp = CHECKPOINTS[1];
    this.camera.position.set(cp.x + 60, heightAt(cp.x, cp.z) + 25, cp.z + 60);
    this.net.onMessage = (m) => this.onNet(m);
    this.net.onClose = () => { if (this.phase === 'play') this.hud.toast('Disconnected - playing offline', 4000); };
    this.renderer.setAnimationLoop(() => this.frame());
  }

  private resize(): void {
    this.renderer.setSize(innerWidth, innerHeight, false);
    this.camera.aspect = innerWidth / innerHeight;
    this.camera.updateProjectionMatrix();
  }

  async start(name: string, color: string, setStatus: (s: string) => void): Promise<void> {
    this.audio.start();
    setStatus('Connecting to server...');
    const ok = await this.net.connect();
    if (ok) {
      const welcomed = new Promise<void>((res) => {
        const prev = this.net.onMessage;
        this.net.onMessage = (m) => { prev(m); if (m.t === 'welcome') res(); };
      });
      this.net.send({ t: 'join', name, color });
      await Promise.race([welcomed, new Promise((r) => setTimeout(r, 2000))]);
    } else {
      setStatus('Server unavailable - starting offline.');
    }
    this.player = new Player(color, this.scene);
    const sp = CHECKPOINTS[0];
    this.player.teleport(sp.x, sp.z);
    this.rig.yaw = 0;
    this.startAt = performance.now();
    this.phase = 'play';
    document.getElementById('menu')!.classList.add('hidden');
    document.getElementById('hud')!.classList.remove('hidden');
    this.hud.toast('Welcome to Lukla! Follow the trail north to Everest Base Camp.', 4500);
    this.hud.addChat('', 'Reach every village, collect the golden prayer stones, and rest at teahouses to acclimatise.', true);
  }

  private onNet(m: ServerMsg): void {
    switch (m.t) {
      case 'welcome':
        this.selfId = m.id;
        this.timeOffset = m.serverTime - performance.now();
        m.players.forEach((p) => { if (p.id !== m.id) this.remotes.add(p); });
        this.leaderboard = m.leaderboard;
        break;
      case 'joined': this.remotes.add(m.player); break;
      case 'left': this.remotes.remove(m.id); break;
      case 'snapshot': this.remotes.snapshot(m.players, this.selfId); break;
      case 'chat': this.hud.addChat(m.from, m.text, m.system); break;
      case 'correct': this.player?.teleport(m.x, m.z); break;
      case 'leaderboard':
        this.leaderboard = m.entries;
        if (this.phase === 'won') this.hud.showWin(this.winText(), this.leaderboard);
        break;
      case 'error': this.hud.toast(m.message, 4000); break;
    }
  }

  private timeOfDay(): number {
    const secs = (performance.now() + this.timeOffset) / 1000;
    return (((secs / DAY_LENGTH_S) + 0.44) % 1 + 1) % 1;
  }

  private winText(): string {
    const t = ((this.winTime - this.startAt) / 1000).toFixed(1);
    return `Time: ${t}s · Prayer stones: ${this.stones}/${STONE_COUNT}`;
  }
  private winTime = 0;

  private frame(): void {
    const dt = Math.min(0.05, this.clock.getDelta());
    this.time += dt;
    const p = this.player;
    if (this.phase === 'menu' || !p) {
      const a = this.time * 0.06;
      const cp = CHECKPOINTS[1];
      const cx = cp.x + Math.cos(a) * 90, cz = cp.z + Math.sin(a) * 90;
      this.camera.position.set(cx, heightAt(cx, cz) + 30, cz);
      this.camera.lookAt(cp.x, heightAt(cp.x, cp.z) + 10, cp.z);
      this.sky.update(0.35, this.camera.position);
      this.props.update(this.time, dt);
      this.renderer.render(this.scene, this.camera);
      return;
    }

    if (this.phase === 'play') this.updatePlay(dt, p);
    else this.rig.update(dt, this.input, p.pos), p.hiker.animate(0, this.time);

    const alt = altitudeAt(p.pos.y);
    this.sky.update(this.timeOfDay(), p.pos);
    this.props.update(this.time, dt);
    this.weather.update(dt, this.camera.position, alt);
    this.remotes.update(this.time);
    this.audio.setAltitude(alt);
    this.renderer.render(this.scene, this.camera);

    // fps
    this.fpsFrames++; this.fpsT += dt;
    if (this.fpsT >= 0.5) {
      this.fpsEl.textContent = `${Math.round(this.fpsFrames / this.fpsT)} FPS`;
      this.fpsFrames = 0; this.fpsT = 0;
    }
    this.input.endFrame();
  }

  private updatePlay(dt: number, p: Player): void {
    const inp = this.input;
    if (inp.consume('KeyT') && !this.hud.chatOpen) { this.hud.openChat(); return; }
    if (inp.consume('KeyM')) this.hud.toggleMap();
    if (inp.consume('F3')) this.fpsEl.classList.toggle('hidden');

    const alt0 = altitudeAt(p.pos.y);
    const near = this.nearestCheckpoint(p.pos);
    const sheltered = near.dist < 30;
    const slope = Math.min(1, slopeAt(p.pos.x, p.pos.z));
    if (this.vitals.stamina <= 0) this.exhausted = true;
    else if (this.vitals.stamina > 25) this.exhausted = false;
    const canSprint = !this.exhausted;
    p.update(dt, inp, this.rig.yaw, speedFactor(this.vitals), canSprint, this.time);
    this.rig.update(dt, inp, p.pos);

    this.vitals = stepVitals(this.vitals, dt, {
      alt: alt0, acclim: this.acclim, daylight: this.sky.daylight, sheltered,
      sprinting: p.sprinting, moving: p.moving && p.moved > 0, slope,
    });
    this.audio.footstep(dt, p.moving && p.grounded && p.moved > 0, p.sprinting);

    // resting & checkpoints
    this.promptText = '';
    if (sheltered && near.index <= this.lastCp) {
      if (!this.rested.has(near.index) && near.index > 0 && this.acclim < MAX_ACCLIM) {
        this.promptText = `Hold E to rest at ${CHECKPOINTS[near.index].name} and acclimatise`;
        if (inp.down('KeyE') && !p.moving) {
          this.restHold += dt;
          this.promptText = `Resting... ${Math.min(100, Math.round((this.restHold / 3) * 100))}%`;
          if (this.restHold >= 3) {
            this.rested.add(near.index);
            this.acclim = this.rested.size;
            this.restHold = 0;
            this.hud.toast(`Acclimatised! You can now climb higher safely (${this.acclim}/${MAX_ACCLIM})`, 3500);
            this.audio.chime([392, 523]);
          }
        } else this.restHold = 0;
      } else this.promptText = `${CHECKPOINTS[near.index].name}: warm and sheltered`;
    } else this.restHold = 0;

    if (this.nextCp < CHECKPOINTS.length) {
      const cp = CHECKPOINTS[this.nextCp];
      if (Math.hypot(cp.x - p.pos.x, cp.z - p.pos.z) < 25) this.reachCheckpoint(this.nextCp);
    }
    STONES.forEach((s, i) => {
      if (this.props.isCollected(i)) return;
      if (Math.hypot(s.x - p.pos.x, s.z - p.pos.z) < 3.5 && Math.abs(heightAt(s.x, s.z) - p.pos.y) < 4) {
        this.props.collectStone(i);
        this.stones++;
        this.net.send({ t: 'stone', index: i });
        this.hud.toast(`Prayer stone found! ${this.stones}/${STONE_COUNT}`, 2000);
        this.audio.chime([880, 1175]);
      }
    });

    if (isCollapsed(this.vitals)) this.collapse(p);

    // network
    this.sendAcc += dt;
    if (this.sendAcc >= 1 / TICK_RATE) {
      this.sendAcc = 0;
      this.net.send({ t: 'state', x: +p.pos.x.toFixed(2), y: +p.pos.y.toFixed(2), z: +p.pos.z.toFixed(2), ry: +p.ry.toFixed(3), anim: p.anim });
    }

    // hud
    const tgt = this.nextCp < CHECKPOINTS.length ? CHECKPOINTS[this.nextCp] : CHECKPOINTS[CHECKPOINTS.length - 1];
    const dx = tgt.x - p.pos.x, dz = tgt.z - p.pos.z;
    const sy = Math.sin(this.rig.yaw), cy = Math.cos(this.rig.yaw);
    const arrow = Math.atan2(dx * cy - dz * sy, dx * -sy + dz * -cy);
    this.hud.update({
      alt: altitudeAt(p.pos.y), ...this.vitals, acclim: this.acclim, stones: this.stones,
      objective: `Next: ${tgt.name} (${Math.round(Math.hypot(dx, dz))} m)`,
      arrowAngle: arrow, prompt: this.promptText,
      names: ['You', ...this.remotes.names()],
    });
    this.hud.drawMap({ x: p.pos.x, z: p.pos.z, ry: p.ry }, this.remotePositions(), (i) => this.props.isCollected(i));
  }

  private remotePositions(): { x: number; z: number }[] {
    return this.remotes.positions();
  }

  private nearestCheckpoint(pos: THREE.Vector3): { index: number; dist: number } {
    let best = { index: 0, dist: Infinity };
    CHECKPOINTS.forEach((cp, i) => {
      const d = Math.hypot(cp.x - pos.x, cp.z - pos.z);
      if (d < best.dist) best = { index: i, dist: d };
    });
    return best;
  }

  private reachCheckpoint(i: number): void {
    this.net.send({ t: 'checkpoint', index: i });
    this.nextCp = i + 1;
    this.lastCp = i;
    this.audio.chime();
    const cp = CHECKPOINTS[i];
    this.hud.toast(`${cp.name} reached!\n${cp.blurb}`, 4000);
    if (i === CHECKPOINTS.length - 1) {
      this.net.send({ t: 'finish' });
      this.phase = 'won';
      this.winTime = performance.now();
      this.input.release();
      this.hud.update({
        alt: altitudeAt(this.player!.pos.y), ...this.vitals, acclim: this.acclim, stones: this.stones,
        objective: 'Summit achieved!', arrowAngle: 0, prompt: '', names: ['You', ...this.remotes.names()],
      });
      setTimeout(() => this.hud.showWin(this.winText(), this.leaderboard), 1800);
    }
  }

  private collapse(p: Player): void {
    const cp = CHECKPOINTS[this.lastCp];
    p.teleport(cp.x, cp.z + 6);
    this.vitals = { stamina: 60, oxygen: 60, warmth: 60 };
    this.exhausted = false;
    this.hud.toast(`You collapsed! Sherpas carried you back to ${cp.name}.`, 4000);
  }
}
