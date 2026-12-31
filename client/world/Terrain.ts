import * as THREE from 'three';
import { WORLD_SIZE } from '../../shared/constants';
import { heightAt, altitudeAt } from '../../shared/terrain';

export const TERRAIN_SEGS = 512;

/** Colour for a terrain sample. ny = normal y (1 = flat). */
export function terrainColor(alt: number, ny: number, d: number, rnd: number, out: THREE.Color): THREE.Color {
  const grass = new THREE.Color(0.24, 0.42, 0.17);
  const alpine = new THREE.Color(0.46, 0.43, 0.26);
  const rock = new THREE.Color(0.43, 0.4, 0.38);
  const snow = new THREE.Color(0.95, 0.97, 1.0);
  const dirt = new THREE.Color(0.52, 0.41, 0.28);
  const sm = (a: number, b: number, x: number) => {
    const t = Math.min(1, Math.max(0, (x - a) / (b - a)));
    return t * t * (3 - 2 * t);
  };
  out.copy(grass).lerp(alpine, sm(3500, 4300, alt)).lerp(rock, sm(4400, 4900, alt));
  const steep = 1 - sm(0.55, 0.8, ny);
  out.lerp(rock, steep * 0.9);
  const snowAmt = sm(5100, 5700, alt + rnd * 150) * (0.35 + 0.65 * sm(0.45, 0.8, ny));
  out.lerp(snow, snowAmt);
  out.lerp(dirt, 1 - sm(3.5, 6.5, d));
  const v = 0.92 + rnd * 0.16;
  out.multiplyScalar(v);
  return out;
}

export function createTerrain(): THREE.Mesh {
  const geo = new THREE.PlaneGeometry(WORLD_SIZE, WORLD_SIZE, TERRAIN_SEGS, TERRAIN_SEGS);
  geo.rotateX(-Math.PI / 2);
  const pos = geo.attributes.position as THREE.BufferAttribute;
  for (let i = 0; i < pos.count; i++) pos.setY(i, heightAt(pos.getX(i), pos.getZ(i)));
  geo.computeVertexNormals();
  const nrm = geo.attributes.normal as THREE.BufferAttribute;
  const colors = new Float32Array(pos.count * 3);
  const c = new THREE.Color();
  for (let i = 0; i < pos.count; i++) {
    const x = pos.getX(i), z = pos.getZ(i);
    const rnd = Math.sin(x * 12.9898 + z * 78.233) * 43758.5453 % 1;
    // distance to trail is cheap: reuse trail module via import-free approximation
    const d = trailDist(x, z);
    terrainColor(altitudeAt(pos.getY(i)), nrm.getY(i), d, Math.abs(rnd), c);
    colors[i * 3] = c.r; colors[i * 3 + 1] = c.g; colors[i * 3 + 2] = c.b;
  }
  geo.setAttribute('color', new THREE.BufferAttribute(colors, 3));
  const mesh = new THREE.Mesh(geo, new THREE.MeshStandardMaterial({ vertexColors: true, roughness: 1, metalness: 0 }));
  mesh.receiveShadow = true;
  return mesh;
}

import { trailX } from '../../shared/trail';
function trailDist(x: number, z: number): number {
  return Math.abs(x - trailX(z));
}
