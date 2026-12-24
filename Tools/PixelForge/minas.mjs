// Mapa "Minas de Solverde": caverna sob a pedreira dos Campos do Sul -> Maps/minas_de_solverde.json e Sprites/Maps/minas_chao.png
// O perigo cresce do norte para o leste: acampamento, tuneis de cristal, galeria dos trilhos, salao da escavacao, camara selada e a arena do Kargath.
// O chao e as paredes sao uma pintura so, feita aqui pixel a pixel; o contorno pintado e a colisao saem da mesma conta. Nada passa por tras de parede.
import path from 'node:path';
import { Img, P, ART, noise, hash, tone, clamp } from './core.mjs';
import { T, n, at, rect, seg, createMap } from './mapkit.mjs';
const { abs, min, max, hypot, floor, round, sin } = Math, W = 110, H = 96, w = W * T, h = H * T;

// ---------- planta: distancia ate a parede em tiles, negativa dentro da caverna ----------
const ROOMS = [ // x, y, meia largura, meia altura
  [40, 10, 8, 4.6], // acampamento
  [17, 9, 7, 4.2], [8.6, 23, 5.6, 5.4], [27, 20.6, 6.6, 3.8], [65, 9.6, 7, 4.2], [57, 21, 6, 3.6], [77, 18.4, 5.6, 4.2], // tuneis de cristal
  [40, 35.4, 11.4, 6], [19.6, 38, 7.6, 5], [7, 50, 4.6, 4], [27, 55, 10, 6.4], [49, 52, 7.6, 5.4], // galeria dos trilhos e Fenda Esquecida
  [38, 78, 15.6, 9.4], [15, 76, 8, 6.4], [66, 76, 13, 9.8], // salao da escavacao
  [71, 41, 9.6, 6], [90, 33, 10.4, 7.6], [92, 47, 8, 4.4], // camara selada
  [96, 76.4, 10.6, 9.6]]; // camara do nucleo
const PATHS = [ // meia largura e pontos
  [1.8, [40, 10], [28, 8], [17, 9], [9, 14], [8.6, 23]], [1.7, [8.6, 23], [17, 27], [27, 20.6], [33, 25.6], [40, 21]], [1.8, [40, 10], [46.6, 16], [40, 21], [40, 35]],
  [1.8, [40, 10], [53, 7.6], [65, 9.6], [75, 9], [77, 18.4]], [1.6, [77, 18.4], [67, 23.6], [57, 21], [48, 25], [40, 21]], [1.6, [17, 9], [21, 14.6], [27, 20.6]],
  [2.2, [40, 35.4], [28, 34], [19.6, 38]], [1.7, [19.6, 38], [10, 41], [7, 50]], [2.1, [19.6, 38], [20, 47], [27, 55]], [2.2, [40, 35.4], [45, 44], [49, 52]], [2.1, [27, 55], [38, 58], [49, 52]], [1.8, [8.6, 23], [7, 32], [19.6, 38]],
  [2.2, [27, 55], [22, 65], [15, 76]], [2.2, [49, 52], [51, 62], [43, 72]], [2.4, [15, 76], [26, 80], [38, 78]], [2.6, [38, 78], [54, 79], [66, 76]],
  [2, [49, 52], [60, 47], [71, 41]], [2, [66, 76], [70, 62], [68, 52], [71, 41]], [1.9, [77, 18.4], [81, 26], [90, 33]], [2.2, [71, 41], [80, 38], [90, 33], [92, 47]],
  [2.2, [92, 47], [97, 55], [96, 68]]];
