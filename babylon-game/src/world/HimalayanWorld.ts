import {
  Color3,
  Color4,
  DirectionalLight,
  DynamicTexture,
  HemisphericLight,
  Mesh,
  MeshBuilder,
  PBRMaterial,
  Scene,
  ShadowGenerator,
  StandardMaterial,
  Vector3,
  VertexBuffer,
  VertexData,
} from '@babylonjs/core';
import { GAME_CONFIG } from '../config/gameConfig';
import { distanceToRoad, heightAt, slopeAt } from './heightmap';
import { buildKathmanduHeritage } from './KathmanduHeritage';
import { ProceduralTextures } from './ProceduralTextures';

function smoothstep(a: number, b: number, x: number): number {
  const t = Math.min(1, Math.max(0, (x - a) / (b - a)));
  return t * t * (3 - 2 * t);
}

/**
 * Rich PBR Himalayan world with procedural bump/albedo textures, sky dome, directional shadows,
 * animated mountain lake, lakeside pier, village, highland monastery, summit pass, and swaying prayer flags.
 */
export class HimalayanWorld {
  public shadowGenerator!: ShadowGenerator;
  private valleyMeshes: Set<Mesh> = new Set();
  private prayerFlags: { mesh: Mesh; phase: number }[] = [];
  private waterBump!: DynamicTexture;

  constructor(private scene: Scene) {
    this.setupLightingAndSky();
    const beforeCount = this.scene.meshes.length;
    this.buildTerrain();
    this.buildLakeAndPier();
    this.buildVillageAndMonastery();
    this.buildForestAndRocks();
    this.buildPrayerFlags();
    // Kathmandu Valley heritage sites (pagodas and stupas) for free-roam exploration.
    buildKathmanduHeritage(this.scene, this.shadowGenerator);
    for (let i = beforeCount; i < this.scene.meshes.length; i++) {
      const m = this.scene.meshes[i];
      if (m instanceof Mesh) this.valleyMeshes.add(m);
      else m.setEnabled(true);
    }
  }

  public addShadowCaster(mesh: Mesh): void {
    this.shadowGenerator.addShadowCaster(mesh, true);
  }

  public setValleyVisible(visible: boolean): void {
    for (const m of this.scene.meshes) {
      if (m.name === 'skyDome') continue;
      if (this.valleyMeshes.has(m as Mesh) || m.name.startsWith('trunk_') || m.name.startsWith('cone_') || m.name.startsWith('rock_')) {
        m.setEnabled(visible);
      }
    }
  }

  private setupLightingAndSky(): void {
    this.scene.clearColor = new Color4(0.55, 0.74, 0.90, 1);
    this.scene.fogMode = Scene.FOGMODE_EXP2;
    this.scene.fogDensity = 0.0028;
    this.scene.fogColor = new Color3(0.75, 0.83, 0.91);

    // ACES Filmic tone mapping for crisp outdoor contrast
    this.scene.imageProcessingConfiguration.toneMappingEnabled = true;
    this.scene.imageProcessingConfiguration.toneMappingType = 1; // ACES
    this.scene.imageProcessingConfiguration.exposure = 1.12;
    this.scene.imageProcessingConfiguration.contrast = 1.15;

    // Sky Dome
    const skyDome = MeshBuilder.CreateSphere('skyDome', { diameter: 900, segments: 16, sideOrientation: Mesh.BACKSIDE }, this.scene);
    const skyMat = new StandardMaterial('skyDomeMat', this.scene);
    skyMat.emissiveTexture = ProceduralTextures.createSkyGradient(this.scene);
    skyMat.disableLighting = true;
    skyDome.material = skyMat;
    skyDome.infiniteDistance = true;
    skyDome.applyFog = false;

    const hemi = new HemisphericLight('hemiLight', new Vector3(0, 1, 0), this.scene);
    hemi.intensity = 0.72;
    hemi.diffuse = new Color3(0.90, 0.95, 1.0);
    hemi.groundColor = new Color3(0.28, 0.32, 0.26);

    const sun = new DirectionalLight('himalayanSun', new Vector3(-0.55, -0.72, -0.42).normalize(), this.scene);
    sun.position = new Vector3(110, 140, 80);
    sun.intensity = 1.45;
    sun.diffuse = new Color3(1.0, 0.94, 0.82);

    this.shadowGenerator = new ShadowGenerator(1024, sun);
    this.shadowGenerator.usePercentageCloserFiltering = true;
    this.shadowGenerator.bias = 0.0008;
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
        const dRoad = distanceToRoad(x, z);

        positions.push(x, y, z);
        uvs.push(ix / segs, iz / segs);

        const grass = new Color3(0.20, 0.41, 0.17);
        const meadow = new Color3(0.34, 0.44, 0.21);
        const soil = new Color3(0.45, 0.37, 0.26);
        const rock = new Color3(0.39, 0.39, 0.41);
        const snow = new Color3(0.95, 0.97, 1.0);
        const roadAsphalt = new Color3(0.26, 0.27, 0.29);

        const c = Color3.Lerp(grass, meadow, smoothstep(11, 22, y));
        Color3.LerpToRef(c, soil, smoothstep(22, 34, y) * 0.7, c);
        const rockMix = Math.max(smoothstep(32, 50, y), smoothstep(0.60, 1.2, slope));
        Color3.LerpToRef(c, rock, rockMix, c);
        const snowMix = smoothstep(46, 62, y) * (1 - smoothstep(0.95, 1.6, slope) * 0.6);
        Color3.LerpToRef(c, snow, snowMix, c);

        // Shoreline sand
        const shore = 1 - smoothstep(GAME_CONFIG.waterLevelY - 0.5, GAME_CONFIG.waterLevelY + 2.4, y);
        Color3.LerpToRef(c, soil, shore * 0.75, c);

        // Painted scenic Himalayan mountain road
        const roadMask = 1 - smoothstep(2.4, 4.4, dRoad);
        Color3.LerpToRef(c, roadAsphalt, roadMask * 0.92, c);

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

    const detail = ProceduralTextures.createTerrainDetail(this.scene, 36, 36);
    const mat = new StandardMaterial('terrainMat', this.scene);
    mat.diffuseTexture = detail.albedo;
    mat.bumpTexture = detail.bump;
    mat.bumpTexture.level = 0.45;
    mat.specularColor = new Color3(0.10, 0.10, 0.10);
    mesh.material = mat;
    mesh.receiveShadows = true;
    mesh.freezeWorldMatrix();
  }

