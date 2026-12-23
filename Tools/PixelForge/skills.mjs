// Icones (24 x 24, na ordem de Resources/Data/skills.json) e efeitos das habilidades: node skills.mjs [folha.png]
import fs from 'node:fs'; import path from 'node:path';
import { P, Img, ART, ROOT, hash, tone } from './core.mjs';
const { sin, cos, abs, max, min, PI, hypot, atan2, round, floor } = Math, TAU = 2 * PI;
const paint = (im, ox, w, h, f) => { for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) { const c = f(x - (w - 1) / 2, y - (h - 1) / 2, x, y); if (c) im.set(ox + x, y, c[0], c[1] ?? 255); } };
const wrap = a => ((a % TAU) + TAU) % TAU;
const seg = (x, y, ax, ay, bx, by) => { const dx = bx - ax, dy = by - ay, t = max(0, min(1, ((x - ax) * dx + (y - ay) * dy) / (dx * dx + dy * dy))); return [hypot(x - ax - dx * t, y - ay - dy * t), t]; };
/** Contorno escuro de 1 pixel, como nos icones dos itens. */
const outline = im => { const o = new Img(im.w, im.h); for (let y = 0; y < im.h; y++) for (let x = 0; x < im.w; x++) if (!im.alpha(x, y) && [[1, 0], [-1, 0], [0, 1], [0, -1]].some(([a, b]) => im.alpha(x + a, y + b) > 200 && floor((x + a) / 24) === floor(x / 24))) o.set(x, y, P.black[0]); o.blit(im, 0, 0); return o; };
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
    return min(w, q) < 1.1 ? [P.white[6]] : [tone(P.green, 4.4 - (u + v) * .22 + (d > -1.4 ? -1.4 : 0))]; }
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

// ---------- habilidades de monstros (Resources/Data/combat.json): icones e uma folha por habilidade
// linha 0: aviso no chao, que enche ate a hora do efeito; linhas 1 e 2: o efeito, metade de tras e metade da frente do corpo
const MOB_ICONS = {
  raizes: (u, v) => { for (const [x, h, s] of [[-6, 5, -.25], [0, 9, .12], [6, 6, .3]]) { const y = 8 - v, w = 2.6 * (1 - y / (h * 1.7)), c = x + s * y; if (y >= 0 && w > .4 && abs(u - c) < w) return [tone(P.wood, 4.4 - (u - c) * .9)]; }
    return v > 6.6 && v < 9.4 && abs(u) < 9.6 ? [tone(P.dirt, 3 - (v - 7))] : null; },
  esporos: (u, v) => { for (const [x, y, r] of [[-3.6, 2.4, 5], [4, 3.4, 4.2], [.8, -3.6, 4.6]]) { const d = hypot(u - x, v - y); if (d < r) return [tone(P.purple, 5.2 - d * .45 - (v - y) * .22)]; }
    return hash(floor(u / 2), floor(v / 2), 3) > .9 && hypot(u, v) < 10 ? [P.green[5]] : null; },
  furia: (u, v) => { const y = 9 - v, w = 7 * sin(min(1, y / 18 + .22) * PI) * (1 - y / 26) + sin(y * .9 + u * .3) * 1.1; if (y < 0 || y > 18 || abs(u) > w) return null; return [abs(u) < w * .42 && y < 10 ? tone(P.glow, 5 - y * .25) : tone(P.red, 4.6 - abs(u) * .2 - y * .04)]; }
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
    return null; }
};
const FRAMES = 8, FLAT = .8, warnTone = { raizes: P.red, esporos: P.purple };
const mobSkills = JSON.parse(fs.readFileSync(path.join(ROOT, 'Assets/Resources/Data/combat.json'), 'utf8')).monsters.flatMap(m => m.skills ?? []);
let mobIcons = new Img(24 * mobSkills.length, 24); mobSkills.forEach((s, i) => paint(mobIcons, i * 24, 24, 24, MOB_ICONS[s.id])); mobIcons = outline(mobIcons);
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
  const o = new Img(820, 420); o.blit(icons.scale(2), 4, 4); o.blit(slash, 250, 4); o.blit(spin, 0, 84); o.blit(ward, 0, 200, 0, 0, 480, 90); [1, 3, 5].forEach((k, i) => o.blit(shout.crop(k * 288, 0, 288, 232), 384 + i * 140 - 40, 190));
  o.bg([116, 150, 96]).scale(2).save(process.argv[2]);
  const m = new Img(1000, 700); m.blit(mobIcons.scale(2), 4, 4); let top = 56;
  for (const { w, h, im } of mobSheets) { [1, 6].forEach((k, i) => m.blit(im.crop(k * w, 0, w, h), i * w, top)); [1, 3, 5].forEach((k, i) => { for (const r of [1, 2]) m.blit(im.crop(k * w, r * h, w, h), (i + 2) * w, top); }); top += h + 2; }
  m.bg([116, 150, 96]).save(process.argv[2].replace('.png', '_mob.png'));
}
