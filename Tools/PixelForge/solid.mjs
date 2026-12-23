// Renderizador de volumes -> sprite pixel art. Projecao obliqua 1:1 (tela = x, y - z):
// piso e paredes ficam alinhados ao pixel. Saida e sempre um sprite 2D de paleta limitada.
import { Img, P, SHADOW, clamp, hash, noise, tone } from './core.mjs';

export const M = { mat: 0 };                    // material do ponto mais proximo
const norm = v => { const l = Math.hypot(...v); return v.map(a => a / l); };
export const LIGHT = norm([-0.55, 0.3, 0.8]);

// ---------- primitivas ----------
export const box = (cx, cy, cz, hx, hy, hz, r = 0) => (x, y, z) => {
  const a = Math.abs(x - cx) - hx + r, b = Math.abs(y - cy) - hy + r, c = Math.abs(z - cz) - hz + r;
  const m = Math.max(a, b, c);
  return (m < 0 ? m : Math.hypot(Math.max(a, 0), Math.max(b, 0), Math.max(c, 0))) - r;
};
export const cyl = (cx, cy, z0, z1, r, r2 = r) => (x, y, z) => {
  const t = clamp((z - z0) / (z1 - z0), 0, 1), R = r + (r2 - r) * t;
  const a = Math.hypot(x - cx, y - cy) - R, c = Math.max(z0 - z, z - z1);
  return Math.max(a, c) < 0 ? Math.max(a, c) : Math.hypot(Math.max(a, 0), Math.max(c, 0));
};
export const ball = (cx, cy, cz, r, sz = 1) => (x, y, z) => (Math.hypot(x - cx, y - cy, (z - cz) / sz) - r) * Math.min(1, sz);
export const cap = (a, b, r, r2 = r) => {
  const ba = [b[0] - a[0], b[1] - a[1], b[2] - a[2]], l = ba[0] ** 2 + ba[1] ** 2 + ba[2] ** 2 || 1e-6;
  return (x, y, z) => { const X = x - a[0], Y = y - a[1], Z = z - a[2], h = clamp((X * ba[0] + Y * ba[1] + Z * ba[2]) / l, 0, 1); return Math.hypot(X - ba[0] * h, Y - ba[1] * h, Z - ba[2] * h) - (r + (r2 - r) * h); };
};
export const torus = (cx, cy, cz, R, r) => (x, y, z) => Math.hypot(Math.hypot(x - cx, y - cy) - R, z - cz) - r;
export const cut = (f, g) => (x, y, z) => Math.max(f(x, y, z), -g(x, y, z));
export const inter = (f, g) => (x, y, z) => Math.max(f(x, y, z), g(x, y, z));

// telhado de duas aguas com beiral arqueado. axis 'x': cumeeira horizontal; 'y': empena de frente
export const roofZ = (o, a) => { const t = Math.abs(a) / o.half; return o.top - o.rise * (t * (1 + o.flare) - o.flare * t * t); };
export const roof = o => {
  const k = 1 / Math.hypot(1, o.rise * (1 + o.flare) / o.half);
  return (x, y, z) => {
    const a = o.axis === 'x' ? y - o.cy : x - o.cx, b = o.axis === 'x' ? x - o.cx : y - o.cy;
    return Math.max(Math.abs(z - roofZ(o, a) + o.th / 2) * k - o.th / 2 * k, Math.abs(a) - o.half, Math.abs(b) - o.len);
  };
};
export const gable = (o, w) => { // corpo da casa ate a face inferior do telhado
  const k = 1 / Math.hypot(1, o.rise * (1 + o.flare) / o.half);
  return (x, y, z) => {
    const a = o.axis === 'x' ? y - o.cy : x - o.cx;
    return Math.max(Math.abs(x - w.cx) - w.hx, Math.abs(y - w.cy) - w.hy, -z, (z - roofZ(o, a) + o.th * 0.6) * k);
  };
};

// ---------- materiais ----------  (x,y,z,n) -> [rampa, tom base, ganho da luz]
export const plain = (ramp, base = 3, gain = 3, tex = 0) => (x, y, z) => [ramp, base + (tex ? (hash(x, y - z, 5) > 0.93 ? -tex : hash(x, y - z, 6) > 0.95 ? tex : 0) : 0), gain];

