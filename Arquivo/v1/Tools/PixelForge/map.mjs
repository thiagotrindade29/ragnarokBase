// Mapa da cidade inicial "Solverde" -> Assets/Resources/Maps/solverde.json (lido pelo Unity e pelo preview)
import fs from 'node:fs'; import path from 'node:path';
import { ART, ROOT, rng, hash } from './core.mjs';
const W = 56, H = 48, T = 32, CX = 28, CY = 22;
const meta = Object.fromEntries(JSON.parse(fs.readFileSync(path.join(ART, 'objects.json'), 'utf8')).objects.map(o => [o.id, o]));

// ---------- terreno (definido nos vertices, dual-grid) ----------
const inR = (x, y, a, b, c, d) => x >= a && x <= c && y >= b && y <= d;
const street = (x, y) => ((x - CX) / 13.2) ** 2 + ((y - 22.6) / 9.2) ** 2 < 1 || (Math.abs(x - CX) <= 3 && y >= 11 && y <= 40) || inR(x, y, 6, 14, 51, 16) || inR(x, y, 9, 14, 12, 34) || inR(x, y, 44, 14, 47, 34) || inR(x, y, 6, 33, 50, 35) || inR(x, y, 20, 11, 36, 16) || inR(x, y, 5, 23, 14, 25) || inR(x, y, 43, 23, 52, 25);
const trail = (x, y) => y >= 40 && Math.abs(x - CX - Math.sin((y - 40) * 0.5) * 1.6) <= 2;
const isDirt = (x, y) => trail(x, y) || inR(x, y, 39, 12, 41, 14) || (y > 43 && y < 46 && x > 27 && x < 48);
const isGrass = (x, y) => !street(x, y) && !isDirt(x, y);
const ground = [], dirt = [], grass = [], decals = [], R = rng(2024);
const mask = (f, x, y) => +f(x, y) | f(x + 1, y) << 1 | f(x, y + 1) << 2 | f(x + 1, y + 1) << 3;
for (let y = 0; y < H; y++) for (let x = 0; x < W; x++) {
  const ph = (x % 4) + (y % 4) * 4, d = mask(isDirt, x, y), g = mask(isGrass, x, y);
  ground.push((y % 8) * 8 + x % 8); dirt.push(d ? d * 16 + ph : -1); grass.push(g ? g * 16 + ph : -1);
  const r = R(); decals.push(g === 15 ? (r < 0.24 ? (R() * 5) | 0 : r < 0.42 ? 5 + ((R() * 7) | 0) : r < 0.46 ? 12 + ((R() * 2) | 0) : r < 0.5 ? 14 : -1) : g === 0 && r < 0.012 ? 14 : -1);
}

// ---------- objetos (coordenadas em tiles; ancora = centro da base) ----------
const objects = [], put = (id, x, y) => { if (!meta[id]) throw new Error('objeto desconhecido ' + id); objects.push({ id, x: Math.round(x * T), y: Math.round(y * T) }); };
put('guild_hall', 28, 12); put('inn', 10.6, 13.7); put('shop_weapon', 40.4, 13.2); put('shop_item', 48.6, 13.7);
put('house_blue', 5.6, 22.6); put('house_red', 9, 32.6); put('house_purple', 50.8, 22.6); put('house_teal', 48, 32.6); put('house_blue', 39.6, 32.5); put('house_purple', 17, 32.6);
put('fountain', CX, CY + 1.4);
for (const [x, y] of [[20.3, 18.6], [35.7, 18.6], [20.3, 28.8], [35.7, 28.8]]) put('flowerbed', x, y);
for (const x of [-1, 3, 7, 11, 15, 19, 23]) { put('wall', x, 39.6); put('wall', 56 - x, 39.6); }
put('tower', 25.6, 40); put('tower', 30.4, 40); put('gate_arch', 28, 39.95);
for (const [x, y] of [[23.4, 15.6], [32.6, 15.6]]) put('banner_red', x, y);
for (const [x, y] of [[24.4, 36.8], [31.6, 36.8], [19.4, 22.6], [36.6, 22.6]]) put('banner_blue', x, y);
for (const [x, y] of [[24.2, 20], [31.8, 20], [24.2, 26.6], [31.8, 26.6], [14.4, 16.2], [42.6, 16.6], [8.4, 26], [48.6, 26], [24.4, 32.4], [31.6, 32.4], [13.4, 36.2], [43, 36.2]]) put('lamp', x, y);
put('stall_red', 16.6, 19.7); put('stall_blue', 39.6, 19.7); put('stall_green', 16.6, 24.5); put('stall_red', 39.6, 24.5);
for (const [x, y] of [[26, 17.6], [30, 17.6], [26, 29.3], [30, 29.3]]) put('bench', x, y);
put('well', 21, 32.4); put('cart', 42, 23.2); put('cart', 45.4, 43.2); put('crates', 13.2, 20.4); put('barrels', 43.2, 20); put('crates', 36, 14.2); put('barrels', 37.2, 13.6); put('barrels', 36.4, 32.2); put('crates', 13.4, 25.6);
put('pots', 25.2, 12.9); put('pots', 30.8, 12.9); put('pots', 45.8, 14.2); put('pots', 51.6, 14.2); put('pots', 7, 14.3); put('pots', 51, 32.9); put('pots', 14.8, 33);
put('signpost', 31.2, 41.6); put('signpost', 33.6, 32);
for (const x of [36, 38, 40, 42]) put('fence', x, 42.2); for (const x of [14, 16, 18, 20]) put('fence', x, 42.4);