const plan = (x, y) => { let d = 99; for (const [a, b, p, q] of ROOMS) d = min(d, (hypot((x - a) / p, (y - b) / q) - 1.2) * min(p, q)); for (const [r, ...p] of PATHS) for (let i = 1; i < p.length; i++) d = min(d, seg(x, y, p[i - 1], p[i]) - r - .45); return d + (noise(x / 3.4, y / 2.8, 41) - .5) * 1.5 + (noise(x / 1.3, y / 1.1, 42) - .5) * .5; };
// fendas escuras: so existem dentro da caverna; as pontes devolvem a passagem
const CRACKS = [[1.3, [27, 31.2], [34, 31.6], [44, 30.4], [54, 32]], [1.3, [13, 52], [20, 57], [25, 61], [35, 62.6]], [1.2, [60.4, 40], [59.4, 47], [61, 54]], [1.9, [84, 60.6], [92, 61.4], [98, 59.8], [108, 61.6]], [1.1, [28, 71], [33, 73], [35, 70]], [1.2, [84.6, 28], [88, 30.6], [93, 27.6]]];
const crack = (x, y) => { let d = 99; for (const [r, ...p] of CRACKS) for (let i = 1; i < p.length; i++) d = min(d, seg(x, y, p[i - 1], p[i]) - r); return d + (noise(x / 1.9, y / 1.6, 43) - .5) * 1.1; };
const BRIDGES = [[37.9, 28.6, 42.1, 33.4, 'wood'], [21.6, 57.6, 25.2, 64, 'wood'], [57.2, 45.2, 62.8, 48.8, 'wood', true], [94.2, 57.4, 99.8, 64.4, 'iron']]; // de norte a sul; true = de oeste a leste
const deck = (x, y) => BRIDGES.find(b => x > b[0] && x < b[2] && y > b[1] && y < b[3]);

// grade fina com interpolacao: a conta completa em cada pixel seria lenta
const S = 4, gw = w / S + 2, gh = h / S + 2, grid = f => { const g = new Float32Array(gw * gh); for (let y = 0; y < gh; y++) for (let x = 0; x < gw; x++) g[y * gw + x] = f(x * S / T, y * S / T); return (px, py) => { const X = px / S, Y = py / S, i = X | 0, j = Y | 0, u = X - i, v = Y - j, k = j * gw + i; return (g[k] * (1 - u) + g[k + 1] * u) * (1 - v) + (g[k + gw] * (1 - u) + g[k + gw + 1] * u) * v; }; };
const wall = grid(plan), gap = grid(crack), inside = (px, py) => wall(px, py) < 0, falls = (px, py) => gap(px, py) < 0 && !deck(px / T, py / T);

