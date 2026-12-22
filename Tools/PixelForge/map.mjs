// Mapa "Solverde" v2, composicao organica -> Assets/Resources/Maps/solverde.json (lido pelo Unity e pelo preview)
import fs from 'node:fs'; import path from 'node:path';
import { ART, ROOT, rng, noise } from './core.mjs';
const W = 48, H = 42, T = 32;
const meta = Object.fromEntries(JSON.parse(fs.readFileSync(path.join(ART, 'objects.json'), 'utf8')).objects.map(o => [o.id, o]));

// ---------- terreno: ruas sao linhas curvas com largura irregular ----------
const seg = (x, y, a, b) => { const X = b[0] - a[0], Y = b[1] - a[1], t = Math.max(0, Math.min(1, ((x - a[0]) * X + (y - a[1]) * Y) / (X * X + Y * Y))); return Math.hypot(x - a[0] - X * t, y - a[1] - Y * t); };
const way = (w, ...p) => (x, y) => { let d = 99; for (let i = 1; i < p.length; i++) d = Math.min(d, seg(x, y, p[i - 1], p[i])); return d < w + (noise(x / 3, y / 3, 7) - .5) * 1.1; };
const blob = (cx, cy, rx, ry, s = 3) => (x, y) => Math.hypot((x - cx) / rx, (y - cy) / ry) < 1 + (noise(x / 3, y / 3, s) - .5) * .5;
const any = (...f) => (x, y) => f.some(q => q(x, y));
const street = any(way(2, [18, 43], [18.5, 36], [21.5, 31], [23, 26]), blob(23.4, 24.6, 6.2, 3.8), way(1.7, [27, 25], [33, 25.6], [39, 24.4], [49, 25.4]), way(1.6, [24, 23], [27.5, 20], [28.5, 17], [29.5, 14]), blob(30, 13.8, 4.6, 1.7, 5));
const paved = any(blob(24.6, 24.4, 3.3, 2.7, 9), way(.8, [18, 34], [13, 33.4], [9.5, 35.4]), way(.9, [36, 26], [36.8, 31], [33.5, 37], [34, 43]), blob(41.5, 26.4, 3, 1.5, 11));
const earth = any(way(1.5, [21, 25], [14, 25.2], [7, 24.6], [-1, 25.6]), blob(7.6, 24.4, 3.6, 1.8, 4), way(1.1, [27, 14.4], [20, 14.6], [14, 13.6], [9, 14.2]), way(1, [33, 37], [40, 37.4], [44, 34]), blob(38.6, 36.8, 3, 1.4, 6));
const inRow = f => (x, y) => +f(x, y), isFlag = inRow((x, y) => paved(x, y)), isDirt = inRow((x, y) => earth(x, y) && !paved(x, y) && !street(x, y)), isGrass = inRow((x, y) => !street(x, y) && !paved(x, y) && !earth(x, y));
// sob a grama fica terra ou calcada: a borda irregular revela o piso vizinho
const near = (f, x, y) => f(x, y) || f(x + 1, y) || f(x - 1, y) || f(x, y + 1) || f(x, y - 1), dirtU = inRow((x, y) => isDirt(x, y) || (isGrass(x, y) && near(isDirt, x, y) && !near((a, b) => street(a, b) || paved(a, b), x, y))), flagU = inRow((x, y) => isFlag(x, y) || (isGrass(x, y) && near(isFlag, x, y) && !near(street, x, y)));
const ground = [], dirt = [], flag = [], grass = [], decals = [], R = rng(77), mask = (f, x, y) => f(x, y) | f(x + 1, y) << 1 | f(x, y + 1) << 2 | f(x + 1, y + 1) << 3;
for (let y = 0; y < H; y++) for (let x = 0; x < W; x++) { const ph = (x % 4) + (y % 4) * 4, q = f => { const m = mask(f, x, y); return m ? m * 16 + ph : -1; }, g = mask(isGrass, x, y), r = R(); ground.push((y % 8) * 8 + x % 8); dirt.push(q(dirtU)); flag.push(q(flagU)); grass.push(q(isGrass)); decals.push(g === 15 ? (r < .3 ? (R() * 5) | 0 : r < .4 ? 5 + ((R() * 7) | 0) : -1) : g === 0 && r < .05 ? 14 : -1); }

