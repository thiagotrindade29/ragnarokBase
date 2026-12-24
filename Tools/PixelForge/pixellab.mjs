// Guerreiro, Aprendiz, Arqueiro, moradores e Ramalto desenhados no PixelLab -> folhas no formato do jogo: node pixellab.mjs [filtro]
// Os quadros originais ficam em pixellab/<nome>/{rotacoes,walk,attack,death,sit}; nada e redimensionado, so escolhido, corrigido e encaixado na celula.
import fs from 'node:fs'; import path from 'node:path'; import { Img, ART } from './core.mjs'; import { load } from './png.mjs'; import { DIRS, LINE, T, crown, hsv } from './elenco.mjs'; import { MORADORES, andar, arte, passo, pose } from './moradores.mjs';
const HERE = path.dirname(new URL(import.meta.url).pathname.replace(/^\/([A-Z]:)/i, '$1')), SRC = process.env.FONTE || path.join(HERE, 'pixellab'), OUT = process.env.SAIDA || ART;
const FEET = 73, WAIST = 43, REST = 76; // linha dos pes, cintura e altura da tela parada
/** Quadros usados em cada direcao. No ataque, o quarto e o do impacto (0,25 s). */
const ATTACK = { south: [0, 3, 4, 5, 6, 7], 'south-west': [7, 0, 1, 2, 4, 5], west: [0, 2, 4, 5, 6, 7], 'north-west': [6, 4, 2, 1, 0, 7], north: [7, 0, 1, 2, 3, 7], 'north-east': [7, 4, 2, 1, 0, 7], east: [1, 2, 3, 4, 0, 7], 'south-east': [7, 4, 3, 2, 5, 6] };
const RAISE = { south: 3, 'south-west': 0, west: 0, 'north-west': 6, north: 3, 'north-east': 3, east: 2, 'south-east': 1 }, 
  FALL = { south: [0, 3, 4, 5, 7], 'south-west': [0, 2, 3, 4, 5], west: [0, 1, 2, 3, 7], 'north-west': [0, 2, 3, 4, 7], north: [0, 1, 2, 4, 7], 'north-east': [0, 2, 3, 4, 7], east: [0, 3, 4, 5, 7], 'south-east': [0, 3, 4, 5, 7] };
const GUERREIRO = { attack: ATTACK, raise: RAISE, fall: FALL, sit: Object.fromEntries(DIRS.map(d => [d, d === 'south' || d === 'east' ? [0, 1, 3, 7] : [0, 1, 2, 7]])) };
/** Quadros de cada heroi: golpe (o quarto e o do impacto), arma erguida, queda e, se tiver, sentar. */
const APRENDIZ = {
  attack: { south: [7, 0, 0, 1, 4, 6], 'south-west': [7, 0, 1, 2, 4, 6], west: [7, 1, 2, 3, 4, 6], 'north-west': [6, 5, 4, 3, 1, 7], north: [0, 1, 2, 4, 5, 7], 'north-east': [7, 5, 4, 2, 6, 7], east: [7, 0, 0, 1, 5, 6], 'south-east': [7, 2, 3, 4, 5, 6] },
  raise: { south: 4, 'south-west': 3, west: 2, 'north-west': 1, north: 2, 'north-east': 4, east: 5, 'south-east': 2 },
  fall: Object.fromEntries(DIRS.map(d => [d, d === 'south' || d === 'north-east' ? [1, 2, 3, 4, 7] : [2, 3, 4, 5, 7]])),
  sit: Object.fromEntries(DIRS.map(d => [d, d === 'east' || d === 'south-east' ? [1, 2, 3, 7] : [0, 1, 2, 7]])) };