// ---------- pintura ----------
const im = new Img(w, h), kind = new Uint8Array(w * h), side = new Uint8Array(w * h).fill(255); // kind: 0 rocha, 1 chao, 2 fenda; side: pixels ate o chao mais proximo
for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) if (inside(x, y) || deck(x / T, y / T)) { kind[y * w + x] = falls(x, y) ? 2 : 1; side[y * w + x] = 0; }
for (let y = 1; y < h; y++) for (let x = 1; x < w; x++) { const i = y * w + x; side[i] = min(side[i], side[i - 1] + 1, side[i - w] + 1); }
for (let y = h - 2; y >= 0; y--) for (let x = w - 2; x >= 0; x--) { const i = y * w + x; side[i] = min(side[i], side[i + 1] + 1, side[i + w] + 1); }
// piso de cada setor: [paleta, tom, x, y, alcance]
const SOIL = [[P.dirt, 1.5, 40, 10, 9], [P.slateB, 2.5, 17, 12, 16], [P.slateB, 2.5, 66, 14, 17], [P.sett, 2.3, 34, 46, 24], [P.flag, 2, 46, 78, 34], [P.black, 3.6, 82, 40, 17], [P.brick, 1.3, 96, 77, 13]];
const soil = (x, y) => { const X = x / T, Y = y / T, j = (noise(X / 1.6, Y / 1.4, 51) - .5) * .5 + (noise(X * 2.2, Y * 2.2, 52) - .5) * .2; let b = 99, s; for (const q of SOIL) { const d = hypot(X - q[2], Y - q[3]) / q[4] + j * (1 + (q[4] % 3) * .3) + (hash(x >> 1, y >> 1, q[4]) - .5) * .11; if (d < b) { b = d; s = q; } } return s; };
const FACE = 54;
let MOUTH = 0; for (let y = 1; y < 12 * T && !MOUTH; y++) if (inside(40 * T, y)) MOUTH = y; // pe da parede na saida
for (let x = 0; x < w; x++) { let down = 999, up = 0, depth = 0; const col = new Uint16Array(h);
  for (let y = h - 1; y >= 0; y--) { down = kind[y * w + x] ? 0 : down + 1; col[y] = min(down, 999); }
  for (let y = 0; y < h; y++) {
    const i = y * w + x, k = kind[i], X = x / T, Y = y / T;
    if (!k) { up = 0; depth = 0;
      const tall = FACE + (noise(x / 17, y / 60, 61) - .5) * 14, d = col[y];
      if (d <= tall) { // parede de frente: blocos lascados, com veios e umidade
        const ledge = noise(x / 13, d / 7, 62), slit = noise(x / 5, d / 19, 63), edge = tall - d, vein = abs(noise(x / 21, d / 15, 64) - .5) < .02 && noise(x / 60, y / 60, 65) > .5;
        let t = 2.9 + (ledge > .6 ? .9 : ledge < .34 ? -.8 : 0) + (slit < .2 ? -1.3 : slit > .8 ? .5 : 0) - (d < 5 ? 1.3 : d < 10 ? .6 : 0) - d / tall * .1; if (edge < 2) t = 5.4; else if (edge < 4) t += 1.1; else if (edge < 7) t -= .5;
        im.set(x, y, vein ? tone(P.glass, 3 + hash(x, y, 3)) : tone(P.slateB, t)); continue; }
      const s = side[i], v = noise(x / 11, y / 9, 66) * .7 + noise(x / 4, y / 4, 67) * .3; // topo da rocha: some no escuro longe do chao
      im.set(x, y, s < 3 ? tone(P.slateB, 2.6 - s * .4) : s < 26 + v * 26 ? tone(P.slateB, .5 + (v > .6 ? .5 : 0)) : hash(x >> 1, y >> 1, 9) > .994 ? [30, 34, 62] : [17, 17, 36]); continue; }
    if (k === 2) { up = 0; depth++; // fenda: a borda do norte mostra a parede que desce
      const rough = noise(x / 6, depth / 11, 71), t = 2.6 - depth / 13 + (rough > .6 ? .7 : rough < .35 ? -.6 : 0); im.set(x, y, depth < 2 ? tone(P.slateB, .6) : t > .1 ? tone(P.slateB, t) : [11, 10, 26]); continue; }
    depth = 0; up++; const [ramp, base] = soil(x, y), v = noise(x / 19, y / 13, 81) * .6 + noise(x / 5.4, y / 4.2, 82) * .4, g = hash(x >> 1, y, 83), f = -wall(x, y) * T;
    let t = base + (v > .62 ? .9 : v < .33 ? -.7 : 0) + (g > .97 ? .9 : g < .03 ? -.8 : 0) - (abs(noise(x / 26, y / 20, 84) - .5) < .011 ? 1 : 0); // manchas, graos e rachaduras
    if (kind[max(0, i - 7 * w)] === 0 && !deck(X, Y)) t -= 1; else if (kind[max(0, i - 13 * w)] === 0 && (x + y) % 2) t -= .8; if (f < 4 && f > 0) t -= .8; // sombra ao pe da parede
    if (kind[min(h - 1, y + 2) * w + x] === 2) t += 1.7; // beira da fenda
    im.set(x, y, tone(ramp, max(.6, t)));
  } }
