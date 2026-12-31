import {
  Color3,
  DynamicTexture,
  Mesh,
  MeshBuilder,
  Scene,
  StandardMaterial,
  Texture,
  TransformNode,
  Vector3,
} from '@babylonjs/core';
import { ProceduralTextures } from './ProceduralTextures';

/**
 * Real 3D Kathmandu Departure Plaza -> Scenic Nepal Highway -> Destination Arrival Gate.
 * Replaces blurry ground-level map tiles with crisp 3D asphalt roads, lane markings,
 * Nepali buildings, street lamps, distant Himalayan peaks, and a real Destination Arrival Bay,
 * while staying synchronized with the real-time OpenStreetMap GPS panel.
 */
export class RealRoadCorridor {
  public readonly root: TransformNode;
  public readonly destinationZ = 760;
  private active = false;
  private originLat = 27.7172;
  private originLon = 85.3240;
  private destLat = 28.2096;
  private destLon = 83.9856;
  private destBannerMat: StandardMaterial | null = null;
  private clouds: Mesh[] = [];
  private flags: { mesh: Mesh; phase: number }[] = [];

  constructor(private scene: Scene, addShadow?: (m: Mesh) => void) {
    this.root = new TransformNode('realRoadCorridorRoot', scene);
    this.buildCorridor(addShadow);
    this.root.setEnabled(false);
  }

  public isActive(): boolean {
    return this.active;
  }

  public activate(startLat: number, startLon: number, destLat: number, destLon: number, destName: string): void {
    this.originLat = startLat;
    this.originLon = startLon;
    this.destLat = destLat;
    this.destLon = destLon;
    this.active = true;
    this.root.setEnabled(true);
    this.updateBannerTexture(destName);
  }

  public deactivate(): void {
    this.active = false;
    this.root.setEnabled(false);
  }

  /** Road centerline X(z) with gentle scenic highway curves. */
  public roadCenterX(z: number): number {
    if (z < 55 || z > this.destinationZ - 45) return 0;
    return Math.sin((z - 55) * 0.011) * 16;
  }

  /** Maps 3D highway progress (z: 0 -> destinationZ) onto the real GPS route between Start and Destination. */
  public worldToTripGps(worldX: number, worldZ: number): { lat: number; lon: number; progress01: number } {
    const t = Math.max(0, Math.min(1, worldZ / this.destinationZ));
    const lat = this.originLat + (this.destLat - this.originLat) * t;
    const lon = this.originLon + (this.destLon - this.originLon) * t + (worldX / 111320);
    return { lat, lon, progress01: t };
  }

  public distanceToDestination(pos: Vector3): number {
    return Math.hypot(pos.x, this.destinationZ - pos.z);
  }

