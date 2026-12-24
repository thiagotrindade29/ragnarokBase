// Icones (24 x 24, na ordem de Resources/Data/skills.json) e efeitos das habilidades: node skills.mjs [folha.png]
import fs from 'node:fs'; import path from 'node:path';
import { P, Img, ART, ROOT, hash, tone } from './core.mjs';
const { sin, cos, abs, max, min, PI, hypot, atan2, round, floor } = Math, TAU = 2 * PI;
const paint = (im, ox, w, h, f) => { for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) { const c = f(x - (w - 1) / 2, y - (h - 1) / 2, x, y); if (c) im.set(ox + x, y, c[0], c[1] ?? 255); } };
const wrap = a => ((a % TAU) + TAU) % TAU;
const seg = (x, y, ax, ay, bx, by) => { const dx = bx - ax, dy = by - ay, t = max(0, min(1, ((x - ax) * dx + (y - ay) * dy) / (dx * dx + dy * dy))); return [hypot(x - ax - dx * t, y - ay - dy * t), t]; };
/** Contorno escuro de 1 pixel, como nos icones dos itens. */
const outline = im => { const o = new Img(im.w, im.h); for (let y = 0; y < im.h; y++) for (let x = 0; x < im.w; x++) if (!im.alpha(x, y) && [[1, 0], [-1, 0], [0, 1], [0, -1]].some(([a, b]) => im.alpha(x + a, y + b) > 200 && floor((x + a) / 24) === floor(x / 24))) o.set(x, y, P.black[0]); o.blit(im, 0, 0); return o; };
/** Flecha na diagonal, de baixo a esquerda para cima a direita. */
const dart = (u, v, vane) => { const [d, t] = seg(u, v, -8, 8, 5, -5), a = (u - v) * .7071, b = (u + v) * .7071; if (a > 6.4 && a < 11 && abs(b) < (11 - a) * .62) return [tone(P.silver, b < 0 ? 6 : 4)]; if (a > -11.6 && a < -6.4 && abs(b) < 2.8 && abs(b) > .7) return [tone(vane, b < 0 ? 5.6 : 4)]; return d < .95 && t < 1 ? [tone(P.wood, 4)] : null; };
const shield = (u, v, k = 1) => max(abs(u) - 7.2 * k + max(0, v) ** 2 * .085 / k, -v - 7.6 * k, v - 9 * k);

