import { MAJOR_PEAKS, NEPAL_BORDER_COORDS, NEPAL_ROUTES, type ItineraryStop, type NepalRoute } from '../data/nepalRoutes';

export type MapBaseLayer = 'hybrid' | 'topo' | 'satellite' | 'streets' | 'tactical';
export type TripVehicleChoice = 'bike' | 'bus';

interface LayerOverlays {
  border: boolean;
  route: boolean;
  peaks: boolean;
  elevationBelts: boolean;
}

const TILE_URLS: Record<Exclude<MapBaseLayer, 'tactical' | 'hybrid'>, (z: number, x: number, y: number) => string> = {
  topo: (z, x, y) => `https://tile.opentopomap.org/${z}/${x}/${y}.png`,
  satellite: (z, x, y) => `https://server.arcgisonline.com/ArcGIS/rest/services/World_Imagery/MapServer/tile/${z}/${y}/${x}`,
  streets: (z, x, y) => `https://tile.openstreetmap.org/${z}/${x}/${y}.png`,
};
const LABELS_OVERLAY_URL = (z: number, x: number, y: number) =>
  `https://a.basemaps.cartocdn.com/rastertiles/voyager_only_labels/${z}/${x}/${y}.png`;

/**
 * Interactive real-coordinate Map of Nepal supporting live web map layers
 * (Topographic, Satellite, Street/Roads, Offline Tactical), toggleable overlays,
 * Start/End markers, pan/zoom, and a full Day-by-Day Trek & Motorcycle Itinerary panel.
 */
export class NepalWorldMap {
  private modal = document.getElementById('nepal-map-modal')!;
  private canvas = document.getElementById('nepal-map-canvas') as HTMLCanvasElement;
  private ctx = this.canvas.getContext('2d')!;
  private itineraryList = document.getElementById('itinerary-list')!;
  private routeMeta = document.getElementById('route-meta')!;
  private startEndSummary = document.getElementById('start-end-summary')!;
  private fromSelect = document.getElementById('planner-from') as HTMLSelectElement;
  private toSelect = document.getElementById('planner-to') as HTMLSelectElement;
  private selectedStopBtn = document.getElementById('btn-start-from-stop') as HTMLButtonElement;

  private baseLayer: MapBaseLayer = 'streets';
  private overlays: LayerOverlays = { border: true, route: true, peaks: true, elevationBelts: false };
  private activeRoute: NepalRoute = NEPAL_ROUTES[0];
  private selectedStopIndex = 0;
  private selectedVehicle: TripVehicleChoice = 'bike';
  private allPlaces: ItineraryStop[] = [];
  private chosenFrom: ItineraryStop | null = null;
  private chosenTo: ItineraryStop | null = null;

  // Web Mercator viewport centered on Nepal (28.32°N, 84.35°E)
  private centerLat = 28.32;
  private centerLon = 84.35;
  private zoom = 7.4;

  private tileCache = new Map<string, HTMLImageElement | 'loading' | 'error'>();
  private dragging = false;
  private lastPointer = { x: 0, y: 0 };
  private isOpen = false;
  private onLaunchFromStop: (route: NepalRoute, startStop: ItineraryStop, destStop: ItineraryStop, vehicle: TripVehicleChoice) => void;

  constructor(onLaunchFromStop: (route: NepalRoute, startStop: ItineraryStop, destStop: ItineraryStop, vehicle: TripVehicleChoice) => void) {
    this.onLaunchFromStop = onLaunchFromStop;
    this.buildPlacesCatalog();
    this.bindUI();
    this.renderItinerary();
  }

