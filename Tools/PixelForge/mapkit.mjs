// Base comum dos mapas: terreno, colisao, vegetacao espontanea e gravacao do JSON lido pelo Unity.
import fs from 'node:fs'; import path from 'node:path';
import { ART, ROOT, rng, noise, hash } from './core.mjs';
export const T = 32;
const meta = Object.fromEntries(JSON.parse(fs.readFileSync(path.join(ART, 'objects.json'), 'utf8')).objects.map(o => [o.id, o]));

// ---------- terreno: ruas sao linhas curvas com largura irregular ----------
export const seg = (x, y, a, b) => { const X = b[0] - a[0], Y = b[1] - a[1], t = Math.max(0, Math.min(1, ((x - a[0]) * X + (y - a[1]) * Y) / (X * X + Y * Y))); return Math.hypot(x - a[0] - X * t, y - a[1] - Y * t); };
export const way = (w, ...p) => (x, y) => { let d = 99; for (let i = 1; i < p.length; i++) d = Math.min(d, seg(x, y, p[i - 1], p[i])); return d < w + (noise(x / 3, y / 3, 7) - .5) * 1.1; };
export const blob = (cx, cy, rx, ry, s = 3) => (x, y) => Math.hypot((x - cx) / rx, (y - cy) / ry) < 1 + (noise(x / 3, y / 3, s) - .5) * .5;
export const any = (...f) => (x, y) => f.some(q => q(x, y));