/** De costas (norte) o gerador trocava o arco de mao: o tiro usa so os quadros com o arco a esquerda. */
const ARQUEIRO = {
  attack: { south: [0, 1, 2, 5, 6, 7], 'south-west': [0, 1, 2, 5, 6, 7], west: [0, 1, 2, 4, 6, 7], 'north-west': [0, 1, 2, 4, 6, 7], north: [7, 0, 0, 6, 6, 7], 'north-east': [2, 3, 4, 5, 6, 8], east: [0, 1, 3, 5, 6, 7], 'south-east': [0, 1, 2, 5, 6, 7] },
  raise: { south: 2, 'south-west': 1, west: 1, 'north-west': 1, north: 0, 'north-east': 3, east: 3, 'south-east': 3 },
  fall: { south: [1, 2, 3, 4, 7], 'south-west': [1, 2, 3, 4, 7], west: [1, 3, 4, 5, 7], 'north-west': [0, 1, 2, 3, 7], north: [1, 2, 3, 4, 7], 'north-east': [2, 4, 5, 6, 8], east: [2, 3, 4, 5, 7], 'south-east': [1, 2, 3, 6, 7] },
  sit: Object.fromEntries(DIRS.map(d => [d, [0, 1, 2, 7]])) };
/** Escudo no braco esquerdo: deslocamento a partir da cabeca, meia largura e se fica atras do corpo. */
const SHIELD = { south: [16, 51, 7], 'south-west': [11, 52, 7], west: [3, 52, 7], 'north-west': [-10, 51, 5], north: [-17, 50, 5, 1], 'north-east': [-13, 47, 4, 1], east: [9, 50, 5, 1], 'south-east': [14, 50, 6] };

const cache = new Map(), raw = f => { if (!cache.has(f)) cache.set(f, load(path.join(SRC, f + '.png'))); return cache.get(f); };
/** Cores que o gerador inventou no golpe: brilho ciano vira o branco do arco, verde vira a tunica. */
function clean(im) { const o = new Img(im.w, im.h); for (let y = 0; y < im.h; y++) for (let x = 0; x < im.w; x++) { if (im.alpha(x, y) < 128) continue; let c = im.get(x, y).slice(0, 3); const [H, s, v] = hsv(c); if (H > 165 && H < 200 && s > .12 && v > 150) c = v > 235 && s < .3 ? [249, 253, 252] : [201, 211, 219]; else if (H > 62 && H < 165 && s > .25) c = v > 80 ? [70, 88, 122] : [57, 51, 83]; o.set(x, y, c); } return o; }
/** O mesmo para o Aprendiz: brilho ciano vira o branco do arco, verde vivo volta ao musgo do colete. */
function cleanNovice(im) { const o = new Img(im.w, im.h); for (let y = 0; y < im.h; y++) for (let x = 0; x < im.w; x++) { if (im.alpha(x, y) < 128) continue; let c = im.get(x, y).slice(0, 3); const [H, s, v] = hsv(c); if (H > 150 && H < 192 && s > .1 && s < .38 && v > 150) c = v > 235 && s < .3 ? [249, 253, 252] : [201, 211, 219]; else if (H > 65 && H < 165 && s > .65) c = v > 90 ? [86, 100, 39] : [48, 61, 33]; o.set(x, y, c); } return o; }
/** Arqueiro: a flecha que voa e do jogo, entao pedaco solto do corpo sai; empunhadura azul vira madeira; na queda, pingo vermelho vivo some. */
function cleanArcher(im, name) { const o = new Img(im.w, im.h), top = crown(im), at = (x, y) => y * im.w + x, seen = new Int32Array(im.w * im.h), parts = [];
  const solid = (x, y) => { if (x < 0 || y < 0 || x >= im.w || y >= im.h || im.alpha(x, y) < 128) return false; const [H, s, v] = hsv(im.get(x, y)); return !(name === 'death' && (H < 12 || H > 345) && s > .55 && v > 150); };
  for (let y = 0; y < im.h; y++) for (let x = 0; x < im.w; x++) { if (seen[at(x, y)] || !solid(x, y)) continue; const p = [[x, y]]; seen[at(x, y)] = parts.length + 1; for (let i = 0; i < p.length; i++) for (let dy = -1; dy <= 1; dy++) for (let dx = -1; dx <= 1; dx++) { const a = p[i][0] + dx, b = p[i][1] + dy; if (solid(a, b) && !seen[at(a, b)]) { seen[at(a, b)] = parts.length + 1; p.push([a, b]); } } parts.push(p); }
  const most = Math.max(...parts.map(p => p.length)); for (const p of parts) if (p.length === most || name !== 'attack' && p.length > 12) for (const [x, y] of p) { let c = im.get(x, y).slice(0, 3); const [H, s, v] = hsv(c); if (y > top + 28 && H > 180 && H < 250 && s > .4 && v > 110) c = [150, 92, 42]; o.set(x, y, c); } return o; }