  private buildLakeAndPier(): void {
    const { lakeCenter, waterLevelY, lakesidePierPoint } = GAME_CONFIG;
    const lake = MeshBuilder.CreateDisc('himalayanLake', { radius: lakeCenter.radius * 1.18, tessellation: 48 }, this.scene);
    lake.rotation.x = Math.PI / 2;
    lake.position.set(lakeCenter.x, waterLevelY, lakeCenter.z);

    this.waterBump = ProceduralTextures.createWaterRipples(this.scene);
    const waterMat = new PBRMaterial('lakeWaterPbr', this.scene);
    waterMat.albedoColor = new Color3(0.06, 0.28, 0.44);
    waterMat.metallic = 0.15;
    waterMat.roughness = 0.12;
    waterMat.bumpTexture = this.waterBump;
    waterMat.bumpTexture.level = 0.35;
    waterMat.alpha = 0.90;
    lake.material = waterMat;
    lake.freezeWorldMatrix();

    // Wooden Lakeside Pier
    const woodTex = ProceduralTextures.createWoodPlanks(this.scene);
    const woodMat = new StandardMaterial('pierWoodMat', this.scene);
    woodMat.diffuseTexture = woodTex;
    woodMat.specularColor = new Color3(0.12, 0.12, 0.12);

    const pier = MeshBuilder.CreateBox('lakesidePier', { width: 14, height: 0.45, depth: 4.4 }, this.scene);
    pier.position.set(lakesidePierPoint.x - 4, waterLevelY + 0.55, lakesidePierPoint.z);
    pier.material = woodMat;
    pier.receiveShadows = true;
    this.shadowGenerator.addShadowCaster(pier);
  }

