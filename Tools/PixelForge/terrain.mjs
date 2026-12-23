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
  for (let y = 0; y < N; y++) for (let x = 0; x < N; x++) { // graos e torroes
    const h = hash(x >> 1, y, 34); if (h > 0.965) { T[y * N + x] += 1; } else if (h < 0.03) T[y * N + x] -= 1;
    if (Math.abs(noise(x / 16, y / 16, 35, 8) - 0.5) < 0.012) T[y * N + x] -= 0.9; // rachaduras finas
  }
  const heap = Array.from({ length: 9 }, () => [R() * N, R() * N]);
  for (let k = 0; k < 64; k++) {
    const g = heap[k % 9], x = k < 48 ? g[0] + (R() - .5) * 26 : R() * N, y = k < 48 ? g[1] + (R() - .5) * 16 : R() * N, r = (k < 48 ? 0.9 : 1.4) + R() * (k % 6 ? 1.5 : 2.6);
    for (let j = -4; j <= 4; j++) for (let i = -5; i <= 5; i++) {
      const d = Math.hypot(i / 1.25, j);
      if (d < r) T[mod(y + j | 0, N) * N + mod(x + i | 0, N)] = d > r - 1 ? (i + j > 0 ? 2 : 5) : 4.6;
      else if (d < r + 0.9 && j > 0) T[mod(y + j | 0, N) * N + mod(x + i | 0, N)] = 2.2;
    }
  }
  for (let y = 0; y < N; y++) for (let x = 0; x < N; x++) im.set(x, y, tone(P.dirt, T[y * N + x]));
  return im;
}

// ---------- bordas organicas (valem para grama, terra, lajes e guias) ----------
const wobble = (X, Y) => (noise(X / 12.8, Y / 12.8, 53, 10) - 0.5) * 0.34 + (noise(X / 8, Y / 8, 51, 16) - 0.5) * 0.3 + (noise(X / 3.2, Y / 3.2, 52, 40) - 0.5) * 0.2;
const field = (shape, x, y) => { // 0..1 dentro do tile, a partir dos quatro cantos
  const u = (x + 0.5) / TILE, v = (y + 0.5) / TILE, s = t => t * t * (3 - 2 * t), c = [shape & 1, shape >> 1 & 1, shape >> 2 & 1, shape >> 3 & 1];
  return (c[0] * (1 - s(u)) + c[1] * s(u)) * (1 - s(v)) + (c[2] * (1 - s(u)) + c[3] * s(u)) * s(v) - 0.5;
};
const eachTile = (rows, fn) => { const out = new Img(16 * TILE, rows * TILE); for (let s = 0; s < rows; s++) for (let p = 0; p < 16; p++) for (let y = 0; y < TILE; y++) for (let x = 0; x < TILE; x++) { const c = fn(s, (p % 4) * TILE + x, (p >> 2) * TILE + y, x, y); if (c) out.set(p * TILE + x, s * TILE + y, c[0], c[1] ?? 255); } return out; };

// guia de pedra entre a rua e a grama. A grama passa por cima: em alguns trechos ela cobre a guia
export function curb() {
  const st = cobble(128, 9, 33, P.flag, 4.3);
  return eachTile(16, (s, X, Y, x, y) => {
    if (s === 0 || s === 15) return null; const f = field(s, x, y), in_ = -0.36 + (noise(X / 6, Y / 6, 58, 128 / 6 | 0) - 0.5) * 0.1;
    if (f < in_ - 0.07) return f > in_ - 0.13 ? [[40, 28, 60], 110] : null;
    if (noise(X / 16, Y / 16, 59, 8) > 0.74) return null; // pedras que faltam
    if (f < in_) return [tone(P.sett, 0.6)];
    const c = st.get(X & 127, Y & 127); return [noise(X / 9, Y / 9, 60, 14) > 0.7 && c[0] < 150 ? tone(P.moss, 2 + hash(X, Y, 6) * 1.6) : c];
  });
}
// manchas de sol (linhas 0-15) e de sombra fresca (16-31) sobre a grama: a posicao vem do mapa, entao o desenho nao se repete
const BAYER = [0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5];
export function sun(g) {
  return eachTile(32, (row, X, Y, x, y) => {
    const s = row & 15, dark = row > 15; if (!s) return null;
    const f = s === 15 ? 0.5 : field(s, x, y) + wobble(X, Y) * 0.8, d = f * 2.6 + 0.15 - BAYER[(Y & 3) * 4 + (X & 3)] / 16; if (d < 0) return null;
    const b = g.get(X & 127, Y & 127), t = P.grass.findIndex(q => q[0] === b[0] && q[1] === b[1]);
    return [dark ? tone(P.grass, Math.max(1, t - 1)) : hash(X >> 1, Y >> 1, 9) > 0.8 ? tone(P.lime, Math.min(5, t + 0.6)) : tone(P.grass, Math.min(5, t + 1))];
  });
}

// ---------- transicao dual-grid: linhas = 16 formas (bits TL1 TR2 BL4 BR8), colunas = 16 fases (4x4) ----------
export function transitions(tex, ramp, tuft) {
  const out = new Img(16 * TILE, 16 * TILE), N = 128;
  const inside = (shape, X, Y, x, y) => shape === 0 ? -1 : shape === 15 ? 1 : field(shape, x, y) + wobble(X, Y);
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
      else if (tuft && f > -0.3 && noise(X / 3.2, Y / 3.2, 56, 40) > 0.76 + (-f - 0.09)) out.set(ox, oy, tone(P.moss, 2.2 + hash(X, Y, 7) * 2)); // grama solta que avanca sobre o caminho
    }
  }
  return out;
}

