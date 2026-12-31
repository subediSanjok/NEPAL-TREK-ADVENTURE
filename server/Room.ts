import type { WebSocket } from 'ws';
import {
  IDLE_TIMEOUT_MS, CHAT_COOLDOWN_MS, MAX_PLAYERS, SPRINT_SPEED, TICK_RATE, STONE_COUNT, WORLD_HALF,
} from '../shared/constants';
import { CHECKPOINTS, STONES } from '../shared/trail';
import {
  parseClientMsg, type ServerMsg, type PlayerState, type LeaderEntry, type ClientMsg,
} from '../shared/protocol';

interface Client {
  ws: WebSocket;
  state: PlayerState;
  lastSeen: number;
  lastState: number;
  lastChat: number;
  joinedAt: number;
  nextCp: number;
  stones: Set<number>;
  finished: boolean;
}

export class Room {
  private clients = new Map<number, Client>();
  private pending = new Map<WebSocket, number | null>();
  private nextId = 1;
  private leaderboard: LeaderEntry[] = [];
  private timer: NodeJS.Timeout | null = null;
  readonly startTime = Date.now();

  start(): void {
    this.timer = setInterval(() => this.tick(), 1000 / TICK_RATE);
  }

  stop(): void {
    if (this.timer) clearInterval(this.timer);
    this.timer = null;
  }

  get playerCount(): number {
    return this.clients.size;
  }

  attach(ws: WebSocket): void {
    this.pending.set(ws, null);
    ws.on('message', (raw) => this.onMessage(ws, raw.toString()));
    ws.on('close', () => this.onClose(ws));
    ws.on('error', () => this.onClose(ws));
  }

  private send(ws: WebSocket, m: ServerMsg): void {
    if (ws.readyState === 1) ws.send(JSON.stringify(m));
  }

  private broadcast(m: ServerMsg, exceptId?: number): void {
    const data = JSON.stringify(m);
    for (const c of this.clients.values()) {
      if (c.state.id !== exceptId && c.ws.readyState === 1) c.ws.send(data);
    }
  }

  private onMessage(ws: WebSocket, raw: string): void {
    const msg = parseClientMsg(raw);
    if (!msg) return;
    const id = this.pending.get(ws) ?? null;
    if (msg.t === 'join') {
      if (id !== null) return;
      this.join(ws, msg);
      return;
    }
    if (id === null) return;
    const c = this.clients.get(id);
    if (!c) return;
    c.lastSeen = Date.now();
    this.handle(c, msg);
  }

  private join(ws: WebSocket, msg: Extract<ClientMsg, { t: 'join' }>): void {
    if (this.clients.size >= MAX_PLAYERS) {
      this.send(ws, { t: 'error', message: 'Server full' });
      ws.close();
      return;
    }
    const id = this.nextId++;
    const sp = CHECKPOINTS[0];
    const now = Date.now();
    const state: PlayerState = { id, name: msg.name, color: msg.color, x: sp.x, y: 0, z: sp.z, ry: 0, anim: 0 };
    const c: Client = {
      ws, state, lastSeen: now, lastState: now, lastChat: 0, joinedAt: now, nextCp: 1, stones: new Set(), finished: false,
    };
    this.clients.set(id, c);
    this.pending.set(ws, id);
    this.send(ws, {
      t: 'welcome', id, serverTime: now - this.startTime,
      players: [...this.clients.values()].map((x) => x.state), leaderboard: this.leaderboard,
    });
    this.broadcast({ t: 'joined', player: state }, id);
    this.broadcast({ t: 'chat', from: 'Server', text: `${state.name} joined the trek.`, system: true });
  }

  private nearTeleportPoint(x: number, z: number): boolean {
    return CHECKPOINTS.some((cp) => Math.hypot(cp.x - x, cp.z - z) < 40);
  }

  private handle(c: Client, msg: ClientMsg): void {
    const now = Date.now();
    switch (msg.t) {
      case 'state': {
        const dt = Math.max(0.05, (now - c.lastState) / 1000);
        c.lastState = now;
        const dist = Math.hypot(msg.x - c.state.x, msg.z - c.state.z);
        const limit = SPRINT_SPEED * 1.5 * dt + 3;
        const inBounds = Math.abs(msg.x) < WORLD_HALF && Math.abs(msg.z) < WORLD_HALF;
        if (!inBounds || (dist > limit && !this.nearTeleportPoint(msg.x, msg.z))) {
          this.send(c.ws, { t: 'correct', x: c.state.x, y: c.state.y, z: c.state.z });
          return;
        }
        Object.assign(c.state, { x: msg.x, y: msg.y, z: msg.z, ry: msg.ry, anim: msg.anim });
        break;
      }
      case 'chat': {
        if (now - c.lastChat < CHAT_COOLDOWN_MS) return;
        c.lastChat = now;
        this.broadcast({ t: 'chat', from: c.state.name, text: msg.text });
        break;
      }
      case 'checkpoint': {
        const cp = CHECKPOINTS[msg.index];
        if (!cp || msg.index !== c.nextCp) return;
        if (Math.hypot(cp.x - c.state.x, cp.z - c.state.z) > 80) return;
        c.nextCp++;
        this.broadcast({ t: 'chat', from: 'Server', text: `${c.state.name} reached ${cp.name}!`, system: true });
        break;
      }
      case 'stone': {
        const s = STONES[msg.index];
        if (!s || c.stones.has(msg.index)) return;
        if (Math.hypot(s.x - c.state.x, s.z - c.state.z) > 25) return;
        c.stones.add(msg.index);
        break;
      }
      case 'finish': {
        if (c.finished || c.nextCp < CHECKPOINTS.length) return;
        c.finished = true;
        const time = Math.round((now - c.joinedAt) / 100) / 10;
        this.leaderboard.push({ name: c.state.name, time, stones: Math.min(STONE_COUNT, c.stones.size) });
        this.leaderboard.sort((a, b) => b.stones - a.stones || a.time - b.time);
        this.leaderboard = this.leaderboard.slice(0, 10);
        this.broadcast({ t: 'chat', from: 'Server', text: `${c.state.name} reached Base Camp in ${time}s!`, system: true });
        this.broadcast({ t: 'leaderboard', entries: this.leaderboard });
        break;
      }
    }
  }

  private onClose(ws: WebSocket): void {
    const id = this.pending.get(ws);
    this.pending.delete(ws);
    if (id == null) return;
    const c = this.clients.get(id);
    if (!c) return;
    this.clients.delete(id);
    this.broadcast({ t: 'left', id });
    this.broadcast({ t: 'chat', from: 'Server', text: `${c.state.name} left the trek.`, system: true });
  }

  private tick(): void {
    const now = Date.now();
    for (const c of [...this.clients.values()]) {
      if (now - c.lastSeen > IDLE_TIMEOUT_MS) c.ws.close();
    }
    if (this.clients.size === 0) return;
    const players = [...this.clients.values()].map(({ state: s }) => ({
      id: s.id, x: s.x, y: s.y, z: s.z, ry: s.ry, anim: s.anim,
    }));
    this.broadcast({ t: 'snapshot', players });
  }
}
