// Personagens chibi originais: boneco posado -> sprite 2D pixel art em 8 direcoes.
// Ordem das linhas: S, SW, W, NW, N, NE, E, SE.
import path from 'node:path';
import { Img, P, ART, SHADOW, clamp, hash, tone } from './core.mjs';
import { MOBS, model as mobModel, pose as mobPose } from './monsters.mjs';

export const DIRS = ['S', 'SW', 'W', 'NW', 'N', 'NE', 'E', 'SE'];
export const ANIMS = { idle: [4, 5], walk: [8, 12], attack: [6, 12], hit: [2, 8], death: [5, 8], skill: [6, 9] };
const KZ = 0.92, KY = 0.4, L = (v => { const l = Math.hypot(...v); return v.map(a => a / l); })([-0.55, 0.5, 0.75]);
const { sin, cos, abs, max, min, hypot, PI } = Math;

const bound = (b, f) => { f.b = b; return f; };
export const ell = (c, r) => { const m = min(...r); return bound([...c, max(...r)], (x, y, z) => { const a = (x - c[0]) / r[0], b = (y - c[1]) / r[1], d = (z - c[2]) / r[2], k = hypot(a, b, d); return (k - 1) * m * (k > 1.6 ? 1 : 0.95); }); };
export const cone = (a, b, r1, r2) => { const X = b[0] - a[0], Y = b[1] - a[1], Z = b[2] - a[2], l = X * X + Y * Y + Z * Z || 1e-6; return bound([a[0] + X / 2, a[1] + Y / 2, a[2] + Z / 2, Math.sqrt(l) / 2 + max(r1, r2)], (x, y, z) => { const px = x - a[0], py = y - a[1], pz = z - a[2], h = clamp((px * X + py * Y + pz * Z) / l, 0, 1); return hypot(px - X * h, py - Y * h, pz - Z * h) - (r1 + (r2 - r1) * h); }); };
export const add = (a, b, k = 1) => [a[0] + b[0] * k, a[1] + b[1] * k, a[2] + b[2] * k];

export function pose(anim, i) {
  const p = { bob: 0, lean: 0, side: 0, fl: [0, 0], fr: [0, 0], hl: [0.35, 0.12, -0.95], hr: [0.35, 0.2, -0.9], wd: [0.25, 0.75, -0.6], pitch: 0, sway: 0, eye: 1 };
  if (anim === 'idle') { const s = [0, 0.5, 1, 0.5][i]; p.bob = -s; p.hl[0] += s * 0.08; p.hr[0] += s * 0.08; p.sway = s * 0.6; }
  if (anim === 'walk') { const f = i / 8 * 2 * PI, s = sin(f); p.fl = [s * 6.5, max(0, cos(f)) * 4.2]; p.fr = [-s * 6.5, max(0, -cos(f)) * 4.2]; p.bob = abs(cos(f)) * 1.8 - 0.4; p.lean = 0.07; p.hl = [0.3, -s * 0.75, -0.75]; p.hr = [0.35, s * 0.6 + 0.1, -0.75]; p.side = cos(f) * 0.5; p.sway = 2 + sin(f * 2) * 1.3; p.wd = [0.2, 0.75, -0.55 + s * 0.15]; }
  if (anim === 'attack') { const T = [[[0.5, -0.2, 0.2], [0.1, -0.6, 0.8], -0.05], [[0.45, -0.45, 0.85], [0.2, -0.85, 0.45], -0.14], [[0.35, 0.5, 0.8], [0.1, 0.55, 0.85], 0.1], [[-0.1, 1, 0.05], [-0.5, 0.85, -0.05], 0.22], [[-0.6, 0.75, -0.35], [-0.95, 0.1, -0.35], 0.2], [[0.1, 0.5, -0.7], [-0.2, 0.8, -0.5], 0.08]][i]; p.hr = T[0]; p.wd = T[1]; p.lean = T[2]; p.fr = [i > 1 ? 5 : -3, 0]; p.fl = [i > 1 ? -4 : 2, 0]; p.bob = i === 3 ? -1.5 : 0; p.hl = [0.6, -0.3, -0.5]; p.sway = i > 1 ? 4 : 0; }
  if (anim === 'hit') { p.lean = -0.2 + i * 0.08; p.hl = [0.9, 0.3, 0.1]; p.hr = [0.9, 0.3, 0.1]; p.fr = [-4, 0]; p.eye = 0; p.bob = -1; }
  if (anim === 'death') { p.pitch = [0.15, 0.55, 1.05, 1.42, 1.5][i]; p.hl = [0.9, 0.2, 0.2 + i * 0.1]; p.hr = [0.9, 0.2, 0.1]; p.eye = 0; p.wd = [0.9, 0.3, 0]; p.fl = [2, 0]; }
  if (anim === 'skill') { const s = [0.2, 0.6, 1, 1, 1, 0.5][i]; p.hl = [0.45, 0.35, -0.8 + s * 1.7]; p.hr = [0.45, 0.35, -0.8 + s * 1.7]; p.wd = [0, 0.1, 1]; p.bob = i > 1 && i < 5 ? 1.5 + i % 2 : -1.5; p.lean = -0.05 * s; p.sway = s * 5; p.shine = i > 1 && i < 5; }
  return p;
}

