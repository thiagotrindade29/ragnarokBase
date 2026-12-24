// Mapa "Campos do Sul": primeiro campo, ligado a estrada sul da cidade -> Assets/Resources/Maps/campos_do_sul.json
// Clareiras ligadas por trilhas no meio da mata fechada. O perigo cresce para o sul; o chefe fica no fundo, depois da pedreira ou das ruinas.
import { T, way, blob, any, n, at, rect, createMap } from './mapkit.mjs';
const W = 100, H = 92;
const water = any(blob(52, 44, 10.5, 5.6, 8), way(2.2, [54, 47], [58, 55], [58, 62], [56.6, 70], [59.5, 76], [59.5, 82], [58, 96]));

// ---------- trilhas: a mesma linha desenha a terra batida e abre a mata em volta ----------
const TRAILS = [
  [1.3, 3, [50, 3], [50, 10], [48, 18]], // entrada e campina
  [1.1, 2.9, [48, 18], [38, 13], [30, 19], [17, 15]], [1, 2.6, [17, 15], [7.6, 23], [12, 34]], // roca e trilha velha
  [1.1, 2.9, [48, 18], [56, 27], [51, 35]], [1, 2.6, [12, 34], [21, 39], [27, 33], [36, 42]], // descidas para o lago
  [1.1, 2.8, [48, 18], [64, 12], [71, 21], [83, 18]], [.8, 2.3, [83, 18], [94, 26], [90, 38]], // bosque do leste e recanto
  [1, 2.7, [83, 18], [78, 32], [84, 43], [72, 49], [80, 62]], [1, 2.8, [66, 44], [72, 49]], // para as ruinas
  [1, 2.7, [36, 46], [29, 50], [22, 60]], [.8, 2.3, [12, 34], [5.6, 46], [12, 55], [22, 60]], // para a pedreira
  [.8, 2.4, [22, 60], [8.6, 70], [12, 82]], [1, 2.6, [22, 60], [33, 69], [28, 80], [46, 82]], // pinheiral e clareira do chefe
  [1, 2.8, [80, 62], [66, 59], [58, 62.6], [46, 60], [38, 65], [33, 69]], // ponte do meio
  [.8, 2.4, [80, 62], [94, 71], [80, 83]], [.9, 2.6, [80, 83], [70, 78], [59.5, 82.6], [46, 82]], // toca do sudeste e ponte do sul
];
const GLADES = [[50, 6.6, 6, 4.4], [48, 18, 13, 6.6], [17, 15, 11, 7], [12, 34, 7.4, 5.8], [52, 44, 18.5, 11], [83, 18, 10, 7], [90, 38, 6, 5], [22, 60, 12.5, 8.6], [80, 62, 13, 9], [80, 83, 9, 4.8], [12, 82, 8, 4.8], [46, 82, 10.6, 5.8]];
const open = any(...TRAILS.map(([, w, ...p]) => way(w + .8, ...p)), ...GLADES.map(([x, y, a, b], i) => blob(x, y, a * 1.12, b * 1.12, 20 + i)));
const street = any(way(1.3, [50, -2], [50, 3.6]), blob(50, 4, 2.6, 1.4));
const paved = any(blob(82, 63, 5, 3, 9), blob(76, 58.6, 2, 1.4, 4), blob(80, 83, 3, 1.6, 6));
const earth = any(...TRAILS.map(([w, , ...p]) => way(w, ...p)), blob(20, 14.6, 5, 2.6, 5), blob(23, 60.4, 5.4, 3, 6), blob(46, 82, 3.4, 1.8, 11));
const { R, P, objects, solid, keep, sow, wild, finish } = createMap({ W, H, seed: 311, street, paved, earth, water });

