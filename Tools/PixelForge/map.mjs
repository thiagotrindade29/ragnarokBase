// Mapa "Solverde": a Praca Velha no centro e oito bairros em volta -> Assets/Resources/Maps/solverde.json (lido pelo Unity e pelo preview)
import fs from 'node:fs'; import path from 'node:path';
import { ART, ROOT } from './core.mjs';
import { T, way, blob, any, n, at, rect, createMap } from './mapkit.mjs';
const W = 96, H = 84;

// ---------- terreno: ruas sao linhas curvas com largura irregular ----------
// Praca Velha: a cidade original, deslocada para o centro do mapa
const core = f => (x, y) => f(x - 24, y - 21);
const oldStreet = core(any(way(2, [18, 43], [18.5, 36], [21.5, 31], [23, 26]), blob(23.4, 24.6, 6.2, 3.8), way(1.7, [27, 25], [33, 25.6], [39, 24.4], [49, 25.4]), way(1.6, [24, 23], [27.5, 20], [28.5, 17], [29.5, 14]), blob(30, 13.8, 4.6, 1.7, 5)));
const oldPaved = core(any(blob(24.6, 24.4, 3.3, 2.7, 9), way(.8, [18, 34], [13, 33.4], [9.5, 35.4]), way(.9, [36, 26], [36.8, 31], [33.5, 37], [34, 43]), blob(41.5, 26.4, 3, 1.5, 11)));
const oldEarth = core(any(way(1.5, [21, 25], [14, 25.2], [7, 24.6], [-1, 25.6]), blob(7.6, 24.4, 3.6, 1.8, 4), way(1.1, [27, 14.4], [20, 14.6], [14, 13.6], [9, 14.2]), way(1, [33, 37], [40, 37.4], [44, 34]), blob(38.6, 36.8, 3, 1.4, 6)));
const street = any(oldStreet,
  way(1.6, [47.6, -2], [47.6, 9], [48.8, 17], [47.4, 25], [45.4, 30.6], [46.4, 35]), // rua da Guilda
  way(2, [42, 62], [42.4, 70], [43.4, 77], [43.4, 88]), // estrada do sul
  way(1.7, [71, 46.2], [78, 46.6], [98, 46.8]), way(1.5, [83.5, 48], [83.8, 56], [81.6, 62], [79.6, 70]), // mercado e descida para a vila
  way(1.5, [43, 69.6], [52, 70.4], [62, 69.6], [72, 70.6], [80, 69.8], [91, 70.8]), way(1.3, [42, 66], [34, 66.8], [27, 69.8], [21, 72.4])); // vila e cais
const paved = any(oldPaved, blob(83.5, 47.2, 7, 4.2, 9), way(1.1, [82.4, 40], [83, 44]), way(1, [90, 40.4], [88, 44.4]),
  way(1, [39.6, 17.6], [44, 19.2], [48.4, 18.8]), blob(39.6, 18.6, 3.4, 1.2, 5), blob(27.4, 21.6, 3.6, 1.8, 7), way(1, [27.4, 21], [27.6, 25], [36, 25.4], [47, 25.6]),
  blob(21.4, 72.6, 5.8, 4.4, 8), way(.9, [58, 63], [58, 66], [59.4, 69.6]), blob(79.6, 19, 4.8, 2.3, 9), blob(73.4, 17.4, 2, 1.1, 4), blob(78.6, 74, 2.6, 1.4, 6));