/** Olhos do mesmo azul do Guerreiro: e a mesma pessoa. O colete, tambem verde, comeca abaixo desta faixa. */
function eyes(im) { const o = im.clone?.() ?? pull(im, (x, y) => [x, y]), a = crown(im); for (let y = a + 12; y < a + 24; y++) for (let x = 0; x < im.w; x++) if (im.alpha(x, y) > 127) { const [H, s] = hsv(im.get(x, y)); if (H > 62 && H < 165 && s > .3) o.set(x, y, [87, 112, 132]); } return o; }
/** No passo de costas o gerador pos uma mecha solta ao lado da cabeca: usa a cabeca do primeiro quadro, na altura de cada um. */
function sameHead(im, ref) { const o = new Img(im.w, im.h), a = crown(im), b = crown(ref); for (let y = 0; y < im.h; y++) for (let x = 0; x < im.w; x++) { const head = y < a + 20, sy = head ? y - a + b : y, s = head ? ref : im; if (sy >= 0 && s.alpha(x, sy) > 127) o.set(x, y, s.get(x, sy).slice(0, 3)); } return o; }
/** Desloca lendo da origem, para nunca abrir frestas. */
const pull = (im, f) => { const o = new Img(im.w, im.h); for (let y = 0; y < im.h; y++) for (let x = 0; x < im.w; x++) { const [a, b] = f(x, y); if (a >= 0 && b >= 0 && a < im.w && b < im.h && im.alpha(a, b) > 127) o.set(x, y, im.get(a, b).slice(0, 3)); } return o; };
const pad = im => (im.h - REST) >> 1;
function breathe(im) { const o = new Img(im.w, im.h), w = WAIST + pad(im); for (let y = 0; y < im.h; y++) for (let x = 0; x < im.w; x++) { const from = y > w ? y : y - 1; if (from >= 0 && im.alpha(x, from) > 127) o.set(x, y, im.get(x, from).slice(0, 3)); } return o; }
/** Recuo do golpe recebido: o corpo inclina para tras, os pes ficam. */
const recoil = (im, d, px) => { const sx = d.includes('west') ? 1 : d.includes('east') ? -1 : 0, sy = d === 'south' ? -1 : d === 'north' ? 1 : 0, foot = FEET + pad(im); return pull(im, (x, y) => { const k = Math.round(px * Math.max(0, foot - y) / 60); return [x - sx * k, y - Math.round(sy * k * .5)]; }); };

function shield(o, X, Y, hw) { const h = 11, half = v => v < -.1 ? 1 : Math.sqrt(Math.max(0, 1 - ((v + .1) / 1.1) ** 2.2)), inside = (x, y) => Math.abs(y) <= h && Math.abs(x) <= hw * half(y / h) + .3;
  for (let y = -h; y <= h; y++) for (let x = -hw; x <= hw; x++) { if (!inside(x, y)) continue; const near = r => !inside(x - r, y) || !inside(x + r, y) || !inside(x, y - r) || !inside(x, y + r), u = x / hw, sun = Math.hypot(x * 7 / hw, y + 1.5); let c = near(1) ? LINE : near(2) ? T.loiro[u < 0 ? 4 : 2] : T.azulC[u < -.25 ? 3 : u < .35 ? 2 : 1]; if (!near(2) && (sun < 2.3 || sun < 5 && (Math.abs(x) < .6 || Math.abs(y + 1.5) < .6))) c = T.loiro[sun < 1.5 ? 5 : 4]; o.set(X + x, Y + y, c); } }
function armed(im, d, ground) { const o = new Img(im.w + 24, im.h), top = crown(im); let sx = 0, n = 0; for (let y = top; y < top + 26; y++) for (let x = 0; x < im.w; x++) if (im.alpha(x, y) > 127) { const [H, s, v] = hsv(im.get(x, y)); if ((H < 45 || H > 335) && s > .4 && v > 60) { sx += x; n++; } }
  const cx = Math.round(sx / n) + 12, [dx, dy, hw, behind] = SHIELD[d], put = () => ground ? shield(o, (im.w >> 1) + 12 + (d.includes('west') ? 20 : -20), FEET + pad(im) - 8, 7) : shield(o, cx + dx, top + dy, hw), body = () => { for (let y = 0; y < im.h; y++) for (let x = 0; x < im.w; x++) if (im.alpha(x, y) > 127) o.set(x + 12, y, im.get(x, y).slice(0, 3)); };
  if (behind || ground) { put(); body(); } else { body(); put(); } return o; }

