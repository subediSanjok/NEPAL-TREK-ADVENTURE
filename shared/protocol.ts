import { CHAT_MAX_LEN, NAME_MAX_LEN } from './constants';

export interface PlayerState {
  id: number;
  name: string;
  color: string;
  x: number;
  y: number;
  z: number;
  ry: number;
  anim: number; // 0 idle, 1 walk, 2 sprint, 3 air
}

export interface LeaderEntry {
  name: string;
  time: number; // seconds
  stones: number;
}

export type ClientMsg =
  | { t: 'join'; name: string; color: string }
  | { t: 'state'; x: number; y: number; z: number; ry: number; anim: number }
  | { t: 'chat'; text: string }
  | { t: 'checkpoint'; index: number }
  | { t: 'stone'; index: number }
  | { t: 'finish' };

export type ServerMsg =
  | { t: 'welcome'; id: number; serverTime: number; players: PlayerState[]; leaderboard: LeaderEntry[] }
  | { t: 'joined'; player: PlayerState }
  | { t: 'left'; id: number }
  | { t: 'snapshot'; players: { id: number; x: number; y: number; z: number; ry: number; anim: number }[] }
  | { t: 'chat'; from: string; text: string; system?: boolean }
  | { t: 'correct'; x: number; y: number; z: number }
  | { t: 'leaderboard'; entries: LeaderEntry[] }
  | { t: 'error'; message: string };

const isNum = (n: unknown): n is number => typeof n === 'number' && Number.isFinite(n);

export function sanitizeName(raw: unknown): string {
  const s = typeof raw === 'string' ? raw : '';
  const clean = s.replace(/[^\p{L}\p{N} _-]/gu, '').trim().slice(0, NAME_MAX_LEN);
  return clean || 'Trekker';
}

export function sanitizeColor(raw: unknown): string {
  return typeof raw === 'string' && /^#[0-9a-fA-F]{6}$/.test(raw) ? raw : '#e8553a';
}

export function parseClientMsg(data: string): ClientMsg | null {
  if (data.length > 2048) return null;
  let m: any;
  try {
    m = JSON.parse(data);
  } catch {
    return null;
  }
  if (!m || typeof m !== 'object') return null;
  switch (m.t) {
    case 'join':
      return { t: 'join', name: sanitizeName(m.name), color: sanitizeColor(m.color) };
    case 'state':
      if (isNum(m.x) && isNum(m.y) && isNum(m.z) && isNum(m.ry) && isNum(m.anim))
        return { t: 'state', x: m.x, y: m.y, z: m.z, ry: m.ry, anim: m.anim | 0 };
      return null;
    case 'chat':
      if (typeof m.text === 'string') {
        // eslint-disable-next-line no-control-regex
        const text = m.text.replace(/[\u0000-\u001f]/g, '').trim().slice(0, CHAT_MAX_LEN);
        return text ? { t: 'chat', text } : null;
      }
      return null;
    case 'checkpoint':
    case 'stone':
      return isNum(m.index) ? { t: m.t, index: m.index | 0 } : null;
    case 'finish':
      return { t: 'finish' };
    default:
      return null;
  }
}