  private buildPlacesCatalog(): void {
    const seen = new Set<string>();
    const list: ItineraryStop[] = [];
    for (const r of NEPAL_ROUTES) {
      for (const s of r.stops) {
        const clean = s.name.split('—')[0].trim();
        if (seen.has(clean)) continue;
        seen.add(clean);
        list.push({ ...s, name: clean });
      }
    }
    // Add extra popular Nepal travel hubs
    const extras: ItineraryStop[] = [
      { day: 1, name: 'Chitwan National Park (Sauraha)', lat: 27.5794, lon: 84.4945, elevationMeters: 170, mode: 'Motorcycle', distanceKm: 165, durationHours: '5 hrs', highlights: 'Subtropical jungle safari, Rapti River sunset, and Tharu culture.' },
      { day: 1, name: 'Lumbini (Birthplace of Buddha)', lat: 27.4698, lon: 83.2757, elevationMeters: 150, mode: 'Motorcycle', distanceKm: 280, durationHours: '7 hrs', highlights: 'Maya Devi Temple, World Peace Pagoda, and monastic zone.' },
      { day: 1, name: 'Nagarkot Sunrise Viewpoint', lat: 27.7174, lon: 85.5200, elevationMeters: 2175, mode: 'Motorcycle', distanceKm: 32, durationHours: '1.5 hrs', highlights: 'Himalayan ridge overlooking Langtang and Everest on clear mornings.' },
    ];
    for (const e of extras) {
      if (!seen.has(e.name)) {
        seen.add(e.name);
        list.push(e);
      }
    }
    this.allPlaces = list;
    this.chosenFrom = this.allPlaces[0] ?? null; // Default: Kathmandu (Thamel)
    this.chosenTo = null; // Traveller MUST pick where they want to go before starting!
  }

  public open(): void {
    this.isOpen = true;
    this.modal.classList.remove('hidden');
    this.resizeCanvas();
    this.draw();
  }

  public close(): void {
    this.isOpen = false;
    this.modal.classList.add('hidden');
  }

  public isVisible(): boolean {
    return this.isOpen;
  }