const ICONS = {
  talho: (u, v) => { // lamina na diagonal e o rastro do corte
    const [d, t] = seg(u, v, -6.5, 7, 6.6, -7.4), side = u + v * .92;
    if (d < 1.9 - max(0, t - .8) * 6 && t > .3) return [tone(P.silver, side > 0 ? 6 : 4)];
    if (seg(u, v, -5.4, 2, -.4, 6.2)[0] < 1.2) return [tone(P.gold, 4)];
    if (d < 1.3 && t <= .3) return [tone(P.wood, 3)];
    const r = hypot(u + 4, v + 3), a = atan2(v + 3, u + 4);
    return r < 12.4 && r > 12.4 - 3.4 * sin(max(0, min(PI, (a + .5) * 1.7))) && a > -.5 && a < 1.35 ? [tone(P.glow, r > 11.4 ? 6 : 4)] : null; },
  giro: (u, v) => { // tres laminas de vento em volta de um centro
    const r = hypot(u, v), a = wrap(atan2(v, u) + r * .16), k = (a % (TAU / 3)) / (TAU / 3);
    if (r < 2.6) return [tone(P.gold, 6 - r)];
    if (r > 4 && r < 10.6 && k < .62 && abs(r - 7.4) < 3.1 * (1 - k * 1.15)) return [tone(P.silver, 6.4 - k * 5)];
    return null; },
  guarda: (u, v) => { const d = shield(u, v); if (d > 0) return null; if (d > -1.7) return [tone(P.gold, u < 0 ? 5 : 3.4)]; return [tone(P.royal, abs(u) < 1.1 || abs(v + 1.4) < 1.1 ? 6 : u < 0 ? 4 : 2.8)]; },
  brado: (u, v) => { // corneta e ondas de som
    const x = u + 4, bell = 1.5 + max(0, x + 4) * .62;
    if (x > -6 && x < 4.6 && abs(v) < bell) return [tone(x > 3 ? P.gold : P.orange, x > 3 ? (v < 0 ? 6 : 4) : 4.6 - v * .5)];
    if (x <= -6 && x > -8 && abs(v) < 1.6) return [tone(P.gold, 3)];
    const r = hypot(x - 1, v), a = abs(atan2(v, x - 1));
    return a < .85 && (abs(r - 7.6) < 1 || abs(r - 11.2) < 1) ? [tone(P.red, r < 9 ? 5 : 3.6)] : null; },
  folego: (u, v) => { // coracao com brilho verde
    const y = v + 1.4, x = abs(u), d = y < -1 ? hypot(x - 3.9, y + 2.4) - 4.5 : x + y * .92 - 8.4;
    if (d > 0) return null;
    const [w] = seg(u, v, 0, -4, 0, 4), [q] = seg(u, v, -4, 0, 4, 0);
    return min(w, q) < 1.1 ? [P.white[6]] : [tone(P.green, 4.4 - (u + v) * .22 + (d > -1.4 ? -1.4 : 0))]; },
  pericia: (u, v) => { // espada erguida entre dois sinais de subida
    if (abs(u) < 1.9 - max(0, -v - 7) * .9 && v < 3 && v > -10) return [tone(P.silver, u < 0 ? 6 : 4)];
    if (abs(v - 3.8) < 1.1 && abs(u) < 4.6) return [tone(P.gold, 4)];
    if (abs(u) < 1.2 && v >= 4 && v < 9) return [tone(P.wood, 3)];
    const x = abs(abs(u) - 7.4), y = v + 5; return y > 0 && y < 3.6 && x < y ? [P.gold[5]] : y >= 3.6 && y < 9 && x < 1.3 ? [P.gold[4]] : null; },
  afronta: (u, v) => { // escudo vermelho rachado ao meio
    const z = ((v + 40) % 6.4) / 3.2, crack = (z < 1 ? z : 2 - z) * 3.6 - 1.8, side = u < crack ? -1 : 1, d = shield(u - side * 1.6, v, .92); if (d > 0 || abs(u - crack) < 1.7) return null;
    return [d > -1.7 ? tone(P.gold, side < 0 ? 5 : 3.4) : tone(P.red, side < 0 ? 4 : 2.8)]; },
  fibra: (u, v) => { // peitoral dourado com um raio de luz
    const w = v < -4 ? 8.6 - (v + 4) * -.5 : 6.6 - (v + 4) * .14, neck = hypot(u, v + 9.5) < 3.6; if (neck || abs(u) > w || v < -8.6 || v > 8.4) return null;
    if (abs(u + v * .5) < 1.2) return [P.white[6]];
    return [tone(P.gold, 4.6 - u * .22 - (abs(u) > w - 1.4 ? 1.4 : 0) - (v > 5 ? .8 : 0))]; },
  marcha: (u, v) => { // bota e vento
    if (u > -3 && u < 3.4 && v > -8.5 && v < 4) return [v < -6 ? tone(P.dirt, 5) : tone(P.wood, 4.2 - (u - 1) * .4)];
    if (u > -3 && u < 9.4 && v >= 4 && v < 8.6 - max(0, 0) && !(u > 5.4 && v < 5.6)) return [v > 7 ? P.wood[0] : tone(P.wood, 4.4 - (v - 4) * .3)];
    return u < -4.4 && [-5, 0, 5].some((y, i) => abs(v - y) < .9 && u > -10 + i) ? [tone(P.silver, 5)] : null; },
  nocoes: (u, v) => { // fogueira de acampamento
    const [a] = seg(u, v, -7.4, 8, 6, 4.6), [b] = seg(u, v, 7.4, 8, -6, 4.6); if (min(a, b) < 1.5) return [tone(P.wood, a < b ? 4 : 3)];
    const y = 5 - v, w = 5.6 * sin(min(1, y / 14 + .24) * PI) * (1 - y / 24) + sin(y * .8) * .7; if (y < 0 || y > 14.5 || abs(u) > w) return null;
    return [abs(u) < w * .45 && y < 8 ? P.gold[6] : abs(u) < w * .8 && y < 11 ? P.orange[4] : P.red[3]]; },
  curativo: (u, v) => { // faixa cruzada com uma folha
    const a = (u + v) * .7071, b = (u - v) * .7071; if (abs(b) < 3.4 && abs(a) < 10.4) { if (abs(a) < 3.4) return [abs(a) < 1 || abs(b) < 1 ? P.green[3] : P.white[6]]; return [abs(b) > 2.2 ? P.dirt[4] : (floor(a) % 3 ? P.dirt[6] : P.dirt[5])]; }
    return abs(a) < 3.4 && abs(b) < 10.4 ? [abs(a) > 2.2 ? P.dirt[4] : (floor(b) % 3 ? P.dirt[6] : P.dirt[5])] : null; },
  corpo_mole: (u, v) => { // rosto zonzo, com a lingua de fora
    if (hypot(u, v) > 9.4) return null; const eye = [-3.8, 3.8].some(x => { const a = abs(u - x), b = abs(v + 1.6); return a < 2.4 && b < 2.4 && abs(a - b) < .9; });
    if (eye) return [P.black[1]]; if (u > 0 && u < 4 && v > 3.6 && v < 7.4) return [P.pink[3]]; if (abs(v - 3.2) < .7 && abs(u) < 4.6) return [P.black[1]];
    return [tone(P.skin, 4.6 - (u + v) * .14)]; },
  disparo_duplo: (u, v) => dart(u - 2.6, v - 2.6, P.glow) ?? dart(u + 2.6, v + 2.6, P.gold), // duas flechas lado a lado
  saraivada: (u, v) => { // flechas caindo num pedaco do chao
    for (const [x, y] of [[-6, 1.4], [0, 4.6], [6, .4], [-3, -4.6], [3.4, -5.6]]) { const a = u - x, b = v - y; if (abs(a) < .8 && b > -5 && b < 1.6) return [b < -3 ? P.white[5] : tone(P.wood, 4)]; if (b >= 1.6 && b < 4.2 && abs(a) < (4.2 - b) * .8) return [tone(P.silver, 5)]; }
    const r = hypot(u / 9.8, (v - 7.4) / 3.2); return r < 1 && r > .62 ? [tone(P.gold, 4.4)] : null; },
  foco: (u, v) => { // mira: circulo e quatro tracos com um olho verde
    const r = hypot(u, v); if (r < 2.2) return [tone(P.lime, 6 - r)]; if (abs(r - 6.6) < 1.1) return [tone(P.green, u + v < 0 ? 5 : 3.4)];
    return r > 5 && r < 10.4 && min(abs(u), abs(v)) < .9 ? [P.gold[5]] : null; },
  olhos_aguia: (u, v) => { // olho de ave sob a sobrancelha
    if (v < -2.4 + u * .12 && v > -6.4 + abs(u + 1) * .3 && abs(u) < 10) return [tone(P.orange, 3.6 - (v + 4) * .4)];
    const lid = 5.6 - u * u * .062; if (abs(v - .6) > lid || abs(u) > 9.6) return null; const r = hypot(u - .6, v - .4);
    return [r < 1.8 ? P.black[0] : r < 4.4 ? tone(P.gold, 6 - r * .5) : abs(v - .6) > lid - 1.2 ? P.orange[2] : P.white[5]]; },
  mira_firme: (u, v) => { // arco armado, de pe
    const x = u + 3.4, r = hypot(x + 3.6, v * .82); if (abs(r - 9.4) < 1.2 && x > 0) return [tone(P.wood, 4.6 - v * .12)];
    if (abs(u - (-3.2 - (1 - abs(v) / 9.6) * 4)) < .6 && abs(v) < 9.6) return [P.white[5]];
    if (abs(v) < .9 && u > -7.4 && u < 7) return [tone(P.gold, 4)]; return u >= 7 && u < 10.6 && abs(v) < (10.6 - u) * .75 ? [tone(P.silver, 5)] : null; },
  entalhar: (u, v) => { // faca cruzando uma flecha
    const [d, t] = seg(u, v, 7.4, 8, -7, -7); if (d < 2 - max(0, t - .86) * 9 && t > .42) return [tone(P.silver, u - v > 0 ? 6 : 4)]; if (d < 1.7 && t <= .42) return [tone(P.red, 3.2)];
    return dart(u, v, P.white); }
};
const { skills } = JSON.parse(fs.readFileSync(path.join(ROOT, 'Assets/Resources/Data/skills.json'), 'utf8'));
let icons = new Img(24 * skills.length, 24); skills.forEach((s, i) => paint(icons, i * 24, 24, 24, ICONS[s.id])); icons = outline(icons);
const out = (im, f) => { im.save(path.join(ART, 'Skills', f)); return im; };
out(icons, 'skills.png');