const floor_ = (x, y) => x >= 0 && y >= 0 && x < w && y < h && kind[(y | 0) * w + (x | 0)] === 1;
const box_ = (x0, y0, x1, y1, f) => { for (let y = max(0, y0 | 0); y < min(h, y1); y++) for (let x = max(0, x0 | 0); x < min(w, x1); x++) f(x, y); };
// pedrinhas espalhadas
for (let k = 0; k < 5200; k++) { const x = hash(k, 1, 91) * w, y = hash(k, 2, 91) * h, r = 1 + hash(k, 3, 91) * 2.4; if (!floor_(x, y - 3) || !floor_(x, y + 3) || deck(x / T, y / T)) continue; const ramp = hash(k, 4, 91) > .5 ? P.slate : soil(x, y)[0]; box_(x - 5, y - 4, x + 6, y + 5, (a, b) => { const d = hypot((a - x) / 1.3, b - y); if (d < r) im.set(a, b, tone(ramp, d > r - 1 ? ((a - x) + (b - y) > 0 ? 1 : 4) : 3.4)); else if (d < r + 1 && b > y) im.set(a, b, tone(P.black, 1)); }); }
// pocas: agua limpa nos tuneis e lodo toxico na galeria. So enfeite, da para pisar
const pool = (cx, cy, rx, ry, ramp) => box_((cx - rx - 1) * T, (cy - ry - 1) * T, (cx + rx + 1) * T, (cy + ry + 1) * T, (x, y) => { if (!floor_(x, y) || !floor_(x, y - 9) || !floor_(x, y + 6)) return; const X = x / T, Y = y / T, d = hypot((X - cx) / rx, (Y - cy) / ry) + (noise(X * 1.7, Y * 2, 95) - .5) * .7; if (d > 1) return; const v = noise(x / 13, y / 5, 96), e = (1 - d) * min(rx, ry) * T; im.set(x, y, tone(ramp, e < 1.6 ? 1 : e < 3.4 ? 5 : ramp === P.green && hash(x >> 2, y >> 2, 97) > .965 ? 5.6 : 2.3 + (v > .66 ? 1.6 : v < .3 ? -.7 : 0))); });
[[12.6, 11.4, 1.7, .9], [7.4, 25.8, 2, 1.1], [29.4, 22.4, 1.9, .9], [68.4, 11.6, 2, 1], [55.2, 22.6, 1.6, .8], [79, 20.4, 1.6, 1], [87, 37, 2.2, 1.1], [94.4, 48.6, 1.8, .9]].forEach(q => pool(...q, P.water));
[[33, 38.2, 2.2, 1.2], [47.4, 33.4, 1.7, 1], [16.6, 40.4, 1.9, 1], [6, 51.4, 1.8, 1], [31.4, 52, 2.3, 1.2], [52.6, 54.6, 1.8, 1]].forEach(q => pool(...q, P.green));
// trilhos: dormentes e duas barras ao longo de uma linha; faltam pedacos
const rails = (...p) => { let run = 0; for (let q = 1; q < p.length; q++) { const [ax, ay] = p[q - 1].map(v => v * T), [bx, by] = p[q].map(v => v * T), L = hypot(bx - ax, by - ay), ux = (bx - ax) / L, uy = (by - ay) / L, s0 = run; run += L;
  box_(min(ax, bx) - 18, min(ay, by) - 18, max(ax, bx) + 18, max(ay, by) + 18, (x, y) => { if (!floor_(x, y)) return; const s = (x - ax) * ux + (y - ay) * uy, d = (x - ax) * -uy + (y - ay) * ux, a = abs(d), S0 = s0 + s; if (s < (q === 1 ? 0 : -3) || s > L + (q === p.length - 1 ? 0 : 3) || a > 15) return;
    const tie = floor(S0 / 14), on = S0 - tie * 14, lost = noise(S0 / 40, q, 101) > .78; if (a > 7.4 && a < 10.6 && !lost) { im.set(x, y, a < 8.4 ? tone(P.iron, 1) : a < 9.6 ? tone(P.iron, d < 0 ? 5 : 4) : tone(P.orange, 1.4)); return; }
    if (on < 6 && a < 13.6 + hash(tie, 1, 102) * 1.6 && hash(tie, 2, 102) > .12) im.set(x, y, tone(P.woodDark, on < 1 ? 4.4 : on > 5 ? .8 : 2.6 + (hash(floor(a / 3), tie, 103) - .5))); else if (a < 14 && hash(x >> 1, y >> 1, 104) > .9) im.set(x, y, tone(P.slate, 2.4)); }); } };
rails([40, 13], [44.6, 16.4], [40, 21], [40, 27.4]); rails([40, 32.4], [40, 36], [30, 35], [20, 38.6]); rails([40, 36], [45, 44], [49, 52], [38, 57.6], [26, 54.6]); rails([49, 52], [51, 62], [43, 73], [38, 78]); rails([53, 78.6], [66, 76.6], [73, 74]);
// pontes: tabuas ou chapas com rebites, e o corrimao
for (const [x0, y0, x1, y1, stuff, across] of BRIDGES) { const [a, b, c, d] = across ? [y0 * T, x0 * T, y1 * T, x1 * T] : [x0 * T, y0 * T, x1 * T, y1 * T]; box_(x0 * T, y0 * T, x1 * T, y1 * T, (px, py) => { const [x, y] = across ? [py, px] : [px, py], im_ = { set: (q, r, s) => across ? im.set(r, q, s) : im.set(q, r, s) }; const u = min(x - a, c - 1 - x), r = floor((y - b) / 7), l = (y - b) % 7, wood = stuff === 'wood';
    if (u < 7) { im_.set(x, y, u < 1 || u > 5.6 ? tone(P.black, .4) : (y - b) % 28 < 6 ? tone(wood ? P.wood : P.iron, u < 3 ? 5 : 3.6) : tone(wood ? P.wood : P.iron, u < 2.4 ? 4.2 : 2.6)); return; }
    if (wood) im_.set(x, y, tone(P.wood, l < 1 ? .4 : l < 2 ? 4.4 : 3 + (hash(r, 1, 111) - .5) * 1.3 + (hash(x >> 2, r, 112) > .82 ? -.7 : 0))); else { const m = (y - b) % 21, o = (x - a) % 24; im_.set(x, y, tone(P.iron, m < 1 || o < 1 ? .6 : m < 2.4 ? 4.6 : hypot(m - 5, o - 5) < 1.6 || hypot(m - 17, o - 20) < 1.6 ? 5 : 2.4 + ((x + y) % 6 < 1 ? .8 : 0) - (noise(x / 9, y / 9, 113) > .68 ? .7 : 0))); }
  }); box_(x0 * T, y1 * T, x1 * T, y1 * T + 5, (x, y) => { if (kind[y * w + x] === 1) im.set(x, y, tone(P.black, 1)); }); }