  private bindUI(): void {
    document.getElementById('btn-close-map')!.addEventListener('click', () => this.close());
    document.getElementById('btn-zoom-in')!.addEventListener('click', () => this.setZoom(this.zoom + 0.8));
    document.getElementById('btn-zoom-out')!.addEventListener('click', () => this.setZoom(this.zoom - 0.8));
    document.getElementById('btn-reset-map')!.addEventListener('click', () => {
      this.centerLat = 28.32;
      this.centerLon = 84.35;
      this.zoom = 7.4;
      this.draw();
    });

    // Base Layer Switchers
    document.querySelectorAll<HTMLButtonElement>('[data-base-layer]').forEach((btn) => {
      btn.addEventListener('click', () => {
        this.baseLayer = btn.dataset.baseLayer as MapBaseLayer;
        document.querySelectorAll('[data-base-layer]').forEach((b) => b.classList.remove('active'));
        btn.classList.add('active');
        this.draw();
      });
    });

    // Overlay Toggles
    const bindToggle = (id: string, key: keyof LayerOverlays) => {
      const el = document.getElementById(id) as HTMLInputElement;
      el.checked = this.overlays[key];
      el.addEventListener('change', () => {
        this.overlays[key] = el.checked;
        this.draw();
      });
    };
    bindToggle('chk-layer-border', 'border');
    bindToggle('chk-layer-route', 'route');
    bindToggle('chk-layer-peaks', 'peaks');
    bindToggle('chk-layer-belts', 'elevationBelts');

    // Route Selector
    const routeTabs = document.getElementById('route-tabs')!;
    routeTabs.innerHTML = '';
    NEPAL_ROUTES.forEach((route, idx) => {
      const b = document.createElement('button');
      b.className = idx === 0 ? 'map-chip active' : 'map-chip';
      b.textContent = route.title.split(' ')[0] === 'Pokhara' ? 'Annapurna + Pokhara' : route.title.split(' ')[0] === 'Everest' ? 'Everest Base Camp' : 'Upper Mustang Moto';
      b.addEventListener('click', () => {
        this.activeRoute = route;
        this.selectedStopIndex = 0;
        routeTabs.querySelectorAll('.map-chip').forEach((x) => x.classList.remove('active'));
        b.classList.add('active');
        this.focusOnRoute(route);
        this.renderItinerary();
        this.draw();
      });
      routeTabs.appendChild(b);
    });

    // Populate FROM & TO destination dropdowns
    this.fromSelect.innerHTML = '';
    this.toSelect.innerHTML = '<option value="">-- Choose where you want to go --</option>';
    this.allPlaces.forEach((p, idx) => {
      const optFrom = document.createElement('option');
      optFrom.value = String(idx);
      optFrom.textContent = `${p.name} (${p.elevationMeters} m)`;
      this.fromSelect.appendChild(optFrom);

      const optTo = document.createElement('option');
      optTo.value = String(idx);
      optTo.textContent = `${p.name} (${p.elevationMeters} m)`;
      this.toSelect.appendChild(optTo);
    });

    this.fromSelect.addEventListener('change', () => {
      this.chosenFrom = this.allPlaces[Number(this.fromSelect.value)] ?? null;
      this.updatePlannerState();
      this.draw();
    });

    this.toSelect.addEventListener('change', () => {
      const v = this.toSelect.value;
      this.chosenTo = v === '' ? null : (this.allPlaces[Number(v)] ?? null);
      if (this.chosenTo) {
        this.centerLat = this.chosenTo.lat;
        this.centerLon = this.chosenTo.lon;
        this.zoom = Math.max(this.zoom, 8.2);
      }
      this.updatePlannerState();
      this.draw();
    });

    // Vehicle Selector (Realistic Bike vs Realistic Nepal Tourist Bus)
    document.querySelectorAll<HTMLButtonElement>('[data-trip-vehicle]').forEach((btn) => {
      btn.addEventListener('click', () => {
        this.selectedVehicle = btn.dataset.tripVehicle as TripVehicleChoice;
        document.querySelectorAll('[data-trip-vehicle]').forEach((b) => b.classList.remove('active'));
        btn.classList.add('active');
        this.updatePlannerState();
      });
    });

    this.selectedStopBtn.addEventListener('click', () => {
      if (!this.chosenFrom || !this.chosenTo || this.chosenFrom.name === this.chosenTo.name) return;
      this.close();
      this.onLaunchFromStop(this.activeRoute, this.chosenFrom, this.chosenTo, this.selectedVehicle);
    });

    // Pan & Zoom on Map Canvas
    this.canvas.addEventListener('pointerdown', (e) => {
      this.dragging = true;
      this.lastPointer = { x: e.clientX, y: e.clientY };
      this.canvas.setPointerCapture(e.pointerId);
    });
    this.canvas.addEventListener('pointermove', (e) => {
      if (!this.dragging) return;
      const dx = e.clientX - this.lastPointer.x;
      const dy = e.clientY - this.lastPointer.y;
      this.lastPointer = { x: e.clientX, y: e.clientY };

      const scale = 256 * Math.pow(2, this.zoom);
      this.centerLon -= (dx / scale) * 360;
      const worldY = this.latToWorldY(this.centerLat) - dy / scale;
      this.centerLat = this.worldYToLat(Math.max(0.05, Math.min(0.95, worldY)));
      this.draw();
    });
    const endDrag = () => (this.dragging = false);
    this.canvas.addEventListener('pointerup', endDrag);
    this.canvas.addEventListener('pointercancel', endDrag);
    this.canvas.addEventListener('wheel', (e) => {
      e.preventDefault();
      this.setZoom(this.zoom + (e.deltaY < 0 ? 0.45 : -0.45));
    }, { passive: false });

    window.addEventListener('resize', () => {
      if (this.isOpen) {
        this.resizeCanvas();
        this.draw();
      }
    });
  }

  private setZoom(next: number): void {
    this.zoom = Math.max(6.2, Math.min(12.5, next));
    this.draw();
  }