export const shingles = (o, ramp, seed = 1) => (x, y, z, n) => {
  const a = o.axis === 'x' ? y - o.cy : x - o.cx, b = o.axis === 'x' ? x - o.cx : y - o.cy;
  if (Math.abs(b) > o.len - 2.2) return [P.wood, Math.abs(b) > o.len - 1 ? 2.6 : 3.6, 2.4];      // tabua de beiral
  if (Math.abs(a) > o.half - 1.4) return [P.wood, 2.2, 1.5];
  const RH = 7, TW = 8;
  const v = o.axis === 'x' ? (a > 0 ? (y - z) - (o.cy - o.top) : (o.cy - o.top) - (y - z)) : Math.abs(a) * 1.45;
  if (v < 3.2) return [ramp, 4.4 - (v > 2 ? 2 : 0) + (Math.floor(b / 9) % 2 ? 0.3 : -0.3) - (Math.abs(b % 9) < 1 ? 1.4 : 0), 1.6]; // cumeeira
  const r = Math.floor(v / RH), lv = v - r * RH, u = b + (r % 2) * TW / 2 + 800, c = Math.floor(u / TW), lu = u - c * TW - TW / 2;
  let t = 3.1 + (hash(c, r, seed) - 0.5) * 1.15 + (noise(b / 22, v / 22, seed) - 0.5) * 1.1;
  const curve = RH - 0.3 - (lu * lu) * 0.11;
  if (lv > curve) t = 1.05;                          // vao entre telhas
  else if (lv > curve - 1.4) t += 0.95;              // borda iluminada
  else if (lv < 1.3) t -= 0.95;                      // sombra da telha de cima
  if (lu < -TW / 2 + 1) t -= 0.75;
  return [ramp, t, 2.6];
};

export const bricks = (ramp, bw = 12, bh = 7, seed = 3, base = 3) => (x, y, z, n) => {
  const front = Math.abs(n[1]) > 0.5, top = n[2] > 0.7, u = (front || top ? x : y) + 900, v = top ? y + 900 : z;
  const r = Math.floor(v / bh), U = u + (r % 2) * bw / 2 + hash(r, 1, seed) * 5, c = Math.floor(U / bw), lu = U - c * bw, lv = v - r * bh;
  let t = base + (hash(c, r, seed) - 0.5) * 1.5;
  if (lu < 1 || lv < 1) t = base - 1.7; else if (lv > bh - 1.6) t += 0.8; else if (lv < 2) t -= 0.55; else if (lu < 2) t += 0.4;
  if (hash(x, y - z, 8) > 0.975) t -= 0.8;
  return [ramp, t, 2.4];
};
export const planks = (ramp, w = 6, vert = true, base = 3) => (x, y, z, n) => {
  const u = (vert ? x : n[2] > 0.6 ? y : z) + 600, v = vert ? (n[2] > 0.6 ? y : z) : x, c = Math.floor(u / w), l = u - c * w;
  let t = base + (hash(c, 3, 2) - 0.5) * 0.9;
  if (l < 1) t = base - 1.7; else if (l < 2) t += 0.6; else if (hash(c, Math.floor(v / 5), 9) > 0.7 && l > 2 && l < 3.1) t -= 0.7;
  return [ramp, t, 2.4];
};

