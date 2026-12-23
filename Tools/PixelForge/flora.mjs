// Natureza v2: folhas desenhadas uma a uma, arvores de varios portes e plantas rasteiras.
import { Img, P, SHADOW, rng, hash, noise, tone, clamp } from './core.mjs';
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

// Copa em tres camadas de massas sobrepostas, com vaos escuros entre elas e tronco aparente. k = porte (.36 muda ... 1.2 anciao)
const { sin, cos, abs, max, min, hypot, sqrt, PI, round, floor, ceil } = Math;
export function tree(ramp, seed, k = 1, { shape = 'round', fruit, wood = P.wood } = {}) {
  const wide = shape === 'wide' ? 1.12 : shape === 'tall' ? .78 : 1, high = shape === 'tall' ? 1.22 : 1, leaf = k < .6 ? MID : BIG;
  const R = rng(seed), w = ceil(270 * k * wide + 24), h = ceil(262 * k * high + 24), ax = w >> 1, ay = h - ceil(18 * k + 6), im = new Img(w, h), tr = 11 * k + (k < .6 ? 1 : 0), th = 52 * k * high, lean = (R() - .5) * 10 * k;
  const parts = [cap([0, 0, 0], [lean, 0, th + 34 * k], tr, tr * .62), cap([lean * .6, 0, th * .55], [lean - 46 * k * wide, -2, th + 34 * k], tr * .6, tr * .26), cap([lean * .6, 0, th * .65], [lean + 46 * k * wide, 0, th + 38 * k], tr * .56, tr * .26), cap([lean * .8, 0, th * .8], [lean + 14 * k, 8 * k, th + 40 * k], tr * .45, tr * .2)];
  for (let i = 0; i < 9; i++) { const a = i / 9 * 6.28 + R() * .5, l = tr * (1.6 + R() * .8); parts.push(cap([0, 0, tr * .9], [cos(a) * l, sin(a) * l * .6, 0], tr * .5, tr * .14)); }
  const hw = min(ax, ceil(62 * k * wide + 6)), up = ceil(118 * k * high); im.blit(render(parts.map(f => ({ f, m: mossBark(bark(wood, 2.6)) })), { l: hw, r: hw, up, down: ceil(16 * k + 3) }, { noShadow: true }).im, ax - hw, ay - up);
  const cx = ax + lean, cy = ay - th - 68 * k * high, layer = (n, y, rx, ry, r, z, a0 = 0, a1 = 2 * PI) => Array.from({ length: n }, (_, i) => { const a = a0 + (a1 - a0) * (n > 1 ? i / (n - 1) : .5) + (R() - .5) * .3; return { x: round(cx + cos(a) * rx * k * wide), y: round(cy + (y * k + sin(a) * ry * k) * high), r: max(4, round((r + (R() - .5) * 6) * k)), z }; });
  const back = [...layer(7, 6, 74, 40, 28, 0, PI * .95, PI * 2.05), ...layer(5, 34, 66, 14, 24, 0, 0, PI)], mid = [...layer(4, -28, 40, 18, 32, 1, PI, 2 * PI), ...layer(5, 18, 62, 18, 27, 1, PI * .02, PI * .98)], front = [...layer(3, 2, 30, 12, 30, 2, PI * 1.1, PI * 1.9), ...layer(4, 32, 42, 10, 22, 2, 0, PI), { x: round(cx - 4 * k), y: round(cy - 52 * k * high), r: round(26 * k), z: 2 }];
  if (shape === 'tall') back.push(...layer(3, -6, 20, 10, 40, 0));
  const c = new Img(w, h), put = (b, s, lift) => { const q = new Img(w, h); canopy(q, b, ramp, { seed: s, leaf, dens: k < .6 ? .14 : .085, lift }); outline(q, ramp, .4); for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) if (q.alpha(x, y)) for (let d = 1; d < 5 * k; d++) if (!q.alpha(x, y + d) && c.alpha(x, y + d)) { const p = c.get(x, y + d); c.set(x, y + d, [p[0] * .74, p[1] * .72, p[2] * .84]); } c.blit(q, 0, 0); };
  put(back, seed, -.55); put(mid, seed + 1, -.05); put(front, seed + 2, .4);
  if (fruit) for (let i = 0, blobs = [...mid, ...front]; i < 22; i++) { const b = blobs[(R() * blobs.length) | 0], x = b.x + (R() - .5) * b.r * 1.4 | 0, y = b.y + (R() - .5) * b.r | 0; if (c.alpha(x, y)) for (const [i, j, t] of [[0, -1, 4.6], [-1, 0, 5.4], [0, 0, 4], [1, 0, 3], [-1, 1, 3], [0, 1, 2.4], [1, 1, 1.6], [0, -2, 1]]) c.set(x + i, y + j, tone(fruit, t)); }
  outline(c, ramp, 0);
  for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) if (im.alpha(x, y) && !c.alpha(x, y) && [4, 9, 15].some(q => c.alpha(x, y - q))) { const p = im.get(x, y); im.set(x, y, [p[0] * .5, p[1] * .45, p[2] * .66]); } // sombra da copa no tronco
  im.blit(c, 0, 0); im.ax = ax; im.ay = ay;
  return { im: trim(im), shadow: shade([...back, ...mid, ...front], ax, ay, tr, seed) };
}
// Sombra longa de copa: borda irregular e frestas de luz entre as folhas. Tronco e copa ficam ligados pela sombra do tronco.
function shade(blobs, ax, ay, tr, seed) {
  const S = new Img(760, 420), X0 = S.ax = 230, Y0 = S.ay = 270, low = min(...blobs.map(b => ay - b.y)), put = (x, y) => S.set(X0 + x, Y0 + y, SHADOW);
  for (const b of blobs) { const h = (ay - b.y) * .55, x = b.x - ax + h * .8, y = -h * .34, r = b.r * .98; for (let j = -r; j <= r; j++) for (let i = -r; i <= r; i++) if (hypot(i, j / .62) < r * (.9 + (hash((x + i) >> 2, (y + j) >> 1, 5) - .5) * .26)) put(x + i, y + j); }
  for (let y = 0; y < S.h; y++) for (let x = 0; x < S.w; x++) if (S.alpha(x, y) && noise(x / 8, y / 4.5, seed) * .72 + noise(x / 3, y / 2, seed + 1) * .28 > .735) S.d[(y * S.w + x) * 4 + 3] = 0; // frestas
  const n = low * .55; for (let t = 0; t < n; t++) for (let i = -tr * .7; i <= tr * .7; i++) put(t * .8 + i, -t * .34);
  for (let j = -tr; j <= tr; j++) for (let i = -tr * 2; i <= tr * 2; i++) if (hypot(i, j * 2) < tr * 1.95) put(4 + i, j - 2);
  return trim(S);
}
export function pine(seed, k = 1) {
  const w = ceil(158 * k), h = ceil(262 * k), ax = w >> 1, ay = h - ceil(14 * k), im = new Img(w, h), R = rng(seed), c = new Img(w, h), T = max(6, round(9 * k + 1)), top = 6, bot = ay - 30 * k, bl = [], hw = ceil(30 * k), up = ceil(90 * k);
  im.blit(render([{ f: cap([0, 0, 0], [0, 0, 60 * k], 9 * k, 6 * k), m: bark(P.wood) }, ...[.3, 1.4, 2.6].map(a => ({ f: cap([0, 0, 7 * k], [cos(a) * 17 * k, sin(a) * 9 * k, 0], 5 * k, k), m: bark(P.wood) }))], { l: hw, r: hw, up, down: ceil(14 * k) }, { noShadow: true }).im, ax - hw, ay - up);
  for (let i = T - 1; i >= 0; i--) { // cada andar: ramos curvos em leque, com sombra sob o andar de cima
    const y = top + (bot - top) * (i / T) ** .92, half = (12 + (i + 1) / T * 58) * k, dh = (bot - top) / T * 1.9; bl.push({ x: ax, y: round(y + dh * .6), r: round(half * .92) });
    for (let j = 0; j < dh; j++) { const q = half * .84 * (j / dh) ** .8; for (let x = -q; x <= q; x++) if (j < dh * (.96 - abs(x) / half * .34)) c.set(ax + x, y + j, tone(P.fern, j > dh * .6 ? .4 : 1)); }
    for (let row = 2; row >= 0; row--) { const n = round((half * .55 + 3) * (row === 0 ? 1.15 : .9)); for (let s = 0; s < n; s++) { const u = (s + R()) / n * 2 - 1, reach = half * (1 - row * .24) * sqrt(1 - u * u * .1), L = 11 * k + R() * 7 * k, x0 = u * reach * .74, y0 = dh * (.9 - row * .3) * (1 - abs(u) * .34), b = 3 - row * .15 - u * .95 + (R() - .5) * 1.1 + (row === 2 ? .5 : 0);
      for (let a = 0; a < L; a++) { const q = a / L, X = ax + x0 + u * a * 1.05, Y = y + y0 - 5 * k + a * .5 + q * q * 5 * k, t = max(1, round(3.4 * k * (1 - q))); for (let j = 0; j < t; j++) c.set(X, Y + j, tone(P.fern, clamp(b + (j === 0 ? 1.1 : j > 1 ? -1 : 0) + (q > .8 ? .5 : 0), .4, 5.6))); if (floor(a) % 3 === 0) { c.set(X + 1, Y + t, tone(P.fern, .7)); c.set(X - 1, Y + t, tone(P.fern, 1)); } } } }
  }
  outline(c, P.fern, 0); im.blit(c, 0, 0); im.ax = ax; im.ay = ay; return { im: trim(im), shadow: shade(bl, ax, ay, 9 * k, seed) };
}
export function bush(ramp, seed, k = 1, fl) {
  const w = ceil(88 * k), h = ceil(70 * k), ax = w >> 1, ay = h - ceil(9 * k), im = new Img(w, h), R = rng(seed), b = [], q = k * .84;
  for (let i = 0; i < 7; i++) b.push({ x: round(ax + (-32 + i * 10.7 + (R() - .5) * 6) * q), y: round(ay - (14 + sin(i / 6 * PI) * 22 + R() * 5) * q), r: round((13 + R() * 5) * q), z: 0 }); for (let i = 0; i < 3; i++) b.push({ x: round(ax + (-19 + i * 18) * q), y: round(ay - (13 + (i % 2) * 5) * q), r: round((13 + R() * 3) * q), z: 1 });
  canopy(im, b, ramp, { seed, leaf: MID, dens: .13 }); if (fl) { const s = []; for (let i = 0; i < 52 * k; i++) { const x = R() * w | 0, y = R() * h | 0; if (im.alpha(x, y - 3) && im.alpha(x, y + 3) && im.alpha(x - 3, y) && im.alpha(x + 3, y)) s.push([x, y]); } flowerDots(im, s, fl, seed); }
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
  tree_ancient: () => tree(P.oakLeaf, 31, 1.2, { shape: 'wide' }), tree_oak_a: () => tree(P.oakLeaf, 3, .8), tree_oak_b: () => tree(P.leaf, 12, .9, { shape: 'wide' }), tree_lime: () => tree(P.lime, 8, .72), tree_tall: () => tree(P.leaf, 17, .78, { shape: 'tall' }), tree_apple: () => tree(P.leaf, 23, .64, { fruit: P.red }), tree_small: () => tree(P.lime, 41, .5), tree_sapling: () => tree(P.oakLeaf, 44, .37),
  tree_blossom: () => tree(P.blossom, 7, .8), tree_autumn: () => tree(P.autumn, 21, .72), tree_pine: () => pine(5, .88), tree_pine_small: () => pine(9, .58),
  bush_a: () => bush(P.leaf, 2), bush_big: () => bush(P.oakLeaf, 6, 1.3), bush_lime: () => bush(P.lime, 4, .85), bush_red: () => bush(P.leaf, 5, 1, [P.red, P.pink]), bush_white: () => bush(P.oakLeaf, 9, 1, [P.white, P.gold]), bush_blue: () => bush(P.lime, 13, .9, [P.blue, P.purple]),
  plant_grass_a: tallGrass(3), plant_grass_b: tallGrass(6), plant_fern_a: fern(2), plant_fern_b: fern(7), plant_flowers_pink: flowers(1, FL), plant_flowers_red: flowers(2, RD), plant_flowers_violet: flowers(3, VL), plant_flowers_gold: flowers(5, [P.gold, P.white], 8), plant_mushrooms: mushrooms, plant_sunflowers: sunflowers,
  rock_big: rock(4, 1.2), rock_small: rock(9, .6), rock_mid: rock(14, .85), rock_basalt_a: basalt(5, 1), rock_basalt_b: basalt(12, .7), stump, log,
};
export const FLORA_COL = { tree_ancient: [46, 24], tree_small: [14, 9], tree_sapling: [10, 7], tree: [24, 14], bush: [36, 14], rock_big: [60, 26], rock_mid: [42, 18], rock_small: [26, 12], rock_basalt_a: [56, 26], rock_basalt_b: [40, 18], stump: [36, 20], log: [62, 14] };
