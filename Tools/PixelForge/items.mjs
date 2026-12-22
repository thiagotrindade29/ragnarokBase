// Icones dos itens (24 x 24), na ordem de Resources/Data/items.json: node items.mjs
import fs from 'node:fs'; import path from 'node:path';
import { P, Img, ART, ROOT, hash, tone } from './core.mjs';
import { ell, cone, add, frame } from './characters.mjs';
const { sin, cos, abs, max, PI, hypot } = Math;
const mat = (r, base = 3.2, gain = 3.2) => () => [P[r], base, gain];
const part = (f, m, g) => ({ f, m: typeof m === 'string' ? mat(m) : m, g });
const flask = (r, z) => [part(ell([0, 0, r * .92], [r, r, r * .95]), (a, b, c) => c > z ? [P.white, 5, 1.6] : [P.pink, a < -r * .35 && c > r ? 5.4 : 3.2, 2.6], 10), part(cone([0, 0, r * 1.7], [0, 0, r * 1.7 + 3.4], 1.9, 1.9), mat('white', 4.6, 2), 11), part(cone([0, 0, r * 1.7 + 4], [0, 0, r * 1.7 + 5.6], 2.1, 1.8), 'wood', 12)];
const sword = (blade, guard, w, base) => { const a = [-6.4, 0, 1.6], d = [.7, 0, .71], at = t => add(a, [d[0] * t, 0, d[2] * t]); return [part(cone(at(6), at(20), w, w * .55), (x, y, z) => [P[blade], (x - a[0]) - (z - a[2]) > 0 ? base - 1 : base + 1, 1.6], 1), part(cone(add(at(5.4), [-3.2, .6, 3.2]), add(at(5.4), [3.2, .6, -3.2]), 1.25, 1.25), guard, 2), part(cone(at(0), at(4.6), 1.15, 1.15), 'woodDark', 3), part(ell(at(-.6), [1.8, 1.8, 1.8]), guard, 4)]; };
const vest = (body, trim) => [part(cone([0, 0, 4], [0, 0, 11], 5.6, 6.2), body, 1), part(cone([-6, 0, 13], [-2.6, 0, 14.6], 2.7, 2.6), trim, 2), part(cone([6, 0, 13], [2.6, 0, 14.6], 2.7, 2.6), trim, 3), part(ell([0, 0, 2.6], [6.6, 6, 1.7]), trim, 4), part(ell([0, 5.4, 16], [2.7, 3.5, 2.7]), mat('black', 1, 1), 5)];
const chain = [...Array(11)].map((_, i) => { const a = PI * (i / 10); return part(ell([cos(a) * 6.6, 0, 9.5 + sin(a) * 7.4], [1.05, 1.05, 1.05]), 'gold', 1 + i % 2); });
const crest = (a, b, k) => abs(a) * 1.5 + abs(b) * .8 < k;
const heater = (w, h, body, rim, mark) => [part((x, y, z) => { const a = x, b = z - 9; return max(max(abs(a) - w + max(0, -b) ** 2 * .085, b - h * .75, -b - h), abs(y) - 1.4 + (a * a + b * b) * .01) * .8; }, (x, y, z) => { const a = x, b = z - 9; return max(abs(a) - w + max(0, -b) ** 2 * .085, b - h * .75, -b - h) > -1.5 ? [P[rim], 4, 2.4] : crest(a, b, mark) ? [P.gold, 5.2, 1.4] : [P[body], 3.1, 3]; }, 1)];
const ICONS = {
  folha: [part(cone([-5, 0, 2.4], [1, 0, 8.6], 1.6, 4.9), 'leaf', 1), part(cone([1, 0, 8.6], [7, 0, 15], 4.9, .5), mat('leaf', 3.7), 1), part(cone([-7, 2.6, .6], [5, 4.6, 12.6], .7, .5), mat('lime', 5, 1), 2)],
  nabo: [part(ell([0, 0, 6.6], [6.4, 6, 6.4]), mat('gold', 3.8, 3.2), 1), part(cone([0, 0, 1.4], [1, 0, -1], 1.6, .5), 'gold', 1), ...[-1, 0, 1].map(s => part(cone([s, 0, 12], [s * 5, 0, 17], 1.2, 1.7), 'leaf', 3 + s))],
  musgo: [part(ell([-1, 0, 5], [7.6, 5, 5]), (a, b, c) => hash(a | 0, c | 0, 3) > .55 && c > 6 ? [P.moss, 3.6, 2.6] : [P.stone, 3.2, 3.4], 1), part(cone([2, 0, 5], [6, 0, 12], 4.4, 1.6), (a, b, c) => c > 9 ? [P.moss, 3.6, 2.6] : [P.stone, 3.6, 3.2], 2)],
  cogumelo: [part(cone([0, 0, 1.6], [0, 0, 7], 2.7, 2.4), mat('plaster', 4.2), 1), part(ell([0, 0, 9.4], [7.8, 7, 5.2]), (a, b, c) => [[-3.4, 11.6], [2.6, 12.6], [4.8, 8.8], [-.6, 8.6]].some(q => hypot(a - q[0], c - q[1]) < 1.35) ? [P.white, 5.4, 1] : [P.orange, 3.5, 3.2], 2)],
  espinho: [part(cone([-5, 0, 2.6], [6, 0, 15], 3.1, .4), mat('green', 3.4), 1), part(cone([1.6, 1, 2.4], [7.6, 1, 9], 2.3, .4), mat('oakLeaf', 3.4), 2)],
  basalto: [part((x, y, z) => { const u = abs(x + 1.4 - (z - 8) * .28), v = abs(y); return max(max(u, u * .5 + v * .866) - 4.6, z - 15 + x * .5, 1 - z) * .8; }, (a, b, c) => c > 14 - a * .5 ? [P.moss, 3.8, 2] : abs(c - 8 - sin(a * 1.4) * 1.2) < .6 ? [P.teal, 5.2, .5] : [P.black, 3.8, 4], 1), part((x, y, z) => { const u = abs(x - 5.4), v = abs(y - 2); return max(max(u, u * .5 + v * .866) - 3, z - 7 + x * .3 - 1.6, 1 - z) * .8; }, mat('black', 4, 4), 2)],
  nucleo: [part(ell([0, 0, 8], [6.4, 5.6, 6.8]), (a, b, c) => { const r = hypot(a + 1, c - 8.6); return r < 3 ? [P.glow, 5.6, .8] : r < 4.4 + sin(Math.atan2(c - 8.6, a + 1) * 5) * .9 ? [P.teal, 4.8, 1] : [P.black, 3.4, 3.8]; }, 1), part(ell([-4.4, 1, 3.2], [3, 3, 2.4]), mat('black', 3.8, 3.8), 2), part(ell([4.6, 1, 3.4], [2.6, 3, 2.6]), mat('black', 3.4, 3.8), 3)],
  presa: [part(cone([-5.4, 0, 3.6], [1.6, 0, 5], 3.3, 2.6), mat('plaster', 4.6), 1), part(cone([1.6, 0, 5], [6, 0, 9.6], 2.6, 1.7), mat('white', 4.6), 1), part(cone([6, 0, 9.6], [6.8, 0, 15.4], 1.7, .4), mat('white', 5), 1), part(ell([-6.6, 0, 3.4], [2, 3.4, 3.4]), 'gold', 2)],
  fruta: [part(ell([-3.4, 0, 4.4], [4.4, 4.2, 4.2]), mat('red', 3.4), 1), part(ell([3.8, 1, 4.8], [4.3, 4.2, 4.2]), mat('red', 3.8), 2), part(cone([-3, 0, 8], [1.6, 0, 14], .7, .7), 'wood', 3), part(cone([3.6, 0, 8.6], [1.6, 0, 14], .7, .7), 'wood', 3), part(cone([1.6, 0, 14], [6.6, 0, 14.6], 2, .8), 'leaf', 4)],
  pao: [part(ell([0, 0, 5.4], [8.6, 5.6, 5]), (a, b, c) => abs(((a + c * .6 + 30) % 5) - 2.5) < .75 && c > 5 ? [P.plaster, 4.8, 1.6] : [P.orange, 2.7, 3], 1)],
  pocao: flask(5.6, 7.6), pocao_grande: flask(7, 11),
  espada_treino: sword('wood', 'woodDark', 1.7, 3.6), espada_ferro: sword('stone', 'wood', 1.9, 3.8), espada_aco: sword('white', 'gold', 2.3, 4),
  broquel: [part(ell([0, 0, 8.6], [8, 2.4, 8]), (a, b, c) => { const r = hypot(a, c - 8.6); return r > 6 ? [P.iron, 4, 2.6] : [P.wood, abs((a + 30) % 3.4 - 1.7) < .4 ? 2 : 3.8, 2.6]; }, 1), part(ell([0, 2.4, 8.6], [2.5, 1.6, 2.5]), mat('iron', 4.4), 2)],
  guarda_folha: heater(7.4, 8.8, 'royal', 'gold', 4),
  elmo_vigia: [part((x, y, z) => { const e = hypot(x / 7.4, y / 7.2, (z - 7) / 8.4); return max((e - 1) * 7, 1.4 - z, -max(2 - y, abs(x) - 4.6, abs(z - 6.4) - 1.5)); }, (x, y, z) => abs(z - 9.6) < 1 ? [P.gold, 4, 2.4] : z < 8.4 && y > 1 && abs(z - 6.4) < 1.6 && abs(x) < 4.7 ? [P.black, 1, 1] : [P.silver, 3.4, 3.8], 1), part(cone([0, 1, 14.6], [0, -5, 17], 1.7, 2.4), mat('red', 3.6), 2)],
  botas_trilha: [-1, 1].flatMap(s => [part(cone([s * 4, -s, 5], [s * 4, -s, 12.6], 2.6, 3), (x, y, z) => z > 11.4 ? [P.plaster, 4.4, 2] : [P.wood, 3.6, 3], s + 2), part(ell([s * 4.4, 2.4 - s, 2.6], [3.2, 4.6, 2.6]), (x, y, z) => z < 1.2 ? [P.woodDark, 2, 2] : [P.wood, 3.4, 3], s + 2)]),
  lamina_clararrio: sword('glass', 'gold', 2.4, 4),
  peitoral_alvorecer: [...vest((a, b, c) => crest(a, c - 8.4, 2.8) && b > 0 ? [P.gold, 5, 1.6] : [P.silver, 3.6 - (abs(a) < .5 ? .9 : 0), 3.6], 'gold')],
  colete: vest('wood', 'woodDark'), malha: vest((a, b, c) => [P.stone, ((a + 40 | 0) + (c | 0)) % 2 ? 4.4 : 2.6, 2.4], 'white'),
  amuleto_folha: [...chain, part(cone([0, 2, 1], [0, 2, 5], 1, 3.5), 'leaf', 14), part(cone([0, 2, 5], [0, 2, 10], 3.5, .7), mat('lime', 3.6), 14)],
  amuleto_presa: [...chain, part(cone([0, 2, 9], [1, 2, 4.6], 2.5, 1.7), mat('white', 4.6), 14), part(cone([1, 2, 4.6], [3, 2, 0], 1.7, .4), mat('white', 5), 14), part(ell([0, 2, 9.6], [2.6, 2.4, 1.6]), 'gold', 15)],
};
const { items } = JSON.parse(fs.readFileSync(path.join(ROOT, 'Assets/Resources/Data/items.json'), 'utf8')), sheet = new Img(24 * items.length, 24);
items.forEach((it, i) => sheet.blit(frame({ parts: ICONS[it.id], eyeC: 'black', size: 1 }, 'idle', 0, 0, 24, 24, 12, 20), i * 24, 0, 0, 0, 24, 24));
fs.mkdirSync(path.join(ART, 'Items'), { recursive: true }); sheet.save(path.join(ART, 'Items', 'items.png'));
// moeda da interface
const c = new Img(16, 16); for (let y = 0; y < 16; y++) for (let x = 0; x < 16; x++) { const u = x - 7.5, v = y - 7.5, r = hypot(u, v); if (r < 7.4) c.set(x, y, r > 6.2 ? P.gold[0] : tone(P.gold, r > 4.6 ? 4.8 - (u + v) * .16 : abs(u) + abs(v) < 3.4 ? 6 : 3.4)); } c.save(path.join(ART, 'Items', 'coin.png'));
// halo no chao, para o item se destacar da grama
const g = new Img(38, 20); for (let y = 0; y < 20; y++) for (let x = 0; x < 38; x++) { const r = hypot((x - 18.5) / 18.5, (y - 9.5) / 9.5); if (r < 1) g.set(x, y, r > .86 ? P.gold[6] : P.glow[6], r > .86 ? 235 : (x + y) % 2 ? 150 : 90); } g.save(path.join(ART, 'Items', 'halo.png'));
// subida de nivel: coluna de luz com fagulhas
const L = new Img(64 * 10, 96); for (let k = 0; k < 10; k++) { const a = k < 2 ? .5 + k * .5 : max(0, 1 - (k - 2) / 8), w = 7 + k * 1.7; for (let y = 0; y < 96; y++) for (let x = 0; x < 64; x++) { const u = abs(x - 31.5), top = max(0, y / 86), ring = hypot((x - 31.5) / (12 + k * 2), (y - 84) / (4.5 + k * .7)); if (abs(ring - 1) < .13) L.set(k * 64 + x, y, P.gold[6], 255 * a); else if (y < 86 && u < w && (x + y) % 2 === 0) L.set(k * 64 + x, y, P.glow[u < w * .4 ? 6 : 5], 190 * a * top); } for (let n = 0; n < 16; n++) { const x = Math.round(31 + (hash(n, 1) - .5) * 44), y = Math.round(84 - hash(n, 2) * 20 - k * (3 + hash(n, 3) * 5)); if (y > 2 && k < 9) for (const [p, q] of [[0, 0], [1, 0], [-1, 0], [0, 1], [0, -1]]) L.set(k * 64 + x + p, y + q, P.gold[p || q ? 4 : 6], 255 * a); } } L.save(path.join(ART, 'Effects', 'level_up.png'));
if (process.argv[2]?.endsWith('.png')) { const o = new Img(24 * 9 + 330, 112); o.blit(sheet, 0, 2, 0, 0, 216, 24); o.blit(sheet, 0, 28, 216, 0, 216, 24); o.blit(sheet, 24, 56, 432, 0, 216, 24); o.blit(c, 2, 84, 0, 0, 16, 16); [0, 2, 4, 6, 8].forEach((k, i) => o.blit(L, 220 + i * 64, 0, k * 64, 0, 64, 96)); o.bg([116, 150, 96]).scale(3).save(process.argv[2]); }