// fachada: reboco + enxaimel + base de pedra + portas e janelas (desenhadas no pixel)
export function facade(w, f) {
  const br = bricks(P.stone, 11, 7, 6, 3), wd = f.wood || P.wood, wall = f.wall || P.plaster;
  return (x, y, z, n) => {
    if (Math.abs(n[0]) > 0.6 && f.side) return facade({ cx: w.cy, cy: w.cx, hx: w.hy, hy: w.hx }, { ...f, doors: [], windows: [], posts: [], braces: [], side: null, ...f.side })(y, x, z, [0, 1, n[2]]);
    if (n[1] < 0.5) return [wall, 3, 2.4];
    const X = x - w.cx, h = f.h, E = w.hx;
    for (const q of f.doors || []) {
      const dx = X - q.x, hw = q.w / 2, arch = q.h - hw * 0.55, top = arch + Math.sqrt(Math.max(0, 1 - (dx / (hw + 0.01)) ** 2)) * hw * 0.55;
      if (Math.abs(dx) < hw && z < top) {
        const l = ((dx + 100) % 5 + 5) % 5;
        if (Math.abs(z - 9) < 1.1 || Math.abs(z - (q.h - 10)) < 1.1) return [P.iron, 2.6, 2];
        if (q.w > 22 && Math.abs(dx) < 0.8) return [P.woodDark, 0.6, 1];
        if (Math.hypot(dx - (q.w > 22 ? 3 : hw - 4), z - q.h * 0.45) < 1.6) return [P.gold, 5, 1];
        return [q.ramp || P.wood, l < 1 ? 1 : l < 2 ? 3.4 : 2.7, 2];
      }
      if (Math.abs(dx) < hw + 3.2 && z < q.h + 3.4 && z < top + 3.6 + Math.abs(dx) * 0.05) return [P.stone, (Math.floor((Math.abs(dx) > hw ? z : dx + 50) / 6) % 2 ? 4.4 : 3.7) - (Math.floor((Math.abs(dx) > hw ? z : dx + 50)) % 6 === 0 ? 1.6 : 0), 2];
    }
    for (const q of f.windows || []) {
      const dx = X - q.x, dz = z - q.z, hw = q.w / 2, hh = q.h / 2;
      const round = q.arch ? hh - (1 - Math.sqrt(Math.max(0, 1 - (dx / (hw + 0.01)) ** 2))) * hw * 0.9 : hh;
      if (Math.abs(dx) < hw && dz > -hh && dz < round) {
        if (Math.abs(dx) < 0.6 || Math.abs(dz - 1) < 0.6) return [wd, 2, 2];
        const g = dx * 0.7 + dz; // reflexo diagonal
        return q.lit ? [P.glow, 2.6 + (dz + hh) / q.h * 2, 0.8] : [P.glass, 1.7 + (dz + hh) / q.h * 1.8 + (g > 0 && g < 2.6 ? 1.6 : 0), 0.9];
      }
      if (Math.abs(dx) < hw + 2 && dz > -hh - 2 && dz < round + 2) return [wd, dz > round ? 4.6 : dz < -hh ? 2 : 3.6, 2];
      if (q.sh && Math.abs(dx) < hw + 2 + q.w * 0.5 && Math.abs(dz) < hh + 1) { const l = ((dz + 60) % 3 + 3) % 3; return [q.sh, Math.abs(dx) < hw + 3 || Math.abs(dx) > hw + 1 + q.w * 0.5 ? 1.5 : l < 1 ? 2.2 : 3.6, 2]; }
    }
    if (f.stone) return (f.skin || br)(x, y, z, n);
    if (z < (f.base ?? 9)) return br(x, y, z, n);
    if (z < (f.base ?? 9) + 3.2) return [wd, z > (f.base ?? 9) + 2 ? 4.2 : 2.8, 2];
    // vigas
    const beam = (d, k = 2.4) => Math.abs(d) < k ? (d > k - 1.1 ? 1.9 : d < -k + 1.1 ? 4.2 : 3.1) : -1;
    let t = beam(-(E - 2 - Math.abs(X)) * Math.sign(X || 1)); if (t > 0) return [wd, t, 2];
    for (const b of f.beams || []) if ((t = beam(-(z - b))) > 0) return [wd, t, 2];
    for (const p of f.posts || []) if ((t = beam(X - p, 2)) > 0) return [wd, t, 2];
    for (const [x0, z0, x1, z1] of f.braces || []) {
      const L = Math.hypot(x1 - x0, z1 - z0), s = ((X - x0) * (x1 - x0) + (z - z0) * (z1 - z0)) / L, d = ((X - x0) * (z1 - z0) - (z - z0) * (x1 - x0)) / L;
      if (s > 0 && s < L && (t = beam(d, 2)) > 0) return [wd, t, 2];
    }
    const nz = noise(x / 9, z / 6, 12);
    return [wall, 3.55 + (nz > 0.72 ? -0.75 : nz < 0.2 ? 0.5 : 0) - (hash(x, z, 3) > 0.985 ? 0.9 : 0), 2.3];
  };
}

// aumenta o porte de uma peca sem esticar pixels: a forma cresce e a textura e desenhada de novo. kx = planta, kz = altura
export const grow = (c, kx, kz = kx) => {
  const u = Math.min(kx, kz), up = q => Math.ceil(q), v = c.v;
  return { ...c, parts: c.parts.filter(Boolean).map(({ f, m }) => ({ f: (x, y, z) => f(x / kx, y / kx, z / kz) * u, m: (x, y, z, n) => m(x / kx, y / kx, z / kz, n) })),
    v: { ...v, l: up(v.l * kx), r: up(v.r * kx), up: up(v.up * kz), down: up(v.down * kx), zmax: up((v.zmax ?? v.up) * kz), back: up((v.back ?? 120) * kx) },
    col: c.col && c.col.map(q => Math.round(q * kx)), dim: c.dim && c.dim.map(q => q * kx), light: c.light && [Math.round(c.light[0] * kx), Math.round(c.light[1] * kz)],
    post: c.post && ((im, at = (x, y, z) => [Math.round(im.ax + x), Math.round(im.ay + y - z)]) => c.post(im, (x, y, z) => at(x * kx, y * kx, z * kz))) };
};

