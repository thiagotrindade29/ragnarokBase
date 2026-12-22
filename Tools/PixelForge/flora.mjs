// Natureza v2: folhas desenhadas uma a uma, arvores de varios portes e plantas rasteiras.
import { Img, P, rng, hash, noise, tone, clamp } from './core.mjs';
import { render, cap, trim, ball, cyl, inter, cut } from './solid.mjs';
import { outline, blobShadow, flowerDots } from './foliage.mjs';

// folha: [x, y, variacao de tom]; ponta para baixo, luz em cima
const BIG = [[-1, -2, 1], [0, -2, 1.3], [-2, -1, 1], [-1, -1, 1.2], [0, -1, .5], [1, -1, .4], [-2, 0, .4], [-1, 0, .3], [0, 0, 0], [1, 0, -.3], [-1, 1, 0], [0, 1, -.6], [1, 1, -1], [0, 2, -1.4], [2, 0, -1.3], [-2, 1, -1.3], [-1, 2, -1.6]];
const MID = [[-1, -1, 1.1], [0, -1, 1], [-1, 0, .4], [0, 0, 0], [1, 0, -.5], [0, 1, -.8], [1, 1, -1.3], [-1, 1, -1.2]];
export function canopy(im, blobs, ramp, { seed = 1, dens = 0.075, leaf = BIG, lift = 0 } = {}) {
  const R = rng(seed), all = blobs.map(b => ({ ry: b.r * 0.84, z: 0, ...b })).sort((a, b) => a.z - b.z || a.y - b.y);
  const y0 = Math.min(...all.map(b => b.y - b.ry)), y1 = Math.max(...all.map(b => b.y + b.ry));
  for (const b of all) {
    for (let y = -b.ry; y <= b.ry; y++) for (let x = -b.r; x <= b.r; x++) if (Math.hypot(x / b.r, y / b.ry) + (hash(b.x + x >> 2, b.y + y >> 2, 4) - 0.5) * 0.2 < 0.95) im.set(b.x + x, b.y + y, tone(ramp, y > b.ry * 0.35 ? 0.4 : 1));
    const pts = [], n = Math.round(b.r * b.ry * 3.14 * dens); for (let k = 0; k < n; k++) { const a = R() * 6.283, q = Math.sqrt(R()); pts.push([Math.cos(a) * q, Math.sin(a) * q, R()]); }
    pts.sort((p, q) => q[1] - p[1] + (q[2] - p[2]) * 0.3);
    for (const [u, v, w] of pts) {
      if (v > 0.5 && w < 0.55) continue;
      const l = -u * 0.55 - v * 0.8 + Math.sqrt(Math.max(0, 1 - u * u - v * v)) * 0.35, g = 1 - (b.y + v * b.ry - y0) / (y1 - y0);
      const t = clamp(1.9 + lift + l * 1.75 + (g - 0.5) * 1.5 + (w - 0.5) * 1.1, 0.8, 5), X = Math.round(b.x + u * b.r), Y = Math.round(b.y + v * b.ry), m = w > 0.5 ? 1 : -1;
      for (const [i, j, k] of leaf) im.set(X + i * m, Y + j, tone(ramp, clamp(t + k, 0, 6)));
    }
  }
}
const bark = (ramp, b = 2.5) => (x, y, z) => { const s = Math.sin(x * 1.1 + noise(x / 4, z / 14, 4) * 7); return [ramp, b + (s > 0.5 ? -1.2 : s < -0.6 ? 0.7 : 0) + (hash(x, z >> 2, 5) > 0.92 ? -0.8 : 0), 3.2]; };
const mossBark = b => (x, y, z, n) => z < 16 && noise(x / 5, z / 5, 9) > 0.55 && x < 4 ? [P.moss, 3, 2.4] : b(x, y, z, n);

