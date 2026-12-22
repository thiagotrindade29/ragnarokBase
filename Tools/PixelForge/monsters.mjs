// Monstros originais dos campos, modelados com as mesmas primitivas dos personagens (ver characters.mjs).
// x = lado, y = frente, z = altura. Grupo 10 = area onde os olhos podem ser desenhados.
import { P, hash, noise } from './core.mjs';
import { ell, cone, add } from './characters.mjs';
const { sin, cos, abs, max, PI } = Math;
const mat = (r, base = 3, gain = 3.4) => () => [P[r], base, gain];

export function pose(anim, i) {
  const p = { bob: 0, lean: 0, pitch: 0, roll: 0, drop: 0, go: 0, legs: [0, 0], sway: 0, eye: 1, open: 0 };
  if (anim === 'idle') { const s = [0, .5, 1, .5][i]; p.bob = -s * .8; p.sway = s; }
  if (anim === 'walk') { const f = i / 8 * 2 * PI; p.legs = [sin(f) * 3.6, max(0, cos(f)) * 2.6, max(0, -cos(f)) * 2.6]; p.bob = abs(cos(f)) * 1.5; p.sway = sin(f) * 1.6; }
  if (anim === 'attack') { p.go = [-2, -4, 4, 8, 5, 1][i]; p.bob = [-1, -2, 2, 1, 0, 0][i]; p.sway = [-1, -2, 2, 3, 2, 0][i]; p.open = i > 1 && i < 5 ? 1 : 0; }
  if (anim === 'hit') { p.go = [-4, -2][i]; p.eye = 0; p.sway = -2; p.bob = 1; }
  if (anim === 'death') { p.roll = [.25, .7, 1.2, 1.5, 1.57][i]; p.drop = [0, .3, .7, 1, 1][i]; p.eye = 0; }
  return p;
}
const leg = (o, p, x, y, side, r, len, ramp, foot) => { const s = p.legs[0] * side, up = (side > 0 ? p.legs[1] : p.legs[2]) || 0, a = [x, y + p.go, len + p.bob], b = [x * 1.08, y + p.go * .7 + s, 1.8 + up]; o.push({ f: cone(a, b, r, r * .86), m: mat(ramp, 2.7), g: side > 0 ? 1 : 2 }, { f: ell(add(b, [0, .9, -.2]), [r * 1.05, r * 1.3, 1.9]), m: mat(foot, 2.8), g: side > 0 ? 1 : 2 }); };

