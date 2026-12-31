import {
  Color3,
  Color4,
  DirectionalLight,
  HemisphericLight,
  Mesh,
  MeshBuilder,
  Scene,
  StandardMaterial,
  Vector3,
  VertexBuffer,
  VertexData,
} from '@babylonjs/core';
import { GAME_CONFIG } from '../config/gameConfig';
import { heightAt, slopeAt } from './heightmap';

function smoothstep(a: number, b: number, x: number): number {
  const t = Math.min(1, Math.max(0, (x - a) / (b - a)));
  return t * t * (3 - 2 * t);
}

/**
 * Builds the Milestone 1 procedural Himalayan environment in Babylon.js:
 * vertex-colored terrain (grass, dirt, rock, snow), reflective mountain lake,
 * instanced pine/rhododendron forest, small Himalayan village, stupa, and swaying prayer flags.
 */
export class HimalayanWorld {
  private prayerFlags: { mesh: Mesh; phase: number }[] = [];

  constructor(private scene: Scene) {
    this.setupLightingAndAtmosphere();
    this.buildTerrain();
    this.buildLake();
    this.buildVillage();
    this.buildForestAndRocks();
    this.buildPrayerFlags();
  }

  private setupLightingAndAtmosphere(): void {
    this.scene.clearColor = new Color4(0.56, 0.74, 0.90, 1);
    this.scene.fogMode = Scene.FOGMODE_EXP2;
    this.scene.fogDensity = 0.0042;
    this.scene.fogColor = new Color3(0.68, 0.78, 0.88);

    const hemi = new HemisphericLight('hemiLight', new Vector3(0, 1, 0), this.scene);
    hemi.intensity = 0.65;
    hemi.diffuse = new Color3(0.92, 0.95, 1.0);
    hemi.groundColor = new Color3(0.28, 0.30, 0.25);

    const sun = new DirectionalLight('himalayanSun', new Vector3(-0.55, -0.75, -0.35).normalize(), this.scene);
    sun.intensity = 1.25;
    sun.diffuse = new Color3(1.0, 0.93, 0.80);
  }

  private buildTerrain(): void {
    const size = GAME_CONFIG.worldSize;
    const segs = GAME_CONFIG.terrainSubdivisions;
    const half = size * 0.5;
    const stride = segs + 1;

    const positions: number[] = [];
    const indices: number[] = [];
    const colors: number[] = [];
    const uvs: number[] = [];

    for (let iz = 0; iz <= segs; iz++) {
      const z = (iz / segs) * size - half;
      for (let ix = 0; ix <= segs; ix++) {
        const x = (ix / segs) * size - half;
        const y = heightAt(x, z);
        const slope = slopeAt(x, z);

        positions.push(x, y, z);
        uvs.push(ix / segs, iz / segs);

        // Blend grass -> soil -> rock -> snow by elevation and slope
        const grass = new Color3(0.22, 0.42, 0.18);
        const soil = new Color3(0.46, 0.38, 0.27);
        const rock = new Color3(0.40, 0.40, 0.41);
        const snow = new Color3(0.94, 0.96, 1.0);

        const c = Color3.Lerp(grass, soil, smoothstep(16, 30, y));
        const rockMix = Math.max(smoothstep(28, 46, y), smoothstep(0.62, 1.25, slope));
        Color3.LerpToRef(c, rock, rockMix, c);
        const snowMix = smoothstep(42, 58, y) * (1 - smoothstep(0.9, 1.6, slope) * 0.65);
        Color3.LerpToRef(c, snow, snowMix, c);

        // Sandy shoreline near lake water level
        const shore = 1 - smoothstep(GAME_CONFIG.waterLevelY - 0.5, GAME_CONFIG.waterLevelY + 2.2, y);
        Color3.LerpToRef(c, soil, shore * 0.75, c);

        colors.push(c.r, c.g, c.b, 1);
      }
    }

    for (let iz = 0; iz < segs; iz++) {
      for (let ix = 0; ix < segs; ix++) {
        const a = iz * stride + ix;
        const b = a + 1;
        const c = a + stride;
        const d = c + 1;
        indices.push(a, c, b, b, c, d);
      }
    }

    const normals: number[] = [];
    VertexData.ComputeNormals(positions, indices, normals);

    const mesh = new Mesh('himalayanTerrain', this.scene);
    const vdata = new VertexData();
    vdata.positions = positions;
    vdata.indices = indices;
    vdata.normals = normals;
    vdata.uvs = uvs;
    vdata.colors = colors;
    vdata.applyToMesh(mesh);
    mesh.setVerticesData(VertexBuffer.ColorKind, colors);

    const mat = new StandardMaterial('terrainMat', this.scene);
    mat.specularColor = new Color3(0.08, 0.08, 0.08);
    mat.roughness = 0.95;
    mesh.material = mat;
    mesh.freezeWorldMatrix();
  }