  private focusOnRoute(route: NepalRoute): void {
    let minLat = 90, maxLat = -90, minLon = 180, maxLon = -180;
    for (const s of route.stops) {
      minLat = Math.min(minLat, s.lat);
      maxLat = Math.max(maxLat, s.lat);
      minLon = Math.min(minLon, s.lon);
      maxLon = Math.max(maxLon, s.lon);
    }
    this.centerLat = (minLat + maxLat) * 0.5;
    this.centerLon = (minLon + maxLon) * 0.5;
    const span = Math.max(maxLon - minLon, maxLat - minLat);
    this.zoom = span > 1.8 ? 8.2 : 9.4;
  }

  private renderItinerary(): void {
    const r = this.activeRoute;
    this.routeMeta.innerHTML = `<strong>${r.title}</strong> · ${r.totalDays} Days · Max ${r.maxElevationMeters.toLocaleString('en-US')} m · ${r.difficulty}<p>${r.summary}</p>`;
    this.startEndSummary.innerHTML = `<span class="pin-start">START</span> ${r.startLabel}<br/><span class="pin-end">END</span> ${r.endLabel}`;

    this.itineraryList.innerHTML = '';
    r.stops.forEach((stop, idx) => {
      const card = document.createElement('div');
      card.className = idx === this.selectedStopIndex ? 'itinerary-card selected' : 'itinerary-card';
      const tag = idx === 0 ? 'START' : idx === r.stops.length - 1 ? 'END' : `DAY ${stop.day}`;
      card.innerHTML = `
        <div class="it-head">
          <span class="it-day">${tag}</span>
          <strong>${stop.name}</strong>
          <span class="it-alt">${stop.elevationMeters.toLocaleString('en-US')} m</span>
        </div>
        <div class="it-sub">${stop.mode} · ${stop.distanceKm > 0 ? stop.distanceKm + ' km' : 'Origin'} · ${stop.durationHours}</div>
        <div class="it-desc">${stop.highlights}</div>
      `;
      card.addEventListener('click', () => {
        this.selectedStopIndex = idx;
        // Clicking any itinerary card sets it as your Destination (or Start if index 0)
        const clean = stop.name.split('—')[0].trim();
        const placeIdx = this.allPlaces.findIndex((p) => p.name === clean);
        if (placeIdx >= 0) {
          if (idx === 0) {
            this.fromSelect.value = String(placeIdx);
            this.chosenFrom = this.allPlaces[placeIdx];
          } else {
            this.toSelect.value = String(placeIdx);
            this.chosenTo = this.allPlaces[placeIdx];
          }
        }
        this.centerLat = stop.lat;
        this.centerLon = stop.lon;
        this.zoom = Math.max(this.zoom, 9.2);
        this.renderItinerary();
        this.draw();
      });
      this.itineraryList.appendChild(card);
    });

    this.updatePlannerState();
  }

  private updatePlannerState(): void {
    const valid = Boolean(this.chosenFrom && this.chosenTo && this.chosenFrom.name !== this.chosenTo.name);
    this.selectedStopBtn.disabled = !valid;

    if (!this.chosenFrom || !this.chosenTo) {
      this.startEndSummary.textContent = 'Please select your destination (TO) above or click a stop below to begin.';
      this.selectedStopBtn.textContent = 'SELECT DESTINATION TO START TRIP';
      return;
    }

    if (this.chosenFrom.name === this.chosenTo.name) {
      this.startEndSummary.textContent = 'Start and Destination cannot be the same place.';
      this.selectedStopBtn.textContent = 'CHOOSE A DIFFERENT DESTINATION';
      return;
    }

    const km = Math.round(this.haversineKm(this.chosenFrom.lat, this.chosenFrom.lon, this.chosenTo.lat, this.chosenTo.lon) * 1.35);
    const vehLbl = this.selectedVehicle === 'bus' ? 'TOURIST BUS' : 'HIMALAYAN BIKE';
    this.startEndSummary.textContent = `Est. Road Distance: ~${km} km · Target Elevation: ${this.chosenTo.elevationMeters.toLocaleString('en-US')} m`;
    this.selectedStopBtn.textContent = `START ${vehLbl}: ${this.chosenFrom.name.toUpperCase()} → ${this.chosenTo.name.toUpperCase()}`;
  }

