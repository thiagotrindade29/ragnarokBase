// Mapa "Campos do Sul": primeiro campo, ligado a estrada sul da cidade -> Assets/Resources/Maps/campos_do_sul.json
import { T, way, blob, any, n, at, rect, createMap } from './mapkit.mjs';
const W = 48, H = 44;
const street = any(way(1.3, [19, -2], [19, 3.6]), blob(19, 4, 2.6, 1.4));
const paved = any(blob(38, 34, 4.6, 2.8, 9), blob(33.2, 36.6, 1.8, 1.2, 4));
const earth = any(way(1.3, [19, 3], [19.6, 8], [22.6, 13.6], [21.4, 20], [26, 26.4], [32, 30], [36, 33]), way(.85, [21.6, 19], [15.4, 20.6], [11.6, 24]), way(.8, [22.6, 13], [28, 12], [33, 12.6]), blob(36.4, 12.6, 4.8, 2.6, 5),
  way(1.05, [26.6, 26.8], [26, 31], [23, 35]), blob(21.4, 36.8, 4.2, 2.4, 6));
const { R, P, solid, ok, sow, plant, finish } = createMap({ W, H, seed: 311, street, paved, earth });

// entrada
P('lamp', [16.4, 5.2], [21.8, 3.6]); P('signpost', [21.6, 6.8]); P('lowwall', [14, 4.4], [24.4, 4.2]); P('bench', [14.8, 7.2]);
// roca abandonada
P('fence', [32.4, 9.6], [34.4, 9.6], [36.4, 9.6], [40.4, 10.2], [41.6, 15.6], [39.6, 15.8], [33.4, 16]); P('cart', [38.6, 12.8]); P('sacks', [35, 11.4]); P('firewood', [41.6, 12]); P('plant_sunflowers', [32.6, 11], [34, 14.8], [36.2, 15.2], [38, 10.8], [42.6, 14.2]);
// lago
P('pond', [8.8, 28.4]); P('log', [13.4, 26.2]); P('stump', [4.8, 24]); P('rock_big', [3.8, 30.6], [13.6, 31.4]); P('rock_mid', [12.6, 23], [6.4, 32.2]);
// ruinas
P('ruin_arch', [38.2, 31.8]); P('ruin_column', [34.2, 32.6], [42.4, 33], [41.8, 36.8], [34.8, 37.6]); P('rock_big', [43.6, 29.4], [30.6, 34.6]); P('rock_mid', [36.4, 37.8], [28.8, 31.4]); P('log', [31.4, 39.4]);
// pedreira de basalto e afloramentos em volta das ruinas: territorio dos Basatus
P('rock_basalt_a', [17.6, 34.8], [28, 35.8], [32.4, 25.6]); P('rock_basalt_b', [21.4, 33.8], [28.8, 33.4], [37.4, 28.2], [41.4, 40], [18.2, 39.8]);
// arvores de referencia
P('tree_ancient', [27.6, 21.4]); P('tree_oak_a', [12.4, 13.8], [29.6, 7.4], [44, 22]); P('tree_oak_b', [6.4, 16.6], [20.4, 32.6]); P('tree_blossom', [16, 28.6], [44.2, 8.4]); P('tree_lime', [10, 9.6], [33.4, 23.2]); P('tree_apple', [27, 16.4], [15.4, 37]); P('tree_autumn', [40.2, 26.6], [25.2, 38.8], [44.6, 39]); P('tree_small', [25.4, 9.4], [17.4, 16.2]); P('tree_sapling', [15.6, 11.4], [30.2, 18.4], [23.8, 30.2], [38.8, 20.4]); P('tree_pine', [6.8, 38.4], [10.6, 41]); P('tree_pine_small', [4.4, 35.4], [13, 40.2]);
solid();

for (let k = 0; k < 900; k++) { const x = R() * W * T, y = (2.4 + R() * (H - 2.4)) * T, rim = y < 4.6 * T || x < 3 * T || x > (W - 3) * T || y > (H - 1.6) * T; if (rim && Math.abs(x / T - 19) > 3.4 && ok(x, y, 20, 66)) plant(['tree_oak_a', 'tree_pine', 'tree_oak_b', 'tree_tall', 'tree_lime', 'tree_pine_small'][(R() * 6) | 0], x, y); }
sow(['bush_a', 'bush_big', 'bush_lime', 'bush_red', 'bush_white', 'bush_blue'], 34, 16, 70, .45); sow(['rock_small'], 18, 8, 60);
sow(['plant_flowers_pink', 'plant_flowers_red', 'plant_flowers_violet', 'plant_flowers_gold'], 130, 9, 24, .5); sow(['plant_fern_a', 'plant_fern_b'], 60, 9, 30, .42); sow(['plant_grass_a', 'plant_grass_b'], 240, 8, 20, .3); sow(['plant_mushrooms'], 16, 6, 30);

const npcs = [n('npc_hunter', 'Batedora Yara', 23, 6.4, 1, 0, '', 'Brotolhos e Musgorras só brigam se você começar.', 'Os Espinhaços das ruínas atacam sem aviso. Vá descansado!', 'Os Basatús guardam as pedras de basalto. Só chegue perto a partir do nível 6!', 'Os Ramaltos dos pinheiros são mansos, mas a chifrada derruba até veterano. Deixe para o nível 9!')];
const zone = (id, monster, x, y, w, h, max) => ({ id, monster, ...rect(x, y, w, h), max });
const zones = [zone('campina', 'mob_brotolho', 4, 9, 16, 11, 4), zone('roca', 'mob_brotolho', 27, 9, 17, 10, 5), zone('lago', 'mob_musgorra', 3, 21, 15, 14, 4), zone('ruinas', 'mob_espinhaco', 29, 28, 16, 12, 4),
  // um Basatu por territorio, longe da saida e dos outros
  zone('pedreira', 'mob_basatu', 18.5, 35.5, 4, 3, 1), zone('pedreira_leste', 'mob_basatu', 24.5, 32.5, 3, 3, 1), zone('rochas_norte', 'mob_basatu', 33.5, 24.5, 4, 2.6, 1), zone('rochas_sul', 'mob_basatu', 37, 40.4, 4, 1.9, 1),
  // Ramaltos: pinheiros do sudoeste e clareira do leste, ate a Serra Clararrio existir
  zone('pinheiros', 'mob_ramalto', 4, 36.3, 11.5, 5, 2), zone('clareira', 'mob_ramalto', 39, 20.2, 6.4, 6.6, 1)];
const exits = [{ ...rect(16.5, 1.4, 5, 1.2), to: 'Solverde_City', label: 'Solverde', toX: 43.4 * T, toY: 81.2 * T, toDir: 4 }];
finish({ id: 'campos_do_sul', name: 'Campos do Sul', scene: 'Campos_do_Sul', spawn: at(19, 4.6), npcs, zones, exits, edge: (x, y, w, h) => x < 2 || x >= w - 2 || y >= h - 2 || y < 3 || (y < 7 && (x < 28 || x > 50)) });