// entrada
P('lamp', [47.4, 5.2], [52.8, 3.6]); P('signpost', [52.6, 9.4]); P('lowwall', [45, 4.4], [55.4, 4.2]); P('bench', [45.6, 7.6]);
// campina: aberta e clara
P('tree_ancient', [41.6, 17.4]); P('tree_blossom', [55.4, 14.6]); P('tree_lime', [57.4, 20.6]); P('tree_sapling', [44.4, 22.6], [52.6, 21.4]); P('rock_mid', [38.6, 20.6], [59, 17]); P('log', [47.6, 13.6]); P('signpost', [50.6, 19.4]);
// roca abandonada, com o moinho parado
P('windmill', [12.4, 13.6]); P('fence', [16, 11.4], [18, 11.4], [20, 11.4], [24, 12], [25, 17.6], [23, 17.8], [16.6, 18.2]); P('cart', [22.4, 14.8]); P('sacks', [18.4, 13.2]); P('firewood', [25.2, 14]); P('hay', [15, 16.4], [9.6, 17.4]); P('plant_sunflowers', [16.2, 13], [17.6, 16.8], [19.8, 17.2], [21.6, 12.8], [26, 16.2], [8.4, 14.6]); P('tree_apple', [23.6, 20.4], [8, 19.6]);
// trilha velha: madeira caida e cogumelos
P('log', [10, 31.4], [15.4, 36.6]); P('stump', [13.6, 30.8], [8, 36.4]); P('plant_mushrooms', [10.8, 32], [14.2, 37], [8.8, 36.8], [16, 33]); P('rock_big', [16.8, 31.6]); P('tree_small', [7.6, 32.6]);
// lago com trapiche e barco parado
P('pier', [43.8, 44.2]); P('boat', [47.8, 45.8]); P('rock_big', [38, 38.6], [66, 39]); P('rock_mid', [40.4, 51.6], [63.4, 50.4], [46.6, 35.6]); P('log', [62.6, 36.6]); P('tree_oak_b', [37.4, 50.6]); P('tree_blossom', [57.6, 36.2]); P('tree_apple', [67.4, 47.6]); P('bench', [41.4, 41]); P('plant_sunflowers', [64.8, 41.6], [44.4, 52.6]);
// bosque do leste
P('tree_autumn', [77.4, 14.8], [88.6, 15], [86.4, 22.6], [78.6, 21.6]); P('tree_apple', [82, 14.2]); P('stump', [84.6, 16.6], [80.4, 23]); P('log', [89, 20]); P('plant_mushrooms', [79.4, 17.4], [87.2, 18.6]);
// recanto escondido: a arvore mais velha dos campos
P('tree_ancient', [91, 37.2]); P('statue', [87.6, 38.2]); P('bench', [89, 40.6]); P('rock_small', [93.6, 40], [86.8, 35.8]);
// pedreira de basalto
P('rock_basalt_a', [14.6, 56.6], [27.8, 55], [30, 61.6], [18.4, 65.4], [12.6, 62.8]); P('rock_basalt_b', [16.4, 55.4], [25.6, 54], [28.6, 63.4], [21.4, 66.8], [31.6, 58.8], [11.8, 59.4]); P('rock_big', [25.4, 65.6]); P('mine_mouth', [21.6, 55]); P('cart', [18.4, 60.6]); P('crates', [18.6, 58.6]);
// ruinas
P('ruin_arch', [82.2, 60.6]); P('ruin_tower', [89.4, 58.8]); P('ruin_wall', [74, 56.2], [88, 67.6]); P('ruin_column', [78.2, 61.4], [86.4, 61.8], [85.8, 65.8], [78.8, 66.4]); P('rock_big', [70.6, 60], [91.4, 64]); P('rock_mid', [80.6, 68.6], [72.6, 65.4]); P('log', [75.4, 67.8]); P('tree_autumn', [70.4, 65.4]);
// toca do sudeste
P('ruin_column', [77.2, 82.4], [83, 82.2], [77.6, 85]); P('ruin_wall', [80, 80.4]); P('rock_big', [86, 84.4], [73.6, 82]); P('rock_mid', [84.4, 86.2]);
// pinheiral do sudoeste
P('pond', [11.4, 81.6]); P('tree_pine', [6.6, 80.4], [17, 80]); P('tree_pine_small', [16.6, 84.6], [7.4, 85]); P('rock_basalt_b', [17.6, 82.4]); P('rock_mid', [15.6, 78.8]);
// clareira do Ramalto
P('statue', [46, 78.6]); P('rock_basalt_a', [38.4, 80.4], [53.6, 80]); P('rock_big', [39.6, 85.4], [52, 85.6]); P('tree_pine', [41, 78.6], [50.6, 78.4]); P('stump', [43, 85.6]);
// pontes
P('bridge', [58, 62]); P('bridge_rail', [58, 61.1], [58, 63.3]); P('bridge', [59.5, 82]); P('bridge_rail', [59.5, 81.1], [59.5, 83.3]);
// placas nas encruzilhadas
P('signpost', [28.4, 17.2], [73, 23.4], [70.6, 46.4], [32.6, 47.6], [35.4, 66.8], [68.6, 60.8]);
solid();

