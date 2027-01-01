import { Color3, Mesh, MeshBuilder, Scene, StandardMaterial } from '@babylonjs/core';

/**
 * Real-city mode, in the spirit of Hyperhoods ("open-world game in your real city").
 * It loads real streets and buildings for a latitude/longitude from OpenStreetMap
 * (Overpass API) and builds a flat 3D city that the player can walk and ride.
 * If the map service is not reachable, a simple street grid is built instead.
 */
export interface CityBuildResult {
  roads: number;
  buildings: number;
  source: 'map' | 'fallback';
  place: string;
}

export interface CitySpawn {
  x: number;
  z: number;
  yaw: number;
}

interface LatLon {
  lat: number;
  lon: number;
}

interface OverpassWay {
  id: number;
  tags?: Record<string, string>;
  geometry?: LatLon[];
}

interface OverpassResponse {
  elements?: OverpassWay[];
}

const M_PER_DEG_LAT = 110540;
const M_PER_DEG_LON = 111320;

const ROAD_WIDTHS: Record<string, number> = {
  motorway: 16,
  trunk: 15,
  primary: 14,
  secondary: 11,
  tertiary: 9,
  residential: 7,
  unclassified: 7,
  living_street: 6,
  service: 5,
  pedestrian: 5,
  track: 4,
  footway: 2.6,
  path: 2.2,
  steps: 2.2,
};

const ROAD_PRIORITY = [
  'primary',
  'secondary',
  'tertiary',
  'trunk',
  'motorway',
  'residential',
  'unclassified',
  'living_street',
  'pedestrian',
  'service',
  'footway',
  'path',
  'steps',
  'track',
];

const MAX_ROADS = 240;
const MAX_BUILDINGS = 420;

function hashString(text: string): number {
  let h = 2166136261;
  for (let i = 0; i < text.length; i++) {
    h ^= text.charCodeAt(i);
    h = Math.imul(h, 16777619);
  }
  return Math.abs(h);
}

export class RealCity {
  private meshes: Mesh[] = [];
  private active = false;
  private built = false;
  private spawn: CitySpawn = { x: 0, z: 0, yaw: 0 };

  constructor(private scene: Scene) {}

  public isActive(): boolean {
    return this.active;
  }

  public isBuilt(): boolean {
    return this.built;
  }

  public setActive(active: boolean): void {
    this.active = active;
    for (const mesh of this.meshes) mesh.setEnabled(active);
  }

  public getSpawnPoint(): CitySpawn {
    return this.spawn;
  }

  /**
   * Loads real streets and buildings around a point and builds them in 3D.
   * onProgress gets a percentage (0..100) and a short place label.
   */
  public async build(
    lat: number,
    lon: number,
    radiusMeters: number,
    onProgress: (pct: number, label: string) => void,
  ): Promise<CityBuildResult> {
    if (this.built) {
      for (const mesh of this.meshes) mesh.dispose();
      this.meshes = [];
      this.built = false;
    }

    const label = await this.reversePlaceName(lat, lon);
    onProgress(8, label);

    let ways: OverpassWay[] = [];
    let source: 'map' | 'fallback' = 'map';

    try {
      ways = await this.fetchWays(lat, lon, radiusMeters);
    } catch {
      ways = [];
    }
    onProgress(30, label);

    const roadWays = ways
      .filter((w) => w.tags?.highway && ROAD_WIDTHS[w.tags.highway] && (w.geometry?.length ?? 0) >= 2)
      .sort((a, b) => {
        const pa = ROAD_PRIORITY.indexOf(a.tags?.highway ?? '');
        const pb = ROAD_PRIORITY.indexOf(b.tags?.highway ?? '');
        return (pa < 0 ? 99 : pa) - (pb < 0 ? 99 : pb);
      })
      .slice(0, MAX_ROADS);

    if (roadWays.length < 4) {
      source = 'fallback';
      ways = [];
    }

    this.buildGround();
    this.buildRoads(roadWays, lat, lon);
    onProgress(60, label);

    const buildingWays = ways
      .filter((w) => w.tags?.building && (w.geometry?.length ?? 0) >= 4)
      .map((w) => {
        const pts = (w.geometry ?? []).map((p) => this.toLocal(p.lat, p.lon, lat, lon));
        const cx = pts.reduce((s, p) => s + p.x, 0) / pts.length;
        const cz = pts.reduce((s, p) => s + p.z, 0) / pts.length;
        return { way: w, pts, cx, cz, dist: Math.hypot(cx, cz) };
      })
      .filter((b) => b.dist < radiusMeters)
      .sort((a, b) => a.dist - b.dist)
      .slice(0, MAX_BUILDINGS);

    if (source === 'fallback') {
      this.buildFallbackGrid();
      onProgress(100, label);
      this.built = true;
      this.setActive(this.active);
      return { roads: 18, buildings: this.buildingsCountFallback, source, place: label };
    }

    this.buildBuildings(buildingWays);
    onProgress(90, label);

    this.pickSpawnFromRoads(roadWays, lat, lon);
    this.built = true;
    this.setActive(this.active);
    onProgress(100, label);

    return { roads: roadWays.length, buildings: buildingWays.length, source, place: label };
  }