// ---------- construcoes e objetos ----------
const objects = [], put = (id, x, y) => { if (!meta[id]) throw new Error('objeto desconhecido ' + id); objects.push({ id, x: Math.round(x * T), y: Math.round(y * T) }); };
const P = (id, ...xy) => xy.forEach(([x, y]) => put(id, x, y));
P('guild_hall', [31.4, 12]); P('house_thatch', [10.6, 12.6]); P('ruin_arch', [41.6, 13.6]); P('ruin_column', [38.4, 14.6], [44.8, 14.2], [45.6, 16.6]);
P('inn_tavern', [15.6, 22.6]); P('shop_smithy', [6.2, 22.6]); P('shop_flower', [33.4, 21.7]); P('house_tall', [38.2, 22]); P('house_turret', [43.8, 22.6]);
P('shop_potion', [27, 31.2]); P('house_corner', [42.8, 32.2]); P('house_cabin', [5.8, 40.2]); P('house_plank', [27.6, 40]);
// desnivel entre a parte alta e a baixa, com escada; os muros nao ficam alinhados
P('terrace', [2, 17], [6, 17], [10, 17], [22.9, 18], [34.1, 18], [38.1, 18], [42.1, 18.7], [46.1, 18.7]); P('terrace', [14, 17], [18.9, 18]); P('stairs', [28.5, 18]);
P('fountain', [25, 25.3]); P('pond', [7.6, 31]); P('trellis', [14.6, 33.6]);
P('market_tarp', [20.6, 30]); P('stall_blue', [30.4, 28.6]); P('stall_green', [10.2, 27.4]); P('table', [15.9, 24.1], [13.2, 24.4]);
P('cart', [36.4, 38.2]); P('well', [40.6, 38.6]); P('firewood', [10.2, 39.4], [3, 24]); P('sacks', [18.6, 31], [7.6, 27]); P('barrels', [22.9, 31], [10, 23.4], [40.3, 23.2]); P('crates', [10.8, 22.4], [32.6, 28.4], [30.8, 39.9]);
P('lamp', [27.6, 22.6], [29.3, 26.9], [36, 23.6], [11.6, 26.4], [19.9, 34.6], [26.2, 18.6], [30.9, 18.7], [27.1, 14.7], [35.2, 33.6], [39.2, 25.2], [3.4, 27.2], [15.8, 38]);
P('bench', [22.2, 22.5], [10.8, 32.4], [11.8, 36], [43, 25.4]); P('planter', [20.6, 23.6], [28.2, 24], [22.7, 27.9], [31.9, 24.6], [30.8, 31.2], [44.8, 24.4], [25.9, 14], [36.6, 13.6], [20.4, 33.8]); P('pots', [18.4, 24.2], [24.2, 31.9], [13.2, 13.7]);
P('signpost', [21.4, 36.4], [30.6, 24]); P('banner_red', [27.6, 13]); P('banner_blue', [35.1, 13.2]);
P('fence', [2, 36.4], [4, 36.4], [22.6, 38.6], [24.6, 38.6], [7, 15], [15.6, 11.6]); P('lowwall', [1, 28.2], [3, 28.2], [14, 30], [16, 30], [38, 33.2], [31, 35], [23.2, 34.6]);

// ---------- vegetacao autoral ----------
P('tree_ancient', [19.8, 28.2], [46.2, 38.4]); P('tree_oak_b', [2.8, 20.8], [22, 12.6], [13.2, 41], [35.3, 31.6]); P('tree_oak_a', [6, 12.4], [40.7, 16.9], [47, 29.2], [2, 33.4]); P('tree_blossom', [14.8, 37.6], [38.6, 11.8], [31, 34]); P('tree_tall', [21, 21.4], [24.7, 11.8], [36, 21.2]); P('tree_lime', [12.2, 30.6], [18.2, 13], [24.4, 37], [45.8, 23]); P('tree_apple', [14, 14.6], [3.2, 14.8], [23, 40.8]); P('tree_small', [28.9, 22.7], [30.3, 37.4], [33.2, 14.9], [39.9, 34.6], [9.6, 29]); P('tree_sapling', [22.2, 16.6], [15.6, 28.6], [34.8, 35.6], [1.4, 30.4]); P('stall_red', [41.4, 27.2]); P('tree_autumn', [37.8, 41], [1.6, 41]); P('tree_pine', [16, 10.6], [44.5, 11.4], [47.2, 15.6], [2, 11]); P('tree_pine_small', [36.6, 16.6], [12.4, 10.4], [43.2, 40.6], [20.2, 11]);
P('stump', [16.6, 15.8], [44, 36.2]); P('log', [40.2, 41], [6.4, 15.9]); P('rock_big', [43.4, 16.8], [2.2, 38.4], [36.6, 40.3]); P('rock_mid', [12.2, 34.8], [4.2, 29.2], [20.6, 15.8], [46.4, 40.8]); P('plant_sunflowers', [4.6, 35.6], [8.4, 37.3], [31.6, 40.8], [13.4, 11.9]);

