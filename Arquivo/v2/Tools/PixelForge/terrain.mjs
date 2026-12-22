// Tiles de terreno 32x32. Texturas toroidais fatiadas em tiles + transicoes dual-grid (16 formas x 16 fases).
import { Img, P, ART, TILE, rng, hash, noise, tone, clamp } from './core.mjs';
import path from 'node:path';

const mod = (a, n) => ((a % n) + n) % n;

// ---------- calcamento: pedras irregulares claras (8x8 tiles = 256px) ----------
export function cobble(N = 256, cell = 13, seed = 5, ramp = P.pave, bright = 4) {
  const im = new Img(N, N), n = Math.round(N / cell), c = N / n;
  const pts = [];
  for (let j = 0; j < n; j++) for (let i = 0; i < n; i++)
    pts.push([(i + 0.5 + (j % 2 ? 0.25 : -0.25) + (hash(i, j, seed) - 0.5) * 0.62) * c, (j + 0.5 + (hash(i, j, seed + 1) - 0.5) * 0.55) * c, hash(i, j, seed + 2), hash(i, j, seed + 3)]);
  const at = (x, y) => {
    let a = 1e9, b = 1e9, id = 0, vx = 0, vy = 0;
    const ci = Math.floor(x / c), cj = Math.floor(y / c);
    for (let dj = -2; dj <= 2; dj++) for (let di = -2; di <= 2; di++) {
      const k = mod(cj + dj, n) * n + mod(ci + di, n), p = pts[k];
      let dx = x - p[0], dy = (y - p[1]);
      dx -= Math.round(dx / N) * N; dy -= Math.round(dy / N) * N;
      const d = Math.pow(Math.abs(dx) ** 2.5 + Math.abs(dy * 1.18) ** 2.5, 1 / 2.5);
      if (d < a) { b = a; a = d; id = k; vx = dx; vy = dy; } else if (d < b) b = d;
    }
    return [b - a, id, vx, vy];
  };
  for (let y = 0; y < N; y++) for (let x = 0; x < N; x++) {
    const [e, id, vx, vy] = at(x + 0.5, y + 0.5), p = pts[id];
    let t = bright + (p[2] - 0.5) * 1.3;
    if (e < 1.15) t = bright - 2.3 + (noise(x / 5, y / 5, 9, Math.round(N / 5)) > 0.62 ? -0.8 : 0);
    else if (e < 2.6) t += (-vx * 0.55 - vy) > 1.5 ? 1 : (vx * 0.55 + vy) > 1.5 ? -0.9 : 0;
    else {
      const q = hash(x, y, 77);
      if (q > 0.985) t -= 1; else if (q < 0.012) t += 1;
      if (p[3] > 0.86 && Math.abs(vx - vy * 0.4 + Math.sin(vy)) < 0.6) t -= 1.1; // rachadura
    }
    im.set(x, y, tone(ramp, t));
  }
  return im;
}

// ---------- grama ----------
export function grass(N = 128) {
  const im = new Img(N, N), R = rng(11);
  const T = new Float32Array(N * N);
  for (let y = 0; y < N; y++) for (let x = 0; x < N; x++) {
    const v = noise(x / 16, y / 16, 3, N / 16) * 0.65 + noise(x / 8, y / 8, 4, N / 8) * 0.35;
    T[y * N + x] = 3.0 + (v > 0.6 ? 0.9 : v < 0.24 ? -0.6 : 0);
  }
  const put = (x, y, t) => { T[mod(y, N) * N + mod(x, N)] = t; };
  const rd = (x, y) => T[mod(y, N) * N + mod(x, N)];
  // laminas de grama em tufos: base escura, ponta clara
  for (let k = 0; k < 1500; k++) {
    const x = (R() * N) | 0, y = (R() * N) | 0, b = Math.round(rd(x, y)), h = 2 + (R() * 4 | 0), l = R() < 0.5 ? -1 : 1;
    if (R() < 0.55) {
      for (let i = 0; i < h; i++) put(x + (i > 1 ? l : 0), y - i, b + (i === h - 1 ? 1.6 : 0.8));
      put(x + 1, y, b - 1); put(x - 1, y + 1, b - 0.8);
    } else { put(x, y, b - 1); put(x + 1, y + 1, b - 1); put(x + 2, y, b - 1); put(x + 1, y, b + 1); }
  }
  for (let y = 0; y < N; y++) for (let x = 0; x < N; x++) im.set(x, y, tone(P.grass, clamp(T[y * N + x], 1, 5)));
  return im;
}