function sheet(id, name, cell, frames, fps, loop, draw) { const [fw, fh, ax, ay] = cell, s = new Img(fw * frames, fh * 8);
  DIRS.forEach((d, row) => { for (let i = 0; i < frames; i++) { const { im, feet } = draw(d, i), dx = ax - (im.w >> 1), dy = ay + 2 - feet; for (let y = 0; y < im.h; y++) for (let x = 0; x < im.w; x++) { if (im.alpha(x, y) < 128) continue; const cx = x + dx, cy = y + dy; if (cx < 1 || cy < 1 || cx > fw - 2 || cy > fh - 2) throw new Error(`${id} ${name}: fora da celula, ${d} quadro ${i} (${cx}, ${cy})`); s.set(i * fw + cx, row * fh + cy, im.get(x, y).slice(0, 3)); } } });
  const file = `Characters/${id}/${id}_${name}.png`; fs.mkdirSync(path.join(OUT, 'Characters', id), { recursive: true }); s.save(path.join(OUT, file)); return { name, file, frames, fps, loop }; }

const made = [], want = process.argv[2] ? new RegExp(process.argv[2]) : /./, HERO = [140, 120, 70, 83], NPC = [112, 112, 56, 93];
for (const [id, de, withShield, q, wash] of [['guerreiro', 'guerreiro', false, GUERREIRO, clean], ['guerreiro_escudo', 'guerreiro', true, GUERREIRO, clean], ['aprendiz', 'aprendiz', false, APRENDIZ, cleanNovice], ['aprendiz_escudo', 'aprendiz', true, APRENDIZ, cleanNovice], ['arqueiro', 'arqueiro', false, ARQUEIRO, cleanArcher]]) { if (!want.test(id)) continue;
  const end = (im, d, ground) => { const o = withShield ? armed(im, d, ground) : im; return { im: o, feet: FEET + pad(im) }; }, look = de === 'aprendiz' ? eyes : im => im, low = de === 'aprendiz' ? 0 : 1, still = d => look(raw(`${de}/rotacoes/${d}`)), hit = (d, i) => look(wash(raw(`${de}/attack/${d}_${i}`), 'attack')), step = (d, i) => { const im = raw(`${de}/walk/${d}_${i}`); return de === 'aprendiz' && d === 'north' && i > 0 && i < 4 ? sameHead(im, raw(`${de}/walk/${d}_0`)) : look(im); };
  made.push({ id, fw: HERO[0], fh: HERO[1], ax: HERO[2], ay: HERO[3], anims: [
    sheet(id, 'idle', HERO, 4, 3, true, (d, i) => end(i < 2 ? still(d) : breathe(still(d)), d)),
    sheet(id, 'walk', HERO, 8, 12, true, (d, i) => end(step(d, i), d)),
    sheet(id, 'attack', HERO, 6, 12, false, (d, i) => end(hit(d, q.attack[d][i]), d)),
    sheet(id, 'hit', HERO, 2, 8, false, (d, i) => end(recoil(still(d), d, i ? 2 : 4), d)),
    sheet(id, 'death', HERO, 5, 8, false, (d, i) => end(wash(raw(`${de}/death/${d}_${q.fall[d][i]}`), 'death'), d, i > low)),
    sheet(id, 'skill', HERO, 6, 9, false, (d, i) => end(i === 0 || i === 5 ? still(d) : i % 2 ? hit(d, q.raise[d]) : breathe(hit(d, q.raise[d])), d)),
    ...(q.sit ? [sheet(id, 'sit', HERO, 4, 10, false, (d, i) => end(look(wash(raw(`${de}/sit/${d}_${q.sit[d][i]}`), 'sit')), d, i > 0))] : [])] }); }
