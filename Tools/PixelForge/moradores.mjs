// Moradores desenhados no PixelLab. Nos quatro primeiros a caminhada e nossa: cada perna foi marcada a mao e se move atras do corpo. Nos sete com 'anda' ela veio pronta, em <de>/walk.
import path from 'node:path'; import { Img } from './core.mjs'; import { load } from './png.mjs'; import { LINE, DIRS } from './elenco.mjs';
const HERE = path.dirname(new URL(import.meta.url).pathname.replace(/^\/([A-Z]:)/i, '$1')), D = (...a) => Object.fromEntries(DIRS.map((d, i) => [d, a[i]]));
const FX = D(0, -.75, -1, -.75, 0, .75, 1, .75), FY = D(1, .7, 0, -.7, -1, -.7, 0, .7);
/** pes: linha da sola; perna: [esquerda, direita, topo] por direcao; uma so perna = perfil, a outra e a copia escura atras; fora: o que esta na frente e nao anda junto. */
export const MORADORES = {
  npc_guard: { de: 'guarda', pes: 81, cintura: 50, passo: 4, sobe: 3, perna: D([[26, 39, 65], [49, 61, 65]], [[26, 41, 65], [42, 55, 65]], [[32, 50, 66]], [[28, 43, 64], [44, 56, 64]], [[26, 38, 64], [47, 59, 64]], [[30, 41, 64], [42, 57, 64]], [[33, 50, 66]], [[31, 42, 65], [45, 62, 65]]), fora: { 'south-west': (x, y) => y < 75 && x > 45 + (y - 65) * 1.1, west: (x, y) => y < 75 && x < 48 - (y - 62) * .7, 'north-west': (x, y) => y < 72 && x < 30, east: (x, y) => (y < 75 && x > 41) || (y < 78 && x > 41 && x < 49) || (y < 81 && x > 41 && x < 45) },
    apaga: { east: (x, y) => x > 50 && y > 68 }, atras: { east: (x, y) => y > 76 ? 'lado' : x < 43 ? 'lado' : x === 43 ? 'linha' : null } },
  npc_smith: { de: 'ferreiro', pes: 77, cintura: 46, passo: 4, sobe: 3, perna: D([[22, 39, 63], [48, 62, 63]], [[25, 43, 64], [44, 59, 64]], [[33, 52, 62]], [[22, 40, 62], [41, 55, 62]], [[20, 35, 61], [42, 57, 61]], [[24, 36, 61], [37, 55, 61]], [[28, 45, 62]], [[24, 35, 69], [43, 61, 64]]), apaga: { east: (x, y) => x > 45 && y > 68 } },
  npc_merchant: { de: 'quitandeira', pes: 73, cintura: 44, passo: 3, sobe: 2, saia: true, perna: D([[26, 36, 68], [39, 49, 68]], [[24, 32, 68], [36, 47, 69]], [[32, 45, 69]], [[27, 38, 69], [39, 45, 69]], [[26, 35, 67], [40, 48, 67]], [[30, 37, 68], [38, 49, 68]], [[30, 43, 69]], [[29, 39, 69], [43, 51, 68]]) },
  npc_mage: { de: 'maga', pes: 84, cintura: 54, passo: 3, sobe: 2, saia: true, perna: D([[30, 41, 77], [51, 62, 77]], [[31, 44, 76], [46, 58, 78]], [[37, 51, 78]], [[31, 44, 78], [49, 58, 77]], [[28, 37, 77], [48, 58, 77]], [[30, 42, 77], [44, 57, 78]], [[37, 46, 78]], [[39, 44, 77], [46, 60, 76]]) },
  npc_noble: { de: 'nobre', pes: 84, cintura: 52, anda: true }, npc_hunter: { de: 'cacador', pes: 78, cintura: 47, anda: true }, npc_farmer: { de: 'fazendeira', pes: 72, cintura: 43, anda: true }, npc_traveler: { de: 'viajante', pes: 85, cintura: 51, anda: true },
  npc_healer: { de: 'curandeira', pes: 73, cintura: 44, anda: true }, npc_elder: { de: 'anciao', pes: 69, cintura: 42, anda: true }, npc_kid: { de: 'crianca', pes: 56, cintura: 34, anda: true }, npc_miner: { de: 'breno', pes: 70, cintura: 42, anda: true }
};
const cache = new Map();
/** Desenho original com o contorno quase preto trocado pelo contorno do Guerreiro. */
export function arte(file) { if (cache.has(file)) return cache.get(file); const im = load(path.join(HERE, 'pixellab', file)), o = new Img(im.w, im.h); for (let y = 0; y < im.h; y++) for (let x = 0; x < im.w; x++) if (im.alpha(x, y) > 127) { const c = im.get(x, y).slice(0, 3); o.set(x, y, c[0] * .3 + c[1] * .59 + c[2] * .11 < 20 ? LINE : c); }
  // alto da cabeca serrilhado: fecha os furos da primeira linha
  for (let y = 0; y < o.h; y++) { const row = []; for (let x = 0; x < o.w; x++) if (o.alpha(x, y) > 127) row.push(x); if (!row.length) continue; if (row.filter((x, i) => !i || x > row[i - 1] + 1).length > 3) row.forEach((x, i) => { if (i && x - row[i - 1] <= 3) for (let q = row[i - 1] + 1; q < x; q++) o.set(q, y, LINE); }); break; }
  cache.set(file, o); return o; }
