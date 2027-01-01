import { Color3, MeshBuilder, PBRMaterial, Scene, ShadowGenerator, TransformNode } from '@babylonjs/core';
import { GAME_CONFIG } from '../config/gameConfig';
import { heightAt } from './heightmap';

/**
 * Kathmandu Valley heritage sites (free-roam exploration, in the spirit of
 * "Gauley: Experience Nepal"). Each site has a 3D landmark in the valley and
 * a discovery radius. Walk close to a site to discover it.
 */
export interface HeritageSite {
  id: string;
  name: string;
  nepali: string;
  info: string;
  x: number;
  z: number;
  radius: number;
}

const VC = GAME_CONFIG.villageCenter;

export const HERITAGE_SITES: HeritageSite[] = [
  {
    id: 'durbar',
    name: 'Kathmandu Durbar Square',
    nepali: 'काठमाडौँ दरबार क्षेत्र',
    info: 'Ancient Malla royal square with tiered pagoda temples and carved wooden windows.',
    x: VC.x + 2,
    z: VC.z + 24,
    radius: 10,
  },
  {
    id: 'swayambhu',
    name: 'Swayambhunath Stupa',
    nepali: 'स्वयम्भूनाथ स्तूप',
    info: 'The Monkey Temple: a white dome, a golden spire and the eyes of Buddha.',
    x: VC.x + 22,
    z: VC.z + 6,
    radius: 10,
  },
  {
    id: 'boudha',
    name: 'Boudhanath Stupa',
    nepali: 'बौद्धनाथ स्तूप',
    info: 'One of the largest stupas in Nepal, circled by prayer flags and pilgrims.',
    x: VC.x + 22,
    z: VC.z - 14,
    radius: 10,
  },
  {
    id: 'patan',
    name: 'Patan Durbar Square',
    nepali: 'पाटन दरबार क्षेत्र',
    info: 'Palace square of Lalitpur, famous for Newari craftsmanship and stone temples.',
    x: VC.x - 4,
    z: VC.z - 24,
    radius: 10,
  },
  {
    id: 'pashupati',
    name: 'Pashupatinath Temple',
    nepali: 'पशुपतिनाथ मन्दिर',
    info: 'Sacred Shiva temple with gilded roofs and stone gates beside the holy river.',
    x: VC.x + 10,
    z: VC.z - 38,
    radius: 10,
  },
];

interface HeritageMaterials {
  stone: PBRMaterial;
  brick: PBRMaterial;
  white: PBRMaterial;
  wood: PBRMaterial;
  roof: PBRMaterial;
  gold: PBRMaterial;
  glow: PBRMaterial;
}

function makeMaterials(scene: Scene): HeritageMaterials {
  const make = (name: string, color: Color3, metallic: number, roughness: number): PBRMaterial => {
    const mat = new PBRMaterial(name, scene);
    mat.albedoColor = color;
    mat.metallic = metallic;
    mat.roughness = roughness;
    return mat;
  };
  return {
    stone: make('heritageStone', new Color3(0.52, 0.48, 0.42), 0, 0.85),
    brick: make('heritageBrick', new Color3(0.56, 0.20, 0.15), 0, 0.8),
    white: make('heritageWhite', new Color3(0.93, 0.90, 0.84), 0, 0.7),
    wood: make('heritageWood', new Color3(0.24, 0.13, 0.08), 0, 0.75),
    roof: make('heritageRoof', new Color3(0.40, 0.11, 0.09), 0.15, 0.55),
    gold: make('heritageGold', new Color3(0.92, 0.72, 0.24), 0.85, 0.25),
    glow: make('heritageGlow', new Color3(1.0, 0.82, 0.45), 0, 0.4),
  };
}

/** Adds all heritage landmarks to the valley scene. */
export function buildKathmanduHeritage(scene: Scene, shadow: ShadowGenerator): void {
  const mats = makeMaterials(scene);

  for (const site of HERITAGE_SITES) {
    const root = new TransformNode(`heritage_${site.id}`, scene);
    root.position.set(site.x, heightAt(site.x, site.z), site.z);

    const ground = MeshBuilder.CreateCylinder(
      `heritagePad_${site.id}`,
      { diameter: 13, height: 0.5, tessellation: 18 },
      scene,
    );
    ground.position.y = 0.1;
    ground.parent = root;
    ground.material = mats.stone;
    ground.receiveShadows = true;

    // A small glowing lantern shows where a site can be discovered.
    const lamp = MeshBuilder.CreateSphere(`heritageLamp_${site.id}`, { diameter: 0.7, segments: 8 }, scene);
    lamp.position.set(0, 3.4, 6.2);
    lamp.parent = root;
    lamp.material = mats.glow;

    const lampPost = MeshBuilder.CreateCylinder(`heritageLampPost_${site.id}`, { diameter: 0.16, height: 3.2, tessellation: 8 }, scene);
    lampPost.position.set(0, 1.6, 6.2);
    lampPost.parent = root;
    lampPost.material = mats.wood;

    if (site.id === 'swayambhu' || site.id === 'boudha') {
      buildStupa(scene, shadow, root, site.id, mats);
    } else {
      buildPagoda(scene, shadow, root, site.id, mats, site.id === 'pashupati' ? 3 : 2);
    }
  }
}

