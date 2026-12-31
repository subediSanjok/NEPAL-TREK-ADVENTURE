import type { ClientMsg, ServerMsg } from '../../shared/protocol';

export class NetClient {
  private ws: WebSocket | null = null;
  connected = false;
  onMessage: (m: ServerMsg) => void = () => {};
  onClose: () => void = () => {};

  connect(timeoutMs = 3000): Promise<boolean> {
    return new Promise((resolve) => {
      const proto = location.protocol === 'https:' ? 'wss' : 'ws';
      let done = false;
      let ws: WebSocket;
      try {
        ws = new WebSocket(`${proto}://${location.host}/ws`);
      } catch {
        resolve(false);
        return;
      }
      const finish = (ok: boolean) => { if (!done) { done = true; resolve(ok); } };
      const timer = setTimeout(() => { ws.close(); finish(false); }, timeoutMs);
      ws.onopen = () => { clearTimeout(timer); this.connected = true; this.ws = ws; finish(true); };
      ws.onerror = () => { clearTimeout(timer); finish(false); };
      ws.onclose = () => { const was = this.connected; this.connected = false; if (was) this.onClose(); finish(false); };
      ws.onmessage = (e) => {
        try { this.onMessage(JSON.parse(e.data as string) as ServerMsg); } catch { /* ignore */ }
      };
    });
  }

  send(m: ClientMsg): void {
    if (this.ws && this.ws.readyState === WebSocket.OPEN) this.ws.send(JSON.stringify(m));
  }
}