const earth = any(oldEarth, blob(56.6, 16.2, 6, 3.2, 5), way(1.1, [48.6, 17], [53, 16.6]), way(.9, [61, 17.6], [67, 19.4], [73, 18], [80, 19]), way(.9, [74.6, 18.4], [73.2, 23.6], [75.8, 28.6], [74, 34.4], [76.4, 39.6], [75.2, 45]),
  way(1, [27.6, 25], [27.4, 29.4], [30, 33.4], [34, 35]), way(1.3, [24, 46.6], [18, 46.4], [2.6, 46.3]), blob(3.6, 46.2, 2.6, 1.7, 5), way(1, [18, 46], [17.4, 38]), blob(17.4, 38.4, 3, 1.3, 7), way(1, [18, 47], [20.8, 51], [20.8, 57], [22, 63], [26, 69]), blob(17, 54.6, 2.6, 1, 8),
  blob(35.4, 76.6, 5, 1.7, 6), way(1, [38, 76], [43, 74]), blob(29, 78.4, 3.8, 1.2, 4), way(.8, [66, 80.6], [68.6, 76], [68, 71]), way(.8, [75, 81], [76.6, 76], [76, 71]), way(.8, [84, 81], [85.6, 76], [85, 71]));
const water = any(way(2.3, [12, -2], [9.6, 7], [8, 16], [10.8, 26], [10.6, 34], [8.8, 41], [9.4, 47], [7.8, 55], [10.8, 65]), way(3.2, [10.8, 65], [12.4, 72], [13.2, 79], [12.8, 88]));
const { R, P, objects, solid, keep, ok, sow, plant, finish } = createMap({ W, H, seed: 77, street, paved, earth, water });

// ---------- Praca Velha ----------
P('guild_hall', [55.4, 33]); P('house_thatch', [34.6, 33.6]); P('ruin_arch', [65.6, 34.6]); P('ruin_column', [62.4, 35.6], [68.8, 35.2], [69.6, 37.6]);
P('inn_tavern', [39.6, 43.6]); P('shop_smithy', [30.2, 43.6]); P('shop_flower', [57.4, 42.7]); P('house_tall', [62.2, 43]); P('house_turret', [67.8, 43.6]);
P('shop_potion', [51.4, 52.7]); P('house_corner', [67, 54.7]); P('house_cabin', [29.8, 61.2]); P('house_plank', [53.4, 61.9]);
// desnivel entre a parte alta e a baixa, com escada; os muros nao ficam alinhados
P('terrace', [26, 38], [30, 38], [34, 38], [46.9, 39], [58.1, 39], [62.1, 39], [66.1, 39.7], [70.1, 39.7]); P('terrace', [38, 38], [42.9, 39]); P('stairs', [52.5, 39]);
P('fountain', [49, 46.3]); P('pond', [31.6, 52]); P('trellis', [38.6, 54.6]);
P('market_tarp', [44.6, 51]); P('stall_blue', [54.4, 49.6]); P('stall_green', [34.2, 48.4]); P('table', [39.9, 45.1], [37.2, 45.4]);
P('cart', [60.4, 59.2]); P('well', [64.6, 59.6]); P('firewood', [34.2, 60.4], [27, 45]); P('sacks', [42.6, 52], [31.6, 48]); P('barrels', [46.9, 52], [34, 44.4], [64.3, 44.2]); P('crates', [34.8, 43.4], [56.6, 49.4], [57, 62.2]);
P('lamp', [51.6, 43.6], [53.3, 47.9], [60, 44.6], [35.6, 47.4], [43.9, 55.6], [50.2, 39.6], [54.9, 39.7], [51.1, 35.7], [59.2, 54.6], [63.2, 46.2], [27.4, 48.2], [39.8, 59]);
P('bench', [46.2, 43.5], [34.8, 53.4], [35.8, 57], [67, 46.4]); P('planter', [44.6, 44.6], [52.2, 45], [46.7, 48.9], [55.9, 45.6], [54.8, 52.2], [68.8, 45.4], [49.9, 35], [60.6, 34.6], [44.4, 54.8]); P('pots', [42.4, 45.2], [48.2, 52.9], [37.2, 34.7]);
P('signpost', [45.4, 57.4], [54.6, 45]); P('banner_red', [51.6, 34]); P('banner_blue', [59.1, 34.2]);
P('fence', [26, 57.4], [28, 57.4], [46.6, 59.6], [48.6, 59.6], [31, 36], [39.6, 32.6]); P('lowwall', [25, 49.2], [27, 49.2], [38, 51], [40, 51], [62, 54.2], [55, 56], [47.2, 55.6]);