function buildStupa(scene: Scene, shadow: ShadowGenerator, root: TransformNode, id: string, mats: HeritageMaterials): void {
  const plinth = MeshBuilder.CreateBox(`stupaBase_${id}`, { width: 9, height: 1.4, depth: 9 }, scene);
  plinth.position.y = 0.95;
  plinth.parent = root;
  plinth.material = mats.stone;
  plinth.receiveShadows = true;
  shadow.addShadowCaster(plinth);

  const step = MeshBuilder.CreateBox(`stupaStep_${id}`, { width: 7.2, height: 1.1, depth: 7.2 }, scene);
  step.position.y = 2.2;
  step.parent = root;
  step.material = mats.brick;
  shadow.addShadowCaster(step);

  const dome = MeshBuilder.CreateSphere(`stupaDome_${id}`, { diameter: 5.6, segments: 14 }, scene);
  dome.scaling.y = 0.86;
  dome.position.y = 3.7;
  dome.parent = root;
  dome.material = mats.white;
  dome.receiveShadows = true;
  shadow.addShadowCaster(dome);

  const harmika = MeshBuilder.CreateBox(`stupaHarmika_${id}`, { width: 2.1, height: 1.5, depth: 2.1 }, scene);
  harmika.position.y = 6.3;
  harmika.parent = root;
  harmika.material = mats.gold;

  // The eyes of Buddha on the four sides of the harmika.
  for (let side = 0; side < 4; side++) {
    const eye = MeshBuilder.CreateBox(`stupaEye_${id}_${side}`, { width: 0.4, height: 0.34, depth: 0.08 }, scene);
    eye.parent = harmika;
    eye.position.set(0, 0.1, 1.08);
    eye.rotation.y = 0;
    const eyeContainer = new TransformNode(`stupaEyePivot_${id}_${side}`, scene);
    eyeContainer.parent = harmika;
    eyeContainer.rotation.y = (Math.PI / 2) * side;
    eye.parent = eyeContainer;
  }

  const spire = MeshBuilder.CreateCylinder(
    `stupaSpire_${id}`,
    { diameterTop: 0.12, diameterBottom: 2.0, height: 4.2, tessellation: 12 },
    scene,
  );
  spire.position.y = 9.1;
  spire.parent = root;
  spire.material = mats.gold;
  shadow.addShadowCaster(spire);

  const crown = MeshBuilder.CreateSphere(`stupaCrown_${id}`, { diameter: 0.6, segments: 10 }, scene);
  crown.position.y = 11.3;
  crown.parent = root;
  crown.material = mats.gold;
}

function buildPagoda(
  scene: Scene,
  shadow: ShadowGenerator,
  root: TransformNode,
  id: string,
  mats: HeritageMaterials,
  tiers: number,
): void {
  // Stone plinth and brick step
  const plinth = MeshBuilder.CreateBox(`pagodaPlinth_${id}`, { width: 10.5, height: 1.5, depth: 10.5 }, scene);
  plinth.position.y = 1.0;
  plinth.parent = root;
  plinth.material = mats.stone;
  plinth.receiveShadows = true;
  shadow.addShadowCaster(plinth);

  const step = MeshBuilder.CreateBox(`pagodaStep_${id}`, { width: 8.6, height: 1.0, depth: 8.6 }, scene);
  step.position.y = 2.25;
  step.parent = root;
  step.material = mats.brick;
  shadow.addShadowCaster(step);

  // Four carved wooden corner pillars
  for (let i = 0; i < 4; i++) {
    const sx = i % 2 === 0 ? -1 : 1;
    const sz = i < 2 ? -1 : 1;
    const pillar = MeshBuilder.CreateCylinder(
      `pagodaPillar_${id}_${i}`,
      { diameter: 0.5, height: 3.6, tessellation: 8 },
      scene,
    );
    pillar.position.set(sx * 3.4, 4.6, sz * 3.4);
    pillar.parent = root;
    pillar.material = mats.wood;
    shadow.addShadowCaster(pillar);
  }

  // Shrine room
  const body = MeshBuilder.CreateBox(`pagodaBody_${id}`, { width: 6.4, height: 3.3, depth: 6.4 }, scene);
  body.position.y = 4.45;
  body.parent = root;
  body.material = mats.brick;
  body.receiveShadows = true;
  shadow.addShadowCaster(body);

  // Tiered pagoda roofs, each one smaller than the one below
  let roofY = 6.1;
  for (let tier = 0; tier < tiers; tier++) {
    const bottom = 9.6 - tier * 1.9;
    const roof = MeshBuilder.CreateCylinder(
      `pagodaRoof_${id}_${tier}`,
      { diameterTop: bottom * 0.34, diameterBottom: bottom, height: 1.25, tessellation: 4 },
      scene,
    );
    roof.rotation.y = Math.PI / 4;
    roof.position.y = roofY + 0.6;
    roof.parent = root;
    roof.material = mats.roof;
    shadow.addShadowCaster(roof);

    // Gold rim under each roof
    const rim = MeshBuilder.CreateBox(`pagodaRim_${id}_${tier}`, { width: bottom * 0.62, height: 0.16, depth: bottom * 0.62 }, scene);
    rim.rotation.y = Math.PI / 4;
    rim.position.y = roofY;
    rim.parent = root;
    rim.material = mats.gold;

    roofY += 1.75;
  }

  // Golden finial
  const finial = MeshBuilder.CreateCylinder(
    `pagodaFinial_${id}`,
    { diameterTop: 0.08, diameterBottom: 0.9, height: 2.4, tessellation: 10 },
    scene,
  );
  finial.position.y = roofY + 1.3;
  finial.parent = root;
  finial.material = mats.gold;
  shadow.addShadowCaster(finial);

  const finialBall = MeshBuilder.CreateSphere(`pagodaFinialBall_${id}`, { diameter: 0.55, segments: 8 }, scene);
  finialBall.position.y = roofY + 2.7;
  finialBall.parent = root;
  finialBall.material = mats.gold;
}