  private haversineKm(lat1: number, lon1: number, lat2: number, lon2: number): number {
    const R = 6371;
    const dLat = ((lat2 - lat1) * Math.PI) / 180;
    const dLon = ((lon2 - lon1) * Math.PI) / 180;
    const a = Math.sin(dLat / 2) ** 2 + Math.cos((lat1 * Math.PI) / 180) * Math.cos((lat2 * Math.PI) / 180) * Math.sin(dLon / 2) ** 2;
    return R * 2 * Math.atan2(Math.sqrt(a), Math.sqrt(1 - a));
  }

  private resizeCanvas(): void {
    const rect = this.canvas.parentElement!.getBoundingClientRect();
    const dpr = Math.min(window.devicePixelRatio || 1, 2);
    this.canvas.width = Math.max(300, Math.floor(rect.width * dpr));
    this.canvas.height = Math.max(260, Math.floor(rect.height * dpr));
    this.ctx.setTransform(dpr, 0, 0, dpr, 0, 0);
  }

  private latToWorldY(lat: number): number {
    const rad = (lat * Math.PI) / 180;
    return 0.5 - Math.log((1 + Math.sin(rad)) / (1 - Math.sin(rad))) / (4 * Math.PI);
  }

  private worldYToLat(y: number): number {
    const n = Math.PI - 2 * Math.PI * y;
    return (180 / Math.PI) * Math.atan(0.5 * (Math.exp(n) - Math.exp(-n)));
  }

  private project(lat: number, lon: number, w: number, h: number): [number, number] {
    const scale = 256 * Math.pow(2, this.zoom);
    const cx = ((this.centerLon + 180) / 360) * scale;
    const cy = this.latToWorldY(this.centerLat) * scale;
    const px = ((lon + 180) / 360) * scale;
    const py = this.latToWorldY(lat) * scale;
    return [w * 0.5 + (px - cx), h * 0.5 + (py - cy)];
  }