// ---------- vegetacao: posicoes autorais + preenchimento com espacamento ----------
const occ = []; for (const o of objects) { const m = meta[o.id]; if (m.colW) occ.push([o.x - m.colW / 2, o.y - m.colH, o.x + m.colW / 2, o.y]); }
const trees = [], free = (x, y, r) => { if (occ.some(o => x + r > o[0] && x - r < o[2] && y + 8 > o[1] && y - r < o[3])) return false; for (let j = -1; j <= 1; j++) for (let i = -1; i <= 1; i++) if (!isGrass(Math.round(x / T + i * 0.6), Math.round(y / T + j * 0.5))) return false; return true; };
const tryT = (id, x, y, gap) => { x *= T; y *= T; if (!free(x, y, 18) || trees.some(t => Math.hypot(t[0] - x, (t[1] - y) * 1.3) < gap)) return false; trees.push([x, y]); put(id, x / T, y / T); return true; };
for (const [id, x, y] of [['tree_blossom', 18.4, 12.6], ['tree_blossom', 37.8, 11], ['tree_autumn', 13.8, 29], ['tree_oak_a', 3, 28.4], ['tree_blossom', 53.6, 28.6], ['tree_oak_b', 42.4, 30], ['tree_oak_a', 20.8, 37.4], ['tree_blossom', 34.6, 37.3], ['tree_oak_b', 7, 37.4], ['tree_autumn', 48.8, 37.5], ['tree_oak_a', 22.6, 45.4], ['tree_oak_b', 51.6, 45.4], ['tree_blossom', 9.4, 45.6]]) tryT(id, x, y, 30);
const kinds = ['tree_oak_a', 'tree_oak_b', 'tree_oak_a', 'tree_pine', 'tree_pine', 'tree_blossom', 'tree_autumn'];
for (let k = 0; k < 900; k++) { const x = R() * W, y = 2 + R() * (H - 2.2), edge = x < 3 || x > 53 || y < 6 || y > 41; if (edge) tryT(kinds[(R() * kinds.length) | 0], x, y, y > 41 ? 125 : 78); }
let bushes = 0; for (let k = 0; k < 700 && bushes < 46; k++) if (tryT(['bush_a', 'bush_red', 'bush_white'][(R() * 3) | 0], R() * W, 4 + R() * (H - 5), 46)) bushes++;

// ---------- colisao em celulas de 16 px ----------
const cell = 16, cw = W * 2, ch = H * 2, blocked = new Uint8Array(cw * ch);
for (const o of objects) { const m = meta[o.id]; if (!m.colW) continue; for (let y = 0; y < ch; y++) for (let x = 0; x < cw; x++) { const px = x * cell + 8, py = y * cell + 8; if (Math.abs(px - o.x) < m.colW / 2 + 5 && py < o.y + 6 && py > o.y - m.colH - 3) blocked[y * cw + x] = 1; } }
for (let y = 0; y < ch; y++) for (let x = 0; x < cw; x++) if (x < 1 || y < 4 || x >= cw - 1 || y >= ch - 1) blocked[y * cw + x] = 1;