// ---------- colisao em celulas de 16 px ----------
const cell = 16, cw = W * 2, ch = H * 2, blocked = new Uint8Array(cw * ch), block = (x, y) => { if (x >= 0 && y >= 0 && x < cw && y < ch) blocked[y * cw + x] = 1; };
const collide = o => {
  const m = meta[o.id], p = m.poly;
  if (p?.length) { // coluna a coluna: tudo entre a borda de tras (ou a ancora) e a borda da frente
    for (let cx = 0; cx < cw; cx++) { const px = cx * cell + 8 - o.x, ys = []; for (const e of [-5, 0, 5]) for (let k = 0; k < p.length; k += 2) { const n = (k + 2) % p.length, [x1, y1, x2, y2] = [p[k], p[k + 1], p[n], p[n + 1]], X = px + e; if ((x1 <= X) !== (x2 <= X)) ys.push([y1 + (y2 - y1) * (X - x1) / (x2 - x1), X]); }
      if (o.id === 'ruin_arch') continue; if (o.id === 'trellis') continue; if (!ys.length) continue; const a = Math.min(...ys.map(q => q[0]), m.flat ? 99 : 0), b = Math.max(...ys.map(q => q[0])); for (let cy = 0; cy < ch; cy++) { const py = cy * cell + 8 - o.y; if (py > a - 5 && py < b + 6) block(cx, cy); } }
    if (o.id === 'ruin_arch' || o.id === 'trellis') { const h = o.id === 'trellis' ? 24 : 39, w = o.id === 'trellis' ? 7 : 14; for (let cy = 0; cy < ch; cy++) for (let cx = 0; cx < cw; cx++) { const px = cx * cell + 8 - o.x, py = cy * cell + 8 - o.y; if (Math.abs(Math.abs(px) - h) < w && py < 6 && py > -24) block(cx, cy); } }
    return;
  }
  if (!m.colW) return; for (let cy = 0; cy < ch; cy++) for (let cx = 0; cx < cw; cx++) if (Math.abs(cx * cell + 8 - o.x) < m.colW / 2 + 5 && cy * cell + 8 < o.y + 6 && cy * cell + 8 > o.y - m.colH - 3) block(cx, cy);
};
objects.forEach(collide);