const MODELS = {
  // Brotolho: nabo de pernas curtas com folhas que balancam
  brotolho(p) {
    const o = [], y = p.go, z = 13 + p.bob, w = p.sway, body = ell([0, y, z], [9.6, 9, 9.4]);
    leg(o, p, -3.6, 0, -1, 2.3, 6, 'plaster', 'dirt'); leg(o, p, 3.6, 0, 1, 2.3, 6, 'plaster', 'dirt');
    o.push({ f: body, m: (a, b, c) => { const h = c - z + noise(a / 3 + 9, b / 3 + 9, 4) * 3; return h > 3.4 ? [P.purple, 3.7, 3] : h > 1.6 ? [P.pink, 3.7, 2.6] : [P.plaster, 4 - (abs((c - z + 5) % 3.4) < .5 && abs(a) > 4 ? .9 : 0), 2.8]; }, g: 10 });
    for (const s of [-1, 1]) { const h = add([s * 9, y + 1, z - 1], [0, 0, 0]), e = [s * 14, y + 3 + p.open * 5, z - 2 + w * .5 + p.open * 3]; o.push({ f: cone(h, e, 1.5, 2.3), m: mat('plaster', 3.4), g: 3 + s }); }
    for (const [x, b, c, k] of [[-8, -1, 11, 1], [8, -1, 11, 1], [0, 3, 15, .8], [-3, -6, 14, .9], [4, -5, 13, .9]]) { const t = [x * .12, y - .5, z + 8], m = [x * .7 + w * .5, y + b * .7, z + 8 + c * .62], e = [x * 1.35 + w, y + b * 1.4, z + 7 + c * .8]; o.push({ f: cone(t, m, 1.2, 3.1 * k), m: mat('leaf', 3.3), g: 12 }, { f: cone(m, e, 3.1 * k, .7), m: mat('leaf', 3.7), g: 13 }); }
    return { parts: o, eyes: [[-3.7, y + 8.4, z - .6], [3.7, y + 8.4, z - .6]], mouth: [0, y + 9, z - 4.2], zc: z, rad: 9 };
  },
  // Musgorra: tartaruga de casco de pedra coberto de musgo e cogumelos
  musgorra(p) {
    const o = [], y = p.go, z = 9 + p.bob * .6, hd = [0, y * 1.5 + 15, z + 2.4 + p.open * 1.5 + p.sway * .4], dome = ell([0, y - 1, z], [13.4, 14.4, 12.4]);
    for (const [x, b, s] of [[-9, 8, 1], [9, 8, -1], [-9, -9, -1], [9, -9, 1]]) leg(o, p, x, b, s, 3.5, 6.5, 'fern', 'oakLeaf');
    const shell = (a, b, c) => max(dome(a, b, c), z - 1.4 - c); shell.b = [0, y - 1, z + 4, 17];
    o.push({ f: shell, m: (a, b, c) => { const v = noise(a / 5 + 20, (b - y) / 5 + 20, 8) + (c - z) * .035, u = abs(((a * .9 + 40) % 8) - 4), q = abs((((b - y) * .85 + 42 + (Math.floor((a * .9 + 40) / 8) % 2) * 4) % 8) - 4); return v > .72 ? [P.moss, 3.3 + hash(a * 2, b * 2, 5) * .9, 3] : u > 3.45 || q > 3.45 ? [P.stone, 1.5, 2] : [P.stone, 3.2, 3.4]; }, g: 5 });
    const rim = ell([0, y - 1, z - .8], [14.6, 15.4, 2.6]); o.push({ f: rim, m: mat('dirt', 2.7, 3), g: 6 });
    o.push({ f: cone([0, y + 9, z], hd, 3.6, 3.8), m: mat('fern', 3), g: 7 }, { f: ell(hd, [5.8, 6, 5.2]), m: (a, b, c) => c < hd[2] - 2.6 ? [P.lime, 4.4, 2] : [P.fern, 3.8, 2.8], g: 10 }, { f: cone([0, y - 14, z - 2], [0, y - 20, z - 4 + p.sway * .5], 2.4, .6), m: mat('fern', 2.8), g: 8 });
    for (const [x, b, s] of [[-6, -4, 1], [3, -8, .8], [7, 2, .7]]) { const c = z + 11.5 - (x * x + b * b) * .045, t = [x * 1.1, y + b, c + 4.6 * s]; o.push({ f: cone([x, y + b, c - 1.5], t, 1.3 * s, 1.2 * s), m: mat('plaster', 4.2), g: 14 }, { f: ell(add(t, [0, 0, .8 * s]), [3.9 * s, 3.9 * s, 2.5 * s]), m: (q, r, v) => hash(q | 0, r | 0, 6) > .82 ? [P.white, 5, 1] : [P.orange, 3.6, 3], g: 15 }); }
    return { parts: o, eyes: [[-3.4, hd[1] + 4.6, hd[2] + 1], [3.4, hd[1] + 4.6, hd[2] + 1]], mouth: [0, hd[1] + 5.8, hd[2] - 2], zc: z, rad: 8 };
  },
  // Espinhaco: javali com espinheiro no dorso
  espinhaco(p) {
    const o = [], y = p.go, z = 14 + p.bob * .7, low = p.open * 2, hd = [0, y * 1.25 + 13, z + 1 - low + p.sway * .3];
    for (const [x, b, s] of [[-5.4, 8, 1], [5.4, 8, -1], [-5.4, -9, -1], [5.4, -9, 1]]) leg(o, p, x, b, s, 2.9, 9, 'shake', 'woodDark');
    o.push({ f: cone([0, y - 7, z], [0, y + 6, z + 1.4], 8.4, 9.4), m: (a, b, c) => [P.shake, 2.9 + (sin(b * 1.7 + a * .8) > .75 ? -.8 : 0) + (c < z - 5 ? .8 : 0), 3.3], g: 5 });
    o.push({ f: ell(hd, [7, 7.6, 7]), m: (a, b, c) => [P.shake, 3.5 + (sin(b * 1.8 + a) > .8 ? -.6 : 0), 3], g: 10 }, { f: cone(add(hd, [0, 5, -1.6]), add(hd, [0, 9.6, -2.6]), 4, 3.3), m: (a, b) => b > hd[1] + 11.4 ? [P.pink, 2.7, 2] : [P.shake, 4.1, 2.6], g: 11 });
    for (const s of [-1, 1]) o.push({ f: cone(add(hd, [s * 3.2, 7.4, -3.6]), add(hd, [s * 5.4, 9.8, 1.6]), 1.35, .5), m: mat('white', 4.9, 2), g: 12 }, { f: cone(add(hd, [s * 4.6, -2, 4.6]), add(hd, [s * 7.8, -3, 9.6]), 2.6, .7), m: mat('shake', 2.7), g: 13 });
    for (let i = 0; i < 6; i++) for (const s of i % 2 ? [-1, 1] : [0]) { const b = y + 7 - i * 3.4, c = z + 8.6 - abs(s) * 1.6, a = [s * 3.6, b, c]; o.push({ f: cone(a, add(a, [s * 3.6, -3, 7 - i * .4]), 2.1, .4), m: mat(i % 2 ? 'oakLeaf' : 'green', 3.3), g: 14 + i % 2 }); if (i % 2) o.push({ f: ell(add(a, [s * 1.6, 1, 1.8]), [1.7, 1.7, 1.7]), m: mat('red', 4), g: 17 }); }
    o.push({ f: cone([0, y - 14, z + 3], [p.sway, y - 19, z + 6], 1.2, .8), m: mat('shake', 2.6), g: 9 });
    return { parts: o, eyes: [[-4.6, hd[1] + 5.4, hd[2] + 1.8], [4.6, hd[1] + 5.4, hd[2] + 1.8]], brow: 1, zc: z, rad: 8 };
  },
  // Basatu: quadrupede de ombros altos, com colunas hexagonais de basalto no dorso, musgo no topo e veios minerais
  basatu(p) {
    p.pitch = p.open ? -.06 : p.go < -3 && p.eye ? .2 : 0; // ergue a frente antes do golpe e desce com o peso
    const o = [], y = p.go, z = 14 + p.bob * .6, hd = [0, y * 1.3 + 17.5, z - 1.5 - p.open * 2.5 + p.sway * .3];
    for (const [x, b, s, r] of [[-8.4, 8, 1, 4.6], [8.4, 8, -1, 4.6], [-7, -10, -1, 3.8], [7, -10, 1, 3.8]]) leg(o, p, x, b, s, r, 9.5, 'slate', 'black');
    o.push({ f: cone([0, y - 9, z - .5], [0, y + 6, z + 2], 9, 11), m: (a, b, c) => [P.slate, c < z - 4 ? 3.1 : 2.4, 3.2], g: 5 });
    // colunas: [lado, frente, raio, topo, inclinacao]
    for (const [i, [x, b, r, h, t]] of [[-1.6, 3.4, 4.6, 24, .05], [-8.2, 6, 4.2, 14, .3], [7.4, 5, 4.4, 18, -.24], [-6.4, -4, 4.4, 18, .24], [3.4, -4.6, 4.4, 18.5, -.1], [-1.4, -11, 4.2, 12.5, .04], [-9.6, -10, 3.2, 7.5, .3], [8.6, -9, 3.6, 10, -.3]].entries()) {
      const top = z + h, f = (a, q, c) => { const k = c - z, u = a - x + t * k * .9, v = q - y - b + k * .1, d = max(abs(u), abs(u) * .5 + abs(v) * .866) - r; return max(d, c - top + (u * .3 - v * .3), z - 3 - c) * .8; };
      f.b = [x, y + b, z + h / 2, h / 2 + r + 5];
      o.push({ f, m: (a, q, c) => { const k = top - c, n = noise(a / 3 + i * 7, q / 3 + 9, 5), vein = abs(k - 7.2 - i % 3 * 1.6 - sin(a * 1.1 + q * .9 + i) * 1.2); return [1, 3, 5, 7].includes(i) && k < .6 + n * 4 && n > .24 ? [P.moss, 3.5 + hash(a * 2, q * 2, 5) * .8, 2.6] : k < 1 ? [P.black, 5, 2] : i % 2 === 0 && vein < .55 && k > 4 ? [P.teal, 5.2, .6] : [P.black, 3.1 - (abs((k + i * 2) % 6.4 - 3.2) < .35 ? 1 : 0), 4.4]; }, g: 20 + i });
    }
    o.push({ f: cone([0, y + 10, z], hd, 7.4, 6.4), m: mat('slate', 2.6), g: 7 }, { f: ell(hd, [7.2, 7.2, 6]), m: mat('slate', 3.7, 2.8), g: 10 }, { f: ell(add(hd, [0, 5.2, -3]), [5.2, 4.4, 3.2]), m: mat('slate', 4.6, 2.2), g: 10 });
    o.push({ f: Object.assign((a, b, c) => max(ell(add(hd, [0, -1.4, 3]), [8, 6.8, 5])(a, b, c), hd[2] + 3.6 - c), { b: [...add(hd, [0, 0, 4]), 9] }), m: (a, b, c) => [P.black, 3.5, 4], g: 11 });
    for (const s of [-1, 1]) o.push({ f: cone(add(hd, [s * 6, 1.5, 2.6]), add(hd, [s * 9.6, 4.6, 5.6]), 2.6, .9), m: mat('black', 3.6, 3.6), g: 12 });
    o.push({ f: cone([0, y - 16, z - 1], [p.sway * .8, y - 23, z - 5], 3.4, 2), m: mat('slate', 2.5), g: 8 }, { f: ell([p.sway, y - 25, z - 5.5], [3.6, 3.6, 3.4]), m: mat('black', 3.2, 4), g: 9 });
    return { parts: o, eyes: [[-4.3, hd[1] + 6.2, hd[2] + .6], [4.3, hd[1] + 6.2, hd[2] + .6]], mouth: [0, hd[1] + 9.6, hd[2] - 4], zc: z, rad: 10 };
  },
};
export const model = (c, p) => MODELS[c.monster](p);
export const MOBS = {
  mob_brotolho: { monster: 'brotolho', eyeC: 'purple' },
  mob_musgorra: { monster: 'musgorra', eyeC: 'wood' },
  mob_espinhaco: { monster: 'espinhaco', eyeC: 'orange', size: 1.06 },
  mob_basatu: { monster: 'basatu', eyeC: 'teal' },
};