// talho: arco largo que abre e se desfaz sobre o alvo (72 x 72, 6 quadros)
const slash = new Img(72 * 6, 72);
for (let k = 0; k < 6; k++) paint(slash, k * 72, 72, 72, (u, v, x, y) => {
  const cx = u + 13, cy = v + 11, r = hypot(cx, cy), a = atan2(cy, cx), head = -.95 + min(1, (k + 1) / 3) * 2.75, tail = -.95 + max(0, k - 2.4) / 3 * 2.75;
  if (a > head || a < tail) return null;
  const t = (a - tail) / max(.01, head - tail), w = 13 * sin(PI * min(1, t * .92 + .04)) * (k < 4 ? 1 : .55);
  const d = 35 - r; if (d < 0 || d > w) return null;
  if (k > 3 && hash(x, y, k) < (k - 3) * .3) return null;
  return [d < 2 ? P.white[6] : tone(P.glow, 6.4 - d * .5)]; });
out(slash, 'slash.png');

// giro: duas laminas de vento correndo em volta do corpo (136 x 112, 6 quadros)
const spin = new Img(136 * 6, 112);
for (let k = 0; k < 6; k++) paint(spin, k * 136, 136, 112, (u, v, x, y) => {
  const q = v * 66 / 54, r = hypot(u, q), a = wrap(atan2(q, u) - k * 1.15) % PI, t = a / PI, R = 46 + min(k, 3) * 6;
  const w = 12 * t * t, d = R - r; if (d < 0 || d > w || t < .2) return null;
  if (k > 3 && hash(x, y, k) < (k - 3) * .3) return null;
  return [d < 2.2 ? P.white[6] : tone(P.silver, 6.4 - d * .3)]; });