  private buildingsCountFallback = 0;

  // ---------- map data ----------

  private async fetchWays(lat: number, lon: number, radius: number): Promise<OverpassWay[]> {
    const query =
      `[out:json][timeout:25];(` +
      `way["highway"](around:${radius},${lat},${lon});` +
      `way["building"](around:${radius},${lat},${lon});` +
      `);out geom;`;
    const controller = new AbortController();
    const timer = setTimeout(() => controller.abort(), 28000);
    try {
      const res = await fetch('https://overpass-api.de/api/interpreter', {
        method: 'POST',
        headers: { 'Content-Type': 'application/x-www-form-urlencoded' },
        body: 'data=' + encodeURIComponent(query),
        signal: controller.signal,
      });
      if (!res.ok) throw new Error(`Overpass error ${res.status}`);
      const json = (await res.json()) as OverpassResponse;
      return Array.isArray(json.elements) ? json.elements : [];
    } finally {
      clearTimeout(timer);
    }
  }

  private async reversePlaceName(lat: number, lon: number): Promise<string> {
    try {
      const controller = new AbortController();
      const timer = setTimeout(() => controller.abort(), 6000);
      try {
        const res = await fetch(
          `https://nominatim.openstreetmap.org/reverse?format=jsonv2&zoom=16&lat=${lat}&lon=${lon}`,
          { headers: { Accept: 'application/json' }, signal: controller.signal },
        );
        if (!res.ok) throw new Error('reverse failed');
        const data = (await res.json()) as { address?: Record<string, string>; display_name?: string };
        const a = data.address ?? {};
        const part = a.suburb || a.neighbourhood || a.quarter || a.village || a.town || a.city_district || a.city || '';
        const city = a.city || a.town || a.county || '';
        const name = part && city ? `${part}, ${city}` : part || city || data.display_name?.split(',')[0] || 'Kathmandu';
        return name;
      } finally {
        clearTimeout(timer);
      }
    } catch {
      return 'Kathmandu';
    }
  }

  private toLocal(lat: number, lon: number, lat0: number, lon0: number): { x: number; z: number } {
    return {
      x: (lon - lon0) * Math.cos((lat0 * Math.PI) / 180) * M_PER_DEG_LON,
      z: (lat - lat0) * M_PER_DEG_LAT,
    };
  }

  // ---------- geometry ----------

  private makeMat(name: string, color: Color3): StandardMaterial {
    const mat = new StandardMaterial(name, this.scene);
    mat.diffuseColor = color;
    mat.specularColor = new Color3(0.05, 0.05, 0.05);
    return mat;
  }

  private mergeInto(batches: Map<StandardMaterial, Mesh[]>): void {
    for (const [mat, list] of batches) {
      if (list.length === 0) continue;
      const merged = Mesh.MergeMeshes(list, true, true, undefined, false, false);
      if (merged) {
        merged.material = mat;
        merged.receiveShadows = true;
        this.meshes.push(merged);
      }
    }
  }