  private buildCorridor(addShadow?: (m: Mesh) => void): void {
    const roadTex = this.createAsphaltRoadTexture();
    const stoneTex = ProceduralTextures.createStoneMasonry(this.scene);
    const woodTex = ProceduralTextures.createWoodPlanks(this.scene);

    const roadMat = new StandardMaterial('highwayAsphaltMat', this.scene);
    roadMat.diffuseTexture = roadTex;
    roadMat.specularColor = new Color3(0.15, 0.15, 0.15);

    const groundMat = new StandardMaterial('valleyFloorMat', this.scene);
    const detail = ProceduralTextures.createTerrainDetail(this.scene, 42, 42);
    groundMat.diffuseTexture = detail.albedo;
    groundMat.diffuseColor = new Color3(0.28, 0.44, 0.24);
    groundMat.specularColor = new Color3(0.05, 0.05, 0.05);

    const curbMat = new StandardMaterial('curbMat', this.scene);
    curbMat.diffuseColor = new Color3(0.76, 0.75, 0.72);

    const brickMat = new StandardMaterial('ktmBrickMat', this.scene);
    brickMat.diffuseTexture = stoneTex;
    brickMat.diffuseColor = new Color3(0.82, 0.56, 0.44);

    const plasterMat = new StandardMaterial('ktmPlasterMat', this.scene);
    plasterMat.diffuseColor = new Color3(0.92, 0.89, 0.82);

    const timberMat = new StandardMaterial('ktmTimberMat', this.scene);
    timberMat.diffuseTexture = woodTex;

    const roofMat = new StandardMaterial('ktmRoofMat', this.scene);
    roofMat.diffuseColor = new Color3(0.58, 0.20, 0.16);

    const lampGlow = new StandardMaterial('lampGlowMat', this.scene);
    lampGlow.emissiveColor = new Color3(1.0, 0.90, 0.60);

    const bayGreen = new StandardMaterial('boardingBayMat', this.scene);
    bayGreen.emissiveColor = new Color3(0.18, 0.78, 0.40);
    bayGreen.alpha = 0.45;

    const destGold = new StandardMaterial('destArchMat', this.scene);
    destGold.emissiveColor = new Color3(0.92, 0.70, 0.22);

    // 1. Wide Green Valley Floor
    const floor = MeshBuilder.CreateGround('corridorGround', { width: 420, height: 1050, subdivisions: 2 }, this.scene);
    floor.position.set(0, -0.06, 390);
    floor.parent = this.root;
    floor.material = groundMat;
    floor.receiveShadows = true;

    // 2. Departure Plaza Asphalt Pad (Kathmandu Bus Park / Thamel)
    const plaza = MeshBuilder.CreateGround('departurePlaza', { width: 38, height: 64, subdivisions: 1 }, this.scene);
    plaza.position.set(0, 0.01, 14);
    plaza.parent = this.root;
    plaza.material = roadMat;
    plaza.receiveShadows = true;

    // Boarding Bay Markings (Bus Bay on right, Bike Bay on left)
    const busBay = MeshBuilder.CreateGround('busBayMarker', { width: 4.6, height: 12.5 }, this.scene);
    busBay.position.set(6.5, 0.03, 12);
    busBay.parent = this.root;
    busBay.material = bayGreen;

    const bikeBay = MeshBuilder.CreateGround('bikeBayMarker', { width: 3.0, height: 4.2 }, this.scene);
    bikeBay.position.set(-5.5, 0.03, 10);
    bikeBay.parent = this.root;
    bikeBay.material = bayGreen;

    // 3. Curved 2-Lane Nepal Highway Segments from z = 40 to z = destinationZ + 30
    const segLen = 20;
    for (let z = 40; z <= this.destinationZ + 20; z += segLen) {
      const x0 = this.roadCenterX(z);
      const x1 = this.roadCenterX(z + segLen);
      const midX = (x0 + x1) * 0.5;
      const midZ = z + segLen * 0.5;
      const angle = Math.atan2(x1 - x0, segLen);

      const seg = MeshBuilder.CreateBox(`roadSeg_${z}`, { width: 12.5, height: 0.08, depth: segLen + 1.6 }, this.scene);
      seg.position.set(midX, 0.0, midZ);
      seg.rotation.y = angle;
      seg.parent = this.root;
      seg.material = roadMat;
      seg.receiveShadows = true;

      // Roadside curbs / kilometer posts
      if (z % 40 === 0) {
        for (const side of [-1, 1]) {
          const post = MeshBuilder.CreateCylinder(`lamp_${z}_${side}`, { diameter: 0.18, height: 5.5, tessellation: 6 }, this.scene);
          post.position.set(midX + side * 7.6, 2.75, midZ);
          post.parent = this.root;
          post.material = curbMat;

          const bulb = MeshBuilder.CreateSphere(`bulb_${z}_${side}`, { diameter: 0.45, segments: 6 }, this.scene);
          bulb.position.set(midX + side * 7.2, 5.4, midZ);
          bulb.parent = this.root;
          bulb.material = lampGlow;
        }
      }
    }

    // 4. Kathmandu City Buildings around Departure Plaza & Roadside Villages
    const buildHouse = (name: string, x: number, z: number, w: number, h: number, d: number, isBrick: boolean) => {
      const b = MeshBuilder.CreateBox(name, { width: w, height: h, depth: d }, this.scene);
      b.position.set(x, h * 0.5, z);
      b.parent = this.root;
      b.material = isBrick ? brickMat : plasterMat;
      b.receiveShadows = true;
      addShadow?.(b);

      const roof = MeshBuilder.CreateBox(name + '_r', { width: w + 0.8, height: 0.55, depth: d + 0.8 }, this.scene);
      roof.position.set(0, h * 0.5 + 0.28, 0);
      roof.parent = b;
      roof.material = roofMat;

      const win = MeshBuilder.CreateBox(name + '_w', { width: w * 0.55, height: 1.2, depth: d + 0.1 }, this.scene);
      win.position.set(0, h * 0.1, 0);
      win.parent = b;
      win.material = lampGlow;
    };

    // Kathmandu Departure Street (left & right of plaza)
    for (let i = 0; i < 6; i++) {
      const bz = -6 + i * 14;
      buildHouse(`ktmLeft_${i}`, -24, bz, 9.5, 6.5 + (i % 3) * 2.2, 8.5, i % 2 === 0);
      buildHouse(`ktmRight_${i}`, 24, bz, 9.5, 7.0 + ((i + 1) % 3) * 2.0, 8.5, i % 2 === 1);
    }

    // Roadside villages & pine trees along the highway
    const pineMat = new StandardMaterial('corridorPine', this.scene);
    pineMat.diffuseColor = new Color3(0.13, 0.34, 0.18);
    for (let z = 90; z < this.destinationZ - 30; z += 45) {
      const cx = this.roadCenterX(z);
      if (z % 135 === 0) {
        buildHouse(`roadVillage_${z}`, cx + 18, z, 8.5, 5.2, 7.0, true);
      }
      for (const side of [-1, 1]) {
        const tx = cx + side * (13 + (z % 7));
        const trunk = MeshBuilder.CreateCylinder(`cTrunk_${z}_${side}`, { diameter: 0.45, height: 2.6, tessellation: 6 }, this.scene);
        trunk.position.set(tx, 1.3, z + side * 6);
        trunk.parent = this.root;
        trunk.material = timberMat;

        const cone = MeshBuilder.CreateCylinder(`cCone_${z}_${side}`, { diameterTop: 0.1, diameterBottom: 3.6, height: 6.4, tessellation: 7 }, this.scene);
        cone.position.set(tx, 5.0, z + side * 6);
        cone.parent = this.root;
        cone.material = pineMat;
      }
    }

    // 5. Distant Snow-Capped Himalayan Peaks on the Horizon
    const peakMat = new StandardMaterial('horizonPeakMat', this.scene);
    peakMat.diffuseColor = new Color3(0.92, 0.95, 1.0);
    for (let i = -3; i <= 3; i++) {
      const pk = MeshBuilder.CreateCylinder(`horizonPeak_${i}`, { diameterTop: 4, diameterBottom: 150, height: 135 + Math.abs(i) * 18, tessellation: 5 }, this.scene);
      pk.position.set(i * 105, 62, this.destinationZ + 220);
      pk.parent = this.root;
      pk.material = peakMat;
    }

    // 6. Destination Welcome Gate Archway & Arrival Plaza
    const destPlaza = MeshBuilder.CreateGround('destPlaza', { width: 34, height: 36 }, this.scene);
    destPlaza.position.set(0, 0.02, this.destinationZ);
    destPlaza.parent = this.root;
    destPlaza.material = roadMat;

    const pillarL = MeshBuilder.CreateBox('destPillarL', { width: 1.4, height: 8.5, depth: 1.4 }, this.scene);
    pillarL.position.set(-8.5, 4.25, this.destinationZ);
    pillarL.parent = this.root;
    pillarL.material = destGold;

    const pillarR = MeshBuilder.CreateBox('destPillarR', { width: 1.4, height: 8.5, depth: 1.4 }, this.scene);
    pillarR.position.set(8.5, 4.25, this.destinationZ);
    pillarR.parent = this.root;
    pillarR.material = destGold;

    const banner = MeshBuilder.CreateBox('destBanner', { width: 18.4, height: 2.2, depth: 0.6 }, this.scene);
    banner.position.set(0, 7.8, this.destinationZ);
    banner.parent = this.root;
    this.destBannerMat = new StandardMaterial('destBannerMat', this.scene);
    this.destBannerMat.emissiveColor = new Color3(0.9, 0.9, 0.9);
    banner.material = this.destBannerMat;

    const arrivalPad = MeshBuilder.CreateGround('destArrivalPad', { width: 14, height: 14 }, this.scene);
    arrivalPad.position.set(0, 0.04, this.destinationZ + 4);
    arrivalPad.parent = this.root;
    arrivalPad.material = bayGreen;

    // 7. Natural Himalayan Vibes: Shimmering Roadside Mountain River, Drifting Clouds & Highway Prayer Flags
    const riverMat = new StandardMaterial('highwayRiverMat', this.scene);
    riverMat.diffuseColor = new Color3(0.10, 0.42, 0.62);
    riverMat.specularColor = new Color3(0.8, 0.9, 1.0);
    riverMat.alpha = 0.88;
    const river = MeshBuilder.CreateGround('trishuliRiver', { width: 28, height: 900, subdivisions: 2 }, this.scene);
    river.position.set(-48, -0.02, 420);
    river.parent = this.root;
    river.material = riverMat;

    const cloudMat = new StandardMaterial('himalayanCloudMat', this.scene);
    cloudMat.emissiveColor = new Color3(0.95, 0.97, 1.0);
    cloudMat.alpha = 0.72;
    cloudMat.disableLighting = true;
    for (let i = 0; i < 16; i++) {
      const c = MeshBuilder.CreateSphere(`cloud_${i}`, { diameterX: 34 + (i % 4) * 14, diameterY: 7, diameterZ: 22 }, this.scene);
      c.position.set(((i * 73) % 320) - 160, 68 + (i % 3) * 14, 40 + i * 52);
      c.parent = this.root;
      c.material = cloudMat;
      this.clouds.push(c);
    }

    const flagCols = [
      new Color3(0.16, 0.44, 0.80),
      new Color3(0.95, 0.95, 0.95),
      new Color3(0.80, 0.19, 0.18),
      new Color3(0.20, 0.56, 0.32),
      new Color3(0.92, 0.74, 0.18),
    ];
    const flagMats = flagCols.map((col, idx) => {
      const m = new StandardMaterial(`hwFlag_${idx}`, this.scene);
      m.diffuseColor = col;
      m.backFaceCulling = false;
      return m;
    });
    for (let z = 120; z < this.destinationZ - 40; z += 180) {
      const cx = this.roadCenterX(z);
      for (let i = 0; i < 10; i++) {
        const t = (i + 0.5) / 10;
        const fx = cx - 9 + t * 18;
        const fy = 7.4 - Math.sin(t * Math.PI) * 0.9;
        const fl = MeshBuilder.CreatePlane(`hwFlag_${z}_${i}`, { width: 1.0, height: 0.7 }, this.scene);
        fl.position.set(fx, fy, z);
        fl.parent = this.root;
        fl.material = flagMats[i % flagMats.length];
        this.flags.push({ mesh: fl, phase: i * 0.5 + z * 0.01 });
      }
    }
  }