out(spin, 'spin.png');

// guarda: escudo de luz que pulsa em volta do corpo enquanto a postura dura (80 x 90, 6 quadros em ciclo)
const ward = new Img(80 * 6, 90);
for (let k = 0; k < 6; k++) paint(ward, k * 80, 80, 90, (u, v, x, y) => {
  const p = 1 + sin(k / 6 * TAU) * .035, d = shield(u, v + 1, 4.44 * p); if (d > 0) return null;
  if (d > -2) return [tone(P.royal, v < 0 ? 6 : 5)];
  const band = wrap((x + y) / 90 * TAU - k / 6 * TAU); if (band < .55 && d < -4) return [P.royal[6], 150];
  return d > -4 ? [P.royal[4], 150] : (x + y) % 2 ? [P.royal[5], 40] : null; });
out(ward, 'ward.png');

// brado: ondas que se abrem ate o alcance da habilidade (288 x 232, 7 quadros)
const shout = new Img(288 * 7, 232);
for (let k = 0; k < 7; k++) paint(shout, k * 288, 288, 232, (u, v, x, y) => {
  const r = hypot(u, v * 144 / 115), a = atan2(v, u);
  for (let n = 0; n < 3; n++) { const R = (k + 1.4) * 24 - n * 17, w = 3.4 - n * .8; if (R < 8 || R > 142) continue; const d = abs(r - R - sin(a * 14 + n) * 1.6); if (d < w && !(k > 4 && hash(x, y, k) < (k - 4) * .28)) return [tone(n ? P.orange : P.glow, 6 - d - n * .8), n === 2 ? 190 : 255]; }
  return null; });
out(shout, 'shout.png');

// ---------- efeitos curtos e reaproveitaveis (Fx.cs): 4 quadros claros e neutros, a cor vem do jogo
// arc: corte que abre e some (56 x 56)
const arc = new Img(56 * 4, 56);
for (let k = 0; k < 4; k++) paint(arc, k * 56, 56, 56, (u, v, x, y) => {
  const cx = u + 12, cy = v + 12, r = hypot(cx, cy), a = atan2(cy, cx), head = [.7, 1.5, 1.85, 1.9][k], tail = [-.4, -.4, .1, .8][k]; if (a > head || a < tail) return null;
  const t = (a - tail) / (head - tail), w = [6, 10, 8, 4][k] * sin(PI * min(1, t * .9 + .06)), d = 30 - r; if (d < 0 || d > w || k === 3 && hash(x, y, k) < .35) return null;
  return [d < 1.6 ? P.white[6] : P.white[5], d > w - 1.6 ? 150 : 255]; });
out(arc, 'arc.png');
// ring: onda no chao (96 x 78)
const ring = new Img(96 * 4, 78);
for (let k = 0; k < 4; k++) paint(ring, k * 96, 96, 78, (u, v, x, y) => {
  const r = hypot(u, v / .8), R = [17, 28, 38, 45][k], w = [7, 5.4, 3.6, 2][k], d = R - r; if (d < 0 || d > w * 1.7 || k === 3 && hash(x >> 1, y >> 1, k) < .4) return null;
  return [d < w * .55 ? P.white[6] : P.white[5], d > w ? 90 : [255, 235, 205, 170][k]]; });
out(ring, 'ring.png');
// rise: fios de luz que sobem em volta do corpo (72 x 88)
const rise = new Img(72 * 4, 88);
for (let k = 0; k < 4; k++) paint(rise, k * 72, 72, 88, (u, v, x, y) => {
  for (let i = 0; i < 11; i++) { const a = i / 11 * TAU + .3, bx = cos(a) * 27, by = 30 + sin(a) * 9 - k * (12 + hash(i, 6) * 8), len = (15 + hash(i, 3) * 13) * [.6, 1, 1, .6][k], up = by - v; if (up < 0 || up > len) continue; const w = 1.9 * (1 - up / len) + .5; if (abs(u - bx) < w) return [P.white[6], 255 - up / len * 150 - (k === 3 ? 70 : 0)]; }
  const r = hypot(u, (v - 30) / .38), R = 29 - k * 2; return k < 3 && abs(r - R) < 2 - k * .4 ? [P.white[5], 200 - k * 50] : null; });