// ---------- vegetacao espontanea: so na grama livre, em manchas ----------
const foot = objects.map(o => { const m = meta[o.id], p = m.poly?.length ? m.poly : null; if (p) { const X = p.filter((_, i) => !(i % 2)), Y = p.filter((_, i) => i % 2); return [o.x + Math.min(...X), o.y + Math.min(...Y), o.x + Math.max(...X), o.y + Math.max(...Y), 1]; } return [o.x - m.colW / 2, o.y - m.colH, o.x + m.colW / 2, o.y]; });
const isB = (x, y) => blocked[(y / cell | 0) * cw + (x / cell | 0)], placed = [];
const ok = (x, y, r, gap) => { const gx = x / T, gy = y / T; if (gx < .3 || gy < 2.4 || gx > W - .3 || gy > H - .2) return false; for (const [a, b] of [[-r, -r * .6], [r, -r * .6], [-r, 3], [r, 3], [0, 0]]) { const X = (x + a) / T, Y = (y + b) / T; if (![0, 1].every(i => [0, 1].every(j => isGrass(Math.floor(X) + i, Math.floor(Y) + j))) || isB(Math.max(0, x + a), y + b)) return false; } return !placed.some(p => Math.hypot(p[0] - x, (p[1] - y) * 1.4) < gap); };
const sow = (ids, n, r, gap, dens = 0) => { let c = 0; for (let k = 0; k < n * 40 && c < n; k++) { const x = R() * W * T, y = R() * H * T; if (noise(x / 110, y / 110, 21) < dens || !ok(x, y, r, gap)) continue; const o = { id: ids[(R() * ids.length) | 0], x: Math.round(x), y: Math.round(y) }; objects.push(o); placed.push([x, y]); collide(o); c++; } return c; };
const n0 = objects.length;
for (let k = 0; k < 500; k++) { const x = R() * W * T, y = (R() < .5 ? 2.4 + R() * 6 : 5 + R() * (H - 5)) * T, e = y < 9 * T || x < 1.6 * T || x > (W - 1.6) * T; if (e && ok(x, y, 20, 74)) { const o = { id: ['tree_oak_a', 'tree_pine', 'tree_oak_b', 'tree_tall', 'tree_lime', 'tree_pine_small', 'tree_oak_a'][(R() * 7) | 0], x: Math.round(x), y: Math.round(y) }; objects.push(o); placed.push([x, y]); collide(o); } }
sow(['bush_a', 'bush_big', 'bush_lime', 'bush_red', 'bush_white', 'bush_blue'], 48, 16, 52, .35); sow(['rock_small'], 14, 8, 40);
sow(['plant_flowers_pink', 'plant_flowers_red', 'plant_flowers_violet', 'plant_flowers_gold'], 85, 9, 24, .42); sow(['plant_fern_a', 'plant_fern_b'], 65, 9, 27, .4); sow(['plant_grass_a', 'plant_grass_b'], 150, 8, 19, .3); sow(['plant_mushrooms'], 9, 6, 24);

for (let y = 0; y < ch; y++) for (let x = 0; x < cw; x++) if (x < 1 || y < 12 || x >= cw - 1 || y >= ch - 1) blocked[y * cw + x] = 1;