  private buildLake(): void {
    const { lakeCenter, waterLevelY } = GAME_CONFIG;
    const lake = MeshBuilder.CreateDisc('himalayanLake', { radius: lakeCenter.radius * 1.15, tessellation: 40 }, this.scene);
    lake.rotation.x = Math.PI / 2;
    lake.position.set(lakeCenter.x, waterLevelY, lakeCenter.z);

    const waterMat = new StandardMaterial('lakeWaterMat', this.scene);
    waterMat.diffuseColor = new Color3(0.10, 0.36, 0.52);
    waterMat.specularColor = new Color3(0.85, 0.92, 1.0);
    waterMat.specularPower = 64;
    waterMat.alpha = 0.88;
    lake.material = waterMat;
    lake.freezeWorldMatrix();
  }

  private buildVillage(): void {
    const { villageCenter } = GAME_CONFIG;
    const plaster = this.makeMat('villagePlaster', new Color3(0.88, 0.85, 0.78));
    const stone = this.makeMat('villageStone', new Color3(0.48, 0.46, 0.43));
    const timber = this.makeMat('villageTimber', new Color3(0.36, 0.22, 0.13));
    const roofRed = this.makeMat('roofRed', new Color3(0.68, 0.20, 0.18));
    const roofBlue = this.makeMat('roofBlue', new Color3(0.20, 0.38, 0.58));
    const gold = this.makeMat('stupaGold', new Color3(0.90, 0.71, 0.28));
    const windowGlow = this.makeMat('windowGlow', new Color3(1.0, 0.84, 0.50), new Color3(0.85, 0.58, 0.18));

    const houses = [
      { dx: -10, dz: -6, w: 7, d: 5.5, h: 4.2, rot: 0.2, roof: roofRed },
      { dx: 8, dz: -8, w: 8.5, d: 6.0, h: 4.8, rot: -0.35, roof: roofBlue },
      { dx: -6, dz: 10, w: 6.5, d: 5.0, h: 3.9, rot: 0.5, roof: roofBlue },
      { dx: 11, dz: 8, w: 9.2, d: 6.2, h: 5.4, rot: -0.15, roof: roofRed }, // Mountain Lodge
    ];

    houses.forEach((h, i) => {
      const x = villageCenter.x + h.dx;
      const z = villageCenter.z + h.dz;
      const y = heightAt(x, z);

      const base = MeshBuilder.CreateBox(`houseBase_${i}`, { width: h.w + 0.6, height: 1.6, depth: h.d + 0.6 }, this.scene);
      base.position.set(x, y + 0.2, z);
      base.rotation.y = h.rot;
      base.material = stone;

      const walls = MeshBuilder.CreateBox(`houseWalls_${i}`, { width: h.w, height: h.h, depth: h.d }, this.scene);
      walls.position.set(0, h.h * 0.5 + 0.5, 0);
      walls.parent = base;
      walls.material = plaster;

      const roof = MeshBuilder.CreateCylinder(`houseRoof_${i}`, { diameterTop: 0.4, diameterBottom: Math.max(h.w, h.d) * 1.45, height: 2.6, tessellation: 4 }, this.scene);
      roof.position.set(0, h.h + 1.8, 0);
      roof.rotation.y = Math.PI / 4;
      roof.parent = base;
      roof.material = h.roof;

      const door = MeshBuilder.CreateBox(`houseDoor_${i}`, { width: 1.2, height: 2.2, depth: 0.12 }, this.scene);
      door.position.set(0, 1.8, h.d * 0.5 + 0.05);
      door.parent = base;
      door.material = timber;

      const win = MeshBuilder.CreateBox(`houseWin_${i}`, { width: 1.3, height: 1.0, depth: 0.12 }, this.scene);
      win.position.set(h.w * 0.28, 2.9, h.d * 0.5 + 0.05);
      win.parent = base;
      win.material = windowGlow;
    });

    // White & Gold Himalayan Stupa (Chorten)
    const sx = villageCenter.x;
    const sz = villageCenter.z + 2;
    const sy = heightAt(sx, sz);
    const plinth = MeshBuilder.CreateBox('stupaPlinth', { width: 3.8, height: 1.1, depth: 3.8 }, this.scene);
    plinth.position.set(sx, sy + 0.55, sz);
    plinth.material = plaster;

    const dome = MeshBuilder.CreateSphere('stupaDome', { diameter: 2.8, segments: 10 }, this.scene);
    dome.position.set(0, 1.5, 0);
    dome.parent = plinth;
    dome.material = plaster;

    const spire = MeshBuilder.CreateCylinder('stupaSpire', { diameterTop: 0.1, diameterBottom: 0.9, height: 2.8, tessellation: 8 }, this.scene);
    spire.position.set(0, 3.6, 0);
    spire.parent = plinth;
    spire.material = gold;
  }