// ---------- NPCs ----------  dir: 0 S,1 SW,2 W,3 NW,4 N,5 NE,6 E,7 SE
const n = (sprite, name, x, y, dir, wander, sign, ...lines) => ({ sprite, name, x: Math.round(x * T), y: Math.round(y * T), dir, wander, sign, lines });
const npcs = [
  n('npc_guard', 'Guarda Bram', 26.3, 38.2, 0, 0, '', 'Além do portão ficam os Campos de Solverde.', 'Volte antes de escurecer, aventureiro.'), n('npc_guard', 'Guarda Ilse', 29.7, 38.2, 0, 0, '', 'Tudo tranquilo no portão sul.'),
  n('npc_noble', 'Mestra Elowen', 28, 14.8, 0, 0, '', 'Bem-vindo a Solverde! Sou a mestra da Guilda dos Aventureiros.', 'Fale com os comerciantes da praça e prepare-se para partir.'),
  n('npc_merchant', 'Pípia', 16.6, 20.5, 0, 0, 'Frutas da estação', 'Frutinhas fresquinhas! Colhidas hoje cedo.'), n('npc_hunter', 'Tarin', 39.6, 20.5, 0, 0, 'Flechas & amuletos', 'Boa mira não se compra. Flecha boa, sim.'),
  n('npc_farmer', 'Dona Lume', 16.6, 25.3, 0, 0, 'Pães e queijos', 'O pão de mel acabou de sair do forno.'), n('npc_traveler', 'Kaleb', 39.6, 25.3, 0, 0, 'Raridades do sul', 'Atravessei três desertos para trazer isto.'),
  n('npc_smith', 'Ferreiro Dorn', 38.6, 14.7, 0, 0, 'Forja do Dorn', 'Aço bom canta quando apanha. Escute só!'), n('npc_mage', 'Sábia Nerith', 46.6, 15.2, 7, 0, 'Poções e ervas', 'A poção rosa cura. A verde... melhor não perguntar.'),
  n('npc_healer', 'Irmã Alba', 31.6, 22.6, 1, 0, '', 'Que a luz do sol e a sombra das folhas o protejam.'), n('npc_elder', 'Velho Otto', 24.9, 29.4, 7, 0, '', 'Esta fonte é mais velha que eu. E olhe que isso é difícil!'),
  n('npc_kid', 'Nico', 25, 25.4, 6, 90, '', 'Quando eu crescer vou ter uma espada igual à sua!'), n('npc_kid', 'Bia', 30.6, 26.6, 2, 90, '', 'Aposto uma corrida até o portão!'),
  n('npc_traveler', 'Rurik', 22.6, 23.6, 6, 70, 'Compro cogumelos', 'Pago bem por cogumelos do bosque.'), n('npc_hunter', 'Sylwen', 34, 24.4, 2, 70, 'Grupo p/ os campos', 'Falta um espadachim no nosso grupo.'),
  n('npc_mage', 'Orvan', 22.8, 16.4, 7, 50, '', 'As pedras da praça formam um mapa das estrelas.'), n('npc_healer', 'Mirela', 34, 15.4, 1, 50, 'Bênçãos grátis', 'Uma bênção para a estrada?'),
  n('npc_merchant', 'Lís', 11.4, 17, 6, 80, '', 'A estalagem tem a melhor sopa da região.'), n('npc_farmer', 'Greta', 11, 28, 0, 80, '', 'Os campos estão cheios de criaturas saltitantes!'), n('npc_noble', 'Dama Coralie', 45.6, 26, 2, 80, '', 'Que dia lindo para passear pela praça.'),
  n('npc_elder', 'Mestre Faro', 45.4, 34, 3, 60, '', 'Paciência também é um atributo.'), n('npc_traveler', 'Joaquim', 28.8, 34, 4, 70, '', 'Acabei de chegar. Que cidade viva!'), n('npc_guard', 'Guarda Tomé', 28, 45, 4, 60, '', 'Os campos ainda estão fechados. Em breve!'),
];
const spawn = { x: CX * T, y: Math.round(27.4 * T) };
for (const p of [...npcs, spawn]) { const c = (p.y / cell | 0) * cw + (p.x / cell | 0); if (blocked[c] && p.wander !== 0) console.warn('AVISO: posicao bloqueada', p.name || 'spawn'); }
const zones = [{ id: 'campo_oeste', x: 6 * T, y: 42 * T, w: 16 * T, h: 5 * T, monster: '', max: 0 }, { id: 'campo_leste', x: 34 * T, y: 42 * T, w: 16 * T, h: 5 * T, monster: '', max: 0 }];
const rows = []; for (let y = 0; y < ch; y++) rows.push(Array.from(blocked.subarray(y * cw, (y + 1) * cw)).join(''));
const city = { id: 'solverde', name: 'Solverde', width: W, height: H, tile: T, mosaicX: CX * T, mosaicY: CY * T, spawnX: spawn.x, spawnY: spawn.y, ground, dirt, grass, decals, objects, npcs, zones, collisionCell: cell, collision: rows };
const f = path.join(ROOT, 'Assets', 'Resources', 'Maps', 'solverde.json'); fs.mkdirSync(path.dirname(f), { recursive: true }); fs.writeFileSync(f, JSON.stringify(city));
// dados embutidos: o preview abre com duplo clique, sem servidor
const j = q => fs.readFileSync(path.join(ART, q), 'utf8'); fs.mkdirSync(path.join(ROOT, 'Preview'), { recursive: true });
fs.writeFileSync(path.join(ROOT, 'Preview', 'data.js'), `window.CITY=${JSON.stringify(city)};\nwindow.OBJECTS=${JSON.stringify(JSON.parse(j('objects.json')).objects)};\nwindow.CHARS=${JSON.stringify(JSON.parse(j('characters.json')).characters)};\n`);
// acessibilidade: todo NPC precisa ser alcancavel a partir do spawn
const seen = new Uint8Array(cw * ch), q = [(spawn.y / cell | 0) * cw + (spawn.x / cell | 0)]; seen[q[0]] = 1; while (q.length) { const c = q.pop(); for (const d of [1, -1, cw, -cw]) if (!blocked[c + d] && !seen[c + d]) { seen[c + d] = 1; q.push(c + d); } }
const far = npcs.filter(p => { const X = p.x / cell | 0, Y = p.y / cell | 0; for (let b = -4; b <= 4; b++) for (let a = -4; a <= 4; a++) if (seen[(Y + b) * cw + X + a]) return false; return true; });
console.log(`objetos ${objects.length}, npcs ${npcs.length}, inalcancaveis: ${far.map(p => p.name).join(', ') || 'nenhum'}`);