// ---------- Alto da Guilda: porta norte, biblioteca e patio de treino ----------
P('wall', [34.2, 8.6], [38.2, 8.6], [42.2, 8.6], [53, 8.6], [57, 8.6], [61, 8.6]); P('gate_arch', [47.6, 8.8]); P('tower', [45, 9.1], [50.2, 9.1]); P('fence', [46.7, 9.6], [48.6, 9.6]); P('crates', [44.4, 10.8]); P('banner_blue', [43.4, 10.4], [51.8, 10.4]);
P('library', [39.6, 17]); P('bench', [36.4, 19.6], [43, 21.2]); P('planter', [35.6, 17.6], [43.7, 17.6]); P('lamp', [44.4, 17.8], [51.4, 14], [45.6, 24], [50, 21.4], [45.8, 12.6], [43.4, 28.8]);
P('dummy', [54.4, 14.8], [57, 14.4], [59.6, 14.8]); P('target', [61.6, 16.4], [62.4, 18.6]); P('weapon_rack', [53.6, 18.6]); P('hay', [60.4, 19]); P('fence', [53.4, 12.9], [55.4, 12.9], [57.4, 12.9], [59.4, 12.9], [54.6, 19.8], [56.6, 19.8]); P('banner_red', [52.4, 13.6], [61.6, 13.4]); P('barrels', [51.4, 19.2]);

// ---------- Jardins da Capela ----------
P('chapel', [27.4, 20]); P('flowerbed', [21.4, 23.2], [33.4, 23.2], [22.8, 27.6], [32, 28.6]); P('trellis', [27.5, 28]); P('bench', [23.8, 21.4], [31, 21.4], [25.2, 26.8], [35.6, 27.2]); P('lamp', [24.8, 24.4], [30.2, 24.2], [38.6, 24.4], [25.8, 31]); P('planter', [24.9, 20.8], [30, 20.8]); P('pond', [18.6, 31]); P('lowwall', [18, 20.6], [36.8, 21.8], [16, 25.6]); P('statue', [35, 20.4]);

// ---------- Ruinas Antigas ----------
P('ruin_tower', [84.4, 17.6]); P('ruin_wall', [77, 14.6], [90, 21], [81, 24.4]); P('ruin_arch', [73.4, 16.6], [87.6, 25.4]); P('ruin_column', [70, 15.2], [71.6, 21.2], [76, 21.6], [82.8, 21.6], [88.4, 17.2], [69, 24.6], [91.4, 25.6], [77.4, 26.6]); P('statue', [79.6, 18.2]);
P('rock_basalt_a', [67.6, 14.8], [92, 14.8]); P('rock_basalt_b', [70.6, 26.2], [85, 27.8]); P('rock_big', [78.6, 22.6], [90.6, 29.4], [67.2, 22.8]); P('rock_mid', [81.4, 14.4], [72.2, 19.6], [86.6, 21.4]); P('log', [70.8, 28.8]); P('signpost', [65.4, 20.6]);

// ---------- Moinho ----------
P('windmill', [17.4, 37.4]); P('crops', [22, 41.4], [22, 44], [15, 42.2]); P('fence', [20.6, 38.9], [22.6, 38.9], [14.2, 44.8], [19.6, 48.9], [23, 48.9]); P('sacks', [15, 38.8], [20, 38.2]); P('hay', [20.6, 36.4], [23.6, 36.8]); P('cart', [21.4, 47.4]); P('house_loft_c', [16.6, 54]); P('barrels', [13.6, 55]); P('firewood', [18.8, 58.4]); P('plant_sunflowers', [13.4, 51.2], [14.4, 57.6], [23.4, 52.6], [24.2, 40]); P('lamp', [16.2, 47.8], [22.4, 55.2], [20.2, 61.4]); P('signpost', [24.4, 48.2]); P('bench', [23.6, 58]);
// ponte e margem oeste
P('bridge', [9.4, 46.3]); P('bridge_rail', [9.4, 45.4], [9.4, 47.6]); P('ruin_column', [2, 44.4], [5.4, 44.2]); P('bench', [2.4, 48.2]); P('lamp', [5.2, 48.6], [13.8, 44]); P('rock_big', [4.4, 41.6], [3.4, 52]); P('log', [2.8, 56.6]);