// rio: 16 formas de terra firme x 16 fases, em 4 quadros empilhados. Fora da agua o tile e transparente; a grama cobre a borda com o mesmo recorte
export const WATER_FRAMES = 4;
export function water() {
  const N = 128, TAU = Math.PI * 2, out = new Img(16 * TILE, 16 * TILE * WATER_FRAMES);
  for (let t = 0; t < WATER_FRAMES; t++) {
    const k = t / WATER_FRAMES * TAU, im = eachTile(16, (s, X, Y, x, y) => {
      if (s === 15) return null; const f = s ? field(s, x, y) + wobble(X, Y) : -1;
      if (f > 0.02) return null;
      if (f > -0.15) { const h = hash(X >> 2, Y >> 1, 21); return [f > -0.05 ? tone(P.dirt, 1.4 + h) : h > 0.7 ? tone(P.stone, 2.6 + h) : tone(P.dirt, 0.6 + h * 0.8)]; }
      if (f > -0.2 + Math.sin(X / N * TAU * 6 + k) * 0.02) return [tone(P.water, 5.2)];
      // ondas curtas e quebradas: a mancha de ruido decide onde a crista aparece
      const v = noise(X / 16, Y / 16, 81, 8), q = noise(X / 8, Y / 4 , 83, 16), w = Math.sin(X / N * TAU * 2 + Y / N * TAU * 8 + Math.sin(X / N * TAU * 3 - k) * 1.5 + v * 5 - k) - (q < 0.52 ? 0.6 : 0);
      const deep = clamp((-f - 0.2) * 1.5, 0, 0.9);
      return [tone(P.water, 2.6 - deep + (v - 0.5) * 0.9 + (w > 0.95 ? 2 : w > 0.78 ? 0.8 : 0) - (f > -0.3 ? 0.5 : 0))];
    });
    out.blit(im, 0, t * 16 * TILE);
  }
  return out;
}

// decalques de chao: tufos, flores, folhas, pedras (32x32 cada)
export function decals() {
  const n = 32, out = new Img(n * TILE, TILE), R = rng(77);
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
    } else if (k >= 16 && k < 21) { // capim entre as pedras da rua
      const m = 3 + k % 3; for (let q = 0; q < m; q++) { const cx = 5 + R() * 22, cy = 9 + R() * 19; for (let i = 0; i < 9; i++) S(cx + (R() - .5) * 9, cy + (R() - .5) * 4, tone(P.moss, 2 + R() * 1.6)); for (let b = 0; b < 5; b++) blade(cx + (b - 2) * 1.3, cy, 3 + R() * 4, (b - 2) * 0.5, 2.2); }
    } else if (k >= 21 && k < 24) { // pedras soltas e lascas
      for (let q = 0; q < 7; q++) { const cx = 4 + R() * 24, cy = 6 + R() * 21, r = 0.9 + R() * 1.7; for (let j = -3; j <= 3; j++) for (let i = -4; i <= 4; i++) { const d = Math.hypot(i / 1.3, j); if (d < r) S(cx + i, cy + j, tone(P.flag, 4.4 - (i * 0.6 + j) * 0.8)); else if (d < r + 0.8 && j > 0) S(cx + i, cy + j, tone(P.sett, 0.8)); } }
    } else if (k >= 24 && k < 28) { // terra: marcas de roda e pegadas
      const sl = (k - 25.5) * 0.12; for (const o of [9, 21]) for (let x = 0; x < 32; x++) { const y = o + (x - 16) * sl + Math.sin(x / 7 + k) * 0.8; if (hash(x >> 2, o, k) > 0.24) { S(x, y, tone(P.dirt, 2.7)); if (hash(x, o, k) > 0.35) S(x, y + 1, tone(P.dirt, 2.2)); if (hash(x, o, k + 9) > 0.5) S(x, y + 2, tone(P.dirt, 4.7)); } }
    } else if (k >= 28 && k < 31) { // tufos secos na terra
      for (let q = 0; q < 2 + k % 2; q++) { const cx = 7 + R() * 18, cy = 12 + R() * 14; for (let i = 0; i < 8; i++) S(cx + (R() - .5) * 11, cy + 1 + R() * 2, tone(P.dirt, 2)); for (let b = 0; b < 8; b++) { const h = 4 + R() * 5, l = (b - 3.5) * 0.5; for (let i = 0; i < h; i++) S(cx + (b - 4) * 1.1 + l * (i * i) / (h * 2.2), cy - i, tone(k === 30 ? P.thatch : P.lime, i === 0 ? 1 : 2 + (i / h) * 2)); } }
    } else for (let q = 0; q < 9; q++) { // folhas caidas
      const cx = 3 + R() * 26, cy = 4 + R() * 24, r = k === 14 ? P.leaf : k === 31 ? P.autumn : P.blossom, t = 3 + R() * 2;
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
  curb().save(path.join(T, 'tiles_curb.png'));
  sun(g).save(path.join(T, 'tiles_sun.png'));
  water().save(path.join(T, 'tiles_water.png'));
  decals().save(path.join(T, 'tiles_decals.png'));
}
if (process.argv[2] === 'run') build();