// saida para a pedreira: vao escorado com a luz do dia entrando
box_(37.6 * T, 0, 42.4 * T, 9 * T, (x, y) => { const cx = 40 * T, a = abs(x - cx), foot = MOUTH; if (y > foot - 50 && y <= foot && a < 48) { const v = (foot - y) / 50; if (a > 38 || v > .84) im.set(x, y, tone(P.wood, a > 46.6 || a < 39.4 && v < .84 || v > .97 ? .6 : 3 + (hash(a > 38 && v < .84 ? x : 3, a > 38 && v < .84 ? 3 : y, 7) - .5) * 1.6)); else im.set(x, y, tone(P.glow, 6 - a / 30 + (hash(x >> 1, y >> 1, 8) > .8 ? -.6 : 0) - (v > .7 ? 1 : 0))); return; }
  if (y > foot && floor_(x, y)) { const r = (y - foot) / 56; if (a < 38 + (y - foot) * .3 && r < 1 && ((x + y) % 2 || r < .4) && hash(x >> 1, y >> 1, 9) > r) { const c = im.get(x, y); im.set(x, y, [c[0] + 46 * (1 - r), c[1] + 40 * (1 - r), c[2] + 18 * (1 - r)]); } } });
// arena: circulo de ferro cravado no piso, com o fosso apagado no centro
box_(84 * T, 66 * T, 108 * T, 88 * T, (x, y) => { if (!floor_(x, y)) return; const u = x / T - 96, v = (y / T - 76.6) / .8, r = hypot(u, v), a = Math.atan2(v, u) * 180 / Math.PI + 360; for (const [R, g] of [[7.2, .2], [3.2, .15]]) if (abs(r - R) < g) { im.set(x, y, abs(r - R) > g - .05 ? tone(P.black, .6) : (a % 15) < 1.4 ? tone(P.orange, 4) : tone(P.iron, 2.6 - (r - R) * 5)); return; } if (r > 3.3 && r < 7.1 && min(a % 45, 45 - a % 45) * r < 3.4) im.set(x, y, tone(P.iron, 1.8 + (hash(x, y, 3) > .8 ? .8 : 0))); if (r < 2.9 && abs(noise(x / 9, y / 8, 121) - .5) < .035) im.set(x, y, tone(P.orange, 3 + hash(x, y, 4) * 2)); });
im.save(path.join(ART, 'Maps', 'minas_chao.png'));