// ---------- Mercado Grande ----------
P('warehouse', [82.2, 39.4]); P('house_row_b', [90, 39.6]); P('stall_red', [79, 44.8]); P('stall_blue', [83.6, 44.2]); P('stall_green', [88.2, 44.9]); P('market_tarp', [78.6, 51], [88.6, 51.4]); P('statue', [83.6, 49.6]);
P('house_tall', [75.6, 55.2]); P('house_turret', [90, 58.4]); P('crates', [86.6, 40.4], [76, 43.2], [91.4, 44.6]); P('barrels', [77.4, 40.8], [91.6, 51.6]); P('sacks', [76.4, 52], [91.4, 53]); P('cart', [79.6, 55]); P('pots', [87.4, 47.4], [78.2, 47.4]); P('planter', [80.6, 46.6], [86.6, 46.4], [81.4, 49.8], [86.4, 49.8]); P('lamp', [77, 45], [90.4, 48.8], [81.8, 53.8], [85.9, 57.6], [83, 62.8], [91.4, 45.2]); P('bench', [81.8, 51], [85.4, 51]); P('banner_red', [80.8, 42.6]); P('banner_blue', [85.6, 42.6]); P('signpost', [74.4, 44]);
P('lowwall', [94.4, 44.9], [94.4, 49.2]); P('crates', [94.4, 46.6]); P('barrels', [94.2, 48]); P('fence', [94, 47.4]);

// ---------- Cais do Rio ----------
P('pier', [15.2, 71], [15.2, 75.6], [11.4, 75.6]); P('boat', [13, 73], [10.6, 77.6], [11.4, 68.6]); P('fish_house', [21.8, 68.4]); P('warehouse', [27.6, 77.6]); P('net_rack', [18.6, 69.8], [21.8, 77.2], [25, 66.2]); P('crates', [18.8, 73.6], [24.2, 78.8]); P('barrels', [18.6, 77], [24.6, 71], [33, 78.6]); P('sacks', [20.2, 74.4]); P('lamp', [17.6, 72.6], [24.6, 74.2], [28, 71], [35.4, 65.4], [18, 78.4]); P('bench', [21.8, 71.4]); P('signpost', [30.4, 69.4]); P('log', [17.6, 81.4]); P('firewood', [25.6, 64.4]);

// ---------- Porta do Sul ----------
P('wall', [29.5, 80.6], [33.5, 80.6], [37.5, 80.6], [49.3, 80.6], [53.3, 80.6], [57.3, 80.6]); P('gate_arch', [43.4, 80.6]); P('tower', [40.6, 81], [46.2, 81]); P('stable', [36, 75.6]); P('hay', [32, 77.4], [40, 73.8]); P('cart', [36.6, 78]); P('fence', [32.4, 78.6], [38.8, 78.4]); P('weapon_rack', [48.6, 77.6]); P('crates', [39, 79]); P('barrels', [50.8, 78]); P('banner_red', [40.8, 77.6]); P('banner_blue', [46.2, 77.6]); P('lamp', [39.9, 71.6], [46, 72.6], [45.2, 66.4]); P('signpost', [45.8, 68.2]); P('bench', [48.6, 72.6]); P('house_cabin', [53, 77]); P('firewood', [56.6, 77.6]);

