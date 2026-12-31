import { describe, it, expect } from 'vitest';
import WebSocket from 'ws';
import { createGameServer } from '../server/index';

function client(port: number) {
  const ws = new WebSocket(`ws://localhost:${port}/ws`);
  const msgs: any[] = [];
  ws.on('message', (d) => msgs.push(JSON.parse(d.toString())));
  const open = new Promise<void>((r) => ws.on('open', () => r()));
  const wait = async (pred: (m: any) => boolean, ms = 3000) => {
    const end = Date.now() + ms;
    while (Date.now() < end) {
      const f = msgs.find(pred);
      if (f) return f;
      await new Promise((r) => setTimeout(r, 20));
    }
    throw new Error('timeout');
  };
  return { ws, msgs, open, wait };
}

describe('server', () => {
  it('handles join, snapshot, chat, leave', async () => {
    const s = await createGameServer(0);
    const a = client(s.port), b = client(s.port);
    await Promise.all([a.open, b.open]);
    a.ws.send(JSON.stringify({ t: 'join', name: 'Anna', color: '#ff0000' }));
    const wa = await a.wait((m) => m.t === 'welcome');
    b.ws.send(JSON.stringify({ t: 'join', name: 'Bob', color: '#00ff00' }));
    await b.wait((m) => m.t === 'welcome');
    expect(wa.id).not.toBe(0);
    await a.wait((m) => m.t === 'joined' && m.player.name === 'Bob');
    await a.wait((m) => m.t === 'snapshot' && m.players.length === 2);
    a.ws.send(JSON.stringify({ t: 'chat', text: 'Namaste' }));
    await b.wait((m) => m.t === 'chat' && m.text === 'Namaste' && m.from === 'Anna');
    // teleport cheat is corrected
    a.ws.send(JSON.stringify({ t: 'state', x: 500, y: 0, z: 0, ry: 0, anim: 1 }));
    await a.wait((m) => m.t === 'correct');
    a.ws.close();
    await b.wait((m) => m.t === 'left');
    b.ws.close();
    await s.close();
  });
});