  private buildGround(): void {
    const groundMat = this.makeMat('cityGroundMat', new Color3(0.15, 0.16, 0.17));
    const ground = MeshBuilder.CreateGround('cityGround', { width: 900, height: 900, subdivisions: 1 }, this.scene);
    ground.position.y = -0.02;
    ground.material = groundMat;
    ground.receiveShadows = true;
    this.meshes.push(ground);
  }

  private buildRoads(roadWays: OverpassWay[], lat0: number, lon0: number): void {
    const roadMat = this.makeMat('cityRoadMat', new Color3(0.27, 0.28, 0.31));
    const mainRoadMat = this.makeMat('cityMainRoadMat', new Color3(0.36, 0.37, 0.40));
    const lineMat = this.makeMat('cityRoadLineMat', new Color3(0.95, 0.72, 0.18));

    const roads: Mesh[] = [];
    const mainRoads: Mesh[] = [];
    const lines: Mesh[] = [];
    let nearest: { x: number; z: number; dist: number } | null = null;

    for (const way of roadWays) {
      const highway = way.tags?.highway ?? 'residential';
      const width = ROAD_WIDTHS[highway] ?? 6;
      const isMain = highway === 'primary' || highway === 'secondary' || highway === 'tertiary' || highway === 'trunk' || highway === 'motorway';
      const pts = (way.geometry ?? []).map((p) => this.toLocal(p.lat, p.lon, lat0, lon0));

      for (let i = 0; i < pts.length - 1; i++) {
        const a = pts[i];
        const b = pts[i + 1];
        const dx = b.x - a.x;
        const dz = b.z - a.z;
        const len = Math.hypot(dx, dz);
        if (len < 0.5) continue;
        const mx = (a.x + b.x) / 2;
        const mz = (a.z + b.z) / 2;
        const yaw = Math.atan2(dx, dz);

        const seg = MeshBuilder.CreateBox('roadSeg', { width, height: 0.08, depth: len + 0.4 }, this.scene);
        seg.position.set(mx, 0.02, mz);
        seg.rotation.y = yaw;
        seg.material = isMain ? mainRoadMat : roadMat;
        (isMain ? mainRoads : roads).push(seg);

        if (isMain && width >= 9) {
          const line = MeshBuilder.CreateBox('roadLine', { width: 0.3, height: 0.03, depth: len }, this.scene);
          line.position.set(mx, 0.08, mz);
          line.rotation.y = yaw;
          line.material = lineMat;
          lines.push(line);
        }

        const d = Math.hypot(mx, mz);
        if (!nearest || d < nearest.dist) nearest = { x: mx, z: mz, dist: d };
      }
    }

    this.mergeInto(
      new Map<StandardMaterial, Mesh[]>([
        [roadMat, roads],
        [mainRoadMat, mainRoads],
        [lineMat, lines],
      ]),
    );

    if (nearest) {
      this.spawn = { x: nearest.x, z: nearest.z, yaw: 0 };
    }
  }

  private buildBuildings(
    buildings: { way: OverpassWay; pts: { x: number; z: number }[]; cx: number; cz: number; dist: number }[],
  ): void {
    const palette: [string, Color3][] = [
      ['cityPlaster', new Color3(0.86, 0.82, 0.74)],
      ['cityTerracotta', new Color3(0.66, 0.36, 0.26)],
      ['cityBrick', new Color3(0.58, 0.27, 0.23)],
      ['cityBlue', new Color3(0.61, 0.70, 0.79)],
      ['cityGrey', new Color3(0.55, 0.55, 0.58)],
      ['cityGreen', new Color3(0.60, 0.70, 0.58)],
    ];
    const mats = palette.map(([name, color]) => this.makeMat(`cityB_${name}`, color));
    const batches = new Map<StandardMaterial, Mesh[]>(mats.map((m) => [m, []]));

    for (const b of buildings) {
      let minX = Infinity;
      let maxX = -Infinity;
      let minZ = Infinity;
      let maxZ = -Infinity;
      for (const p of b.pts) {
        if (p.x < minX) minX = p.x;
        if (p.x > maxX) maxX = p.x;
        if (p.z < minZ) minZ = p.z;
        if (p.z > maxZ) maxZ = p.z;
      }
      const w = maxX - minX;
      const d = maxZ - minZ;
      if (w < 3 || d < 3 || w > 70 || d > 70) continue;

      const levels = Number(b.way.tags?.['building:levels'] ?? '0');
      const hash = hashString(String(b.way.id));
      const height = levels > 0 && levels < 20 ? levels * 3.1 : 6 + (hash % 5) * 2.4;

      const box = MeshBuilder.CreateBox('cityBuilding', { width: w * 0.9, height, depth: d * 0.9 }, this.scene);
      box.position.set((minX + maxX) / 2, height / 2, (minZ + maxZ) / 2);
      const mat = mats[hash % mats.length];
      box.material = mat;
      batches.get(mat)!.push(box);
    }

    this.mergeInto(batches);
  }