// ---------- colisao, objetos e monstros ----------
const { P: put, objects, solid, keep, fill, finish } = createMap({ W, H, seed: 97, street: () => true, paved: () => false, earth: () => false });
for (let y = 0; y < H * 2; y++) for (let x = 0; x < W * 2; x++) { const X = x * 16 + 8, Y = y * 16 + 8, b = deck(X / T, Y / T); if (b) { if ((b[5] ? min(Y / T - b[1], b[3] - Y / T) : min(X / T - b[0], b[2] - X / T)) < .3) fill(x, y, 2); } else if (wall(X, Y) > -.12) fill(x, y, 1); else if (gap(X, Y) < .1) fill(x, y, 2); }
// acampamento
put('campfire', [40.4, 9.6]); put('mine_tent', [35.6, 9.4]); put('storage_chest', [44.4, 8.2]); put('crates', [46.4, 10.4]); put('barrels', [33.4, 11.6]); put('log', [38, 11.8]); put('mine_post', [36.8, 6.8], [43.6, 13.4]); put('sacks', [47, 8.4]); put('mine_cart', [43.4, 15.4]);
// tuneis de cristal
put('crystal_blue_a', [12.6, 7.6], [21.8, 10.8], [4.8, 21.4], [12.4, 25.4], [22.4, 19.6], [31.6, 19.4], [59.6, 8.2], [70.6, 11], [61.6, 20], [73, 17.4], [80.6, 16.8]); put('crystal_blue_b', [16.4, 6.4], [9, 13.4], [6.6, 27], [26, 23.4], [34.4, 24.6], [47.4, 17.4], [54, 7], [66, 6.8], [53, 19.6], [66.4, 23], [76.6, 21.6], [28.6, 7.4], [48.8, 24.4], [21, 14]); put('stalagmite_a', [19.8, 6.8], [5.6, 19.8], [62.4, 12.4], [79.4, 21]); put('stalagmite_b', [10.6, 20.4], [29.4, 18.4], [68.6, 7], [59, 23.4]);
// galeria dos trilhos
put('mine_cart', [35, 33.6], [22.6, 37], [30.6, 57], [50.6, 49.8]); put('mine_cart_empty', [46, 38], [14.4, 36.4], [23.4, 52.4]); put('ore_heap', [31.6, 35.2], [16, 36], [35, 53.4], [46, 55]); put('mine_post', [36.6, 34.2], [48.6, 36.8], [25.6, 35], [21.6, 50.4], [35, 56.6], [44.4, 49.6], [53.4, 50.4]); put('crystal_amber_a', [29.4, 33.6], [13.6, 39.8], [19, 52.6]); put('crystal_amber_b', [50, 34], [24.8, 41], [36, 51.4], [55, 53.6], [44.8, 45]); put('crates', [25, 58.6], [42.6, 54]); put('barrels', [51.6, 38]);
// Fenda Esquecida
put('crystal_blue_a', [4.4, 48]); put('ore_heap', [9.6, 48.4]); put('stalagmite_a', [3.8, 51.8]);
// salao da escavacao: pilares tapam a linha de tiro
put('rock_pillar_a', [29.6, 76], [36.8, 72.8], [44.6, 78], [33.6, 83], [60, 72.6], [68.6, 78.6], [73.4, 71.4]); put('rock_pillar_b', [40, 83.6], [49.4, 73.6], [26, 81.6], [63.6, 82.6], [57.8, 79], [74.4, 79.6], [15.4, 74]); put('crystal_amber_a', [24.8, 72.6], [50.6, 82], [56, 69.6], [77.4, 75], [9.2, 76]); put('crystal_amber_b', [36.4, 86], [45.6, 71], [66.4, 69], [70, 84.4], [18.6, 80.8], [21.8, 65.6], [50, 63.6]); put('ore_heap', [42, 74], [64.6, 74], [12, 79.6], [70.8, 76]); put('mine_cart', [53, 76.6]); put('mine_cart_empty', [31, 79.4]); put('mine_post', [40, 71], [61.4, 78.6], [12, 72.4], [69, 61]); put('stalagmite_a', [48, 85], [75.6, 82.6], [24, 78]); put('stalagmite_b', [59, 84.4], [19.4, 73]);
// camara selada
put('crystal_blue_a', [64.4, 39.4], [77, 43.4], [82.6, 35], [97.6, 31.4], [86, 47.6]); put('crystal_blue_b', [70.6, 36.6], [74.6, 45.6], [94, 38.6], [97.8, 45.6], [88.6, 27.6], [81.6, 27], [67.8, 53.6]); put('ruin_column', [68, 43.6], [87.6, 34.6], [94.6, 33.4]); put('rock_pillar_b', [91, 36], [74, 38.6]); put('stalagmite_a', [66, 37.6], [99, 36], [84.6, 30.6]); put('stalagmite_b', [89, 50], [78.4, 40]);
// camara do nucleo
put('brazier', [95, 55.2], [99.2, 55.2], [92.4, 66.6], [100, 66.6], [87, 72.6], [105, 72.6], [87.4, 82.4], [104.6, 82.4]); put('ore_heap', [89.6, 69.4], [103.6, 85]); put('mine_cart_empty', [102.6, 69.6]); put('crystal_amber_b', [96, 85.4], [85.8, 77.4], [106, 77.4]);
solid();
// zonas de monstros: [especie, x, y, w, h, quantos]
const zone = (id, monster, x, y, zw, zh, m) => ({ id, monster, ...rect(x, y, zw, zh), max: m });
const zones = [zone('tunel_oeste', 'mob_morcego', 12, 6, 10, 6, 3), zone('poco_azul', 'mob_morcego', 4, 19, 9, 8, 3), zone('curva_cristal', 'mob_morcego', 22, 18, 10, 6, 2), zone('tunel_leste', 'mob_morcego', 59, 6, 12, 7, 2), zone('salao_azul', 'mob_morcego', 52, 18, 10, 6, 1), zone('descida', 'mob_morcego', 73, 15, 9, 7, 1),
  zone('galeria', 'mob_rastejador', 31, 32, 19, 8, 3), zone('desvio', 'mob_rastejador', 13, 34, 13, 8, 2), zone('patio', 'mob_rastejador', 19, 50, 16, 9, 3), zone('cruzamento', 'mob_rastejador', 43, 48, 12, 8, 2),
  zone('escavacao', 'mob_golem', 25, 71, 26, 14, 4), zone('escavacao_oeste', 'mob_golem', 9, 71, 12, 10, 2), zone('escavacao_leste', 'mob_golem', 56, 69, 20, 15, 4),
  zone('antecamara', 'mob_sentinela', 63, 36, 16, 10, 3), zone('selada', 'mob_sentinela', 81, 27, 18, 12, 3), zone('guarda', 'mob_sentinela', 85, 43, 13, 7, 2),
  zone('nucleo', 'mob_kargath', 92, 74, 8, 6, 1)];