// ---------- Vila Baixa ----------
P('house_row', [66.4, 67.6]); P('house_loft', [74, 67.4]); P('inn_lantern', [87.4, 67.8]); P('house_loft_b', [65.8, 80.4]); P('house_cabin', [75, 80.4]); P('house_plank', [84, 80.8]); P('well', [78.8, 74.6]); P('clothesline', [70.6, 74.4], [81, 77.4], [61.6, 75]); P('crops', [70.6, 79.6], [90, 79.8]); P('fence', [61, 78.4], [63, 78.4], [69.4, 77], [71.4, 77], [88.8, 77.4], [90.8, 77.4]); P('lamp', [62.6, 71.8], [70.6, 68.6], [77.6, 67.8], [83.4, 72.4], [91.6, 72.6], [55, 68.4]); P('bench', [76.2, 73.4], [81.4, 74.4], [70.4, 72.6]); P('table', [83.4, 69], [91.4, 69.2]); P('pots', [62.6, 68], [71.2, 67.6]); P('planter', [77, 68.6], [82.4, 68.2]); P('sacks', [87.6, 81.4]); P('plant_sunflowers', [62.4, 80.8], [69, 81.4], [79.4, 80.4], [92.2, 81.6]); P('barrels', [79.8, 81.6]); P('hay', [92, 75.6]);

// ---------- vegetacao autoral ----------
P('tree_ancient', [43.8, 49.2], [71.2, 60.6]); P('tree_oak_b', [26.8, 41.8], [37.2, 62], [59.3, 52.6]); P('tree_oak_a', [30, 33.4], [64.7, 37.9], [71, 50.2], [26, 54.4]); P('tree_blossom', [38.8, 58.6], [62.6, 32.8], [55, 55]); P('tree_tall', [45, 42.4], [48.7, 32.8], [60, 42.2]); P('tree_lime', [38, 52.4], [42.2, 34], [47.7, 58.7], [71.4, 44.1]); P('tree_apple', [40, 36.6], [27.2, 35.8], [47, 61.8]); P('tree_small', [52.9, 43.7], [54.3, 58.4], [57.2, 35.9], [63.9, 55.6], [31.4, 53]); P('tree_sapling', [46.2, 37.6], [39.6, 49.6], [58.8, 56.6], [25.4, 51.4]); P('stall_red', [65.4, 48.2]); P('tree_autumn', [61.4, 62.8], [25.6, 62]); P('tree_pine', [40, 31.6], [68.5, 32.4], [71.2, 36.6], [26, 32]); P('tree_pine_small', [60.6, 37.6], [36.4, 31.4], [67.2, 61.6]);
P('stump', [40.6, 36.8], [68, 57.2]); P('log', [64.2, 62], [30.4, 36.9]); P('rock_big', [67.4, 37.8], [26.2, 59.4], [65.8, 61.2]); P('rock_mid', [36.2, 55.8], [28.2, 50.2], [44.6, 36.8], [70.4, 61.8]); P('plant_sunflowers', [28.6, 56.6], [32.4, 58.3], [50.6, 62.2], [37.4, 32.9]);
// arvores marcantes de cada bairro
P('tree_ancient', [66.4, 28.6], [14.8, 29.8], [57.6, 75.2]); P('tree_blossom', [20.4, 19.4], [35.4, 31.6], [31.6, 71.6], [73.6, 74.8], [92.6, 55]); P('tree_autumn', [69.4, 21.4], [90.8, 31.4], [48.4, 67.4], [94, 66]); P('tree_oak_b', [41.4, 26.8], [80.4, 31.2], [25.4, 35.4], [61, 59.4], [4.4, 61]); P('tree_oak_a', [22.8, 33], [64.2, 23.8], [86.4, 32.8], [87.8, 75.4], [72.4, 60.4], [36.4, 70.4], [3, 37]); P('tree_lime', [38.6, 28.6], [51.2, 26.6], [72, 51.6], [58.6, 72.8], [14, 61.8], [79, 63.6]); P('tree_apple', [13, 50.6], [24.2, 61.6], [62.4, 73.4], [80.6, 72.2], [94, 74]); P('tree_pine', [15.6, 14], [20, 14.4], [65.6, 11.6], [73.4, 11.6], [92.6, 11.6], [5, 18], [4, 28], [5.2, 70], [6.4, 80]); P('tree_pine_small', [87, 29.6], [70.6, 32.4], [17, 23], [5.4, 33.6], [22.6, 81.6]); P('tree_tall', [31.8, 14.2], [63.4, 29], [24.6, 13.6], [76.4, 62.6]); P('tree_small', [78, 58.6], [86.4, 53.8], [53.4, 73.2], [46.6, 28.6]); P('tree_sapling', [44.6, 22.4], [90, 73.4], [26.4, 74], [64.2, 76.6]);
P('bush_big', [24.2, 40.8], [72.6, 39.4], [62, 21.6]); P('stump', [60.4, 26.6], [15.6, 65.6]); P('rock_big', [13.6, 19.2], [6.2, 57.6]);