// water: rio opcional, vence qualquer piso; pontes e tabuados (DECKS) devolvem a passagem por cima dele
const DECKS = { bridge: [-112, -30, 112, 30], pier: [-64, -20, 64, 20] };
export function createMap({ W, H, seed, street: street_, paved: paved_, earth: earth_, water = () => false, top = 2.4 }) {
const wet = water, street = (x, y) => street_(x, y) && !wet(x, y), paved = (x, y) => paved_(x, y) && !wet(x, y), earth = (x, y) => earth_(x, y) || wet(x, y);
const inRow = f => (x, y) => +f(x, y), isFlag = inRow((x, y) => paved(x, y)), isDirt = inRow((x, y) => earth_(x, y) && !wet(x, y) && !paved(x, y) && !street(x, y)), isGrass = inRow((x, y) => !street(x, y) && !paved(x, y) && !earth(x, y));
// sob a grama fica terra ou calcada: a borda irregular revela o piso vizinho
const near = (f, x, y) => f(x, y) || f(x + 1, y) || f(x - 1, y) || f(x, y + 1) || f(x, y - 1), dirtU = inRow((x, y) => isDirt(x, y) || (isGrass(x, y) && near(isDirt, x, y) && !near((a, b) => street(a, b) || paved(a, b), x, y))), flagU = inRow((x, y) => isFlag(x, y) || (isGrass(x, y) && near(isFlag, x, y) && !near(street, x, y)));
const ground = [], dirt = [], flag = [], grass = [], decals = [], R = rng(seed), mask = (f, x, y) => f(x, y) | f(x + 1, y) << 1 | f(x, y + 1) << 2 | f(x + 1, y + 1) << 3;
for (let y = 0; y < H; y++) for (let x = 0; x < W; x++) { const ph = (x % 4) + (y % 4) * 4, q = f => { const m = mask(f, x, y); return m ? m * 16 + ph : -1; }, g = mask(isGrass, x, y), r = R(); ground.push((y % 8) * 8 + x % 8); dirt.push(q(dirtU)); flag.push(q(flagU)); grass.push(q(isGrass)); decals.push(g === 15 ? (r < .3 ? (R() * 5) | 0 : r < .4 ? 5 + ((R() * 7) | 0) : -1) : g === 0 && r < .05 ? 14 : -1); }

// guias so onde rua ou lajes encostam na grama; manchas de luz so em grama cheia; detalhes do piso por sorteio proprio (nao mexe no plantio)
const curb = [], sun = [], river = [], land = (x, y) => !wet(x, y), hard = (x, y) => street(x, y) || paved(x, y), corners = (f, x, y) => mask(inRow(f), x, y), lum = s => (x, y) => { const v = noise(x / 4.6, y / 3.8, seed + 5) * .68 + noise(x / 1.7, y / 1.5, seed + 6) * .32; return (s > 0 ? v > .57 : v < .4) && corners(isGrass, x, y) === 15 && corners(isGrass, x - 1, y - 1) === 15; };
for (let y = 0; y < H; y++) for (let x = 0; x < W; x++) {
  const ph = (x % 4) + (y % 4) * 4, i = y * W + x, g = mask(isGrass, x, y), hi = corners(lum(1), x, y), lo = corners(lum(-1), x, y), r = hash(x, y, seed + 7), k = hash(y, x, seed + 8);
  curb.push(g && g < 15 && corners(hard, x, y) && !mask(isDirt, x, y) ? g * 16 + ph : -1);
  sun.push(g !== 15 ? -1 : hi ? hi * 16 + ph : lo ? 256 + lo * 16 + ph : -1);
  const l = corners(land, x, y); river.push(l === 15 ? -1 : l * 16 + ph); if (l !== 15) { decals[i] = -1; curb[i] = -1; }
  if (g === 0 && l === 15 && decals[i] < 0) { const s = corners(street, x, y), d = mask(isDirt, x, y); if (d === 15) decals[i] = r < .2 ? 24 + (k * 4 | 0) : r < .28 ? 28 + (k * 3 | 0) : r < .34 ? 21 + (k * 3 | 0) : -1; else if (!d && s) decals[i] = r < .2 ? 16 + (k * 5 | 0) : r < .26 ? 21 + (k * 3 | 0) : r < .29 ? 31 : -1; }
}

const objects = [], put = (id, x, y) => { if (!meta[id]) throw new Error('objeto desconhecido ' + id); objects.push({ id, x: Math.round(x * T), y: Math.round(y * T) }); };
const P = (id, ...xy) => xy.forEach(([x, y]) => put(id, x, y));

// ---------- colisao em celulas de 16 px: 0 livre, 1 parede, 2 so impede de andar (agua, cerca e o que e baixo): a flecha passa por cima ----------
const SHORT = /^(fence|lowwall|bridge_rail|pond|crops|boat|pier|bench|planter|pots|sacks|log|stump|table|firewood|rock_small|rock_mid|mine_cart|mine_cart_empty|ore_heap|campfire|storage_chest|brazier|crystal_blue_b|crystal_amber_b|stalagmite_b)$/;
const cell = 16, cw = W * 2, ch = H * 2, blocked = new Uint8Array(cw * ch), fill = (x, y, v) => { if (x >= 0 && y >= 0 && x < cw && y < ch && blocked[y * cw + x] !== 1) blocked[y * cw + x] = v; }, block = (x, y) => fill(x, y, 1);
const collide = o => {
  const m = meta[o.id], p = m.poly, block = (x, y) => fill(x, y, SHORT.test(o.id) ? 2 : 1);
  if (p?.length) { // coluna a coluna: tudo entre a borda de tras (ou a ancora) e a borda da frente
    for (let cx = 0; cx < cw; cx++) { const px = cx * cell + 8 - o.x, ys = []; for (const e of [-5, 0, 5]) for (let k = 0; k < p.length; k += 2) { const n = (k + 2) % p.length, [x1, y1, x2, y2] = [p[k], p[k + 1], p[n], p[n + 1]], X = px + e; if ((x1 <= X) !== (x2 <= X)) ys.push([y1 + (y2 - y1) * (X - x1) / (x2 - x1), X]); }
      if (o.id === 'ruin_arch') continue; if (o.id === 'trellis') continue; if (!ys.length) continue; const a = Math.min(...ys.map(q => q[0]), m.flat ? 99 : 0), b = Math.max(...ys.map(q => q[0])); for (let cy = 0; cy < ch; cy++) { const py = cy * cell + 8 - o.y; if (py > a - 5 && py < b + 6) block(cx, cy); } }
    if (o.id === 'ruin_arch' || o.id === 'trellis') { const h = o.id === 'trellis' ? 24 : 39, w = o.id === 'trellis' ? 7 : 14; for (let cy = 0; cy < ch; cy++) for (let cx = 0; cx < cw; cx++) { const px = cx * cell + 8 - o.x, py = cy * cell + 8 - o.y; if (Math.abs(Math.abs(px) - h) < w && py < 6 && py > -24) block(cx, cy); } }
    return;
  }
  if (!m.colW) return; for (let cy = 0; cy < ch; cy++) for (let cx = 0; cx < cw; cx++) if (Math.abs(cx * cell + 8 - o.x) < m.colW / 2 + 5 && cy * cell + 8 < o.y + 6 && cy * cell + 8 > o.y - m.colH - 3) block(cx, cy);
};
const placed = [], keep = list => list.forEach(p => { placed.push([p.x, p.y]); view.push([p.x, p.y]); }), view = []; // moradores: nada nasce em cima deles
const smooth = t => t * t * (3 - 2 * t), depth = (X, Y) => { const x = Math.floor(X), y = Math.floor(Y), u = smooth(X - x), v = smooth(Y - y); return (wet(x, y) * (1 - u) + wet(x + 1, y) * u) * (1 - v) + (wet(x, y + 1) * (1 - u) + wet(x + 1, y + 1) * u) * v; };
const solid = () => {
  for (let cy = 0; cy < ch; cy++) for (let cx = 0; cx < cw; cx++) if (depth((cx + .5) / 2, (cy + .5) / 2) > .42) fill(cx, cy, 2);
  for (const o of objects) { const d = DECKS[o.id]; if (d) for (let cy = 0; cy < ch; cy++) for (let cx = 0; cx < cw; cx++) { const x = cx * cell + 8 - o.x, y = cy * cell + 8 - o.y; if (x > d[0] && x < d[2] && y > d[1] && y < d[3]) blocked[cy * cw + cx] = 0; } }
  objects.forEach(collide);
};

// ---------- vegetacao espontanea: so na grama livre, em manchas ----------
const isB = (x, y) => blocked[(y / cell | 0) * cw + (x / cell | 0)];
// arvore sorteada nao pode tapar porta, morador nem ponte
const hides = (x, y) => view.some(([a, b]) => Math.abs(x - a) < 88 && y > b && y - b < 170);
const ok = (x, y, r, gap) => { if (r >= 20 && hides(x, y)) return false; const gx = x / T, gy = y / T; if (gx < .3 || gy < top || gx > W - .3 || gy > H - .2) return false; for (const [a, b] of [[-r, -r * .6], [r, -r * .6], [-r, 3], [r, 3], [0, 0]]) { const X = (x + a) / T, Y = (y + b) / T; if (![0, 1].every(i => [0, 1].every(j => isGrass(Math.floor(X) + i, Math.floor(Y) + j))) || isB(Math.max(0, x + a), y + b)) return false; } return !placed.some(p => Math.hypot(p[0] - x, (p[1] - y) * 1.4) < gap); };
const sow = (ids, n, r, gap, dens = 0) => { let c = 0; for (let k = 0; k < n * 40 && c < n; k++) { const x = R() * W * T, y = R() * H * T; if (noise(x / 110, y / 110, 21) < dens || !ok(x, y, r, gap)) continue; const o = { id: ids[(R() * ids.length) | 0], x: Math.round(x), y: Math.round(y) }; objects.push(o); placed.push([x, y]); collide(o); c++; } return c; };
const plant = (id, x, y) => { const o = { id, x: Math.round(x), y: Math.round(y) }; objects.push(o); placed.push([x, y]); collide(o); };

// Mata fechada: arvores em toda area onde open(x,y) e falso, e o chao dela vira parede. A orla recebe troncos mais juntos.
// Logo ao sul de um lugar aberto so entra o que e baixo (arbusto, muda, arvore pequena), senao a copa esconderia o caminho.
const LOW = ['bush_big', 'bush_a', 'bush_lime', 'bush_big', 'tree_sapling'], MID = ['tree_small', 'bush_big', 'tree_sapling'], COVER = 1.2;
const wild = (open, trees, { core = 74, rim = 54, low = 40 } = {}) => {
  const inside = (x, y) => !open(x, y) && !wet(Math.floor(x), Math.floor(y)), edgeNear = (x, y) => [[2, 0], [-2, 0], [0, 2], [0, -2]].some(([a, b]) => open(x + a, y + b)); let c = 0;
  const headroom = (x, y) => { for (let d = .5; d < 8; d += .5) if ([-1.4, 0, 1.4].some(a => open(x + a, y - d) || wet(Math.floor(x + a), Math.floor(y - d)))) return d + COVER; return 9; };
  for (let k = 0; k < W * H * 16; k++) { const x = R() * W, y = 1 + R() * (H - .6); if (!inside(x, y) || !inside(x + .5, y) || !inside(x - .5, y) || !inside(x, y + .4) || [[-1, 0], [1, 0], [0, 1], [0, -1]].some(([a, b]) => wet(Math.floor(x + a), Math.floor(y + b)))) continue;
    const h = headroom(x, y), fits = trees(x, y).filter(id => meta[id].ay / T <= h), kinds = fits.length ? fits : h > 4.2 ? MID : LOW, X = x * T, Y = y * T, gap = !fits.length ? low : edgeNear(x, y) ? rim : core;
    if (placed.some(p => Math.hypot(p[0] - X, (p[1] - Y) * 1.35) < gap)) continue; plant(kinds[(R() * kinds.length) | 0], X, Y); c++; }
  for (let cy = 0; cy < ch; cy++) for (let cx = 0; cx < cw; cx++) if (inside((cx + .5) / 2, (cy + .5) / 2)) block(cx, cy);
  return c;
};

// Fecha a borda (menos as saidas), elimina bolsoes inalcancaveis e grava. extra: npcs, zones, exits, ambient...
const finish = ({ id, name, scene, spawn, edge, npcs = [], zones = [], exits = [], ...extra }) => {
for (let y = 0; y < ch; y++) for (let x = 0; x < cw; x++) if (edge(x, y, cw, ch)) blocked[y * cw + x] = 1;
for (const p of [...npcs, spawn]) if (isB(p.x, p.y)) console.warn('AVISO: posicao bloqueada', p.name || 'spawn');
const seen = new Uint8Array(cw * ch), q = [(spawn.y / cell | 0) * cw + (spawn.x / cell | 0)]; seen[q[0]] = 1; while (q.length) { const c = q.pop(); for (const d of [1, -1, cw, -cw]) if (!blocked[c + d] && !seen[c + d]) { seen[c + d] = 1; q.push(c + d); } }
for (let c = 0; c < cw * ch; c++) if (!seen[c] && !blocked[c]) blocked[c] = 2; // bolsoes fechados: o clique vai ao ponto livre mais proximo
const rows = []; for (let y = 0; y < ch; y++) rows.push(Array.from(blocked.subarray(y * cw, (y + 1) * cw)).join(''));
for (const e of exits) { let free = 0; for (let y = 0; y < ch; y++) for (let x = 0; x < cw; x++) { const X = x * cell + 8, Y = y * cell + 8; if (X > e.x && X < e.x + e.w && Y > e.y && Y < e.y + e.h && !blocked[y * cw + x]) free++; } if (!free) throw new Error('saida inalcancavel: ' + e.to); }
const map = { id, name, scene, width: W, height: H, tile: T, mosaicX: 0, mosaicY: 0, spawnX: spawn.x, spawnY: spawn.y, ambient: [250, 232, 218], shadowAlpha: .42, glow: 1.5, ground, dirt, flag, curb, ...(river.some(v => v >= 0) ? { water: river } : {}), grass, sun, decals, objects, npcs, zones, exits, collisionCell: cell, collision: rows, ...extra };
const f = path.join(ROOT, 'Assets', 'Resources', 'Maps', id + '.json'); fs.mkdirSync(path.dirname(f), { recursive: true }); fs.writeFileSync(f, JSON.stringify(map));
const far = npcs.filter(p => !seen[(p.y / cell | 0) * cw + (p.x / cell | 0)]), g = grass.filter(v => v >= 240).length;
console.log(`${name}: objetos ${objects.length}, npcs ${npcs.length}, inalcancaveis: ${far.map(p => p.name).join(', ') || 'nenhum'}, grama ${(g / (W * H) * 100).toFixed(0)}%`);
return map;
};
return { W, H, R, objects, fill, wild, put, P, solid, keep, ok, sow, plant, finish, isB, noise };
}

export const n = (sprite, name, x, y, dir, wander, sign, ...lines) => ({ sprite, name, x: Math.round(x * T), y: Math.round(y * T), dir, wander, sign, lines });
export const at = (x, y) => ({ x: Math.round(x * T), y: Math.round(y * T) });
export const rect = (x, y, w, h) => ({ x: x * T, y: y * T, w: w * T, h: h * T });