for (const [id, m] of Object.entries(MORADORES)) { if (!want.test(id)) continue;
  const low = im => { const o = new Img(im.w, im.h); for (let y = 0; y < im.h; y++) for (let x = 0; x < im.w; x++) { const from = y > m.cintura ? y : y - 1; if (from >= 0 && im.alpha(x, from) > 127) o.set(x, y, im.get(x, from).slice(0, 3)); } return o; };
  made.push({ id, fw: NPC[0], fh: NPC[1], ax: NPC[2], ay: NPC[3], anims: [
    sheet(id, 'idle', NPC, 4, 3, true, (d, i) => ({ im: i < 2 ? pose(id, d) : low(pose(id, d)), feet: m.pes })),
    sheet(id, 'walk', NPC, 8, 12, true, (d, i) => m.anda ? andar(id, d, i) : { im: passo(id, d, i), feet: m.pes })] }); }
/** Monstros das Minas: quadros por direcao, na ordem de DIRS. Ficam de fora os que o gerador encheu de faisca ou poeira; o efeito do golpe e do jogo. */
const porDir = (...q) => { const m = Object.fromEntries(DIRS.map((d, i) => [d, [...q[i]].map(Number)])); return d => m[d]; }, pes = (...p) => Object.fromEntries(DIRS.map((d, i) => [d, p[i]]));
const MINAS = {
  mob_morcego: { de: 'morcego', cintura: 40, voa: 14, pes: pes(76, 77, 80, 76, 75, 76, 80, 77), golpe: porDir('123457', '012346', '012456', '012346', '033456', '012356', '122346', '012456'), queda: porDir('34568', '34568', '12358', '12358', '34568', '12358', '34568', '12358') },
  mob_rastejador: { de: 'rastejador', cintura: 40, pes: pes(79, 77, 73, 72, 74, 72, 74, 77), golpe: porDir('234678', '123678', '124567', '123567', '123457', '123457', '123567', '234678'), queda: porDir('12344', '12344', '12344', '12344', '12333', '12344', '12344', '12344'), apaga: [1, 1, 1, .78, .6] },
  mob_golem: { de: 'golem', cintura: 52, pes: pes(80, 82, 82, 81, 78, 81, 82, 82), golpe: porDir('234778', '123678', '123678', '012357', '123678', '123678', '123568', '123568'), queda: porDir('12348', '23468', '12678', '23458', '00458', '24568', '12678', '01248') },
  mob_sentinela: { de: 'sentinela', cintura: 50, pes: pes(83, 84, 83, 82, 82, 82, 83, 84), golpe: porDir('233457', '123458', '123456', '022457', '123457', '123457', '123457', '123457'), queda: porDir('12348', '14568', '03458', '23458', '45678', '23458', '23458', '12678') },
  // o martelo mudava de cor e de mao em tres lados: eles usam o lado oposto espelhado
  mob_kargath: { de: 'kargath', cela: [176, 168, 88, 128], cintura: 70, espelho: { west: 'east', 'north-west': 'north-east', 'south-east': 'south-west' }, pes: pes(109, 113, 114, 112, 109, 112, 114, 113), golpe: porDir('123568', '122678', '123678', '123678', '123678', '123678', '123678', '122678'), queda: porDir('12348', '23478', '03458', '23478', '34568', '23478', '03458', '23478') } };
const virar = im => { const o = new Img(im.w, im.h); for (let y = 0; y < im.h; y++) for (let x = 0; x < im.w; x++) if (im.alpha(x, y) > 127) o.set(im.w - 1 - x, y, im.get(x, y).slice(0, 3)); return o; };
const apagar = (im, k) => { const o = new Img(im.w, im.h); for (let y = 0; y < im.h; y++) for (let x = 0; x < im.w; x++) if (im.alpha(x, y) > 127) o.set(x, y, im.get(x, y).slice(0, 3).map((v, i) => Math.round(v * k + (1 - k) * [30, 20, 36][i]))); return o; };
/** Lascas, poeira e faiscas soltas do corpo saem; o corpo e o rastro da lamina ficam. */
function semLascas(im) { const o = new Img(im.w, im.h), seen = new Uint8Array(im.w * im.h), parts = [], ok = (x, y) => x >= 0 && y >= 0 && x < im.w && y < im.h && im.alpha(x, y) > 127 && !seen[y * im.w + x];
  for (let y = 0; y < im.h; y++) for (let x = 0; x < im.w; x++) { if (!ok(x, y)) continue; const p = [[x, y]]; seen[y * im.w + x] = 1; for (let i = 0; i < p.length; i++) for (let dy = -1; dy <= 1; dy++) for (let dx = -1; dx <= 1; dx++) { const a = p[i][0] + dx, b = p[i][1] + dy; if (ok(a, b)) { seen[b * im.w + a] = 1; p.push([a, b]); } } parts.push(p); }
  const most = Math.max(...parts.map(p => p.length)); for (const p of parts) if (p.length === most || p.length > 90) for (const [x, y] of p) o.set(x, y, im.get(x, y).slice(0, 3)); return o; }