  private buildForestAndRocks(): void {
    const trunkMat = this.makeMat('pineTrunk', new Color3(0.34, 0.23, 0.14));
    const pineMat = this.makeMat('pineLeaf', new Color3(0.14, 0.34, 0.18));
    const rhodoMat = this.makeMat('rhodoBloom', new Color3(0.76, 0.15, 0.24));
    const rockMat = this.makeMat('boulderRock', new Color3(0.45, 0.44, 0.42));

    // Master meshes for GPU-friendly instancing on mobile
    const trunkMaster = MeshBuilder.CreateCylinder('trunkMaster', { diameterTop: 0.26, diameterBottom: 0.45, height: 2.4, tessellation: 6 }, this.scene);
    trunkMaster.material = trunkMat;
    trunkMaster.isVisible = false;

    const coneMaster = MeshBuilder.CreateCylinder('coneMaster', { diameterTop: 0.1, diameterBottom: 3.2, height: 5.5, tessellation: 7 }, this.scene);
    coneMaster.material = pineMat;
    coneMaster.isVisible = false;

    const rockMaster = MeshBuilder.CreatePolyhedron('rockMaster', { type: 1, size: 1.0 }, this.scene);
    rockMaster.material = rockMat;
    rockMaster.isVisible = false;

    const { lakeCenter, villageCenter, waterLevelY } = GAME_CONFIG;
    let seed = 4219;
    const rand = () => {
      seed = (seed * 1664525 + 1013904223) >>> 0;
      return seed / 4294967296;
    };

    for (let i = 0; i < 240; i++) {
      const x = (rand() - 0.5) * 280;
      const z = (rand() - 0.5) * 280;
      if (Math.hypot(x - lakeCenter.x, z - lakeCenter.z) < lakeCenter.radius + 4) continue;
      if (Math.hypot(x - villageCenter.x, z - villageCenter.z) < villageCenter.flatRadius + 2) continue;

      const y = heightAt(x, z);
      const slope = slopeAt(x, z);
      if (y < waterLevelY + 1.0 || y > 36 || slope > 0.85) continue;

      const sc = 0.75 + rand() * 0.85;
      const t = trunkMaster.createInstance(`trunk_${i}`);
      t.position.set(x, y + 1.1 * sc, z);
      t.scaling.setAll(sc);

      const c = coneMaster.createInstance(`cone_${i}`);
      c.position.set(x, y + 4.2 * sc, z);
      c.scaling.set(sc, sc * (0.9 + rand() * 0.3), sc);

      if (rand() < 0.14) {
        const bush = MeshBuilder.CreateSphere(`rhodo_${i}`, { diameter: 1.6 * sc, segments: 6 }, this.scene);
        bush.position.set(x + 1.5, y + 0.7, z + 1.1);
        bush.material = rhodoMat;
      }
    }

    for (let i = 0; i < 65; i++) {
      const x = (rand() - 0.5) * 260;
      const z = (rand() - 0.5) * 260;
      if (Math.hypot(x - villageCenter.x, z - villageCenter.z) < villageCenter.flatRadius) continue;
      const y = heightAt(x, z);
      if (y < waterLevelY) continue;

      const r = rockMaster.createInstance(`rock_${i}`);
      const sx = 0.9 + rand() * 2.2;
      r.position.set(x, y + sx * 0.3, z);
      r.scaling.set(sx, sx * 0.65, sx * 0.9);
      r.rotation.y = rand() * Math.PI * 2;
    }
  }

  private buildPrayerFlags(): void {
    const colors = [
      new Color3(0.16, 0.44, 0.80),
      new Color3(0.95, 0.95, 0.95),
      new Color3(0.80, 0.19, 0.18),
      new Color3(0.20, 0.56, 0.32),
      new Color3(0.92, 0.74, 0.18),
    ];
    const mats = colors.map((c, i) => {
      const m = this.makeMat(`flagMat_${i}`, c);
      m.backFaceCulling = false;
      return m;
    });

    const { villageCenter } = GAME_CONFIG;
    const ax = villageCenter.x - 9;
    const bx = villageCenter.x + 9;
    const z = villageCenter.z - 2;
    const ay = heightAt(ax, z);
    const by = heightAt(bx, z);

    for (let i = 0; i < 12; i++) {
      const t = (i + 0.5) / 12;
      const fx = ax + (bx - ax) * t;
      const fy = ay + (by - ay) * t + 5.2 - Math.sin(t * Math.PI) * 0.9;
      const flag = MeshBuilder.CreatePlane(`prayerFlag_${i}`, { width: 0.85, height: 0.6 }, this.scene);
      flag.position.set(fx, fy, z);
      flag.material = mats[i % mats.length];
      this.prayerFlags.push({ mesh: flag, phase: i * 0.6 });
    }
  }

  public update(elapsedSeconds: number): void {
    for (const f of this.prayerFlags) {
      f.mesh.rotation.x = Math.sin(elapsedSeconds * 3.2 + f.phase) * 0.28;
    }
  }

  private makeMat(name: string, diffuse: Color3, emissive?: Color3): StandardMaterial {
    const m = new StandardMaterial(name, this.scene);
    m.diffuseColor = diffuse;
    m.specularColor = new Color3(0.1, 0.1, 0.1);
    if (emissive) m.emissiveColor = emissive;
    return m;
  }
}
