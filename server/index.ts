import express from 'express';
import http from 'node:http';
import path from 'node:path';
import { fileURLToPath } from 'node:url';
import { WebSocketServer } from 'ws';
import { Room } from './Room';

export function createGameServer(port: number): Promise<{ server: http.Server; room: Room; port: number; close: () => Promise<void> }> {
  const app = express();
  const dist = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '../dist');
  app.get('/health', (_req, res) => res.json({ ok: true }));
  app.use(express.static(dist));
  const server = http.createServer(app);
  const wss = new WebSocketServer({ server, path: '/ws', maxPayload: 4096 });
  const room = new Room();
  room.start();
  wss.on('connection', (ws) => room.attach(ws));
  return new Promise((resolve) => {
    server.listen(port, () => {
      const addr = server.address();
      const actual = typeof addr === 'object' && addr ? addr.port : port;
      resolve({
        server, room, port: actual,
        close: () => new Promise<void>((r) => {
          room.stop();
          for (const c of wss.clients) c.terminate();
          wss.close();
          server.close(() => r());
        }),
      });
    });
  });
}

const isMain = process.argv[1] && fileURLToPath(import.meta.url) === path.resolve(process.argv[1]);
if (isMain) {
  const port = Number(process.env.PORT ?? 3000);
  createGameServer(port).then((s) => console.log(`Nepal Trek Adventure server on http://localhost:${s.port}`));
}