const chao = im => { for (let y = im.h - 1; y > 0; y--) for (let x = 0; x < im.w; x++) if (im.alpha(x, y) > 127) return y; return 0; };
/** Monstros: quadros escolhidos em cada direcao. No ataque, o quarto e o do impacto (0,25 s). */
const MOBS = { mob_ramalto: { de: 'ramalto', cintura: 63, pes: { south: 85, 'south-west': 86, west: 87, 'north-west': 87, north: 87, 'north-east': 87, east: 86, 'south-east': 86 },
  golpe: d => d === 'north-west' ? [7, 6, 0, 1, 3, 5] : [0, 1, 2, 3, 5, 7], queda: d => d === 'south-west' ? [1, 3, 5, 6, 8] : [1, 2, 3, 5, 8] }, ...MINAS };
for (const [id, m] of Object.entries(MOBS)) { if (!want.test(id)) continue; const C = m.cela ?? NPC;
  const lado = (a, d, f) => { const e = m.espelho?.[d], im = arte(`${m.de}/${a}/${e ?? d}${f}.png`); return e ? virar(im) : im; }, still = d => lado('rotacoes', d, ''), low = im => pull(im, (x, y) => [x, y > m.cintura ? y : y - 1]);
  const at = (a, d, f) => { const q = lado(a, d, '_' + f), im = id in MINAS && a !== 'walk' ? semLascas(q) : q; return { im, feet: m.pes[d] + ((im.h - still(d).h) >> 1) }; };
  const back = (d, px) => { const sx = d.includes('west') ? 1 : d.includes('east') ? -1 : 0, sy = d === 'south' ? -1 : d === 'north' ? 1 : 0; return pull(still(d), (x, y) => { const k = Math.round(px * Math.max(0, m.pes[d] - y) / 60); return [x - sx * k, y - Math.round(sy * k * .5)]; }); };
  made.push({ id, fw: C[0], fh: C[1], ax: C[2], ay: C[3], anims: [
    sheet(id, 'idle', C, 4, m.voa ? 8 : 3, true, (d, i) => m.voa ? at('walk', d, i * 2) : { im: i < 2 ? still(d) : low(still(d)), feet: m.pes[d] }),
    sheet(id, 'walk', C, 8, 12, true, (d, i) => at('walk', d, i)),
    sheet(id, 'attack', C, 6, 12, false, (d, i) => at('attack', d, m.golpe(d)[i])),
    sheet(id, 'hit', C, 2, 8, false, (d, i) => ({ im: back(d, i ? 2 : 4), feet: m.pes[d] })),
    sheet(id, 'death', C, 5, 8, false, (d, i) => { const q = at('death', d, m.queda(d)[i]); if (m.apaga) q.im = apagar(q.im, m.apaga[i]); if (m.voa && i > 1) q.feet = Math.round(i > 2 ? chao(q.im) : (q.feet + chao(q.im)) / 2); return q; })] }); } // quem voa cai ate o chao
const file = path.join(ART, 'characters.json'), list = JSON.parse(fs.readFileSync(file, 'utf8')).characters.filter(q => !made.some(m => m.id === q.id)).concat(made).sort((a, b) => a.id < b.id ? -1 : 1);
if (OUT === ART) fs.writeFileSync(file, JSON.stringify({ characters: list }, null, 1)); console.log(made.length, 'personagens');
