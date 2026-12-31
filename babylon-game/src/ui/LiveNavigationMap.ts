import type { NepalRoute } from '../data/nepalRoutes';
import type { MapBaseLayer } from './NepalWorldMap';

const LIVE_TILE_URLS: Record<Exclude<MapBaseLayer, 'tactical'>, (z: number, x: number, y: number) => string> = {
  streets: (z, x, y) => `https://tile.openstreetmap.org/${z}/${x}/${y}.png`,
  satellite: (z, x, y) => `https://server.arcgisonline.com/ArcGIS/rest/services/World_Imagery/MapServer/tile/${z}/${y}/${x}`,
  topo: (z, x, y) => `https://tile.opentopomap.org/${z}/${x}/${y}.png`,
};

/**
 * Live street-level real GPS navigation map shown on screen once a trip starts.
 * Renders ALL real roads (OpenStreetMap / Satellite / Topo) centered on the player's
 * live Bus or Bike GPS position, plus the route polyline and live lat/lon readout.
 */
export class LiveNavigationMap {
  private container = document.getElementById('live-gps-panel')!;
  private canvas = document.getElementById('live-gps-canvas') as HTMLCanvasElement;
  private ctx = this.canvas.getContext('2d')!;
  private coordsEl = document.getElementById('live-gps-coords')!;

  private layer: Exclude<MapBaseLayer, 'tactical'> = 'streets';
  private zoom = 15;
  private route: NepalRoute | null = null;
  private tileCache = new Map<string, HTMLImageElement | 'loading' | 'error'>();
  private onLayerChanged?: (layer: Exclude<MapBaseLayer, 'tactical'>) => void;

  constructor(onLayerChanged?: (layer: Exclude<MapBaseLayer, 'tactical'>) => void) {
    this.onLayerChanged = onLayerChanged;

    document.querySelectorAll<HTMLButtonElement>('[data-live-layer]').forEach((btn) => {
      btn.addEventListener('click', () => {
        const next = btn.dataset.liveLayer as Exclude<MapBaseLayer, 'tactical'>;
        this.layer = next;
        document.querySelectorAll('[data-live-layer]').forEach((b) => b.classList.remove('active'));
        btn.classList.add('active');
        this.onLayerChanged?.(next);
      });
    });

    document.getElementById('btn-live-zoom-in')!.addEventListener('click', () => {
      this.zoom = Math.min(17, this.zoom + 1);
    });
    document.getElementById('btn-live-zoom-out')!.addEventListener('click', () => {
      this.zoom = Math.max(9, this.zoom - 1);
    });
  }

  public show(route: NepalRoute): void {
    this.route = route;
    this.container.classList.remove('hidden');
  }

  public hide(): void {
    this.container.classList.add('hidden');
  }

  public update(lat: number, lon: number, headingDeg: number, vehicleLabel: string): void {
    if (this.container.classList.contains('hidden')) return;
    this.coordsEl.textContent = `${vehicleLabel} · ${lat.toFixed(4)}°N, ${lon.toFixed(4)}°E`;
    this.draw(lat, lon, headingDeg);
  }

  private latToWorldY(lat: number): number {
    const rad = (lat * Math.PI) / 180;
    return 0.5 - Math.log((1 + Math.sin(rad)) / (1 - Math.sin(rad))) / (4 * Math.PI);
  }

  private draw(lat: number, lon: number, headingDeg: number): void {
    const w = this.canvas.width;
    const h = this.canvas.height;
    const ctx = this.ctx;

    ctx.fillStyle = '#141e19';
    ctx.fillRect(0, 0, w, h);

    const z = Math.round(this.zoom);
    const worldSize = Math.pow(2, z);
    const centerTileX = ((lon + 180) / 360) * worldSize;
    const centerTileY = this.latToWorldY(lat) * worldSize;

    const minX = Math.floor(centerTileX - w / 512 - 1);
    const maxX = Math.ceil(centerTileX + w / 512 + 1);
    const minY = Math.floor(centerTileY - h / 512 - 1);
    const maxY = Math.ceil(centerTileY + h / 512 + 1);

    for (let tx = minX; tx <= maxX; tx++) {
      for (let ty = minY; ty <= maxY; ty++) {
        if (ty < 0 || ty >= worldSize) continue;
        const wx = ((tx % worldSize) + worldSize) % worldSize;
        const key = `${this.layer}/${z}/${wx}/${ty}`;
        const cached = this.tileCache.get(key);
        const dx = w * 0.5 + (tx - centerTileX) * 256;
        const dy = h * 0.5 + (ty - centerTileY) * 256;

        if (cached instanceof HTMLImageElement) {
          ctx.drawImage(cached, dx, dy, 256.5, 256.5);
        } else if (!cached) {
          this.tileCache.set(key, 'loading');
          const img = new Image();
          img.crossOrigin = 'anonymous';
          img.onload = () => this.tileCache.set(key, img);
          img.onerror = () => this.tileCache.set(key, 'error');
          img.src = LIVE_TILE_URLS[this.layer](z, wx, ty);
        }
      }
    }

    // Draw route polyline
    if (this.route) {
      const scale = 256 * worldSize;
      const cx = ((lon + 180) / 360) * scale;
      const cy = this.latToWorldY(lat) * scale;
      ctx.save();
      ctx.strokeStyle = '#e5b44b';
      ctx.lineWidth = 3;
      ctx.setLineDash([6, 4]);
      ctx.beginPath();
      this.route.stops.forEach((s, i) => {
        const px = w * 0.5 + (((s.lon + 180) / 360) * scale - cx);
        const py = h * 0.5 + (this.latToWorldY(s.lat) * scale - cy);
        if (i === 0) ctx.moveTo(px, py);
        else ctx.lineTo(px, py);
      });
      ctx.stroke();
      ctx.restore();
    }

    // Draw rotated live GPS vehicle arrow at center
    ctx.save();
    ctx.translate(w * 0.5, h * 0.5);
    ctx.rotate((headingDeg * Math.PI) / 180);
    ctx.fillStyle = '#e5b44b';
    ctx.strokeStyle = '#101713';
    ctx.lineWidth = 2;
    ctx.beginPath();
    ctx.moveTo(0, -10);
    ctx.lineTo(7, 8);
    ctx.lineTo(0, 4);
    ctx.lineTo(-7, 8);
    ctx.closePath();
    ctx.fill();
    ctx.stroke();
    ctx.restore();
  }
}