function model(c, p) { // devolve primitivas [f, material, grupo]
  const o = [], push = (f, m, g, b) => { if (b) f.b = b; o.push({ f, m, g }); }, k = c.size || 1, Z = 13 + p.bob, sk = P[c.skin || 'skin'];
  const mat = (ramp, base = 3, gain = 3.4) => () => [ramp, base, gain], A = P[c.main], B = P[c.trim || 'gold'], hem = c.hem ?? 11;
  const lean = z => [p.side, p.lean * (z - 13), z + p.bob];
  // pernas e botas
  for (const [s, f] of [[-1, p.fr], [1, p.fl]]) {
    const hip = [s * 3.2, 0, Z + 1], ft = [s * 3.5, f[0], 2.4 + f[1]], kn = [(hip[0] + ft[0]) / 2, (hip[1] + ft[1]) / 2 + 1.2 + f[1] * 0.4, (hip[2] + ft[2]) / 2 + 0.5];
    push(cone(hip, kn, 3.4, 3), mat(P[c.pants || 'woodDark'], 2.8), 1); push(cone(kn, ft, 3, 2.8), mat(P[c.boots || 'wood'], 2.9), 1); push(ell(add(ft, [0, 1.6, -0.3]), [3, 4.4, 2.5]), mat(P[c.boots || 'wood'], 2.8), 1);
    if (c.knight) { push(ell(add(kn, [0, 1.6, 0]), [3.3, 2.6, 2.9]), mat(P.silver, 3.9, 3.2), 7); push(ell(add(ft, [0, -0.2, 3.4]), [3.7, 3.7, 1.1]), mat(P.gold, 3.6, 2.6), 8); }
  }
  // tronco
  const t0 = lean(16), t1 = lean(24);
  push(cone(t0, t1, 5.4 * (c.fat || 1), 5.5), (x, y, z) => { const h = z - p.bob; if (c.knight) { if (abs(h - 16) < 1.4) return [P.wood, abs(x) < 1.7 && y > 0 ? 5 : 2, 2]; if (y > 0 && hypot(x * 1.15, h - 21.6 + abs(x) * 0.5) < 2.1) return [P.gold, 4.6, 2]; if (h > 25.6) return [P.gold, 3.6, 2.6]; return [P.silver, 3.5 - (abs(x) < 0.5 && h < 20 ? 1 : 0), 3.8]; } if (c.armor) return [P.iron, 3.2 + (abs(h - 20) < 0.7 ? -1.3 : 0), 3.6]; if (c.apron && y > 1 && abs(x) < 4) return [P.white, 4, 2]; if (abs(h - 16) < 1.5) return [P[c.belt || 'wood'], abs(x) < 1.6 && y > 0 ? 5.5 : 2.4, 2]; if (c.vest && y > 0 && abs(x) < 2.2) return [P[c.vest], 4, 2.4]; return [A, 3, 3.4]; }, 2);
  // saia / barra da roupa
  const top = 17 + p.bob, bt = hem + p.bob * 0.4, R0 = 5.2 * (c.fat || 1), R1 = c.flare || 7, sy = -p.sway * 0.5;
  push((x, y, z) => { const h = clamp((top - z) / (top - bt), 0, 1), r = R0 + (R1 - R0) * h, a = Math.atan2(y, x), w = sin(a * 7) * 0.45 * h; return max(hypot(x - p.side, (y - sy * h) * 1.12) - r - w, z - top, bt - z) * 0.85; },
    (x, y, z) => { const h = z - bt; if (c.apron && y > 0 && abs(x) < 5 && h > 2.5) return [P.white, 4 - (abs(abs(x) - 4.6) < 0.5 ? 1 : 0), 2]; if (h < (c.trimH || 1.7)) return [B, 3.6, 2.6]; if (c.knight && abs(x) > 3.6 && h > 4) return [P.silver, 3.3 + (abs((h % 3) - 1.5) < 0.4 ? -1.1 : 0), 3.4]; if (c.split && y > 0 && abs(x) < 0.8) return [A, 1.4, 1]; return [A, 3 + sin(Math.atan2(y, x) * 7) * 0.5, 3.2]; }, 2, [p.side, sy / 2, (top + bt) / 2, hypot((top - bt) / 2, R1 + 2) + abs(sy)]);
  // bracos
  const LA = 11, hands = {};
  for (const [s, h] of [[-1, p.hr], [1, p.hl]]) {
    const sh = add(lean(24), [s * 6.2, 0, 0]), n = hypot(...h) || 1, hd = add(sh, [s * h[0] / n, h[1] / n, h[2] / n], LA), el = add([(sh[0] + hd[0]) / 2, (sh[1] + hd[1]) / 2, (sh[2] + hd[2]) / 2], [s * 1.2, -1.2, -0.4]);
    push(cone(sh, el, 3, 2.6), mat(P[c.sleeve || c.main], 3.2), 3 + s); push(cone(el, hd, 2.6, c.wide ? 4 : 2.2), mat(c.bare ? sk : P[c.sleeve2 || c.sleeve || c.main], c.bare ? 3.6 : 3.2), 3 + s); push(ell(hd, [2.5, 2.5, 2.5]), mat(c.glove ? P[c.glove] : sk, 3.7), 3 + s);
    if (c.knight) { push(ell(add(sh, [s * 1.2, 0, 1.3]), [4.9, 4.7, 3.7]), (x, y, z) => z < sh[2] - 0.9 ? [P.gold, 3.8, 2.6] : [P.silver, 3.8, 4], 6); push(cone(add(el, [0, 0, 0.2]), add(hd, [0, 0, 1.6]), 3.1, 3.2), (x, y, z) => abs(hypot(x - hd[0], y - hd[1], z - hd[2]) - LA * 0.4) < 0.75 ? [P.gold, 3.7, 2.6] : [P.silver, 3.5, 3.6], 3 + s); }
    if (c.pads) push(ell(add(sh, [s * 0.8, 0, 1.2]), [4.2, 4, 3.2]), mat(P[c.pads], 3.4, 4), 6);
    hands[s] = hd;
  }
  // cabeca
  const H = add(lean(35.5), [p.side * 0.4, p.lean * 3, p.bob * 0.1]), HR = [9.4, 9, 9], hr = P[c.hair], hs = c.style || 'short';
  push(ell(H, HR), mat(sk, 3.9, 2.2), 10);
  const hx = H[0], hy = H[1], hz = H[2];
  const hairM = (x, y, z) => { const a = Math.atan2(x - hx, y - hy + 0.01), q = z - hz, w = sin(a * 8 + q * 0.16); return [hr, 2.85 + (w > 0.8 ? 0.55 : w < -0.82 ? -0.85 : 0) + (abs(q - 5.4 - w * 0.9) < 1.1 && w > -0.7 ? 1.05 : 0), 3.1]; };
  if (hs !== 'bald') {
    const hood = ell(add(H, [0, -0.9, 1.1]), [10.7, 10.4, 10.4]), side = hs === 'short' || hs === 'wild' ? -3 : -7;
    push((x, y, z) => { const X = x - hx, Y = y - hy, q = z - hz, ln = 2.2 + abs(((X + 41.5 + (c.part || 0)) % 5) - 2.5) * 1.1 - abs(X) * 0.12; const face = max(min(max(1.2 - Y, abs(X) - 7.7), 1.8 - Y), q - ln), low = max(0.5 - Y, q - side), nape = q + 8 + (Y < 0 ? 1 : 0); return max(hood(x, y, z), -face, -low, -nape); }, hairM, 11, hood.b);
    if (hs === 'short' || hs === 'spiky' || hs === 'wild') for (const [x, y, z, a, b, d, r] of (hs === 'wild' ? [[0, -2, 8.4, -3, -4, 5.5, 4.4], [4, -2, 7.4, 6, -3, 3.4, 3.8], [-5, -3, 6.4, -6, -3, 2.6, 4], [1, 4, 8, 4, 4, 2.6, 3], [7, -3, 2, 4.6, -4, -1.6, 3.8], [-7, -3, 2, -4.6, -4, -1.6, 3.8]] : hs === 'spiky' ? [[0, -2, 8, 2, -3, 6, 4.5], [-5, -3, 6, -7, -4, 2, 4], [5, -3, 6, 7, -4, 2, 4]] : [[1, -3, 8.6, 6, -5, 3.4, 3], [-3, -4, 8, -6, -6, 1.5, 3.4]]).concat([[0, -8, 1, 0, -5, -6, 5], [-7, -4, 0, -5, -4, -5, 4], [7, -4, 0, 5, -4, -5, 4], [-5, -7, 4, -4, -6, -2, 4], [5, -7, 4, 4, -6, -2, 4]])) push(cone(add(H, [x, y, z]), add(H, [x + a * 0.8, y + b * 0.8, z + d * 0.8]), r, 0.5), hairM, 11);
    const sw = p.sway;
    if (hs === 'long') push(cone(add(H, [0, -5, -2]), add(H, [0, -7 - sw, -19]), 8.2, 5.2), hairM, 11);
    if (hs === 'pony') { push(cone(add(H, [0, -9, 5]), add(H, [0, -14 - sw * 0.5, 2]), 3, 4), hairM, 11); push(cone(add(H, [0, -14 - sw * 0.5, 2]), add(H, [0, -14 - sw, -13]), 4, 1), hairM, 11); push(ell(add(H, [0, -10, 5.5]), [2.6, 2.6, 3]), mat(B, 3.6), 12); }
    if (hs === 'twin') for (const s of [-1, 1]) { push(cone(add(H, [s * 9, -3, 4]), add(H, [s * 14, -5 - sw * 0.5, -4]), 3, 3.8), hairM, 11); push(cone(add(H, [s * 14, -5 - sw * 0.5, -4]), add(H, [s * 13, -5 - sw, -16]), 3.8, 1), hairM, 11); push(ell(add(H, [s * 9.6, -3, 4.5]), [2.4, 2.6, 2.6]), mat(B, 3.6), 12); }
    if (hs === 'bun') push(ell(add(H, [0, -5, 11]), [4.8, 4.8, 4.4]), hairM, 11);
  }
  if (c.beard) push(ell(add(H, [0, 5.4, -7.2]), [6.4, 4.4, c.beard]), mat(hr, 3.2), 12);
  // chapeus
  const hat = c.hat, hc = P[c.hatC || c.main];
  if (hat === 'witch' || hat === 'straw') { const w = hat === 'straw' ? 15 : 16; push((x, y, z) => max(hypot(x - hx, y - hy + 1) - w, abs(z - hz - 5.5 + hypot(x - hx, y - hy) * 0.1) - 1) * 0.9, (x, y) => [hc, 3.4 + (hat === 'straw' && sin(hypot(x - hx, y - hy) * 2.6) > 0.3 ? -0.8 : 0), 3], 13); if (hat === 'witch') { push(cone(add(H, [0, -1, 6]), add(H, [0, -2, 17]), 9.4, 4.2), (x, y, z) => z - hz < 9 ? [B, 3.6, 2.6] : [hc, 3, 3.4], 13); push(cone(add(H, [0, -2, 17]), add(H, [5, -5, 23]), 4.2, 0.8), mat(hc, 3), 13); } else push(ell(add(H, [0, -1, 6]), [9.4, 9.4, 7]), (x, y, z) => z - hz < 8 ? [B, 3.2, 2.4] : [hc, 3.4, 3], 13); }
  if (hat === 'helm') { const e = ell(add(H, [0, -0.6, 1.4]), [11.2, 11, 11]); push((x, y, z) => max(e(x, y, z), -max(2 - (y - hy), abs(x - hx) - 7, z - hz - 3.4), hz - 6 - z), (x, y, z) => abs(z - hz - 4.2) < 1 ? [P.gold, 3.8, 2.6] : [P.iron, 3.3, 4], 13); push(cone(add(H, [0, 5, 11]), add(H, [0, -11, 8]), 1.8, 3), mat(hc, 3.4), 14); }
  if (hat === 'cap') { push(ell(add(H, [0, -1, 5]), [11, 11, 8.4]), mat(hc, 3.2), 13); push(cone(add(H, [7, 0, 9]), add(H, [13, -7, 16]), 1.6, 0.6), mat(P.white, 4.4), 14); }
  if (hat === 'band') { const e = ell(add(H, [0, -0.8, 1.1]), [11.2, 11, 11]); push((x, y, z) => max(e(x, y, z), abs(z - hz - 4.6) - 1.3), mat(hc, 3.6), 13); }
  if (hat === 'crown') for (let i = 0; i < 9; i++) { const a = i / 9 * 2 * PI; push(ell(add(H, [sin(a) * 9.6, cos(a) * 9.4 - 1, 6.2]), [2.5, 2.5, 2.5]), mat([P.pink, P.white, P.gold][i % 3], 4), 13); }
  if (hat === 'hood') { const e = ell(add(H, [0, -1.4, 1]), [12, 12, 12]); push((x, y, z) => max(e(x, y, z), -max(3 - (y - hy), hypot(x - hx, z - hz + 1) - 8.4)), mat(hc, 3.2), 13); }
  // capa, cachecol, mochila
  if (c.cape) { const sw = p.sway; push((x, y, z) => { const h = clamp((26 + p.bob - z) / 21, 0, 1); return max(abs(y + 5 + h * (2 + sw * 1.4) - x * x * 0.03) - 1.1, abs(x) - 5.5 - h * 3.5, z - 26 - p.bob, 4 - z) * 0.75; }, (x, y, z) => [P[c.cape], z < 6.2 ? 4.4 : 3 + sin(x * 1.1) * 0.6, 3], 15); }
  // capa longa do guerreiro: presa nos ombros, abre para os lados e balanca com o passo
  if (c.mantle) { const M = P[c.mantle], sw = p.sway; push((x, y, z) => { const h = clamp((27.5 + p.bob - z) / 24, 0, 1), X = x - p.side, w = 7.6 + h * 7.4; return max(abs(y + 4.6 + h * (3 + sw * 1.9) + sin(X * 0.75 + sw * 0.5) * 0.8 * h - X * X * 0.03) - 1.15, abs(X) - w, z - 27.5 - p.bob, 3.6 + abs(sin(X * 0.5)) * 0.9 - z) * 0.7; }, (x, y, z) => { const h = clamp((27.5 + p.bob - z) / 24, 0, 1), X = abs(x - p.side); const off = y + 4.6 + h * (3 + sw * 1.9) - X * X * 0.03, inner = off > 0.4; return X > 6.7 + h * 7.4 && off < 0.5 || z < 5.2 ? [P.gold, 3.7, 2.4] : [M, (inner ? 1.7 : 2.8) + sin((x - p.side) * 0.95) * 0.75, 3.2]; }, 15, [p.side, -8 - sw, 15, 22 + sw * 2]);
    push((x, y, z) => hypot(hypot(x - p.side, (y - p.lean * 12)) - 5, (z - 27.4 - p.bob) * 0.8) - 2.1, mat(M, 3.7), 16); push(ell([p.side + 0.2, 6.6 + p.lean * 12, 26.6 + p.bob], [1.6, 1.4, 1.6]), mat(P.gold, 4.8, 2), 18); }
  // escudo no antebraco esquerdo
  if (c.shield) { const h = hands[1], q = [h[0] + 2.4, h[1] + 1.4, h[2] + 1.6], n = (v => { const l = hypot(...v); return v.map(a => a / l); })([0.72, 0.69, 0.08]), u = [n[1], -n[0], 0], w = [0, 0, 1], loc = (x, y, z) => { const a = [x - q[0], y - q[1], z - q[2]]; return [a[0] * u[0] + a[1] * u[1], a[2], a[0] * n[0] + a[1] * n[1] + a[2] * n[2]]; }, shape = (a, b) => max(abs(a) - 6.1 + max(0, -b - 1) * max(0, -b - 1) * 0.085, b - 6.6 + abs(a) * 0.12, -b - 8.4);
    push((x, y, z) => { const [a, b, d] = loc(x, y, z); return max(shape(a, b) * 0.8, abs(d + (a * a + b * b) * 0.02) - 0.9) * 0.8; }, (x, y, z) => { const [a, b, d] = loc(x, y, z); if (shape(a, b) > -1.35) return [P.gold, 4, 2.6]; if (d < -0.5 - (a * a + b * b) * 0.02) return [P.wood, 2.6, 2.4]; return abs(a) * 1.5 + abs(b + 0.4) * 0.8 < 3.7 ? [P.gold, 5, 1.6] : [P.royal, 3, 3]; }, 19, [...q, 10.5]); }
  if (c.scarf) { const S = P[c.scarf]; push((x, y, z) => hypot(hypot(x - p.side, y - p.lean * 12) - 4.6, z - 27.5 - p.bob) - 2.4, mat(S, 3.4), 16); push(cone([2, -5, 27 + p.bob], [4, -9 - p.sway * 1.6, 17 + p.sway + p.bob], 2.2, 2.8), mat(S, 3.2), 16); }
  if (c.pack) { push(ell([0, -9, 22 + p.bob], [7.4, 5.4, 8]), (x, y, z) => [P.dirt, abs(z - 23 - p.bob) < 1 ? 1.4 : 3, 3.2], 17); push(cone([-8, -9, 31 + p.bob], [8, -9, 31 + p.bob], 2.8, 2.8), mat(P[c.pack], 3.4), 17); }
  // arma / ferramenta na mao direita
  if (c.weapon) { const n = hypot(...p.wd), d = [-p.wd[0] / n, p.wd[1] / n, p.wd[2] / n], h = hands[-1], q = c.weapon;
    if (q === 'sword') { push(cone(add(h, d, -3), add(h, d, 3), 1.1, 1.1), mat(P.wood, 2.6), 20); push(cone(add(h, d, 5), add(h, d, c.knight ? 25 : 23), c.knight ? 2 : 1.75, 1), p.shine ? mat(P.royal, 6, 1) : mat(c.knight ? P.silver : P.iron, 4.6, 2.6), 21); const u = [d[1], -d[0], 0], m = hypot(...u) || 1, g = u.map(a => a / m); push(cone(add(add(h, d, 3.6), g, -3.6), add(add(h, d, 3.6), g, 3.6), 1.2, 1.2), mat(P.gold, 3.8), 22); }
    const v = [h[0] - 0.5, h[1] + 1.6, 0];
    if (q === 'staff') { push(cone([v[0], v[1], 2], [v[0], v[1], 41], 1.2, 1.2), mat(P.wood, 3.2), 20); push(ell([v[0], v[1], 44], [3.3, 3.3, 3.3]), mat(P[c.orb || 'teal'], 4.4, 3), 21); }
    if (q === 'spear') { push(cone([v[0], v[1], 1], [v[0], v[1], 46], 1.1, 1.1), mat(P.wood, 3.2), 20); push(cone([v[0], v[1], 46], [v[0], v[1], 55], 2.4, 0.4), mat(P.iron, 4.6), 21); }
    if (q === 'hammer') { push(cone(add(h, d, -3), add(h, d, 10), 1.1, 1.1), mat(P.wood, 3), 20); push(ell(add(h, d, 11), [4, 3.2, 3.6]), mat(P.iron, 3.4), 21); }
    if (q === 'basket') push(ell(add(h, [0, 1, -5]), [5, 4.4, 4]), (x, y, z) => z > h[2] - 4 ? [hash(x, y) > 0.5 ? P.red : P.green, 4, 2] : [P.dirt, 3 + (((x + z) | 0) % 2 ? 0.7 : -0.7), 3], 21);
  }
  return { parts: o, H, sk, k };
}