  public updateVibes(dt: number, elapsed: number): void {
    if (!this.active) return;
    for (const c of this.clouds) {
      c.position.x += dt * 1.4;
      if (c.position.x > 190) c.position.x = -190;
    }
    for (const f of this.flags) {
      f.mesh.rotation.x = Math.sin(elapsed * 3.4 + f.phase) * 0.3;
    }
  }

  private updateBannerTexture(destName: string): void {
    if (!this.destBannerMat) return;
    const tex = new DynamicTexture('destSignTex', { width: 512, height: 96 }, this.scene, false);
    const ctx = tex.getContext();
    ctx.fillStyle = '#17241f';
    ctx.fillRect(0, 0, 512, 96);
    ctx.strokeStyle = '#e5b44b';
    ctx.lineWidth = 6;
    ctx.strokeRect(4, 4, 504, 88);
    tex.drawText(`WELCOME TO ${destName.toUpperCase()}`, null, 60, 'bold 28px Segoe UI, sans-serif', '#e5b44b', null, true);
    this.destBannerMat.diffuseTexture = tex;
  }

  private createAsphaltRoadTexture(): DynamicTexture {
    const tex = new DynamicTexture('asphaltTex', { width: 256, height: 256 }, this.scene, true);
    const ctx = tex.getContext();
    ctx.fillStyle = '#2d3034';
    ctx.fillRect(0, 0, 256, 256);

    // Asphalt grain
    for (let i = 0; i < 2500; i++) {
      const x = (i * 53) % 256;
      const y = (i * 97) % 256;
      ctx.fillStyle = i % 2 === 0 ? 'rgba(255,255,255,0.06)' : 'rgba(0,0,0,0.12)';
      ctx.fillRect(x, y, 2, 2);
    }

    // White highway edge lines
    ctx.fillStyle = '#e6e6e6';
    ctx.fillRect(14, 0, 6, 256);
    ctx.fillRect(236, 0, 6, 256);

    // Dashed Himalayan Gold center highway divider
    ctx.fillStyle = '#e5b44b';
    ctx.fillRect(125, 16, 6, 96);
    ctx.fillRect(125, 144, 6, 96);

    tex.update();
    tex.wrapU = Texture.WRAP_ADDRESSMODE;
    tex.wrapV = Texture.WRAP_ADDRESSMODE;
    return tex;
  }
}