// ---------- terra batida com pedrinhas ----------
export function dirt(N = 128) {
  const im = new Img(N, N), R = rng(23), T = new Float32Array(N * N);
  for (let y = 0; y < N; y++) for (let x = 0; x < N; x++) {
    const v = noise(x / 16, y / 8, 31, 8) * 0.6 + noise(x / 4, y / 4, 32, N / 4) * 0.4;
    T[y * N + x] = 3.6 + (v > 0.66 ? 0.9 : v < 0.27 ? -0.7 : 0);
  }
  for (let k = 0; k < 38; k++) {
    const x = R() * N, y = R() * N, r = 1.2 + R() * 2.6;
    for (let j = -4; j <= 4; j++) for (let i = -5; i <= 5; i++) {
      const d = Math.hypot(i / 1.25, j);
      if (d < r) T[mod(y + j | 0, N) * N + mod(x + i | 0, N)] = d > r - 1 ? (i + j > 0 ? 2 : 5) : 4.6;
      else if (d < r + 0.9 && j > 0) T[mod(y + j | 0, N) * N + mod(x + i | 0, N)] = 2.2;
    }
  }
  for (let y = 0; y < N; y++) for (let x = 0; x < N; x++) im.set(x, y, tone(P.dirt, T[y * N + x]));
  return im;
}

// ---------- transicao dual-grid: linhas = 16 formas (bits TL1 TR2 BL4 BR8), colunas = 16 fases (4x4) ----------
export function transitions(tex, ramp, tuft) {
  const out = new Img(16 * TILE, 16 * TILE), N = 128;
  const inside = (shape, X, Y, x, y) => {
    if (shape === 0) return -1; if (shape === 15) return 1;
    const u = (x + 0.5) / TILE, v = (y + 0.5) / TILE, s = t => t * t * (3 - 2 * t);
    const c = [shape & 1, shape >> 1 & 1, shape >> 2 & 1, shape >> 3 & 1];
    const f = (c[0] * (1 - s(u)) + c[1] * s(u)) * (1 - s(v)) + (c[2] * (1 - s(u)) + c[3] * s(u)) * s(v);
    const n = (noise(X / 8, Y / 8, 51, 16) - 0.5) * 0.42 + (noise(X / 3.2, Y / 3.2, 52, 40) - 0.5) * 0.2;
    return f - 0.5 + n;
  };
  for (let s = 0; s < 16; s++) for (let p = 0; p < 16; p++) {
    const px = (p % 4) * TILE, py = (p >> 2) * TILE;
    for (let y = 0; y < TILE; y++) for (let x = 0; x < TILE; x++) {
      const X = px + x, Y = py + y, f = inside(s, X, Y, x, y), ox = p * TILE + x, oy = s * TILE + y;
      if (f > 0) {
        let c = tex.get(X % N, Y % N);
        if (f < 0.055) c = tone(ramp, tuft ? (hash(X, 1, 3) > 0.5 ? 1 : 2) : 2);
        else if (f < 0.12 && tuft) c = tone(ramp, hash(X >> 1, Y >> 2, 8) > 0.45 ? 5 : 4);
        out.set(ox, oy, c);
      } else if (f > -0.09) out.set(ox, oy, [40, 28, 60], 110); // sombra de contato
    }
  }
  return out;
}

// decalques de chao: tufos, flores, folhas, pedras (32x32 cada)
export function decals() {
  const n = 16, out = new Img(n * TILE, TILE), R = rng(77);
  const flowers = [P.red, P.gold, P.white, P.purple, P.pink, P.blue];
  for (let k = 0; k < n; k++) {
    const ox = k * TILE, S = (x, y, c) => { if (x >= 0 && y >= 0 && x < 32 && y < 32) out.set(ox + (x | 0), y | 0, c); };
    const blade = (x, y, h, l, t) => { for (let i = 0; i < h; i++) { S(x + l * (i * i) / (h * 2.2), y - i, tone(P.grass, i === 0 ? 1 : t + (i / h) * 2)); } };
    if (k < 5) { // tufos altos
      const m = 2 + k % 3;
      for (let q = 0; q < m; q++) { const cx = 7 + R() * 18, cy = 13 + R() * 14; for (let b = 0; b < 8; b++) blade(cx + (b - 4) * 1.1, cy + (b % 2), 5 + R() * 6, (b - 3.5) * 0.45, 2.4); }
    } else if (k < 12) { // flores
      const f = flowers[(k - 5) % 6], m = 4 + (R() * 4 | 0);
      for (let q = 0; q < m; q++) {
        const cx = 5 + R() * 22, cy = 8 + R() * 19;
        blade(cx, cy + 5, 5, 0, 2); blade(cx - 2, cy + 5, 3, -0.8, 2); blade(cx + 2, cy + 5, 3, 0.8, 2.4);
        for (const [i, j, t] of [[0, -1, 5], [-1, 0, 5], [1, 0, 4], [0, 1, 3], [-1, -1, 5], [1, 1, 2], [1, -1, 4], [-1, 1, 3], [0, -2, 5], [-2, 0, 4], [2, 0, 3], [0, 2, 2]]) S(cx + i, cy + j, tone(f, t));
        S(cx, cy, tone(f === P.gold ? P.orange : P.gold, 4));
      }
    } else if (k < 14) { // pedras
      for (let q = 0; q < 3; q++) {
        const cx = 7 + R() * 18, cy = 10 + R() * 14, r = 2.5 + R() * 3;
        for (let j = -7; j <= 7; j++) for (let i = -8; i <= 8; i++) { const d = Math.hypot(i / 1.3, j); if (d < r) S(cx + i, cy + j, tone(P.stone, d > r - 1.1 ? 1.3 : 3.6 - (i * 0.5 + j) * 0.65)); }
      }
    } else for (let q = 0; q < 9; q++) { // folhas caidas
      const cx = 3 + R() * 26, cy = 4 + R() * 24, r = k === 14 ? P.leaf : P.blossom, t = 3 + R() * 2;
      S(cx, cy, tone(r, t)); S(cx + 1, cy, tone(r, t + 1)); if (R() > 0.4) S(cx + 1, cy + 1, tone(r, t - 1));
    }
  }
  return out;
}

