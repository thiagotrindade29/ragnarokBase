// Vegetacao: copas feitas de folhas carimbadas em camadas (sem 3D), com luz vinda do alto a esquerda.
import { Img, P, SHADOW, rng, hash, noise, tone, clamp } from './core.mjs';
import { render, cap, trim } from './solid.mjs';

const LEAVES = [
  [[-1, 0, 0], [0, 0, 0], [1, 0, 0], [0, -1, 1], [-1, -1, 1], [0, 1, -1], [1, 1, -1]],
  [[-1, 0, 0], [0, 0, 0], [1, 0, 0], [2, 0, -1], [0, -1, 1], [1, -1, 1], [0, 1, -1], [1, 1, -1]],
  [[0, -1, 1], [0, 0, 0], [0, 1, 0], [-1, 0, 1], [1, 0, 0], [1, 1, -1], [0, 2, -1]],
];
export function foliage(im, blobs, ramp, o = {}) {
  const R = rng(o.seed || 1), dens = o.density || 0.17, all = blobs.map(b => ({ ry: b.r * 0.82, ...b })).sort((a, b) => (a.z || 0) - (b.z || 0) || a.y - b.y);
  const y0 = Math.min(...all.map(b => b.y - b.ry)), y1 = Math.max(...all.map(b => b.y + b.ry));
  for (const b of all) {
    for (let y = -b.ry; y <= b.ry; y++) for (let x = -b.r; x <= b.r; x++) { // massa escura
      const d = Math.hypot(x / b.r, y / b.ry) + (hash(b.x + x >> 1, b.y + y >> 1, 4) - 0.5) * 0.22;
      if (d < 0.97) im.set(b.x + x, b.y + y, tone(ramp, d > 0.8 && y > 0 ? 0.6 : 1.2));
    }
    const n = Math.round(b.r * b.ry * Math.PI * dens), pts = [];
    for (let k = 0; k < n; k++) { const a = R() * 6.283, q = Math.sqrt(R()) * 0.96; pts.push([Math.cos(a) * q, Math.sin(a) * q, R()]); }
    pts.sort((p, q) => q[1] - p[1] + (q[2] - p[2]) * 0.35);
    for (const [u, v, w] of pts) {
      const nz = Math.sqrt(Math.max(0, 1 - u * u - v * v)), l = -u * 0.5 - v * 0.75 + nz * 0.42;
      const g = 1 - (b.y + v * b.ry - y0) / (y1 - y0);
      let t = 2.05 + l * 1.95 + (g - 0.5) * 1.5 + (w - 0.5) * 0.9; t = Math.round(clamp(t, 0.6, 5.4));
      if (v > 0.55 && w < 0.5) continue;
      const lf = LEAVES[(w * 97 | 0) % 3], X = Math.round(b.x + u * b.r), Y = Math.round(b.y + v * b.ry), m = w > 0.5 ? 1 : -1;
      for (const [i, j, k] of lf) im.set(X + i * m, Y + j, tone(ramp, t + k * (o.contrast ?? 0.9)));
    }
  }
}
export function outline(im, ramp, t = 0) {
  const e = [];
  for (let y = 0; y < im.h; y++) for (let x = 0; x < im.w; x++) if (im.alpha(x, y) && (!im.alpha(x + 1, y) || !im.alpha(x - 1, y) || !im.alpha(x, y + 1) || !im.alpha(x, y - 1))) e.push([x, y]);
  const y0 = Math.min(...e.map(q => q[1])), y1 = Math.max(...e.map(q => q[1]));
  for (const [x, y] of e) im.set(x, y, tone(ramp, t + ((y - y0) < (y1 - y0) * 0.35 && x < im.w * 0.6 ? 1 : 0)));
}
export function blobShadow(blobs, ax, ay, extra = []) { // projeta cada massa no chao
  const S = new Img(260, 200); S.ax = 90; S.ay = 130;
  for (const b of [...blobs.map(b => { const h = ay - b.y; return { x: b.x - ax + h * 0.62, y: -h * 0.3, r: b.r, k: 0.62 }; }), ...extra])
    for (let y = -b.r; y <= b.r; y++) for (let x = -b.r; x <= b.r; x++) if (Math.hypot(x, y / b.k) < b.r * (0.9 + (hash((b.x + x) >> 2, (b.y + y) >> 1, 5) - 0.5) * 0.24)) S.set(S.ax + b.x + x, S.ay + b.y + y, SHADOW);
  return trim(S);
}
export function tree(kind, seed) {
  const R = rng(seed), W = 150, H = 178, ax = 75, ay = 166, ramp = P[kind];
  const im = new Img(W, H), lean = (R() - 0.5) * 8, th = 40 + R() * 8;
  const bark = (x, y, z, n) => [P.wood, 2.5 + (Math.sin(x * 1.5 + noise(x / 3, z / 12, 4) * 6) > 0.35 ? -1.1 : 0.45) + (hash(x, z >> 2, 5) > 0.9 ? -0.8 : 0), 3];
  const parts = [cap([0, 0, 0], [lean, 0, th + 22], 7.5, 5), cap([lean * 0.6, 0, th * 0.7], [lean - 24, -2, th + 26], 4, 2), cap([lean * 0.6, 0, th * 0.75], [lean + 24, 0, th + 28], 4, 2)];
  for (const [a, l] of [[0.2, 13], [1.2, 12], [2.1, 12], [3, 14], [4.4, 9], [5.4, 9]]) parts.push(cap([0, 0, 8], [Math.cos(a) * l, Math.sin(a) * l * 0.55, 0], 4.2, 1.2));
  im.blit(render(parts.map(f => ({ f, m: bark })), { l: 40, r: 40, up: 90, down: 12 }, { noShadow: true }).im, ax - 40, ay - 90);
  const blobs = []; const cx = ax + lean, cy = ay - th - 48;
  const ring = [[0, -30, 26, 0], [-24, -16, 24, 0], [25, -14, 24, 0], [-36, 6, 21, 1], [37, 8, 21, 1], [0, -8, 30, 1], [-18, 18, 22, 2], [20, 19, 22, 2], [1, 24, 20, 3]];
  for (const [x, y, r, z] of ring) blobs.push({ x: Math.round(cx + x + (R() - 0.5) * 8), y: Math.round(cy + y + (R() - 0.5) * 7), r: Math.round(r + (R() - 0.5) * 5), z });
  const c = new Img(W, H); foliage(c, blobs, ramp, { seed });
  for (let k = 0; k < 9; k++) { // frestas com folhas soltas
    const b = blobs[(R() * blobs.length) | 0], x = b.x + (R() - 0.5) * b.r * 2.3, y = b.y + (R() - 0.5) * b.ry * 2; if (c.alpha(x, y)) c.set(x, y, tone(ramp, 5.4));
  }
  outline(c, ramp, 0);
  for (let y = 0; y < H; y++) for (let x = 0; x < W; x++) if (im.alpha(x, y) && !c.alpha(x, y) && (c.alpha(x, y - 5) || c.alpha(x, y - 9))) { const p = im.get(x, y); im.set(x, y, [p[0] * 0.58, p[1] * 0.52, p[2] * 0.72]); }
  im.blit(c, 0, 0); im.ax = ax; im.ay = ay;
  return { im: trim(im), shadow: blobShadow(blobs, ax, ay, [{ x: 4, y: -1, r: 13, k: 0.5 }]) };
}
export function pine(seed) {
  const W = 96, H = 170, ax = 48, ay = 160, im = new Img(W, H), R = rng(seed), blobs = [];
  im.blit(render([{ f: cap([0, 0, 0], [0, 0, 40], 6, 5), m: (x, y, z) => [P.wood, 2.4 + (Math.sin(x * 2) > 0.3 ? -1 : 0.4), 3] }], { l: 20, r: 20, up: 50, down: 10 }, { noShadow: true }).im, ax - 20, ay - 50);
  const c = new Img(W, H), T = 7;
  for (let k = T - 1; k >= 0; k--) { // saias de galhos, de baixo para cima
    const y = 12 + k * 17, w = 9 + k * 5.2, h = 27;
    blobs.push({ x: ax, y: y + 14, r: w * 0.95 });
    for (let j = 0; j < h; j++) { const hw = w * Math.pow(j / h, 0.82); for (let x = -hw; x <= hw; x++) { const e = hash((x + 90) >> 1, k, seed) * 5; if (j < h - e * (0.4 + Math.abs(x) / w)) { const g = -x / w * 1.2 + (1 - j / h) * 1.3; let t = 1.7 + g * 0.9 + (T - k) * 0.12; if (((x * 0.6 + j + 90) | 0) % 5 === 0) t += 1.1; if (hash(x, j, k) > 0.88) t += 0.9; if (j > h - e - 4) t -= 0.7; c.set(ax + x, y + j, tone(P.pine, clamp(t, 0.6, 5.4))); } } }
  }
  outline(c, P.pine, 0); im.blit(c, 0, 0); im.ax = ax; im.ay = ay;
  return { im: trim(im), shadow: blobShadow(blobs, ax, ay, [{ x: 4, y: -1, r: 12, k: 0.5 }]) };
}
export function flowerDots(im, spots, ramps, seed) {
  const R = rng(seed);
  for (const [x, y] of spots) { const r = ramps[(R() * ramps.length) | 0]; for (const [i, j, t] of [[0, -1, 5], [-1, 0, 5], [1, 0, 4], [0, 1, 2.6], [-1, -1, 4.4], [1, 1, 2]]) im.set(x + i, y + j, tone(r, t)); im.set(x, y, tone(r === P.gold ? P.orange : P.gold, 5)); }
}
export function bush(seed, flower) {
  const W = 60, H = 48, ax = 30, ay = 42, im = new Img(W, H), R = rng(seed);
  const blobs = [{ x: 20, y: 28, r: 13 }, { x: 40, y: 28, r: 13 }, { x: 30, y: 20, r: 15 }, { x: 30, y: 33, r: 13, z: 1 }].map(b => ({ ...b, x: b.x + ((R() * 4) | 0) - 2, r: b.r + ((R() * 3) | 0) - 1 }));
  foliage(im, blobs, P.leaf, { seed }); 
  if (flower) { const s = []; for (let k = 0; k < 17; k++) { const x = 9 + R() * 42 | 0, y = 9 + R() * 30 | 0; if (im.alpha(x, y) && im.alpha(x, y - 3) && im.alpha(x, y + 3)) s.push([x, y]); } flowerDots(im, s, flower, seed); }
  outline(im, P.leaf, 0); im.ax = ax; im.ay = ay;
  return { im: trim(im), shadow: blobShadow(blobs, ax, ay + 3) };
}