const npcs = [n('npc_traveler', 'Mercador Breno', 41.8, 11.6, 0, 0, '', 'Daqui para dentro ninguém varre o chão. Leve antídoto: o Rastejador morde e o veneno fica.', 'As Sentinelas ficam de tocaia na câmara do leste. Se algo pinga no escuro, não é água.', 'O Kargath ergue o braço antes de bater. Saia da frente do corredor, nunca para trás!', 'O baú aí do lado é seu. O que você guardar comigo, comigo fica.')];
keep(npcs);
for (const q of objects) if (!floor_(q.x, q.y)) console.warn('AVISO: fora do chao', q.id, q.x / T, q.y / T);
const field = { toX: 21.6 * T, toY: 56.8 * T };
const exits = [{ ...rect(38, round(MOUTH / 16 + .5) / 2, 4, 1.2), to: 'Campos_do_Sul', label: 'Campos do Sul', ...field, toDir: 0 }];
const map = finish({ id: 'minas_de_solverde', name: 'Minas de Solverde', scene: 'Minas_de_Solverde', spawn: at(40, 8), npcs, zones, exits, edge: (x, y, a, b) => x < 1 || y < 1 || x >= a - 1 || y >= b - 1,
  backdrop: 'Maps/minas_chao.png', torch: 7, ambient: [116, 120, 164], shadowAlpha: .42, ground: [], dirt: [], flag: [], curb: [], grass: [], sun: [], decals: [] });
const free = map.collision.join('').split('0').length - 1, mobs = zones.reduce((a, z) => a + z.max, 0);
console.log('tiles livres', free / 4, 'monstros', mobs, 'por mil', (mobs / free * 4000).toFixed(1));
for (const z of zones) { let f = 0, all = 0; for (let y = z.y + 8; y < z.y + z.h; y += 16) for (let x = z.x + 8; x < z.x + z.w; x += 16) { all++; if (map.collision[y / 16 | 0][x / 16 | 0] === '0') f++; } console.log(`  ${z.id}: ${z.max} ${z.monster}, livre ${(100 * f / all).toFixed(0)}%`); if (f < 30 * z.max && f / all < .45) throw new Error('area apertada: ' + z.id); }
if (process.argv[2]) { const o = new Img(w / 4, h / 4); for (let y = 0; y < o.h; y++) for (let x = 0; x < o.w; x++) o.set(x, y, im.get(x * 4 + 1, y * 4 + 1)); for (const q of objects) for (let a = -2; a < 3; a++) for (let b = -2; b < 3; b++) o.set(q.x / 4 + a, q.y / 4 + b, /crystal_blue/.test(q.id) ? [90, 190, 255] : /amber|fire|braz|post/.test(q.id) ? [255, 180, 60] : [230, 230, 230]); o.save(process.argv[2]); im.crop(33 * T, 3 * T, 34 * T, 34 * T).save(process.argv[2].replace('.png', '_a.png')); im.crop(76 * T, 54 * T, 34 * T, 34 * T).save(process.argv[2].replace('.png', '_b.png')); }