  private buildFallbackGrid(): void {
    const roadMat = this.makeMat('cityRoadFallbackMat', new Color3(0.30, 0.31, 0.34));
    const plasterMat = this.makeMat('cityFallbackPlaster', new Color3(0.80, 0.74, 0.66));
    const brickMat = this.makeMat('cityFallbackBrick', new Color3(0.60, 0.32, 0.25));

    const roadMeshes: Mesh[] = [];
    for (let i = -4; i <= 4; i++) {
      const h = MeshBuilder.CreateBox('fbRoad', { width: 620, height: 0.08, depth: 8 }, this.scene);
      h.position.set(0, 0.02, i * 68);
      h.material = roadMat;
      roadMeshes.push(h);
      const v = MeshBuilder.CreateBox('fbRoad', { width: 8, height: 0.08, depth: 620 }, this.scene);
      v.position.set(i * 68, 0.03, 0);
      v.material = roadMat;
      roadMeshes.push(v);
    }
    this.mergeInto(new Map<StandardMaterial, Mesh[]>([[roadMat, roadMeshes]]));

    const plaster: Mesh[] = [];
    const brick: Mesh[] = [];
    let count = 0;
    for (let bx = -4; bx <= 3; bx++) {
      for (let bz = -4; bz <= 3; bz++) {
        for (let k = 0; k < 3; k++) {
          const hash = Math.abs(bx * 73856093 + bz * 19349663 + k * 83492791);
          const w = 16 + (hash % 14);
          const d = 16 + ((hash >> 3) % 14);
          const height = 7 + (hash % 6) * 2.6;
          const x = bx * 68 + 20 + (k % 2) * 20 + ((hash >> 5) % 5);
          const z = bz * 68 + 20 + Math.floor(k / 2) * 22 + ((hash >> 7) % 5);
          const box = MeshBuilder.CreateBox('fbBuilding', { width: w, height, depth: d }, this.scene);
          box.position.set(x, height / 2, z);
          const mat = hash % 2 === 0 ? plasterMat : brickMat;
          box.material = mat;
          (mat === plasterMat ? plaster : brick).push(box);
          count++;
        }
      }
    }
    this.mergeInto(
      new Map<StandardMaterial, Mesh[]>([
        [plasterMat, plaster],
        [brickMat, brick],
      ]),
    );
    this.buildingsCountFallback = count;
    this.spawn = { x: 0, z: 6, yaw: 0 };
  }

  private pickSpawnFromRoads(roadWays: OverpassWay[], lat0: number, lon0: number): void {
    // Spawn on the road point nearest to the requested place.
    let best: { x: number; z: number; yaw: number; dist: number } | null = null;
    for (const way of roadWays) {
      const pts = (way.geometry ?? []).map((p) => this.toLocal(p.lat, p.lon, lat0, lon0));
      for (let i = 0; i < pts.length - 1; i++) {
        const a = pts[i];
        const b = pts[i + 1];
        const dx = b.x - a.x;
        const dz = b.z - a.z;
        const len = Math.hypot(dx, dz);
        if (len < 0.5) continue;
        const mx = (a.x + b.x) / 2;
        const mz = (a.z + b.z) / 2;
        const dist = Math.hypot(mx, mz);
        if (!best || dist < best.dist) {
          best = { x: mx, z: mz, yaw: Math.atan2(dx, dz), dist };
        }
      }
    }
    if (best) this.spawn = { x: best.x, z: best.z, yaw: best.yaw };
  }
}