// mosaico circular da praca (elemento unico, projecao 1:1 do chao)
export function mosaic(D = 352) {
  const im = new Img(D, D), c = D / 2, base = [P.pave, P.slate, P.orange];
  for (let y = 0; y < D; y++) for (let x = 0; x < D; x++) {
    const dx = x + 0.5 - c, dy = y + 0.5 - c, r = Math.hypot(dx, dy), a = Math.atan2(dy, dx) + Math.PI;
    if (r > c - 1) continue;
    const ringW = 13, ring = Math.floor((c - r) / ringW), lr = mod(c - r, ringW);
    const rm = c - (ring + 0.5) * ringW, segs = Math.max(8, Math.round((2 * Math.PI * rm) / 17 / 8) * 8);
    const sa = a / (2 * Math.PI) * segs + (ring % 2) * 0.5, seg = mod(Math.floor(sa), segs), la = mod(sa, 1) * (2 * Math.PI * rm / segs), lw = 2 * Math.PI * rm / segs;
    let ramp = base[0], t = 4.1 + (hash(seg, ring, 6) - 0.5) * 1.2;
    if (ring === 0) { ramp = P.stone; t = 3.7 + (hash(seg, ring, 6) - 0.5) * 0.7; }
    if (ring === 2 || ring === 7) { ramp = P.slate; t = 3.1 + (hash(seg, ring, 6) - 0.5) * 0.9; }
    if (ring > 2 && ring < 7) { // estrela de 8 pontas
      const k = Math.abs(mod(a / (Math.PI / 4), 1) - 0.5) * 2, lim = (ring - 2.4) / 4.6;
      if (k > 1 - lim * 0.82) { ramp = P.dirt; t = 4.0 + (hash(seg, ring, 9) - 0.5) * 1.1; }
    }
    if (lr < 1.1 || la < 1.1) t = ramp === P.slate ? 1.4 : ramp === P.dirt ? 1.9 : 1.7;
    else {
      const hl = (dx * -0.55 - dy) / r; // borda iluminada conforme direcao
      if (lr < 2.2) t += hl > 0.2 ? 0.9 : hl < -0.2 ? -0.7 : 0;
      if (lr > ringW - 1.2) t += hl > 0.2 ? -0.7 : hl < -0.2 ? 0.8 : 0;
      if (hash(x, y, 71) > 0.985) t -= 1;
    }
    im.set(x, y, tone(ramp, t));
  }
  return im;
}

// calcamento urbano: pedras pequenas e quentes, com musgo nas juntas
function mossJoints(im, N, seed, amt) {
  for (let y = 0; y < N; y++) for (let x = 0; x < N; x++) {
    const v = noise(x / 32, y / 32, seed, N / 32) * 0.7 + noise(x / 8, y / 8, seed + 1, N / 8) * 0.3, p = im.get(x, y), l = p[0] + p[1] + p[2];
    if (v > amt && l < 300 && l > 0) im.set(x, y, tone(P.moss, 1.6 + hash(x, y, seed) * 1.9)); else if (v > amt + 0.13 && hash(x, y, 3) > 0.72) im.set(x, y, tone(P.moss, 2.4 + hash(y, x, 4) * 1.6));
  }
  return im;
}
export const sett = () => mossJoints(cobble(256, 10.6, 5, P.sett, 3.6), 256, 61, 0.63);
export const flag = () => mossJoints(cobble(128, 18, 15, P.flag, 3.9), 128, 71, 0.56);

export function build() {
  const T = path.join(ART, 'Tiles'), g = grass(), d = dirt();
  sett().save(path.join(T, 'tiles_cobble.png'));
  transitions(g, P.grass, true).save(path.join(T, 'tiles_grass.png'));
  transitions(d, P.dirt, false).save(path.join(T, 'tiles_dirt.png'));
  transitions(flag(), P.flag, false).save(path.join(T, 'tiles_flag.png'));
  decals().save(path.join(T, 'tiles_decals.png'));
}
if (process.argv[2] === 'run') build();