  private draw(): void {
    if (!this.isOpen) return;
    const rect = this.canvas.parentElement!.getBoundingClientRect();
    const w = rect.width;
    const h = rect.height;
    const ctx = this.ctx;

    // 1. Tactical Dark Alpine Base Background (always visible, also serves as offline fallback)
    ctx.fillStyle = '#121c17';
    ctx.fillRect(0, 0, w, h);

    // 2. Live Web Map Tile Layer (Hybrid / Topo / Satellite / Streets)
    if (this.baseLayer === 'hybrid') {
      this.drawWebTiles(w, h, 'satellite');
      this.drawLabelTiles(w, h);
    } else if (this.baseLayer !== 'tactical') {
      this.drawWebTiles(w, h, this.baseLayer);
    }

    // 3. Optional Elevation Belts Overlay
    if (this.overlays.elevationBelts) {
      this.drawElevationBelts(w, h);
    }

    // 4. Nepal National Border Polygon
    if (this.overlays.border) {
      ctx.save();
      ctx.beginPath();
      NEPAL_BORDER_COORDS.forEach(([lon, lat], i) => {
        const [x, y] = this.project(lat, lon, w, h);
        if (i === 0) ctx.moveTo(x, y);
        else ctx.lineTo(x, y);
      });
      ctx.closePath();
      if (this.baseLayer === 'tactical') {
        ctx.fillStyle = 'rgba(34, 58, 44, 0.72)';
        ctx.fill();
      }
      ctx.strokeStyle = '#e5b44b';
      ctx.lineWidth = 2.4;
      ctx.stroke();
      ctx.restore();
    }

    // 5. Major 8,000m+ Himalayan Peaks
    if (this.overlays.peaks) {
      ctx.font = 'bold 11px Segoe UI, sans-serif';
      for (const pk of MAJOR_PEAKS) {
        const [x, y] = this.project(pk.lat, pk.lon, w, h);
        if (x < -40 || x > w + 40 || y < -40 || y > h + 40) continue;
        ctx.fillStyle = '#ffffff';
        ctx.beginPath();
        ctx.moveTo(x, y - 6);
        ctx.lineTo(x + 5, y + 4);
        ctx.lineTo(x - 5, y + 4);
        ctx.closePath();
        ctx.fill();
        ctx.fillStyle = 'rgba(16,23,19,0.78)';
        ctx.fillRect(x + 7, y - 8, ctx.measureText(`${pk.name} (${pk.elevationMeters}m)`).width + 8, 16);
        ctx.fillStyle = '#e5b44b';
        ctx.fillText(`${pk.name} (${pk.elevationMeters}m)`, x + 11, y + 4);
      }
    }

    // 6. Active Route Polyline + Start/End & Day Waypoint Pins
    if (this.overlays.route) {
      const stops = this.activeRoute.stops;
      ctx.save();
      ctx.strokeStyle = '#e5b44b';
      ctx.lineWidth = 3.5;
      ctx.setLineDash([8, 5]);
      ctx.beginPath();
      stops.forEach((s, i) => {
        const [x, y] = this.project(s.lat, s.lon, w, h);
        if (i === 0) ctx.moveTo(x, y);
        else ctx.lineTo(x, y);
      });
      ctx.stroke();
      ctx.restore();

      stops.forEach((s, i) => {
        const [x, y] = this.project(s.lat, s.lon, w, h);
        const isStart = i === 0;
        const isEnd = i === stops.length - 1;
        const isSelected = i === this.selectedStopIndex;

        ctx.beginPath();
        ctx.arc(x, y, isStart || isEnd || isSelected ? 9 : 6, 0, Math.PI * 2);
        ctx.fillStyle = isStart ? '#2ecc71' : isEnd ? '#b52c36' : isSelected ? '#ffffff' : '#e5b44b';
        ctx.fill();
        ctx.lineWidth = 2;
        ctx.strokeStyle = '#101713';
        ctx.stroke();

        const label = isStart ? 'START' : isEnd ? 'END' : `D${s.day}`;
        ctx.font = 'bold 11px Segoe UI, sans-serif';
        const tw = ctx.measureText(label).width;
        ctx.fillStyle = 'rgba(16, 23, 19, 0.85)';
        ctx.fillRect(x - tw * 0.5 - 4, y - 24, tw + 8, 15);
        ctx.fillStyle = isStart ? '#6ef2a5' : isEnd ? '#ff8b94' : '#ffffff';
        ctx.fillText(label, x - tw * 0.5, y - 13);
      });

      // Highlight traveller's custom FROM -> TO trip line & pins on the map!
      if (this.chosenFrom && this.chosenTo && this.chosenFrom.name !== this.chosenTo.name) {
        const [fx, fy] = this.project(this.chosenFrom.lat, this.chosenFrom.lon, w, h);
        const [tx, ty] = this.project(this.chosenTo.lat, this.chosenTo.lon, w, h);
        ctx.save();
        ctx.strokeStyle = '#6ef2a5';
        ctx.lineWidth = 4;
        ctx.beginPath();
        ctx.moveTo(fx, fy);
        ctx.lineTo(tx, ty);
        ctx.stroke();
        ctx.restore();
      }
    }
  }