export const pose = (id, d) => arte(`${MORADORES[id].de}/rotacoes/${d}.png`);
/** Caminhada pronta: a tela dela e maior que a da pose parada, com o corpo no mesmo centro. */
export function andar(id, d, i) { const m = MORADORES[id], im = arte(`${m.de}/walk/${d}_${i}.png`); return { im, feet: m.pes + ((im.h - pose(id, d).h) >> 1) }; }
/** Quadro da caminhada, 0 a 7: corpo sobe um pixel na passagem, pernas alternam e o pe que avanca sai do chao. */
export function passo(id, d, i) { const m = MORADORES[id], im = pose(id, d), o = new Img(im.w, im.h), p = i / 8 * Math.PI * 2, legs = m.perna[d], fora = m.fora?.[d] || (() => false), apaga = m.apaga?.[d] || (() => false), atras = m.atras?.[d], up = Math.abs(Math.sin(p)) > .8 ? 1 : 0;
  const isLeg = (x, y) => legs.some(([a, b, h]) => y >= h && x >= a && x <= b) && !fora(x, y), dark = c => [c[0] * .62, c[1] * .55, c[2] * .68].map(Math.round);
  // pixel da perna; o que uma arma esconde e completado com a cor da propria perna
  const leg = (x, y, a, b) => { if (x < a || x > b) return null; if (!fora(x, y)) return im.alpha(x, y) > 127 ? im.get(x, y).slice(0, 3) : null; const w = atras?.(x, y); if (!w) return null; if (w === 'linha') return LINE; for (let q = x; q >= a; q--) if (!fora(q, y) && im.alpha(q, y) > 127) { const c = im.get(q, y).slice(0, 3); if (c.join() !== LINE.join()) return c; } return LINE; };
  const list = legs.length > 1 ? legs.map((l, n) => ({ l, s: n ? -1 : 1 })) : [{ l: legs[0], s: -1, far: true }, { l: legs[0], s: 1 }]; const sole = ([a, b, h]) => { for (let y = im.h - 1; y > h; y--) for (let x = a; x <= b; x++) if (im.alpha(x, y) > 127) return y; return h; }; if (legs.length > 1) list.sort((a, b) => sole(a.l) - sole(b.l));
  for (const { l: [a, b, h], s, far } of list) { const c = Math.cos(p) * s, lift = Math.max(0, -Math.sin(p) * s), end = sole([a, b, h]), dy = Math.round(c * FY[d] * 1.4 - lift * m.sobe);
    for (let y = h - 1; y < im.h; y++) { const sy = Math.max(h, y - dy); if (sy > end) continue; const k = m.saia ? 1 : (sy - h) / Math.max(1, end - h), dx = Math.round(c * FX[d] * m.passo * k); for (let x = 0; x < im.w; x++) { const sx = x - dx; const q = leg(sx, sy, a, b); if (!q) continue; o.set(x, y, far && q.join() !== LINE.join() ? dark(q) : q); } } }
  for (let y = 0; y < im.h; y++) for (let x = 0; x < im.w; x++) if (im.alpha(x, y) > 127 && !isLeg(x, y) && !apaga(x, y) && y - up >= 0) o.set(x, y - up, im.get(x, y).slice(0, 3));
  return o; }
