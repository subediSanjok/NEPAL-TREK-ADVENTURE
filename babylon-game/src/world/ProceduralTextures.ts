import { DynamicTexture, Scene, Texture } from '@babylonjs/core';

/**
 * Generates crisp procedural tileable albedo & bump textures on offscreen canvases
 * so terrain, stone masonry, timber, slate roofs, and mountain water look rich and tactile
 * without external image downloads.
 */
export class ProceduralTextures {
  public static createTerrainDetail(scene: Scene, uScale = 28, vScale = 28): { albedo: DynamicTexture; bump: DynamicTexture } {
    const size = 256;
    const albedo = new DynamicTexture('terrainDetailAlbedo', { width: size, height: size }, scene, true);
    const bump = new DynamicTexture('terrainDetailBump', { width: size, height: size }, scene, true);
    const actx = albedo.getContext();
    const bctx = bump.getContext();

    const aImg = actx.getImageData(0, 0, size, size);
    const bImg = bctx.getImageData(0, 0, size, size);

    for (let y = 0; y < size; y++) {
      for (let x = 0; x < size; x++) {
        const idx = (y * size + x) * 4;
        const n1 = Math.sin(x * 0.21 + Math.cos(y * 0.17) * 2.1) * 0.5 + 0.5;
        const n2 = ((Math.sin(x * 12.9898 + y * 78.233) * 43758.5453) % 1 + 1) % 1;
        const grain = 0.84 + (n1 * 0.12 + n2 * 0.14);
        const lum = Math.min(255, Math.floor(grain * 238));
        aImg.data[idx] = lum;
        aImg.data[idx + 1] = lum;
        aImg.data[idx + 2] = lum;
        aImg.data[idx + 3] = 255;

        const bVal = Math.floor((n1 * 0.45 + n2 * 0.55) * 255);
        bImg.data[idx] = bVal;
        bImg.data[idx + 1] = bVal;
        bImg.data[idx + 2] = bVal;
        bImg.data[idx + 3] = 255;
      }
    }

    actx.putImageData(aImg, 0, 0);
    bctx.putImageData(bImg, 0, 0);
    albedo.update();
    bump.update();

    [albedo, bump].forEach((t) => {
      t.wrapU = Texture.WRAP_ADDRESSMODE;
      t.wrapV = Texture.WRAP_ADDRESSMODE;
      t.uScale = uScale;
      t.vScale = vScale;
    });

    return { albedo, bump };
  }

  public static createStoneMasonry(scene: Scene): DynamicTexture {
    const size = 256;
    const tex = new DynamicTexture('stoneMasonryTex', { width: size, height: size }, scene, true);
    const ctx = tex.getContext();
    ctx.fillStyle = '#4e4b45';
    ctx.fillRect(0, 0, size, size);

    const rows = 8;
    const rowH = size / rows;
    for (let r = 0; r < rows; r++) {
      let x = (r % 2) * -18;
      while (x < size) {
        const w = 34 + ((r * 19 + x * 7) % 28);
        const shade = 112 + ((r * 31 + x * 13) % 44);
        ctx.fillStyle = `rgb(${shade}, ${shade - 4}, ${shade - 10})`;
        ctx.fillRect(x + 2, r * rowH + 2, w - 3, rowH - 3);
        x += w;
      }
    }
    tex.update();
    tex.wrapU = Texture.WRAP_ADDRESSMODE;
    tex.wrapV = Texture.WRAP_ADDRESSMODE;
    tex.uScale = 2;
    tex.vScale = 1.5;
    return tex;
  }

  public static createWoodPlanks(scene: Scene): DynamicTexture {
    const size = 256;
    const tex = new DynamicTexture('woodPlankTex', { width: size, height: size }, scene, true);
    const ctx = tex.getContext();
    ctx.fillStyle = '#4a2e1b';
    ctx.fillRect(0, 0, size, size);

    for (let y = 0; y < size; y += 32) {
      const tone = 72 + ((y * 17) % 26);
      ctx.fillStyle = `rgb(${tone + 18}, ${tone - 8}, ${tone - 26})`;
      ctx.fillRect(0, y + 1, size, 30);
      ctx.fillStyle = 'rgba(20,10,4,0.35)';
      ctx.fillRect(0, y, size, 2);
    }
    tex.update();
    tex.wrapU = Texture.WRAP_ADDRESSMODE;
    tex.wrapV = Texture.WRAP_ADDRESSMODE;
    return tex;
  }

  public static createWaterRipples(scene: Scene): DynamicTexture {
    const size = 256;
    const tex = new DynamicTexture('waterRippleTex', { width: size, height: size }, scene, true);
    const ctx = tex.getContext();
    const img = ctx.getImageData(0, 0, size, size);
    for (let y = 0; y < size; y++) {
      for (let x = 0; x < size; x++) {
        const idx = (y * size + x) * 4;
        const w1 = Math.sin(x * 0.14 + Math.sin(y * 0.09) * 2.5);
        const w2 = Math.cos(y * 0.16 - Math.cos(x * 0.11) * 2.0);
        const v = Math.floor((0.5 + 0.25 * (w1 + w2)) * 255);
        img.data[idx] = v;
        img.data[idx + 1] = v;
        img.data[idx + 2] = 255;
        img.data[idx + 3] = 255;
      }
    }
    ctx.putImageData(img, 0, 0);
    tex.update();
    tex.wrapU = Texture.WRAP_ADDRESSMODE;
    tex.wrapV = Texture.WRAP_ADDRESSMODE;
    tex.uScale = 12;
    tex.vScale = 12;
    return tex;
  }

  public static createSkyGradient(scene: Scene): DynamicTexture {
    const tex = new DynamicTexture('himalayanSkyTex', { width: 64, height: 256 }, scene, false);
    const ctx = tex.getContext();
    const grad = ctx.createLinearGradient(0, 0, 0, 256);
    grad.addColorStop(0.0, '#184478'); // Deep alpine zenith blue
    grad.addColorStop(0.45, '#5b9bd5'); // Crisp mountain sky
    grad.addColorStop(0.72, '#cfe0ee'); // Misty Himalayan horizon
    grad.addColorStop(0.88, '#f5d2a4'); // Warm sunlit mountain haze
    grad.addColorStop(1.0, '#2a3a30');
    ctx.fillStyle = grad;
    ctx.fillRect(0, 0, 64, 256);
    tex.update();
    return tex;
  }
}