const npcs = [n('npc_hunter', 'Batedora Yara', 54, 7.4, 1, 0, '', 'Os campos são grandes: siga as trilhas e olhe as placas. Quanto mais ao sul, mais perigoso.', 'Brotolhos não brigam, mas catam o que você deixar no chão. Derrube um e ele devolve tudo.', 'Mexeu com um Espinhaço das ruínas, os vizinhos dele vêm junto. Puxe um de cada vez!', 'Os Basatús guardam a pedreira. Só chegue perto a partir do nível 6!', 'No fundo do sul vive o Ramalto, o senhor da galhada. É manso, até alguém bater nele. Leve poções!')];
keep(npcs); keep([at(50, 4.6), at(50, 8), at(58, 62), at(54, 62), at(62, 62), at(59.5, 82), at(55.6, 82), at(63.4, 82), at(21.6, 56.4)]);
const PINE = ['tree_pine', 'tree_pine_small', 'tree_pine', 'tree_tall'], AUTUMN = ['tree_autumn', 'tree_oak_a', 'tree_autumn', 'tree_lime'], WOOD = ['tree_oak_a', 'tree_oak_b', 'tree_tall', 'tree_lime', 'tree_oak_a', 'tree_pine'];
console.log('mata:', wild(open, (x, y) => y > 70 && x < 62 ? PINE : x > 66 && y < 30 ? AUTUMN : WOOD), 'arvores');
sow(['tree_oak_a', 'tree_lime', 'tree_small', 'tree_sapling', 'tree_small'], 26, 22, 150, .4);
sow(['bush_a', 'bush_big', 'bush_lime', 'bush_red', 'bush_white', 'bush_blue'], 120, 16, 58, .4); sow(['rock_small'], 50, 8, 60);
sow(['plant_flowers_pink', 'plant_flowers_red', 'plant_flowers_violet', 'plant_flowers_gold'], 330, 9, 24, .46); sow(['plant_fern_a', 'plant_fern_b'], 180, 9, 28, .4); sow(['plant_grass_a', 'plant_grass_b'], 560, 8, 20, .3); sow(['plant_mushrooms'], 34, 6, 30);

const zone = (id, monster, x, y, w, h, max) => ({ id, monster, ...rect(x, y, w, h), max });
const zones = [zone('campina', 'mob_brotolho', 37, 13, 22, 10, 5), zone('roca', 'mob_brotolho', 8, 11, 18, 10, 5), zone('bosque', 'mob_brotolho', 75, 13, 17, 10, 4),
  zone('trilha_velha', 'mob_musgorra', 6, 29, 13, 10, 3), zone('lago', 'mob_musgorra', 35, 34, 34, 20, 4), zone('recanto', 'mob_musgorra', 86, 34, 8, 8, 2),
  zone('ruinas', 'mob_espinhaco', 69, 55, 22, 14, 5), zone('toca', 'mob_espinhaco', 73, 79.6, 14, 7, 3),
  // um Basatu por territorio, longe da saida e dos outros
  zone('pedreira', 'mob_basatu', 13, 56, 5, 4, 1), zone('pedreira_leste', 'mob_basatu', 25, 57, 5, 4, 1), zone('pedreira_sul', 'mob_basatu', 19.6, 63.4, 5, 3, 1), zone('pinheiral', 'mob_basatu', 13.4, 79.4, 4, 5, 1),
  zone('clareira', 'mob_ramalto', 42, 80.6, 8, 4, 1)];
const exits = [{ ...rect(47.5, 1.4, 5, 1.2), to: 'Solverde_City', label: 'Solverde', toX: 43.4 * T, toY: 81.2 * T, toDir: 4 },
  // a mina cobra experiencia: nivel 10, ou o Ramalto vencido uma vez
  { ...rect(20.7, 54.4, 1.8, 1), to: 'Minas_de_Solverde', label: 'Minas de Solverde', toX: 40 * T, toY: 7.4 * T, toDir: 0, level: 10, slain: 'mob_ramalto', refusal: 'As Minas são perigosas demais. Volte no nível 10 ou depois de vencer o Ramalto.' }];
const map = finish({ id: 'campos_do_sul', name: 'Campos do Sul', scene: 'Campos_do_Sul', spawn: at(50, 4.6), npcs, zones, exits, edge: (x, y, w, h) => x < 2 || x >= w - 2 || y >= h - 2 || y < 3 || (y < 7 && (x < 90 || x > 110)) });

// toda area precisa de chao livre e alcancavel para os monstros surgirem
for (const z of zones) { let free = 0, all = 0; for (let y = z.y + 8; y < z.y + z.h; y += 16) for (let x = z.x + 8; x < z.x + z.w; x += 16) { all++; if (map.collision[y / 16 | 0][x / 16 | 0] === '0') free++; } console.log(`  ${z.id}: ${z.max} ${z.monster}, livre ${(100 * free / all).toFixed(0)}%`); if (free < 30 * z.max && free / all < .45) throw new Error('area apertada: ' + z.id); }