const EYE = { hero: P.teal };
export function frame(c, anim, i, dir, fw, fh, ax, ay) {
  const mob = !!(c.monster || c.parts), p = mob ? mobPose(anim, i) : pose(anim, i), M = c.parts ? { parts: c.parts, eyes: [] } : mob ? mobModel(c, p) : model(c, p), { parts, H } = M, k = M.k || c.size || 1, th = dir * PI / 4, C = cos(th), S = sin(th), cp = cos(p.pitch), sp = sin(p.pitch), im = new Img(fw, fh);
  const N = parts.length, F = parts.map(q => q.f), BB = new Float64Array(N * 4); F.forEach((f, n) => BB.set(f.b || [0, 0, 0, 1e6], n * 4)); const dl = hypot(KZ, KY), D = [0, -KZ / dl, -KY / dl];
  const cr = cos(p.roll || 0), sr = sin(p.roll || 0), zc = M.zc || 0, zd = zc + ((M.rad || 0) - zc) * (p.drop || 0);
  let hit = 0;
  const toM = (X, Y, Zz) => { X /= k; Y /= k; Zz /= k; const x = X * C + Y * S, y0 = -X * S + Y * C; const u = y0 * cp + Zz * sp, v = -y0 * sp + Zz * cp; if (!p.roll) return [x, u, v]; const q = v - zd; return [x * cr - q * sr, u, x * sr + q * cr + zc]; };
  const ds = q => { let d = 1e9; const a = q[0], b = q[1], c0 = q[2]; for (let n = 0; n < N; n++) { const j = n * 4, u = a - BB[j], w = b - BB[j + 1], g = c0 - BB[j + 2], e = max(d, 0) + BB[j + 3]; if (u * u + w * w + g * g > e * e * 1.0001 + 1e-6) continue; const v = F[n](a, b, c0); if (v < d) { d = v; hit = n; } } return d * k; };
  const G = new Int16Array(fw * fh).fill(-1), T = new Float32Array(fw * fh), Q = new Float32Array(fw * fh), R = new Array(fw * fh);
  // blocos 4x4 vazios sao descartados com um unico raio central
  const BW = Math.ceil(fw / 4), skip = new Uint8Array(BW * Math.ceil(fh / 4));
  for (let by = 0; by < fh / 4; by++) for (let bx = 0; bx < BW; bx++) { const X = bx * 4 + 2 - ax, v = by * 4 + 2 - ay, y = 62, z = (y * KY - v) / KZ; let t = 0, m = 1e9; for (let n = 0; n < 60 && t < 135 && m > 4; n++) { const d = ds(toM(X, y + D[1] * t, z + D[2] * t)); m = min(m, d); t += max(d * 0.92, 0.5); } if (m > 4) skip[by * BW + bx] = 1; }
  for (let sy = 0; sy < fh; sy++) for (let sx = 0; sx < fw; sx++) {
    if (skip[(sy >> 2) * BW + (sx >> 2)]) continue;
    const X = sx - ax + 0.5, v = sy - ay + 0.5; // v = y*KY - z*KZ ; comeca bem a frente
    let y = 62, z = (y * KY - v) / KZ, d = 0, ok = false, t = 0;
    for (let n = 0; n < 60 && t < 135; n++) { d = ds(toM(X, y + D[1] * t, z + D[2] * t)); if (d < 0.18) { ok = true; break; } t += d * 0.92; }
    if (!ok) continue;
    y += D[1] * t; z += D[2] * t; const m = toM(X, y, z), h = hit, f = F[h], e = 0.5, g = parts[h];
    let nx = f(m[0] + e, m[1], m[2]) - f(m[0] - e, m[1], m[2]), ny = f(m[0], m[1] + e, m[2]) - f(m[0], m[1] - e, m[2]), nz = f(m[0], m[1], m[2] + e) - f(m[0], m[1], m[2] - e);
    if (p.roll) { const a = nx * cr + nz * sr, b = -nx * sr + nz * cr; nx = a; nz = b; }
    { const a = ny * cp - nz * sp, b = ny * sp + nz * cp; ny = a; nz = b; } { const a = nx * C - ny * S, b = nx * S + ny * C; nx = a; ny = b; } const l = hypot(nx, ny, nz) || 1; nx /= l; ny /= l; nz /= l;
    const nl = max(0, nx * L[0] + ny * L[1] + nz * L[2]), ao = clamp((3.2 - ds(toM(X + nx * 3.2, y + ny * 3.2, z + nz * 3.2))) / 3.2, 0, 1);
    const [ramp, base, gain] = g.m(m[0], m[1], m[2]), q = sy * fw + sx;
    G[q] = g.g; R[q] = ramp; Q[q] = t; T[q] = base + (nl - 0.55) * gain * 0.8 - ao * 1.25;
  }
  const at = (x, y) => x < 0 || y < 0 || x >= fw || y >= fh ? -1 : G[y * fw + x];
  for (let y = 0; y < fh; y++) for (let x = 0; x < fw; x++) {
    const q = y * fw + x; const nb = [[1, 0], [-1, 0], [0, 1], [0, -1]];
    if (G[q] < 0) { for (const [a, b] of [[0, 1], [-1, 0], [1, 0], [0, -1]]) if (at(x + a, y + b) >= 0) { const c0 = R[(y + b) * fw + x + a][0]; im.set(x, y, [c0[0] * 0.62, c0[1] * 0.55, c0[2] * 0.68]); break; } continue; }
    let t = T[q]; for (const [a, b] of nb) { const g = at(x + a, y + b); if (g >= 0 && g !== G[q] && Q[q] - Q[(y + b) * fw + x + a] > 1.1) { t -= 1.35; break; } }
    im.set(x, y, tone(R[q], t));
  }
  // rosto desenhado no pixel, somente onde a pele da cabeca esta visivel
  const proj = m => { if (p.roll) { const q = m[2] - zc; m = [m[0] * cr + q * sr, m[1], -m[0] * sr + q * cr + zd]; } const y0 = m[1] * cp - m[2] * sp, z0 = m[1] * sp + m[2] * cp, X = (m[0] * C - y0 * S) * k, Y = (m[0] * S + y0 * C) * k; return [X + ax, Y * KY - z0 * k * KZ + ay]; };
  const face = (x, y, col) => { x |= 0; y |= 0; if (at(x, y) === 10) im.set(x, y, col); };
  const front = dir === 0 || dir === 1 || dir === 7, sideV = dir === 2 || dir === 6;
  if (mob) {
    const eye = P[c.eyeC], dark = P.black[0];
    M.eyes.forEach((e, n) => {
      const s = n ? 1 : -1, facing = [0, 1, 2, 7, 6].includes(dir) && !(dir === 2 && s < 0) && !(dir === 6 && s > 0); if (!facing) return;
      let [x, y] = proj(e); x = Math.round(x) - 1; y = Math.round(y) - 1;
      if (!p.eye) { face(x - 1, y, dark); face(x, y + 1, dark); face(x + 1, y + 1, dark); face(x + 2, y, dark); return; }
      for (let a = 0; a < 2; a++) { face(x + a, y - 1, dark); face(x + a, y, dark); face(x + a, y + 1, tone(eye, 3)); } face(x + (s < 0 ? 1 : 0), y - 1, P.white[6]);
      if (M.brow) { face(x + (s < 0 ? -1 : 2), y - 3, dark); face(x + (s < 0 ? 0 : 1), y - 2, dark); face(x + (s < 0 ? 1 : 0), y - 2, dark); }
    });
    if (M.mouth && front) { const [x, y] = proj(M.mouth); face(x - 1, y, dark); face(x, y + (p.open ? 1 : 0), dark); if (p.open) { face(x - 1, y + 1, P.red[2]); face(x, y, P.red[2]); } }
  } else if (front || sideV) {
    const eye = P[c.eye || 'blue'], dark = P.black[0], s = dir === 1 || dir === 2 ? -1 : 1;
    const sides = front ? [-1, 1] : [dir === 2 ? 1 : -1];
    for (const e of sides) {
      let [x, y] = proj(add(H, sideV ? [e * 5.6, 6.6, -1] : [e * 3.9, 8.1, -1])); x = Math.round(x) - 1; y = Math.round(y) - 1;
      if (p.eye) { const n = 2; for (let a = 0; a < n; a++) { face(x + a, y - 1, dark); face(x + a, y, tone(eye, 1)); face(x + a, y + 1, tone(eye, 2.4)); face(x + a, y + 2, tone(eye, 4)); } face(x + (s > 0 ? 0 : 1), y, P.white[6]); face(x + (e < 0 ? -1 : n), y - 1, dark); }
      else { face(x - 1, y, dark); face(x, y + 1, dark); face(x + 1, y + 1, dark); face(x + 2, y, dark); }
      const [bx, by] = proj(add(H, sideV ? [e * 6.6, 5.4, -4.4] : [e * 6, 6.4, -4.4])); face(bx, by, P.pink[4]); face(bx + 1, by, P.pink[4]);
    }
    if (!c.beard) { const [mx, my] = proj(add(H, [0, 8.6, -5])); face(mx, my, P.skin[1]); if (front) face(mx - 1, my, P.skin[1]); }
  }
  return im;
}