  private buildVillageAndMonastery(): void {
    const { villageCenter, monasteryPoint, summitPassPoint } = GAME_CONFIG;
    const stoneTex = ProceduralTextures.createStoneMasonry(this.scene);
    const woodTex = ProceduralTextures.createWoodPlanks(this.scene);

    const stoneMat = new StandardMaterial('stoneMat', this.scene);
    stoneMat.diffuseTexture = stoneTex;
    stoneMat.bumpTexture = stoneTex;
    stoneMat.bumpTexture.level = 0.5;
    stoneMat.specularColor = new Color3(0.1, 0.1, 0.1);

    const woodMat = new StandardMaterial('woodMat', this.scene);
    woodMat.diffuseTexture = woodTex;
    woodMat.specularColor = new Color3(0.12, 0.12, 0.12);

    const plaster = this.makeMat('plasterMat', new Color3(0.90, 0.87, 0.80));
    const roofRed = this.makeMat('roofRedMat', new Color3(0.66, 0.19, 0.18));
    const roofSlate = this.makeMat('roofSlateMat', new Color3(0.24, 0.30, 0.38));
    const goldMat = new PBRMaterial('stupaGoldPbr', this.scene);
    goldMat.albedoColor = new Color3(0.92, 0.72, 0.24);
    goldMat.metallic = 0.82;
    goldMat.roughness = 0.26;
    const winGlow = this.makeMat('winGlowMat', new Color3(1.0, 0.86, 0.52), new Color3(0.95, 0.65, 0.20));

    const houses = [
      { x: villageCenter.x - 11, z: villageCenter.z - 6, w: 7.5, d: 5.5, h: 4.4, rot: 0.2, roof: roofRed },
      { x: villageCenter.x + 9, z: villageCenter.z - 8, w: 9.5, d: 6.2, h: 5.2, rot: -0.35, roof: roofSlate },
      { x: villageCenter.x - 7, z: villageCenter.z + 11, w: 6.8, d: 5.2, h: 4.0, rot: 0.45, roof: roofSlate },
      { x: villageCenter.x + 12, z: villageCenter.z + 9, w: 10.5, d: 6.8, h: 6.0, rot: -0.15, roof: roofRed },
      // Highland Monastery at monasteryPoint
      { x: monasteryPoint.x, z: monasteryPoint.z, w: 11.5, d: 8.5, h: 6.4, rot: 0.1, roof: roofRed },
    ];

    houses.forEach((h, i) => {
      const y = heightAt(h.x, h.z);
      const base = MeshBuilder.CreateBox(`houseBase_${i}`, { width: h.w + 0.8, height: 2.0, depth: h.d + 0.8 }, this.scene);
      base.position.set(h.x, y + 0.25, h.z);
      base.rotation.y = h.rot;
      base.material = stoneMat;
      base.receiveShadows = true;
      this.shadowGenerator.addShadowCaster(base);

      const walls = MeshBuilder.CreateBox(`houseWalls_${i}`, { width: h.w, height: h.h, depth: h.d }, this.scene);
      walls.position.set(0, h.h * 0.5 + 0.6, 0);
      walls.parent = base;
      walls.material = plaster;
      walls.receiveShadows = true;
      this.shadowGenerator.addShadowCaster(walls);

      const roof = MeshBuilder.CreateCylinder(`houseRoof_${i}`, { diameterTop: 0.5, diameterBottom: Math.max(h.w, h.d) * 1.48, height: 2.8, tessellation: 4 }, this.scene);
      roof.position.set(0, h.h + 2.0, 0);
      roof.rotation.y = Math.PI / 4;
      roof.parent = base;
      roof.material = h.roof;
      this.shadowGenerator.addShadowCaster(roof);

      const door = MeshBuilder.CreateBox(`houseDoor_${i}`, { width: 1.3, height: 2.3, depth: 0.14 }, this.scene);
      door.position.set(0, 1.9, h.d * 0.5 + 0.05);
      door.parent = base;
      door.material = woodMat;

      const win = MeshBuilder.CreateBox(`houseWin_${i}`, { width: 1.5, height: 1.1, depth: 0.14 }, this.scene);
      win.position.set(h.w * 0.28, 3.1, h.d * 0.5 + 0.05);
      win.parent = base;
      win.material = winGlow;
    });

    // Golden Stupas at Village & Summit Pass
    [
      { x: villageCenter.x, z: villageCenter.z + 2 },
      { x: summitPassPoint.x, z: summitPassPoint.z },
    ].forEach((pt, idx) => {
      const sy = heightAt(pt.x, pt.z);
      const plinth = MeshBuilder.CreateBox(`stupaPlinth_${idx}`, { width: 4.0, height: 1.2, depth: 4.0 }, this.scene);
      plinth.position.set(pt.x, sy + 0.6, pt.z);
      plinth.material = plaster;
      this.shadowGenerator.addShadowCaster(plinth);

      const dome = MeshBuilder.CreateSphere(`stupaDome_${idx}`, { diameter: 3.0, segments: 12 }, this.scene);
      dome.position.set(0, 1.6, 0);
      dome.parent = plinth;
      dome.material = plaster;

      const spire = MeshBuilder.CreateCylinder(`stupaSpire_${idx}`, { diameterTop: 0.12, diameterBottom: 1.0, height: 3.2, tessellation: 10 }, this.scene);
      spire.position.set(0, 3.9, 0);
      spire.parent = plinth;
      spire.material = goldMat;
    });
  }