// ---------- render ----------
// parts: [{f, m, b?}]  view: {l,r,up,down} em px ao redor da ancora
export function render(parts, v, opt = {}) {
  const W = v.l + v.r, H = v.up + v.down, im = new Img(W, H), zt = v.zmax ?? v.up;
  const ds = (x, y, z) => { let d = 1e9; for (let i = 0; i < parts.length; i++) { const q = parts[i].f(x, y, z); if (q < d) { d = q; M.mat = i; } } return d; };
  const depth = new Float32Array(W * H).fill(-1e9), id = new Int16Array(W * H).fill(-1), T = new Float32Array(W * H), R = new Array(W * H);
  const S = Math.SQRT1_2 * 0.92;
  const march = (x, y, z) => { // sombra projetada
    for (let t = 2.5, i = 0; t < 260 && i < 48; i++) { const d = ds(x + LIGHT[0] * t, y + LIGHT[1] * t, z + LIGHT[2] * t); if (d < 0.25) return 1; t += Math.max(0.8, d); if (z + LIGHT[2] * t > zt) return 0; }
    return 0;
  };
  for (let sy = 0; sy < H; sy++) for (let sx = 0; sx < W; sx++) {
    const x = sx - v.l + 0.5, k = sy - v.up + 0.5; let z = zt, d = 0, hit = false;
    for (let i = 0; i < 220 && z > -0.2; i++) { d = ds(x, k + z, z); if (d < 0.22) { hit = true; break; } z -= Math.max(0.2, d * S); }
    if (!hit) continue;
    const y = k + z, m = M.mat, e = 0.6; ds(x, y, z);
    const f = parts[m].f;
    let n = [f(x + e, y, z) - f(x - e, y, z), f(x, y + e, z) - f(x, y - e, z), f(x, y, z + e) - f(x, y, z - e)]; n = norm(n.map(a => a || 1e-6));
    const nl = Math.max(0, n[0] * LIGHT[0] + n[1] * LIGHT[1] + n[2] * LIGHT[2]);
    const sh = opt.noShadow ? 0 : march(x + n[0] * 1.2, y + n[1] * 1.2, z + n[2] * 1.2);
    let ao = 0; for (const q of [3, 7]) ao += clamp((q - ds(x + n[0] * q, y + n[1] * q, z + n[2] * q)) / q, 0, 1) * 0.5;
    const [ramp, base, gain] = parts[m].m(x, y, z, n);
    const i = sy * W + sx;
    T[i] = base + (nl * (sh ? 0.18 : 1) - 0.42) * gain * 0.75 - (sh ? 0.75 : 0) - ao * 1.1;
    R[i] = ramp; depth[i] = z + y * 0.5; id[i] = m;
  }
  // contorno seletivo: descontinuidade de profundidade e silhueta usam o tom escuro da propria rampa
  for (let sy = 0; sy < H; sy++) for (let sx = 0; sx < W; sx++) {
    const i = sy * W + sx; if (id[i] < 0) continue;
    let t = T[i], edge = 0, inner = 0;
    for (const [a, b] of [[1, 0], [-1, 0], [0, 1], [0, -1]]) {
      if (v.tile && (sx + a < 0 || sx + a >= W)) continue;
      const X = sx + a, Y = sy + b, j = Y * W + X;
      if (X < 0 || Y < 0 || X >= W || Y >= H || id[j] < 0) edge = 1; else if (depth[j] - depth[i] > 5) inner = 1;
    }
    if (inner) t -= 1.5; if (edge) t = Math.min(t - 1.6, 1.1);
    im.set(sx, sy, tone(R[i], t));
  }
  im.depth = depth;
  // sombra no chao, sprite separado
  let shadow = null;
  if (!opt.noShadow) {
    const ext = Math.ceil(zt * 0.75), g = v.back ?? 120; shadow = new Img(W + ext, g + v.down); shadow.ax = v.l; shadow.ay = g;
    for (let y = 0; y < shadow.h; y++) for (let x = 0; x < shadow.w; x++) {
      const gx = x - v.l + 0.5, gy = y - g + 0.5; const e = ds(gx, gy, 0.6); // projetada + contato pontilhado no pe do objeto
      if (e < 1.4 || (e < 4.5 && (x + y) % 2 === 0) || march(gx, gy, 0.6)) shadow.set(x, y, SHADOW);
    }
  }
  im.ax = v.l; im.ay = v.up;
  return { im, shadow };
}
export function trim(im) { // recorta sobras transparentes preservando a ancora
  let x0 = im.w, y0 = im.h, x1 = -1, y1 = -1;
  for (let y = 0; y < im.h; y++) for (let x = 0; x < im.w; x++) if (im.alpha(x, y)) { x0 = Math.min(x0, x); x1 = Math.max(x1, x); y0 = Math.min(y0, y); y1 = Math.max(y1, y); }
  if (x1 < 0) return im;
  const o = im.crop(x0, y0, x1 - x0 + 1, y1 - y0 + 1); o.ax = im.ax - x0; o.ay = im.ay - y0; return o;
}
