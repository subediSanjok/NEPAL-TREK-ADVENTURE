import { Color3, Mesh, MeshBuilder, Scene, StandardMaterial, Texture, TransformNode } from '@babylonjs/core';
import type { MapBaseLayer } from '../ui/NepalWorldMap';

const EARTH_CIRCUMFERENCE_M = 40075016.686;

/**
 * Projects actual OpenStreetMap / Satellite / Topographic street map tiles (showing ALL real roads
 * of Kathmandu, Pokhara, or any chosen Nepal starting city) directly onto the 3D ground plane
 * and keeps real GPS (lat, lon) coordinates synchronized with 3D driving.
 */
export class RealMapGround {
  public readonly root: TransformNode;
  private tiles: Mesh[] = [];
  private originLat = 27.7172; // Kathmandu (Thamel)
  private originLon = 85.3240;
  private centerTileX = 0;
  private centerTileY = 0;
  private tileMeters = 540;
  private readonly zoom = 16; // Street-level zoom showing every road, lane & highway!
  private layer: Exclude<MapBaseLayer, 'tactical'> = 'streets';
  private active = false;

  constructor(private scene: Scene) {
    this.root = new TransformNode('realMapGroundRoot', scene);
    this.root.setEnabled(false);
  }

  public isActive(): boolean {
    return this.active;
  }

  public activateAt(lat: number, lon: number, layer: Exclude<MapBaseLayer, 'tactical'> = 'streets'): void {
    this.originLat = lat;
    this.originLon = lon;
    this.layer = layer;
    this.active = true;
    this.root.setEnabled(true);

    const latRad = (lat * Math.PI) / 180;
    this.tileMeters = (EARTH_CIRCUMFERENCE_M * Math.cos(latRad)) / Math.pow(2, this.zoom);

    const [tx, ty] = this.latLonToTile(lat, lon, this.zoom);
    this.centerTileX = Math.floor(tx);
    this.centerTileY = Math.floor(ty);
    this.rebuildTileGrid();
  }

  public deactivate(): void {
    this.active = false;
    this.root.setEnabled(false);
  }

  public setLayer(layer: Exclude<MapBaseLayer, 'tactical'>): void {
    if (this.layer === layer) return;
    this.layer = layer;
    if (this.active) this.rebuildTileGrid();
  }

  /** Converts 3D world (x, z) meters from start origin to exact real-world GPS (lat, lon). */
  public worldToLatLon(worldX: number, worldZ: number): { lat: number; lon: number } {
    const metersPerDegLat = 111320;
    const metersPerDegLon = 111320 * Math.cos((this.originLat * Math.PI) / 180);
    return {
      lat: this.originLat + worldZ / metersPerDegLat,
      lon: this.originLon + worldX / metersPerDegLon,
    };
  }

  public updateAroundPlayer(worldX: number, worldZ: number): void {
    if (!this.active) return;
    const { lat, lon } = this.worldToLatLon(worldX, worldZ);
    const [tx, ty] = this.latLonToTile(lat, lon, this.zoom);
    const curX = Math.floor(tx);
    const curY = Math.floor(ty);
    if (curX !== this.centerTileX || curY !== this.centerTileY) {
      this.centerTileX = curX;
      this.centerTileY = curY;
      this.rebuildTileGrid();
    }
  }

  private rebuildTileGrid(): void {
    this.tiles.forEach((m) => m.dispose());
    this.tiles = [];

    const [originTx, originTy] = this.latLonToTile(this.originLat, this.originLon, this.zoom);

    // 3x3 real map tile grid (~1.6 km x 1.6 km of real Kathmandu streets around the vehicle)
    for (let dx = -1; dx <= 1; dx++) {
      for (let dz = -1; dz <= 1; dz++) {
        const tx = this.centerTileX + dx;
        const ty = this.centerTileY + dz;

        const worldCenterX = (tx + 0.5 - originTx) * this.tileMeters;
        const worldCenterZ = (originTy - (ty + 0.5)) * this.tileMeters;

        const plane = MeshBuilder.CreateGround(
          `realTile_${tx}_${ty}`,
          { width: this.tileMeters, height: this.tileMeters, subdivisions: 2 },
          this.scene,
        );
        plane.position.set(worldCenterX, 0, worldCenterZ);
        plane.parent = this.root;
        plane.receiveShadows = true;

        const mat = new StandardMaterial(`realTileMat_${tx}_${ty}`, this.scene);
        const url = this.tileUrl(this.zoom, tx, ty);
        const tex = new Texture(url, this.scene, false, true);
        tex.anisotropicFilteringLevel = 8;
        mat.diffuseTexture = tex;
        mat.specularColor = new Color3(0.05, 0.05, 0.05);
        plane.material = mat;

        this.tiles.push(plane);
      }
    }
  }

  private tileUrl(z: number, x: number, y: number): string {
    if (this.layer === 'satellite') {
      return `https://server.arcgisonline.com/ArcGIS/rest/services/World_Imagery/MapServer/tile/${z}/${y}/${x}`;
    }
    if (this.layer === 'topo') {
      return `https://tile.opentopomap.org/${z}/${x}/${y}.png`;
    }
    return `https://tile.openstreetmap.org/${z}/${x}/${y}.png`;
  }

  private latLonToTile(lat: number, lon: number, z: number): [number, number] {
    const n = Math.pow(2, z);
    const x = ((lon + 180) / 360) * n;
    const rad = (lat * Math.PI) / 180;
    const y = ((1 - Math.log(Math.tan(rad) + 1 / Math.cos(rad)) / Math.PI) / 2) * n;
    return [x, y];
  }
}