// ---------- NPCs ----------  dir: 0 S,1 SW,2 W,3 NW,4 N,5 NE,6 E,7 SE
const n = (sprite, name, x, y, dir, wander, sign, ...lines) => ({ sprite, name, x: Math.round(x * T), y: Math.round(y * T), dir, wander, sign, lines });
const npcs = [
  n('npc_guard', 'Guarda Bram', 27.2, 19.4, 0, 0, '', 'A escada leva ao Salão da Guilda.', 'As ruínas a leste são antigas. Cuidado com as pedras soltas.'), n('npc_guard', 'Guarda Ilse', 20.6, 39.4, 0, 0, '', 'A estrada do sul ainda está fechada, viajante.'),
  n('npc_noble', 'Mestra Elowen', 30.8, 14, 0, 0, '', 'Bem-vindo a Solverde! Sou a mestra da Guilda dos Aventureiros.', 'Fale com os comerciantes da praça e prepare-se para partir.'),
  n('npc_merchant', 'Pípia', 20.6, 30.8, 0, 0, 'Frutas da estação', 'Frutinhas fresquinhas! Colhidas hoje cedo.'), n('npc_hunter', 'Tarin', 30.4, 29.4, 0, 0, 'Flechas & amuletos', 'Boa mira não se compra. Flecha boa, sim.'),
  n('npc_farmer', 'Dona Lume', 10.2, 28.2, 0, 0, 'Pães e queijos', 'O pão de mel acabou de sair do forno.'), n('npc_traveler', 'Kaleb', 41.4, 28, 0, 0, 'Raridades do sul', 'Atravessei três desertos para trazer isto.'),
  n('npc_smith', 'Ferreiro Dorn', 7.7, 23.6, 1, 0, 'Forja do Dorn', 'Aço bom canta quando apanha. Escute só!'), n('npc_mage', 'Sábia Nerith', 25.7, 33.9, 0, 0, 'Poções e ervas', 'A poção rosa cura. A verde... melhor não perguntar.'),
  n('npc_healer', 'Irmã Alba', 27.6, 25.6, 1, 0, '', 'Que a luz do sol e a sombra das folhas o protejam.'), n('npc_elder', 'Velho Otto', 12.4, 33, 2, 0, '', 'Venho todo dia ver os nenúfares. Eles também me conhecem.'),
  n('npc_kid', 'Nico', 26.7, 27, 3, 80, '', 'Quando eu crescer vou ter uma espada igual à sua!'), n('npc_kid', 'Bia', 16.2, 33.6, 2, 70, '', 'O arco de flores é a entrada do jardim secreto!'),
  n('npc_traveler', 'Rurik', 14.6, 25.8, 6, 50, 'Compro cogumelos', 'Pago bem por cogumelos do bosque.'), n('npc_hunter', 'Sylwen', 36.8, 25.4, 2, 70, 'Grupo p/ os campos', 'Falta um espadachim no nosso grupo.'),
  n('npc_mage', 'Orvan', 40, 15.4, 7, 40, '', 'Estas colunas já eram ruínas quando a vila nasceu.'), n('npc_healer', 'Mirela', 34.4, 25.2, 0, 0, 'Flores da Mirela', 'Leve uma flor. Combina com aventura.'),
  n('npc_merchant', 'Lís', 17.4, 25, 1, 0, '', 'A taverna tem a melhor sopa da região.'), n('npc_farmer', 'Greta', 38, 37.4, 6, 60, '', 'O poço é fundo, mas a água é doce.'), n('npc_noble', 'Dama Coralie', 9.8, 35.8, 4, 0, '', 'Este jardim é o melhor segredo de Solverde.'),
  n('npc_elder', 'Mestre Faro', 36.6, 29.6, 0, 50, '', 'Paciência também é um atributo.'), n('npc_traveler', 'Joaquim', 18.8, 36.6, 5, 50, '', 'Acabei de chegar. Que vila viva!'), n('npc_farmer', 'Tina', 12.4, 14.6, 0, 40, '', 'Daqui de cima dá para ver a praça inteira.'),
];
const spawn = { x: Math.round(23.4 * T), y: Math.round(27.3 * T) };
for (const p of [...npcs, spawn]) if (isB(p.x, p.y)) console.warn('AVISO: posicao bloqueada', p.name || 'spawn');
const seen = new Uint8Array(cw * ch), q = [(spawn.y / cell | 0) * cw + (spawn.x / cell | 0)]; seen[q[0]] = 1; while (q.length) { const c = q.pop(); for (const d of [1, -1, cw, -cw]) if (!blocked[c + d] && !seen[c + d]) { seen[c + d] = 1; q.push(c + d); } }
for (let c = 0; c < cw * ch; c++) if (!seen[c]) blocked[c] = 1; // bolsoes fechados: o clique vai ao ponto livre mais proximo
const rows = []; for (let y = 0; y < ch; y++) rows.push(Array.from(blocked.subarray(y * cw, (y + 1) * cw)).join(''));
const city = { id: 'solverde', name: 'Solverde', width: W, height: H, tile: T, mosaicX: 0, mosaicY: 0, spawnX: spawn.x, spawnY: spawn.y, ambient: [250, 232, 218], shadowAlpha: .42, glow: 1.5, ground, dirt, flag, grass, decals, objects, npcs, zones: [], collisionCell: cell, collision: rows };
const f = path.join(ROOT, 'Assets', 'Resources', 'Maps', 'solverde.json'); fs.mkdirSync(path.dirname(f), { recursive: true }); fs.writeFileSync(f, JSON.stringify(city));
// dados embutidos: o preview abre com duplo clique, sem servidor
const j = q => fs.readFileSync(path.join(ART, q), 'utf8');
fs.writeFileSync(path.join(ROOT, 'Preview', 'data.js'), `window.CITY=${JSON.stringify(city)};\nwindow.OBJECTS=${JSON.stringify(JSON.parse(j('objects.json')).objects)};\nwindow.CHARS=${JSON.stringify(JSON.parse(j('characters.json')).characters)};\n`);
const far = npcs.filter(p => !seen[(p.y / cell | 0) * cw + (p.x / cell | 0)]), g = grass.filter(v => v >= 240).length;
console.log(`objetos ${objects.length} (espontaneos ${objects.length - n0}), npcs ${npcs.length}, inalcancaveis: ${far.map(p => p.name).join(', ') || 'nenhum'}, grama ${(g / (W * H) * 100).toFixed(0)}%`);