out(rise, 'rise.png');
// stars: estrelinhas girando sobre quem ficou atordoado (48 x 22, em ciclo)
const stars = new Img(48 * 4, 22);
for (let k = 0; k < 4; k++) { const row = new Img(48, 22); paint(row, 0, 48, 22, (u, v) => { for (let i = 0; i < 3; i++) { const a = (i + k / 4) / 3 * TAU, sx = cos(a) * 17, sy = sin(a) * 5.4, z = sin(a) > 0 ? 5.2 : 3.8, dx = abs(u - sx), dy = abs(v - sy); if (dx + dy < z && min(dx, dy) < 1.5) return [min(dx, dy) < .7 && dx + dy < z - 1.4 ? P.gold[6] : P.gold[4]]; } return null; });
  const edge = new Img(48, 22); for (let y = 0; y < 22; y++) for (let x = 0; x < 48; x++) if (!row.alpha(x, y) && [[1, 0], [-1, 0], [0, 1], [0, -1]].some(([a, b]) => row.alpha(x + a, y + b) > 200)) edge.set(x, y, P.black[0]); edge.blit(row, 0, 0); stars.blit(edge, k * 48, 0); }
out(stars, 'stars.png');
// arrow: a flecha em voo, em 16 direcoes, a partir da direita e no sentido anti-horario (32 x 32); o ultimo quadro do voo e a ponta
const flying = new Img(32 * 16, 32);
for (let k = 0; k < 16; k++) { const one = new Img(32, 32), c = cos(k / 16 * TAU), s = -sin(k / 16 * TAU);
  paint(one, 0, 32, 32, (u, v) => { const a = u * c + v * s, b = -u * s + v * c; if (a > 6 && a < 11.4 && abs(b) < (11.4 - a) * .5) return [tone(P.silver, b < 0 ? 6 : 4.4)]; if (a > -11 && a < -6 && abs(b) < 2.3 && abs(b) > .6) return [P.white[b < 0 ? 6 : 4]]; return abs(b) < .85 && a > -11 && a <= 6 ? [tone(P.wood, 4.2)] : null; });
  const edge = new Img(32, 32); for (let y = 0; y < 32; y++) for (let x = 0; x < 32; x++) if (!one.alpha(x, y) && [[1, 0], [-1, 0], [0, 1], [0, -1]].some(([a, b]) => one.alpha(x + a, y + b) > 200)) edge.set(x, y, P.black[0]); edge.blit(one, 0, 0); flying.blit(edge, k * 32, 0); }
out(flying, 'arrow.png');
// aim: os 3 x 3 quadros que a chuva de flechas vai atingir (96 x 96), clara: a cor vem do jogo
const spot = new Img(96, 96);
paint(spot, 0, 96, 96, (u, v, x, y) => { const e = min(x, y, 95 - x, 95 - y), corner = min(x, 95 - x) < 22 && min(y, 95 - y) < 22; if (e < 2) return [P.white[6], corner ? 255 : 150]; if (e < 4 && corner) return [P.white[6], 255]; if (x % 32 === 0 || y % 32 === 0) return [P.white[6], 90]; return [P.white[6], 58]; });
out(spot, 'aim.png');
// mark: escudo partido sobre quem aceitou a afronta (24 x 24, em ciclo: o proprio icone, balancando)
const mark = new Img(24 * 4, 24), broken = icons.crop(24 * skills.findIndex(s => s.id === 'afronta'), 0, 24, 24); [0, 1, 2, 1].forEach((d, k) => mark.blit(broken, k * 24, -d));
out(mark, 'mark.png');