// ---------- NPCs ----------  dir: 0 S,1 SW,2 W,3 NW,4 N,5 NE,6 E,7 SE
const npcs = [
  n('npc_guard', 'Guarda Bram', 51.2, 40.4, 0, 0, '', 'A escada leva ao Salão da Guilda.', 'As ruínas ficam a nordeste. Cuidado com as pedras soltas.'), n('npc_guard', 'Guarda Ilse', 44.6, 60.4, 0, 0, '', 'A estrada do sul está aberta, viajante.', 'Cuidado: os Espinhaços atacam quem chega perto.'),
  n('npc_noble', 'Mestra Elowen', 54.8, 35, 0, 0, '', 'Bem-vindo a Solverde! Sou a mestra da Guilda dos Aventureiros.', 'Fale com os comerciantes da praça e prepare-se para partir.'),
  n('npc_merchant', 'Pípia', 44.6, 51.8, 0, 0, 'Frutas da estação', 'Frutinhas fresquinhas! Colhidas hoje cedo.'), n('npc_hunter', 'Tarin', 54.4, 50.4, 0, 0, 'Flechas & amuletos', 'Boa mira não se compra. Flecha boa, sim.'),
  n('npc_farmer', 'Dona Lume', 34.2, 49.2, 0, 0, 'Pães e queijos', 'O pão de mel acabou de sair do forno.'), n('npc_traveler', 'Kaleb', 65.4, 49, 0, 0, 'Raridades do sul', 'Atravessei três desertos para trazer isto.'),
  n('npc_smith', 'Ferreiro Dorn', 31.7, 44.6, 1, 0, 'Forja do Dorn', 'Aço bom canta quando apanha. Escute só!'), n('npc_mage', 'Sábia Nerith', 50, 55.3, 0, 0, 'Poções e ervas', 'A poção rosa cura. A verde... melhor não perguntar.'),
  n('npc_healer', 'Irmã Alba', 51.6, 46.6, 1, 0, '', 'Que a luz do sol e a sombra das folhas o protejam.'), n('npc_elder', 'Velho Otto', 36.4, 54, 2, 0, '', 'Venho todo dia ver os nenúfares. Eles também me conhecem.'),
  n('npc_kid', 'Nico', 47.5, 49.4, 3, 24, '', 'Quando eu crescer vou ter uma espada igual à sua!'), n('npc_kid', 'Bia', 40.2, 54.6, 2, 70, '', 'O arco de flores é a entrada do jardim secreto!'),
  n('npc_traveler', 'Rurik', 38.6, 46.8, 6, 50, 'Compro cogumelos', 'Pago bem por cogumelos do bosque.'), n('npc_hunter', 'Sylwen', 60.8, 46.4, 2, 70, 'Grupo p/ os campos', 'Falta um espadachim no nosso grupo.'),
  n('npc_mage', 'Orvan', 64, 36.4, 7, 40, '', 'Estas colunas já eram ruínas quando a vila nasceu.'), n('npc_healer', 'Mirela', 58.4, 46.2, 0, 0, 'Flores da Mirela', 'Leve uma flor. Combina com aventura.'),
  n('npc_merchant', 'Lís', 41.4, 46, 1, 0, '', 'A taverna tem a melhor sopa da região.'), n('npc_farmer', 'Greta', 62, 58.4, 6, 60, '', 'O poço é fundo, mas a água é doce.'), n('npc_noble', 'Dama Coralie', 33.8, 56.8, 4, 0, '', 'Este jardim é o melhor segredo de Solverde.'),
  n('npc_elder', 'Mestre Faro', 60.6, 50.6, 0, 50, '', 'Paciência também é um atributo.'), n('npc_traveler', 'Joaquim', 42.8, 57.6, 5, 50, '', 'Acabei de chegar. Que vila viva!'), n('npc_farmer', 'Tina', 36.2, 34.9, 0, 30, '', 'Daqui de cima dá para ver a praça inteira.'),
  // moradores dos bairros novos
  n('npc_guard', 'Guarda Breno', 47.6, 11.4, 0, 0, '', 'A porta do norte está fechada. A estrada leva à Serra Clararrio.', 'Quando a passagem abrir, vá preparado: lá as feras são outras.'), n('npc_mage', 'Arquivista Selma', 41.8, 19, 1, 0, '', 'Bem-vindo à biblioteca. Silêncio, os livros estão descansando.', 'Muitos volumes falam das ruínas a leste. Nenhum concorda com o outro.'),
  n('npc_guard', 'Instrutor Ulric', 48.6, 48.1, 7, 0, 'Instrutor de classes', 'Golpe bom começa nos pés.'), n('npc_kid', 'Caio', 59.4, 17.4, 5, 40, '', 'O instrutor Ulric desceu para a praça. Agora o pátio é meu!', 'Um dia eu acerto o meio do alvo. Hoje acertei a cerca.'),
  n('npc_healer', 'Irmã Celeste', 28.8, 22, 1, 0, '', 'A capela fica aberta do primeiro ao último sino.', 'Descanse no jardim antes de seguir viagem.'), n('npc_farmer', 'Jardineira Flora', 25.6, 25.4, 2, 50, '', 'Estes canteiros florescem em todas as estações. Segredo de família!'),
  n('npc_hunter', 'Ciro', 77.4, 20, 6, 60, '', 'Esta torre já foi um farol, muito antes de o rio mudar de curso.', 'Repare na estátua: a lanterna dela nunca apaga.'), n('npc_farmer', 'Moleira Benta', 19, 39.4, 0, 0, '', 'Vento bom, farinha boa. É só isso que eu peço.'), n('npc_farmer', 'Iara', 19.6, 45, 6, 0, '', 'As abóboras deste ano estão maiores que o Nico!'),
  n('npc_elder', 'Peregrino Amon', 4.2, 47, 6, 0, '', 'A ponte é velha, mas aguenta. Como eu.', 'Além destas árvores, a estrada do oeste se perde.'), n('npc_hunter', 'Pescador Zeca', 14.4, 75.9, 2, 0, '', 'Shhh... você vai espantar os peixes.'), n('npc_traveler', 'Barqueiro Nélio', 19.8, 72.6, 2, 0, '', 'Meus barcos descem o rio quando a água sobe. Hoje, não.'),
  n('npc_smith', 'Capataz Rufo', 84.2, 41, 1, 0, '', 'Caixa pesada embaixo, caixa leve em cima. Parece fácil, né?'), n('npc_merchant', 'Talita', 83.6, 45.4, 0, 0, '', 'O Mercado Grande acabou de abrir! Ainda estou arrumando a banca.'), n('npc_traveler', 'Amaro', 87, 48.4, 2, 50, '', 'Venho de longe só para ver este mercado.'),
  n('npc_guard', 'Guarda Ivo', 92.6, 47.2, 2, 0, '', 'A estrada do leste está interditada. Volte outro dia.'), n('npc_farmer', 'Dora, a cavalariça', 37.6, 76.8, 1, 0, '', 'As baias estão limpas. Só faltam os cavalos!'), n('npc_elder', 'Vovô Tião', 72.6, 69.4, 0, 0, '', 'Na Vila Baixa todo mundo se conhece. Agora conheço você também.'),
  n('npc_kid', 'Lulu', 68.2, 73.4, 6, 70, '', 'Pega-pega! Está com você!'), n('npc_noble', 'Dalva', 86.6, 69.4, 0, 0, '', 'A Taverna da Lanterna só fecha quando o último hóspede dorme.'),
];
// chegou depois: nao entra em keep para nao mudar o plantio de toda a cidade
const lira = n('npc_hunter', 'Caçadora Lira', 47.4, 75.2, 1, 0, 'Mestra do arco', 'Quem olha primeiro atira primeiro.');