// k = porte (0.5 muda ... 1.6 anciao)
export function tree(ramp, seed, k = 1, { shape = 'round', fruit, wood = P.wood } = {}) {
  const R = rng(seed), W = Math.ceil(190 * k + 30), H = Math.ceil(205 * k + 30), ax = W >> 1, ay = H - 14, im = new Img(W, H), tr = 7.5 * k + (k > 1.2 ? 4 : 0), th = (shape === 'tall' ? 50 : 38) * k, lean = (R() - 0.5) * 12 * k;
  const parts = [cap([0, 0, 0], [lean, 0, th + 28 * k], tr, tr * 0.6), cap([lean * .6, 0, th * .6], [lean - 32 * k, -2, th + 30 * k], tr * .55, tr * .25), cap([lean * .6, 0, th * .7], [lean + 32 * k, 0, th + 32 * k], tr * .5, tr * .25)];
  const roots = k > 1.2 ? 10 : 6; for (let i = 0; i < roots; i++) { const a = i / roots * 6.28 + R() * .5, l = tr * (1.6 + R() * .7); parts.push(cap([0, 0, tr * .9], [Math.cos(a) * l, Math.sin(a) * l * .6, 0], tr * .5, tr * .13)); }
  const hw = Math.min(ax, Math.ceil(44 * k + 6)); im.blit(render(parts.map(f => ({ f, m: mossBark(bark(wood)) })), { l: hw, r: hw, up: Math.ceil(100 * k), down: 13 }, { noShadow: true }).im, ax - hw, ay - Math.ceil(100 * k));
  const cx = ax + lean, cy = ay - th - 50 * k, blobs = [], sx = shape === 'tall' ? .72 : shape === 'wide' ? 1.15 : 1, sy = shape === 'tall' ? 1.3 : shape === 'wide' ? .82 : 1, add = (x, y, r, z) => blobs.push({ x: Math.round(cx + x * k * sx), y: Math.round(cy + y * k * sy), r: Math.max(5, Math.round(r * k)), z });
  for (let i = 0; i < 6; i++) { const a = 3.3 + i / 5 * 2.9 + (R() - .5) * .35; add(Math.cos(a) * (36 + R() * 10), Math.sin(a) * (30 + R() * 8), 20 + R() * 7, 0); }
  add(-8 + R() * 16, -10, 32, 1); for (let i = 0; i < 5; i++) add(-46 + i * 23 + (R() - .5) * 10, 8 + (R() - .5) * 14 + (i % 2) * 9, 17 + R() * 8, 1 + (i % 2)); for (let i = 0; i < 3; i++) add(-22 + i * 22 + (R() - .5) * 8, 27 + (R() - .5) * 7, 14 + R() * 5, 3);
  const c = new Img(W, H); canopy(c, blobs, ramp, { seed, leaf: k < 0.7 ? MID : BIG, dens: k < 0.7 ? 0.13 : 0.075 });
  if (fruit) for (let i = 0; i < 16; i++) { const b = blobs[(R() * blobs.length) | 0], x = b.x + (R() - .5) * b.r * 1.4 | 0, y = b.y + (R() - .5) * b.r | 0; if (c.alpha(x, y)) for (const [i, j, t] of [[0, -1, 4.6], [-1, 0, 5.4], [0, 0, 4], [1, 0, 3], [-1, 1, 3], [0, 1, 2.4], [1, 1, 1.6], [0, -2, 1]]) c.set(x + i, y + j, tone(fruit, t)); }
  outline(c, ramp, 0);
  for (let y = 0; y < H; y++) for (let x = 0; x < W; x++) if (im.alpha(x, y) && !c.alpha(x, y) && [4, 8, 13].some(q => c.alpha(x, y - q))) { const p = im.get(x, y); im.set(x, y, [p[0] * .52, p[1] * .47, p[2] * .68]); }
  im.blit(c, 0, 0); im.ax = ax; im.ay = ay;
  return { im: trim(im), shadow: shade(blobs, ax, ay, tr, k) };
}
const shade = (blobs, ax, ay, tr, k) => blobShadow(blobs.map(b => ({ ...b, y: ay - (ay - b.y) * .55, r: Math.round(b.r * .95) })), ax, ay, [{ x: 3, y: -1, r: Math.round(tr * 1.9), k: .5 }]);
export function pine(seed, k = 1) {
  const W = Math.ceil(110 * k), H = Math.ceil(185 * k), ax = W >> 1, ay = H - 10, im = new Img(W, H), R = rng(seed), c = new Img(W, H), T = Math.round(8 * k + 1), top = 6, bot = ay - 24 * k, blobs = [];
  im.blit(render([{ f: cap([0, 0, 0], [0, 0, 50 * k], 7 * k, 5 * k), m: bark(P.wood) }, ...[0.3, 1.4, 2.6].map(a => ({ f: cap([0, 0, 6 * k], [Math.cos(a) * 13 * k, Math.sin(a) * 7 * k, 0], 4 * k, k), m: bark(P.wood) }))], { l: 22, r: 22, up: 70, down: 10 }, { noShadow: true }).im, ax - 22, ay - 70);
  for (let i = T - 1; i >= 0; i--) {
    const y = top + (bot - top) * (i / T) ** 0.92, w = (9 + (i + 1) / T * 40) * k, h = (bot - top) / T * 1.75; blobs.push({ x: ax, y: y + h * .6, r: w * .9 });
    for (let j = 0; j < h; j++) { const q = w * (j / h) ** .8 * .9; for (let x = -q; x <= q; x++) c.set(ax + x, y + j, tone(P.fern, j > h * .7 ? .3 : 1)); }
    const n = Math.round(w * 1.5); for (let s = 0; s < n; s++) { const u = (s + R()) / n * 2 - 1, d = .35 + R() * .65, x0 = u * w * d * .75, y0 = h * d * (1 - Math.abs(u) * .12), L = 5 + R() * 5; let t = 2.7 - u * .9 + (1 - d) * 1.3 + (R() - .5) * 1.1; for (let a = 0; a < L; a++) { const X = ax + x0 + u * a * 1.1, Y = y + y0 + a * .75; c.set(X, Y, tone(P.fern, clamp(t + (a < 2 ? .9 : a > L - 2 ? -.4 : 0), .6, 5.4))); c.set(X, Y + 1, tone(P.fern, clamp(t - 1.2, .2, 4))); } }
  }
  outline(c, P.fern, 0); im.blit(c, 0, 0); im.ax = ax; im.ay = ay; return { im: trim(im), shadow: shade(blobs, ax, ay, 7 * k, k) };
}
export function bush(ramp, seed, k = 1, flowers) {
  const W = Math.ceil(76 * k), H = Math.ceil(62 * k), ax = W >> 1, ay = H - 8, im = new Img(W, H), R = rng(seed), b = []; for (let i = 0; i < 5; i++) b.push({ x: Math.round(ax + (-24 + i * 12 + (R() - .5) * 6) * k), y: Math.round(ay - (14 + Math.sin(i / 4 * 3.14) * 15 + R() * 4) * k), r: Math.round((11 + R() * 4) * k) }); b.push({ x: ax - 4, y: Math.round(ay - 13 * k), r: Math.round(14 * k), z: 1 });
  canopy(im, b, ramp, { seed, leaf: MID, dens: .13 }); if (flowers) { const s = []; for (let i = 0; i < 40 * k; i++) { const x = R() * W | 0, y = R() * H | 0; if (im.alpha(x, y - 3) && im.alpha(x, y + 3) && im.alpha(x - 3, y) && im.alpha(x + 3, y)) s.push([x, y]); } flowerDots(im, s, flowers, seed); }
  outline(im, ramp, 0); im.ax = ax; im.ay = ay; return { im: trim(im), shadow: blobShadow(b, ax, ay) };
}
// ---- plantas rasteiras (sprites pequenos) ----
const small = (W, H, draw, sh = 9) => { const im = new Img(W, H); im.ax = W >> 1; im.ay = H - 5; draw(im, (x, y, r, t) => im.set(Math.round(im.ax + x), Math.round(im.ay + y), tone(r, clamp(t, 0, 6)))); return { im: trim(im), shadow: sh ? blobShadow([], 0, 0, [{ x: 2, y: 0, r: sh, k: .45 }]) : null }; };
const blade = (S, x, y, h, l, r, t) => { for (let i = 0; i < h; i++) { const X = x + l * (i / h) ** 1.8 * h * .6; S(X, y - i, r, t + i / h * 2.2); if (i < h * .55) S(X + 1, y - i, r, t - 1 + i / h * 1.6); } };
export const tallGrass = seed => () => small(40, 34, (im, S) => { const R = rng(seed); for (let i = 0; i < 26; i++) { const x = (R() - .5) * 25; blade(S, x, R() * 4 - i / 9, 9 + R() * 13, x / 16 + (R() - .5) * .6, seed % 2 ? P.grass : P.lime, 1 + R() * 1.2); } }, 12);
export const fern = seed => () => small(46, 34, (im, S) => { const R = rng(seed); for (let i = 0; i < 9; i++) { const a = -2.95 + i / 8 * 2.75, L = 13 + R() * 6; for (let q = 0; q < L; q++) { const x = Math.cos(a) * q * 1.15, y = Math.sin(a) * q * 1.05 + q * q * .035 - 1, w = Math.max(0, 3.6 * (1 - q / L)); for (let j = -w; j <= w; j++) if ((q + (j < 0 ? 1 : 0)) % 2 || Math.abs(j) < 1) S(x + j * Math.sin(a) * .5, y + Math.abs(j) * .5 + j * .3, P.fern, 2.2 + (j < 0 ? 1.3 : 0) + q / L * 1.2 - (Math.abs(j) < .8 ? .9 : 0)); } } }, 13);
export const flowers = (seed, ramps, n = 11) => () => small(48, 34, (im, S) => { const R = rng(seed), p = Array.from({ length: n }, () => [(R() - .5) * 34, -R() * 12]).sort((a, b) => a[1] - b[1]); for (let i = 0; i < 24; i++) blade(S, (R() - .5) * 34, 1 - R() * 9, 4 + R() * 6, (R() - .5), P.grass, 1.2); for (const [x, y] of p) { const h = 5 + R() * 7, r = ramps[(R() * ramps.length) | 0]; blade(S, x, y, h, 0, P.fern, 1.6); const Y = y - h; for (const [i, j, t] of [[0, -2, 5.4], [-1, -1, 5], [0, -1, 4.4], [1, -1, 4], [-2, 0, 5], [-1, 0, 4], [1, 0, 3], [2, 0, 3], [-1, 1, 3], [0, 1, 2.6], [1, 1, 2]]) S(x + i, Y + j, r, t); S(x, Y, r === P.gold ? P.orange : P.gold, 4.6); } }, 13);
export const mushrooms = () => small(30, 24, (im, S) => { for (const [x, y, r] of [[-6, -2, 5], [5, 0, 4], [0, 1, 2.6]]) { for (let j = 0; j < r + 2; j++) for (let i = -1; i <= 1; i++) S(x + i, y - j, P.white, 4.4 - i); for (let j = -r; j <= 0; j++) for (let i = -r - 1; i <= r + 1; i++) if (Math.hypot(i / 1.25, j) < r) S(x + i, y - r - 1 + j, hash(i, j, r) > .86 ? P.white : P.red, hash(i, j, r) > .86 ? 6 : 3.4 - i * .3 - j * .15); } }, 8);
export const sunflowers = () => small(48, 60, (im, S) => { const R = rng(4); for (const [x, y, h] of [[-13, -3, 34], [10, -4, 40], [-2, 0, 27], [17, 0, 24]]) { for (let i = 0; i < h; i++) { S(x, y - i, P.fern, 2.4); S(x + 1, y - i, P.fern, 1.2); if (i % 9 === 4) for (let q = 0; q < 6; q++) { const s = i % 2 ? 1 : -1; S(x + s * q, y - i - q * .4, P.lime, 3); S(x + s * q, y - i - q * .4 + 1, P.lime, 2); } } for (let j = -8; j <= 8; j++) for (let i = -8; i <= 8; i++) { const r = Math.hypot(i, j), a = Math.atan2(j, i); if (r < 3.4) S(x + i, y - h + j, P.wood, 2 + (r < 2 ? 1 : 0)); else if (r < 6 + Math.cos(a * 9) * 1.7) S(x + i, y - h + j, P.gold, 4 - (i + j) * .13); } } }, 14);
const rockM = s => (x, y, z, n) => n[2] > .55 && noise(x / 6, y / 6, s) > .5 ? [P.moss, 3.2 + (hash(x, y - z, 3) - .5) * 1.6, 2.4] : [P.stone, 2.9 + (noise(x / 4, (y - z) / 4, s) - .5) * 1.6, 3.6];
const solid = (parts, v) => { const r = render(parts, v); return { im: trim(r.im), shadow: trim(r.shadow) }; };
export const rock = (s, k) => () => { const R = rng(s), p = []; for (let i = 0; i < 4; i++) { const r = (8 + R() * 7) * k, bx = (R() - .5) * 26 * k, by = -6 * k - R() * 9 * k, c = R() * 3; p.push({ f: (x, y, z) => (Math.hypot((x - bx) / 1.15, y - by, z * 1.35) - r + Math.max(0, Math.sin((x + c * z) * .28 / k)) * 1.6 * k) * .7, m: rockM(s) }); } return solid(p, { l: 38 * k | 0, r: 38 * k | 0, up: 50 * k | 0, down: 14 * k | 0, zmax: 22 * k, back: 44 * k | 0 }); };
// afloramento de basalto: colunas de seis lados, com musgo e veios minerais
export const basalt = (s, k) => () => { const R = rng(s), p = []; for (const [x, y, r, h] of [[-13, -12, 9, 30], [4, -17, 9.5, 43], [18, -11, 8, 24], [-3, -4, 8, 17], [11, -2, 6.5, 9], [-21, -3, 6.5, 10]]) { const X = x * k, Y = y * k, q = r * k, H = (h + R() * 5) * k, i = p.length; p.push({ f: (a, b, c) => { const u = Math.abs(a - X), v = Math.abs(b - Y); return Math.max(Math.max(u, u * .5 + v * .866) - q, c - H + ((a - X) * .22 - (b - Y) * .18), -c) * .85; }, m: (a, b, c, n) => { const t = noise(a / 5, b / 5, s + i); return n[2] > .6 ? (t > .5 ? [P.moss, 3.4 + (hash(a, b, 3) - .5) * 1.5, 2.4] : [P.black, 4.7, 2]) : Math.abs(H - c - 8 * k - i % 3 * 3 - Math.sin(a * .8 + b * .6) * 1.3) < .6 && i % 2 ? [P.teal, 5, .5] : [P.black, 3.2 - (Math.abs((c + i * 3) % 9 - 4.5) < .5 ? 1 : 0), 4.2]; } }); } return solid(p, { l: 40 * k | 0, r: 40 * k | 0, up: 86 * k | 0, down: 14 * k | 0, zmax: 54 * k, back: 50 * k | 0 }); };
const ring = (u, v) => [P.thatch, 3.6 - (Math.floor(Math.hypot(u, v) * .75) % 2) * 1.5, 1.4];
export const stump = () => solid([{ f: cyl(0, -9, 0, 17, 14, 11), m: (x, y, z, n) => n[2] > .7 ? ring(x, y + 9) : mossBark(bark(P.wood, 3))(x, y, z, n) }, ...[0, 1, 2.2, 3.1, 4.4].map(a => ({ f: cap([Math.cos(a) * 9, -9 + Math.sin(a) * 9, 6], [Math.cos(a) * 20, -9 + Math.sin(a) * 15, 0], 4.5, 1.5), m: bark(P.wood, 3) }))], { l: 26, r: 26, up: 46, down: 10, zmax: 20, back: 40 });
export const log = () => solid([{ f: (x, y, z) => Math.max(Math.hypot(y + 8, z - 8) - 8.5, Math.abs(x) - 30), m: (x, y, z, n) => Math.abs(n[0]) > .7 ? ring(y + 8, z - 8) : n[2] > .3 && noise(x / 7, y / 5, 3) > .5 ? [P.moss, 3.4 + (hash(x, y - z, 2) - .5) * 1.5, 2.4] : [P.wood, 2.8 + (Math.sin((y - z) * 1.3 + noise(x / 9, z / 3, 2) * 5) > .5 ? -1.1 : .3), 3] }, { f: cap([10, -8, 14], [17, -9, 25], 3.5, 2.6), m: bark(P.wood, 3) }], { l: 34, r: 34, up: 42, down: 6, zmax: 28, back: 36 });
const FL = [P.pink, P.white], RD = [P.red, P.orange, P.gold], VL = [P.purple, P.blue, P.white];
export const FLORA = {
  tree_ancient: () => tree(P.oakLeaf, 31, 1.5, { shape: 'wide' }), tree_oak_a: () => tree(P.oakLeaf, 3, 1.05), tree_oak_b: () => tree(P.leaf, 12, 1.2, { shape: 'wide' }), tree_lime: () => tree(P.lime, 8, .9), tree_tall: () => tree(P.leaf, 17, .95, { shape: 'tall' }), tree_apple: () => tree(P.leaf, 23, .78, { fruit: P.red }), tree_small: () => tree(P.lime, 41, .58), tree_sapling: () => tree(P.oakLeaf, 44, .42),
  tree_blossom: () => tree(P.blossom, 7, 1), tree_autumn: () => tree(P.autumn, 21, .85), tree_pine: () => pine(5), tree_pine_small: () => pine(9, .62),
  bush_a: () => bush(P.leaf, 2), bush_big: () => bush(P.oakLeaf, 6, 1.3), bush_lime: () => bush(P.lime, 4, .85), bush_red: () => bush(P.leaf, 5, 1, [P.red, P.pink]), bush_white: () => bush(P.oakLeaf, 9, 1, [P.white, P.gold]), bush_blue: () => bush(P.lime, 13, .9, [P.blue, P.purple]),
  plant_grass_a: tallGrass(3), plant_grass_b: tallGrass(6), plant_fern_a: fern(2), plant_fern_b: fern(7), plant_flowers_pink: flowers(1, FL), plant_flowers_red: flowers(2, RD), plant_flowers_violet: flowers(3, VL), plant_flowers_gold: flowers(5, [P.gold, P.white], 8), plant_mushrooms: mushrooms, plant_sunflowers: sunflowers,
  rock_big: rock(4, 1.2), rock_small: rock(9, .6), rock_mid: rock(14, .85), rock_basalt_a: basalt(5, 1), rock_basalt_b: basalt(12, .7), stump, log,
};
export const FLORA_COL = { tree_ancient: [46, 24], tree_small: [14, 9], tree_sapling: [10, 7], tree: [24, 14], bush: [36, 14], rock_big: [60, 26], rock_mid: [42, 18], rock_small: [26, 12], rock_basalt_a: [56, 26], rock_basalt_b: [40, 18], stump: [36, 20], log: [62, 14] };