// ---------- habilidades de monstros (Resources/Data/combat.json): icones e uma folha por habilidade
// linha 0: aviso no chao, que enche ate a hora do efeito; linhas 1 e 2: o efeito, metade de tras e metade da frente do corpo
const MOB_ICONS = {
  raizes: (u, v) => { for (const [x, h, s] of [[-6, 5, -.25], [0, 9, .12], [6, 6, .3]]) { const y = 8 - v, w = 2.6 * (1 - y / (h * 1.7)), c = x + s * y; if (y >= 0 && w > .4 && abs(u - c) < w) return [tone(P.wood, 4.4 - (u - c) * .9)]; }
    return v > 6.6 && v < 9.4 && abs(u) < 9.6 ? [tone(P.dirt, 3 - (v - 7))] : null; },
  esporos: (u, v) => { for (const [x, y, r] of [[-3.6, 2.4, 5], [4, 3.4, 4.2], [.8, -3.6, 4.6]]) { const d = hypot(u - x, v - y); if (d < r) return [tone(P.purple, 5.2 - d * .45 - (v - y) * .22)]; }
    return hash(floor(u / 2), floor(v / 2), 3) > .9 && hypot(u, v) < 10 ? [P.green[5]] : null; },
  furia: (u, v) => { const y = 9 - v, w = 7 * sin(min(1, y / 18 + .22) * PI) * (1 - y / 26) + sin(y * .9 + u * .3) * 1.1; if (y < 0 || y > 18 || abs(u) > w) return null; return [abs(u) < w * .42 && y < 10 ? tone(P.glow, 5 - y * .25) : tone(P.red, 4.6 - abs(u) * .2 - y * .04)]; },
  martelo: (u, v) => { const a = (u - v) * .707, b = (u + v) * .707; if (a > .6 && a < 8.4 && abs(b) < 5.6) return [tone(P.iron, 4.6 - b * .3 + (a > 7 ? -1.4 : 0) + (abs(b) < 1 ? .8 : 0))]; if (a > -9.5 && a <= .6 && abs(b) < 1.4) return [tone(P.wood, 4 - b)];
    return v > 5 && abs(v - 7.4 - sin(u * 1.4)) < 1 && u < 2 ? [P.orange[5]] : null; },
  sobrecarga: (u, v) => { const r = hypot(u, v + 1.4); if (v < 2.6 && r > 4 && r < 8.6) return [tone(P.red, 4.4 - u * .16 - v * .1)]; if (v >= 2.6 && v < 8.6 && abs(abs(u) - 6.2) < 2.3) return v > 6 ? [tone(P.silver, 5)] : [tone(P.red, 4 - u * .1)];
    return abs(u) < 3.4 && abs(v - 5 - sin(u * 2.2) * 1.6) < .9 ? [P.glass[6]] : null; },
  chamado: (u, v) => { for (const [x, y, r] of [[-5.4, -3.6, 1], [5, -5.4, .8]]) { const a = abs(u - x), b = v - y; if (a < 4.8 * r && abs(b + a * .35 - sin(a * 1.6) * .8) < 1.5 * r) return [tone(P.purple, 4.4 - a * .2)]; }
    for (const [x, h, s] of [[-4, 8, -.2], [1, 12, .05], [5.4, 7, .3]]) { const y = 9 - v, c = x + s * y, w = 2.6 * (y > h * .66 ? max(0, (h - y) / (h * .34)) : 1); if (y >= 0 && y < h && abs(u - c) < w) return [tone(P.glass, u - c < -.6 ? 5.6 : 3.4)]; } return v > 7.6 && v < 9.8 && abs(u) < 8.4 ? [tone(P.slate, 3)] : null; },
  peconha: (u, v) => { const w = v < 0 ? (v + 9) * .55 : Math.sqrt(max(0, 36 - (v - 2.4) ** 2)); if (v < -9 || abs(u) > w) return null; const eye = min(hypot(u - 2.2, v - 2), hypot(u + 2.2, v - 2)); return [eye < 1.4 ? P.black[1] : abs(u) < 1.6 && abs(v - 5.6) < .7 ? P.black[1] : tone(P.green, 5 - u * .24 - v * .12)]; }
};
const BURST = {
  // raizes: estacas de madeira rompem o chao em dois aneis e recolhem
  raizes: (rx, ry) => { const stakes = []; for (const [ring, n] of [[.45, 9], [.84, 15]]) for (let i = 0; i < n; i++) { const a = (i + ring) / n * TAU; stakes.push({ x: cos(a) * rx * ring, y: sin(a) * ry * ring, h: 20 + hash(i, n) * 13, lean: cos(a) * .3, late: ring > .6 ? .8 : 0 }); }
    return (k, half) => { const rise = s => { const t = k - s.late; return t < 0 ? 0 : t < 1.2 ? .55 + t * .4 : t < 4 ? 1 : max(0, 1 - (t - 4) / 2.6); }, mine = stakes.filter(s => (s.y < 0) === !half).sort((a, b) => b.y - a.y);
      return (u, v, x, y) => { for (const s of mine) { const g = rise(s), up = s.y - v, h = s.h * g, w = 5 * (1 - up / max(1, h)) * min(1, g + .2), c = s.x + s.lean * up + sin(up * .35) * .8;
          if (up >= 0 && up < h && abs(u - c) < w + 1) return abs(u - c) > w ? [P.woodDark[0]] : [tone(P.wood, 4.2 - (u - c) * .8 + (up > h - 5 ? 1 : 0))];
          if (g > 0 && k < 6 && abs(up + 1) < 3 && abs(u - s.x) < 7 && hash(x, y, k) < .55 - k * .05) return [tone(P.dirt, 2 + hash(x, y, 5) * 3)]; }
        const q = v * rx / ry, r = hypot(u, q); if ((v < 0) !== !half) return null;
        return k < 4 && abs(r - rx * (.3 + k * .22)) < 4 - k * .7 && hash(x, y, k + 9) < .7 ? [tone(P.dirt, 5 - k * .6), 210] : null; }; }; },
  // esporos: bolhas arroxeadas incham, sobem e se desfazem
  esporos: (rx, ry) => { const puffs = Array.from({ length: 13 }, (_, i) => { const a = i * 2.4, r = Math.sqrt((i + .4) / 13) * .82; return { x: cos(a) * rx * r, y: sin(a) * ry * r, s: 9 + hash(i, 4) * 6, late: hash(i, 8) * 1.6 }; });
    return (k, half) => (u, v, x, y) => { let best = null;
      for (const p of puffs) { if ((p.y < 0) !== !half) continue; const t = k - p.late; if (t < 0) continue; const s = p.s * min(1, .5 + t * .25), d = hypot(u - p.x, v - (p.y - 4 - t * 2.6)); if (d < s && !(k > 3 && hash(x >> 1, y >> 1, k) < (k - 3) * .22)) best = [tone(P.purple, 5.6 - d / s * 2 - (v - p.y + 4 + t * 2.6) / s * 1.2), 225]; }
      if (best) return best;
      return hash(x >> 1, y >> 1, 40 + k) > .985 && hypot(u / rx, (v + k * 3) / ry) < 1 && (v < 0) === !half ? [P.green[5]] : null; }; },
  // furia: labaredas sobem em volta do corpo e folhas giram para fora
  furia: (rx, ry) => (k, half) => (u, v, x, y) => {
    for (let i = 0; i < 14; i++) { const a = i / 14 * TAU, bx = cos(a) * rx * .8, by = sin(a) * ry * .8; if ((by < 0) !== !half) continue; const up = by - v, h = (30 + hash(i, 2) * 20) * sin(min(1, (k + 1) / 7) * PI), p = up / max(1, h), w = 6.6 * sin(min(1, p * .75 + .25) * PI) ** .7; const d = abs(u - bx - sin(up * .22 + k * 1.3 + i) * 2.4 * p); if (up >= 0 && p < 1 && d < w) return [d > w - 1.3 ? P.red[2] : d < w * .45 && p < .45 ? tone(P.glow, 5 - p * 4) : p < .6 ? P.orange[3] : P.red[3]]; }
    for (let i = 0; i < 12; i++) { const a = i / 12 * TAU + k * .35, r = .35 + k * .09, lx = cos(a) * rx * r, ly = sin(a) * ry * r - k * 3; if ((sin(a) < 0) !== !half) continue; if (abs(u - lx) + abs(v - ly) * 1.6 < 3.4) return [tone(P.autumn, 3 + i % 3)]; }
    return null; },
  // martelo: lajes de pedra saltam do chao rachado, com brasa por baixo. O corredor e feito de varias destas, em sequencia
  martelo: (rx, ry) => { const slabs = [[-17, -9, 15, -.5], [13, -11, 17, .4], [-3, -2, 22, .1], [-19, 7, 13, -.6], [16, 8, 16, .5], [1, 13, 14, .15]];
    return (k, half) => { const g = k < 1 ? .6 : k < 4 ? 1 : max(0, 1 - (k - 4) / 3); return (u, v, x, y) => {
      for (const [sx, sy, sh, lean] of slabs) { if ((sy < 0) !== !half) continue; const up = sy - v, h = sh * g, c = sx + lean * up, w = 7.5 - up * .16, cut = h - (u - c) * lean * .9; if (h > 2 && up >= -2 && up < cut && abs(u - c) < w) return [abs(u - c) > w - 1.1 || up > cut - 1.2 ? (up > cut - 1.2 ? P.stone[6] : P.black[1]) : tone(P.stone, 3.6 - (u - c) * lean * .5 - (up < 3 ? 1 : 0) + (hash(x, y, 4) > .92 ? 1 : 0))]; }
      if ((v < 0) !== !half) return null; const r = hypot(u / rx, v / ry); if (r > 1) return null;
      const crack = abs(sin(Math.atan2(v, u) * 3.5 + r * 5)); if (k < 6 && crack < .22 && r < .92) return [k < 3 ? P.orange[5] : P.orange[2], 235];
      return hash(x >> 1, y >> 1, k + 60) < .34 - k * .045 && r > .35 ? [tone(P.stone, 5 - k * .3), 200] : null; }; }; },
  // sobrecarga: aneis de energia fecham sobre o Colosso e raios correm para dentro
  sobrecarga: (rx, ry) => (k, half) => (u, v, x, y) => { if ((v < 0) !== !half) return null; const q = v * rx / ry, r = hypot(u, q) / rx, a = Math.atan2(q, u);
    for (const lag of [0, .32]) { const R = 1.02 - (k + 1) / 8 * .92 + lag; if (R < 1 && R > .08 && abs(r - R - sin(a * 11 + k) * .012) < .014) return [lag ? P.blue[4] : P.glass[6], 235]; }
    const n = 14, s = (a / TAU + 1) * n + sin(r * 26 + k * 2.1) * .13 + k * .06, f = s - floor(s), from = .98 - k * .1, to = from - .34; if (abs(f - .5) * r * rx * TAU / n < 1.5 && r < from && r > max(.06, to)) return [r < to + .08 ? P.white[6] : P.glass[5]];
    return hash(x >> 1, y >> 1, k + 90) > .992 && r < 1 ? [P.glass[6]] : null; },
  // chamado: poeira no chao e lascas de cristal que sobem em volta
  chamado: (rx, ry) => (k, half) => (u, v, x, y) => { for (let i = 0; i < 16; i++) { const a = i / 16 * TAU + hash(i, 1) * .3, bx = cos(a) * rx * .82, by = sin(a) * ry * .82; if ((by < 0) !== !half) continue; const h = (16 + hash(i, 3) * 16) * sin(min(1, (k + 1) / 8) * PI) ** .6, up = by - v, w = 3.8 * (up > h * .6 ? max(0, (h - up) / (h * .4)) : 1), d = u - bx - cos(a) * up * .25; if (up >= 0 && up < h && abs(d) < w) return [abs(d) > w - .9 ? P.glass[1] : tone(P.glass, d < 0 ? 5.6 : 3.4)]; }
    const r = hypot(u / rx, v / ry); return (v < 0) === !half && abs(r - .4 - k * .08) < .09 && hash(x >> 1, y >> 1, k + 70) < .6 - k * .07 ? [tone(P.stone, 4.6), 190] : null; }
};
const FRAMES = 8, FLAT = .8, warnTone = { raizes: P.red, esporos: P.purple, martelo: P.red, sobrecarga: P.blue };
const mobSkills = JSON.parse(fs.readFileSync(path.join(ROOT, 'Assets/Resources/Data/combat.json'), 'utf8')).monsters.flatMap(m => m.skills ?? []);
const venoms = JSON.parse(fs.readFileSync(path.join(ROOT, 'Assets/Resources/Data/combat.json'), 'utf8')).monsters.flatMap(m => m.venom ?? []); // so icone, no fim da folha
let mobIcons = new Img(24 * (mobSkills.length + venoms.length), 24); [...mobSkills, ...venoms].forEach((s, i) => paint(mobIcons, i * 24, 24, 24, MOB_ICONS[s.id])); mobIcons = outline(mobIcons);
out(mobIcons, 'mob_icons.png');
const mobSheets = mobSkills.map(s => {
  const rx = (s.radius || 1.7) * 32, ry = rx * FLAT, w = 2 * Math.ceil(rx) + 24, h = 2 * Math.ceil(ry) + 76, im = new Img(w * FRAMES, h * 3), row = new Img(w, h);
  for (let k = 0; k < FRAMES; k++) {
    if (s.radius) paint(im, k * w, w, h, (u, v, x, y) => { const r = hypot(u, v / FLAT), a = atan2(v / FLAT, u), ramp = warnTone[s.id], full = (k + 1) / FRAMES * rx;
      if (r > rx) return null;
      if (r > rx - 3) return [r > rx - 1.4 ? ramp[2] : ramp[5]];
      if (r > rx - 7 && wrap(a * 1 + k * .12) % (TAU / 24) < TAU / 48) return [ramp[4], 220];
      if (abs(r - full) < 1.3) return [ramp[6], 230];
      return r < full ? [ramp[3], (x + y) % 2 ? 200 : 165] : [ramp[3], 105]; });
    const half = BURST[s.id](rx, ry);
    for (const f of [0, 1]) { row.d.fill(0); paint(row, 0, w, h, half(k, f)); im.blit(row, k * w, h * (f + 1)); }
  }
  return { w, h, im: out(im, `mob_${s.id}.png`) };
});

if (process.argv[2]?.endsWith('.png')) {
  const o = new Img(820, 560); o.blit(icons.scale(2), 4, 4); o.blit(slash, 340, 90); o.blit(spin, 0, 84); o.blit(ward, 0, 200, 0, 0, 480, 90); [1, 3, 5].forEach((k, i) => o.blit(shout.crop(k * 288, 0, 288, 232), 384 + i * 140 - 40, 190));
  o.blit(arc, 4, 440); o.blit(ring, 236, 430); o.blit(rise, 4, 300); o.blit(stars, 630, 440); o.blit(mark, 630, 480);
  o.bg([116, 150, 96]).scale(2).save(process.argv[2]);
  const m = new Img(2100, 1700); m.blit(mobIcons.scale(2), 4, 4); let top = 56;
  for (const { w, h, im } of mobSheets) { [1, 6].forEach((k, i) => m.blit(im.crop(k * w, 0, w, h), i * w, top)); [1, 3, 5].forEach((k, i) => { for (const r of [1, 2]) m.blit(im.crop(k * w, r * h, w, h), (i + 2) * w, top); }); top += h + 2; }
  m.bg([116, 150, 96]).save(process.argv[2].replace('.png', '_mob.png'));
}