solid(); keep(npcs); keep(objects.filter(o => /^(house|shop|inn|guild|chapel|library|windmill|warehouse|stable|fish|stall|market|crops|ruin_tower|well)/.test(o.id)));
keep([at(6, 46.6), at(12.6, 46.6), at(47.6, 9), at(15, 73), at(43.4, 80.4)]);

const rim = (x, y) => y < 6.8 * T || x < 1.8 * T || x > (W - 1.8) * T || y > (H - 1.2) * T;
for (let k = 0; k < 2600; k++) { const x = R() * W * T, y = (2.4 + R() * (H - 2.4)) * T; if ((rim(x, y) || (x > 13 * T && x < 23 * T && y < 13 * T)) && ok(x, y, 20, 74)) plant(['tree_oak_a', 'tree_pine', 'tree_oak_b', 'tree_tall', 'tree_lime', 'tree_pine_small', 'tree_oak_a'][(R() * 7) | 0], x, y); }
sow(['tree_oak_a', 'tree_lime', 'tree_small', 'tree_oak_b', 'tree_tall', 'tree_apple', 'tree_pine_small', 'tree_sapling'], 70, 22, 105, .46);
sow(['bush_a', 'bush_big', 'bush_lime', 'bush_red', 'bush_white', 'bush_blue'], 170, 16, 52, .35); sow(['rock_small'], 46, 8, 40);
sow(['plant_flowers_pink', 'plant_flowers_red', 'plant_flowers_violet', 'plant_flowers_gold'], 290, 9, 24, .42); sow(['plant_fern_a', 'plant_fern_b'], 210, 9, 27, .4); sow(['plant_grass_a', 'plant_grass_b'], 480, 8, 19, .3); sow(['plant_mushrooms'], 26, 6, 24);

const spawn = at(47.4, 48.3);
const exits = [{ ...rect(40.9, 82.5, 5, 1.3), to: 'Campos_do_Sul', label: 'Campos do Sul', toX: 50 * T, toY: 4.6 * T, toDir: 0 }];
const city = finish({ id: 'solverde', name: 'Solverde', scene: 'Solverde_City', spawn, npcs: [...npcs, lira], exits, edge: (x, y, w, h) => x < 1 || y < 13 || x >= w - 1 || y >= h - 1 });
// dados embutidos: o preview abre com duplo clique, sem servidor
const j = q => fs.readFileSync(path.join(ART, q), 'utf8');
fs.writeFileSync(path.join(ROOT, 'Preview', 'data.js'), `window.CITY=${JSON.stringify(city)};\nwindow.OBJECTS=${JSON.stringify(JSON.parse(j('objects.json')).objects)};\nwindow.CHARS=${JSON.stringify(JSON.parse(j('characters.json')).characters)};\n`);