  private buildForestAndRocks(): void {
    const trunkMat = this.makeMat('pineTrunk', new Color3(0.34, 0.23, 0.14));
    const pineMat = this.makeMat('pineLeaf', new Color3(0.13, 0.34, 0.18));
    const rhodoMat = this.makeMat('rhodoBloom', new Color3(0.78, 0.15, 0.24));
    const rockMat = this.makeMat('boulderRock', new Color3(0.45, 0.44, 0.42));

    const trunkMaster = MeshBuilder.CreateCylinder('trunkMaster', { diameterTop: 0.28, diameterBottom: 0.48, height: 2.5, tessellation: 6 }, this.scene);
    trunkMaster.material = trunkMat;
    trunkMaster.isVisible = false;

    const coneMaster = MeshBuilder.CreateCylinder('coneMaster', { diameterTop: 0.1, diameterBottom: 3.4, height: 5.8, tessellation: 7 }, this.scene);
    coneMaster.material = pineMat;
    coneMaster.isVisible = false;

    const rockMaster = MeshBuilder.CreatePolyhedron('rockMaster', { type: 1, size: 1.0 }, this.scene);
    rockMaster.material = rockMat;
    rockMaster.isVisible = false;

    const { lakeCenter, villageCenter, monasteryPoint, waterLevelY } = GAME_CONFIG;
    let seed = 4219;
    const rand = () => {
      seed = (seed * 1664525 + 1013904223) >>> 0;
      return seed / 4294967296;
    };

    for (let i = 0; i < 320; i++) {
      const x = (rand() - 0.5) * 370;
      const z = (rand() - 0.5) * 370;
      if (Math.hypot(x - lakeCenter.x, z - lakeCenter.z) < lakeCenter.radius + 5) continue;
      if (Math.hypot(x - villageCenter.x, z - villageCenter.z) < villageCenter.flatRadius + 3) continue;
      if (Math.hypot(x - monasteryPoint.x, z - monasteryPoint.z) < 16) continue;
      if (distanceToRoad(x, z) < 7.5) continue;

      const y = heightAt(x, z);
      const slope = slopeAt(x, z);
      if (y < waterLevelY + 1.0 || y > 40 || slope > 0.85) continue;

      const sc = 0.8 + rand() * 0.9;
      const t = trunkMaster.createInstance(`trunk_${i}`);
      t.position.set(x, y + 1.15 * sc, z);
      t.scaling.setAll(sc);

      const c = coneMaster.createInstance(`cone_${i}`);
      c.position.set(x, y + 4.4 * sc, z);
      c.scaling.set(sc, sc * (0.9 + rand() * 0.3), sc);

      if (rand() < 0.14) {
        const bush = MeshBuilder.CreateSphere(`rhodo_${i}`, { diameter: 1.7 * sc, segments: 6 }, this.scene);
        bush.position.set(x + 1.6, y + 0.75, z + 1.1);
        bush.material = rhodoMat;
      }
    }

    for (let i = 0; i < 80; i++) {
      const x = (rand() - 0.5) * 340;
      const z = (rand() - 0.5) * 340;
      if (distanceToRoad(x, z) < 6.5) continue;
      if (Math.hypot(x - villageCenter.x, z - villageCenter.z) < villageCenter.flatRadius) continue;
      const y = heightAt(x, z);
      if (y < waterLevelY) continue;

      const r = rockMaster.createInstance(`rock_${i}`);
      const sx = 0.9 + rand() * 2.4;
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

    const lines = [
      { ax: GAME_CONFIG.villageCenter.x - 10, bx: GAME_CONFIG.villageCenter.x + 10, z: GAME_CONFIG.villageCenter.z - 2 },
      { ax: GAME_CONFIG.monasteryPoint.x - 9, bx: GAME_CONFIG.monasteryPoint.x + 9, z: GAME_CONFIG.monasteryPoint.z - 8 },
    ];

    lines.forEach((l, li) => {
      const ay = heightAt(l.ax, l.z);
      const by = heightAt(l.bx, l.z);
      for (let i = 0; i < 12; i++) {
        const t = (i + 0.5) / 12;
        const fx = l.ax + (l.bx - l.ax) * t;
        const fy = ay + (by - ay) * t + 5.4 - Math.sin(t * Math.PI) * 0.9;
        const flag = MeshBuilder.CreatePlane(`prayerFlag_${li}_${i}`, { width: 0.9, height: 0.65 }, this.scene);
        flag.position.set(fx, fy, l.z);
        flag.material = mats[i % mats.length];
        this.prayerFlags.push({ mesh: flag, phase: i * 0.6 + li });
      }
    });
  }

  public update(elapsedSeconds: number): void {
    for (const f of this.prayerFlags) {
      f.mesh.rotation.x = Math.sin(elapsedSeconds * 3.2 + f.phase) * 0.28;
    }
    if (this.waterBump) {
      this.waterBump.uOffset = elapsedSeconds * 0.03;
      this.waterBump.vOffset = elapsedSeconds * 0.02;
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