  private drawWebTiles(w: number, h: number, layer: Exclude<MapBaseLayer, 'tactical' | 'hybrid'>): void {
    const z = Math.max(5, Math.min(12, Math.round(this.zoom)));
    const tileScale = Math.pow(2, this.zoom - z) * 256;
    const worldSize = Math.pow(2, z);
    const centerTileX = ((this.centerLon + 180) / 360) * worldSize;
    const centerTileY = this.latToWorldY(this.centerLat) * worldSize;

    const minX = Math.floor(centerTileX - w / (2 * tileScale) - 1);
    const maxX = Math.ceil(centerTileX + w / (2 * tileScale) + 1);
    const minY = Math.floor(centerTileY - h / (2 * tileScale) - 1);
    const maxY = Math.ceil(centerTileY + h / (2 * tileScale) + 1);

    for (let tx = minX; tx <= maxX; tx++) {
      for (let ty = minY; ty <= maxY; ty++) {
        if (ty < 0 || ty >= worldSize) continue;
        const wrappedX = ((tx % worldSize) + worldSize) % worldSize;
        const key = `${layer}/${z}/${wrappedX}/${ty}`;
        const cached = this.tileCache.get(key);

        const drawX = w * 0.5 + (tx - centerTileX) * tileScale;
        const drawY = h * 0.5 + (ty - centerTileY) * tileScale;

        if (cached instanceof HTMLImageElement) {
          this.ctx.drawImage(cached, drawX, drawY, tileScale + 0.5, tileScale + 0.5);
        } else if (!cached) {
          this.tileCache.set(key, 'loading');
          const img = new Image();
          img.crossOrigin = 'anonymous';
          img.onload = () => {
            this.tileCache.set(key, img);
            this.draw();
          };
          img.onerror = () => this.tileCache.set(key, 'error');
          img.src = TILE_URLS[layer](z, wrappedX, ty);
        }
      }
    }
  }

  private drawLabelTiles(w: number, h: number): void {
    const z = Math.max(5, Math.min(12, Math.round(this.zoom)));
    const tileScale = Math.pow(2, this.zoom - z) * 256;
    const worldSize = Math.pow(2, z);
    const centerTileX = ((this.centerLon + 180) / 360) * worldSize;
    const centerTileY = this.latToWorldY(this.centerLat) * worldSize;

    const minX = Math.floor(centerTileX - w / (2 * tileScale) - 1);
    const maxX = Math.ceil(centerTileX + w / (2 * tileScale) + 1);
    const minY = Math.floor(centerTileY - h / (2 * tileScale) - 1);
    const maxY = Math.ceil(centerTileY + h / (2 * tileScale) + 1);

    for (let tx = minX; tx <= maxX; tx++) {
      for (let ty = minY; ty <= maxY; ty++) {
        if (ty < 0 || ty >= worldSize) continue;
        const wrappedX = ((tx % worldSize) + worldSize) % worldSize;
        const key = `labels/${z}/${wrappedX}/${ty}`;
        const cached = this.tileCache.get(key);
        const drawX = w * 0.5 + (tx - centerTileX) * tileScale;
        const drawY = h * 0.5 + (ty - centerTileY) * tileScale;

        if (cached instanceof HTMLImageElement) {
          this.ctx.drawImage(cached, drawX, drawY, tileScale + 0.5, tileScale + 0.5);
        } else if (!cached) {
          this.tileCache.set(key, 'loading');
          const img = new Image();
          img.crossOrigin = 'anonymous';
          img.onload = () => {
            this.tileCache.set(key, img);
            this.draw();
          };
          img.onerror = () => this.tileCache.set(key, 'error');
          img.src = LABELS_OVERLAY_URL(z, wrappedX, ty);
        }
      }
    }
  }

  private drawElevationBelts(w: number, h: number): void {
    const belts: { label: string; latA: number; latB: number; color: string }[] = [
      { label: 'High Himalayas (3,000m–8,849m)', latA: 28.4, latB: 30.2, color: 'rgba(220, 238, 255, 0.22)' },
      { label: 'Mid-Hills / Pahad (800m–3,000m)', latA: 27.2, latB: 28.4, color: 'rgba(85, 155, 92, 0.20)' },
      { label: 'Terai Plains (60m–800m)', latA: 26.3, latB: 27.2, color: 'rgba(229, 180, 75, 0.18)' },
    ];
    for (const b of belts) {
      const [x1, y1] = this.project(b.latB, 80.1, w, h);
      const [x2, y2] = this.project(b.latA, 88.2, w, h);
      this.ctx.fillStyle = b.color;
      this.ctx.fillRect(x1, y1, x2 - x1, y2 - y1);
    }
  }
}
