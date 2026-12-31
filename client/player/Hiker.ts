import * as THREE from 'three';

export interface Hiker {
  group: THREE.Group;
  animate: (anim: number, t: number) => void;
}

export function createHiker(color: string): Hiker {
  const group = new THREE.Group();
  const jacket = new THREE.MeshStandardMaterial({ color, roughness: 0.8 });
  const pants = new THREE.MeshStandardMaterial({ color: 0x2b3340, roughness: 0.9 });
  const skin = new THREE.MeshStandardMaterial({ color: 0xd9a77c, roughness: 0.8 });
  const hat = new THREE.MeshStandardMaterial({ color: 0x1f2937, roughness: 0.9 });
  const pack = new THREE.MeshStandardMaterial({ color: 0x3b6a3f, roughness: 0.9 });

  const torso = new THREE.Mesh(new THREE.BoxGeometry(0.7, 0.85, 0.4), jacket);
  torso.position.y = 1.35;
  const head = new THREE.Mesh(new THREE.SphereGeometry(0.24, 12, 10), skin);
  head.position.y = 2.0;
  const beanie = new THREE.Mesh(new THREE.SphereGeometry(0.26, 12, 8, 0, Math.PI * 2, 0, Math.PI / 2), hat);
  beanie.position.y = 2.04;
  const backpack = new THREE.Mesh(new THREE.BoxGeometry(0.56, 0.75, 0.32), pack);
  backpack.position.set(0, 1.4, -0.34);

  const limb = (w: number, h: number, mat: THREE.Material, x: number, y: number) => {
    const pivot = new THREE.Group();
    pivot.position.set(x, y, 0);
    const m = new THREE.Mesh(new THREE.BoxGeometry(w, h, w), mat);
    m.position.y = -h / 2;
    pivot.add(m);
    m.castShadow = true;
    return pivot;
  };
  const armL = limb(0.2, 0.75, jacket, -0.46, 1.72);
  const armR = limb(0.2, 0.75, jacket, 0.46, 1.72);
  const legL = limb(0.26, 0.95, pants, -0.18, 0.95);
  const legR = limb(0.26, 0.95, pants, 0.18, 0.95);

  [torso, head, beanie, backpack].forEach((m) => { m.castShadow = true; });
  group.add(torso, head, beanie, backpack, armL, armR, legL, legR);

  const animate = (anim: number, t: number) => {
    let swing = 0, speed = 0;
    if (anim === 1) { swing = 0.7; speed = 9; }
    else if (anim === 2) { swing = 1.1; speed = 14; }
    else if (anim === 3) { swing = 0.4; speed = 0; }
    const s = anim === 3 ? 0.6 : Math.sin(t * speed) * swing;
    legL.rotation.x = s; legR.rotation.x = -s;
    armL.rotation.x = anim === 3 ? -2.4 : -s; armR.rotation.x = anim === 3 ? -2.4 : s;
    torso.rotation.x = anim === 2 ? 0.2 : 0;
    group.children[0].position.y = 1.35 + (anim === 0 ? Math.sin(t * 2) * 0.01 : Math.abs(Math.sin(t * speed)) * 0.03);
  };
  return { group, animate };
}