const KNIGHT = { full: 1, knight: 1, hair: 'hairBrown', style: 'wild', part: 1.4, main: 'royal', trim: 'gold', pants: 'slate', boots: 'silver', sleeve: 'slate', glove: 'silver', mantle: 'royal', weapon: 'sword', eye: 'blue', hem: 9.4, flare: 7.4, trimH: 1.3 };
export const CAST = {
  ...MOBS,
  hero: { full: 1, hair: 'hairBrown', style: 'short', main: 'teal', trim: 'gold', vest: 'white', pants: 'dirt', boots: 'wood', glove: 'wood', scarf: 'red', pads: 'iron', cape: 0, weapon: 'sword', eye: 'teal', hem: 10, flare: 7.6 },
  // Guerreiro: aparencia nova do jogador, em aprovacao. A versao _escudo aparece com um escudo equipado.
  guerreiro: KNIGHT,
  guerreiro_escudo: { ...KNIGHT, shield: 1 },
  npc_guard: { hair: 'hairBlond', main: 'blue', trim: 'gold', armor: 1, pads: 'iron', sleeve: 'iron', glove: 'iron', boots: 'iron', pants: 'slate', hat: 'helm', hatC: 'red', weapon: 'spear', cape: 'red', hem: 9 },
  npc_merchant: { hair: 'hairPink', style: 'twin', main: 'orange', trim: 'white', apron: 1, sleeve: 'white', skin: 'skin', hem: 6, flare: 8.6, weapon: 'basket', eye: 'purple', belt: 'red' },
  npc_smith: { hair: 'hairBlack', style: 'bald', beard: 6.4, skin: 'skinTan', main: 'wood', trim: 'woodDark', bare: 1, sleeve: 'white', fat: 1.2, hem: 9, flare: 8, weapon: 'hammer', belt: 'iron', hat: 'band', hatC: 'red', eye: 'wood' },
  npc_mage: { hair: 'hairSilver', style: 'long', main: 'purple', trim: 'gold', wide: 1, hat: 'witch', hem: 2, flare: 8.4, trimH: 2.6, weapon: 'staff', orb: 'teal', eye: 'purple' },
  npc_healer: { hair: 'hairBlond', style: 'long', main: 'white', trim: 'gold', wide: 1, hat: 'crown', hem: 2, flare: 8.6, trimH: 2.6, vest: 'blue', belt: 'gold', eye: 'blue' },
  npc_elder: { hair: 'hairSilver', style: 'bun', beard: 9.5, main: 'green', trim: 'dirt', hem: 2.5, flare: 7.8, weapon: 'staff', orb: 'gold', eye: 'wood', size: 0.94, wide: 1 },
  npc_hunter: { hair: 'hairGreen', style: 'pony', main: 'green', trim: 'gold', sleeve: 'dirt', glove: 'wood', pants: 'wood', cape: 'woodDark', hat: 'cap', hem: 10, eye: 'green' },
  npc_kid: { hair: 'hairRed', style: 'spiky', main: 'blue', trim: 'white', sleeve: 'white', bare: 1, pants: 'dirt', boots: 'red', hem: 11, size: 0.76, eye: 'green', scarf: 'gold' },
  npc_traveler: { hair: 'hairBlack', style: 'short', skin: 'skinDark', main: 'red', trim: 'gold', vest: 'white', pants: 'slate', pack: 'blue', hem: 9, flare: 7.6, eye: 'wood' },
  npc_farmer: { hair: 'hairBrown', style: 'twin', skin: 'skinTan', main: 'plasterY', trim: 'red', sleeve: 'white', hat: 'straw', hatC: 'gold', hem: 6, flare: 8.6, weapon: 'basket', eye: 'green', belt: 'red' },
  npc_noble: { hair: 'hairBlue', style: 'long', main: 'pink', trim: 'white', wide: 1, hem: 1.8, flare: 10, trimH: 3, vest: 'white', belt: 'gold', eye: 'blue' },
};
export const animsOf = n => CAST[n].full ? Object.keys(ANIMS) : CAST[n].monster ? ['idle', 'walk', 'attack', 'hit', 'death'] : ['idle', 'walk'];
/** Tamanho de herois, NPCs e monstros. Tem de ser igual a CharacterAnimator.Scale no jogo. Os sprites sao redesenhados no tamanho final, nunca esticados. */
export const SCALE = 1.25;
const grow = v => Math.ceil(v * SCALE / 2) * 2;
export function build(name, a) { // uma animacao por chamada, para paralelizar
  const o = CAST[name], c = { ...o, size: (o.size || 1) * SCALE }, [w, h, x, y] = c.full ? [112, 96, 56, 66] : c.monster ? [88, 80, 44, 56] : [72, 80, 36, 68];
  const [fw, fh, ax, ay] = [grow(w), grow(h), Math.round(x * SCALE), Math.round(y * SCALE)], [n, fps] = ANIMS[a], s = new Img(fw * n, fh * 8);
  for (let d = 0; d < 8; d++) for (let i = 0; i < n; i++) s.blit(frame(c, a, i, d, fw, fh, ax, ay), i * fw, d * fh);
  const f = `Characters/${name}/${name}_${a}.png`; s.save(path.join(ART, f));
  return { id: name, fw, fh, ax, ay, anims: [{ name: a, file: f, frames: n, fps, loop: a === 'idle' || a === 'walk' }] };
}
export function fx() { // sombra de personagem e marcador de clique
  const sw = grow(30), sh = grow(14), s = new Img(sw, sh); for (let y = 0; y < sh; y++) for (let x = 0; x < sw; x++) if (hypot((x - (sw - 1) / 2) / ((sw - 1) / 2), (y - (sh - 1) / 2) / ((sh - 1) / 2)) < 1) s.set(x, y, SHADOW); s.save(path.join(ART, 'Effects', 'char_shadow.png'));
  const m = new Img(40 * 4, 24); for (let k = 0; k < 4; k++) for (let y = 0; y < 24; y++) for (let x = 0; x < 40; x++) { const u = (x - 19.5), v = (y - 11.5) * 1.75, r = hypot(u, v), R = 18 - k * 3, a = Math.atan2(v, u); if (abs(r - R) < 1.5 && abs(sin(a * 2 + k * 0.3)) > 0.35) m.set(k * 40 + x, y, tone(P.gold, 5.4 - (r > R ? 1.6 : 0))); else if (r < 2.6) m.set(k * 40 + x, y, P.gold[6]); } m.save(path.join(ART, 'Effects', 'click_marker.png'));
  // saida de mapa: anel de luz no chao com fagulhas subindo
  const e = new Img(104 * 6, 64); for (let k = 0; k < 6; k++) { for (let y = 0; y < 64; y++) for (let x = 0; x < 104; x++) { const u = x - 51.5, v = (y - 45.5) * 2.7, r = hypot(u, v), a = Math.atan2(v, u) + k * PI / 18; if (abs(r - 44) < 2 && sin(a * 6) > -.35) e.set(k * 104 + x, y, tone(P.gold, sin(a * 6) > .5 ? 6 : 4.6)); else if (abs(r - 34) < 1.4 && sin(a * 9 + 1) > .2) e.set(k * 104 + x, y, tone(P.gold, 5)); else if (r < 44) e.set(k * 104 + x, y, P.glow[5], (x + y) % 2 ? 46 : 84); }
    for (let n = 0; n < 11; n++) { const a = hash(n, 1) * 2 * PI, t = (hash(n, 2) + k / 6) % 1, x = Math.round(51 + cos(a) * 38), y = Math.round(45 + sin(a) * 13 - t * 30); if (t < .85) { e.set(k * 104 + x, y, P.gold[6]); if (t < .5) { e.set(k * 104 + x, y - 1, P.gold[5]); e.set(k * 104 + x, y + 1, P.gold[4]); } } } } e.save(path.join(ART, 'Effects', 'exit_marker.png'));
  // impacto de golpe
  const h = new Img(40 * 4, 40); for (let k = 0; k < 4; k++) for (let y = 0; y < 40; y++) for (let x = 0; x < 40; x++) { const u = x - 19.5, v = y - 19.5, r = hypot(u, v), a = Math.atan2(v, u), R = [9, 15, 18, 18][k], I = [0, 3, 9, 14][k], sp = Math.pow(abs(cos(a * 4 + .5)), 5) * R; if (r < sp && r > I) h.set(k * 40 + x, y, tone(P.glow, 6 - r / R * 2.6)); else if (k < 2 && r < 5 - k * 2) h.set(k * 40 + x, y, P.white[6]); } h.save(path.join(ART, 'Effects', 'hit_spark.png'));
  const g = new Img(128, 128); for (let y = 0; y < 128; y++) for (let x = 0; x < 128; x++) { const r = hypot(x - 63.5, y - 63.5) / 64, q = Math.floor(max(0, 1 - r) * 7) / 7; if (q > 0) g.set(x, y, [255, 214, 130], q * q * 90); } g.save(path.join(ART, 'Effects', 'lamp_glow.png'));
}
