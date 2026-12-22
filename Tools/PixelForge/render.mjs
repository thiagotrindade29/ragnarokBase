// Compoe o mapa em PNG sem navegador: node render.mjs saida.png [raiz] [x y w h em tiles] [escala]
import fs from 'node:fs'; import path from 'node:path'; import { Img, ROOT } from './core.mjs'; import { load } from './png.mjs';
const [out, rootArg, X = 0, Y = 0, Wt = 0, Ht = 0, K = 1] = process.argv.slice(2), root = rootArg && rootArg !== '.' ? path.resolve(rootArg) : ROOT, A = path.join(root, fs.existsSync(path.join(root, 'Assets/Sprites')) ? 'Assets/Sprites' : 'Assets/Art'), J = f => JSON.parse(fs.readFileSync(f, 'utf8'));
const M = J(path.join(root, 'Assets/Resources/Maps/solverde.json')), O = Object.fromEntries(J(path.join(A, 'objects.json')).objects.map(o => [o.id, o])), C = Object.fromEntries(J(path.join(A, 'characters.json')).characters.map(o => [o.id, o]));
const T = 32, ox = X * T, oy = Y * T, W = (+Wt || M.width) * T, H = (+Ht || M.height) * T, im = new Img(W, H), sh = new Img(W, H), c = {}, L = f => c[f] ||= load(path.join(A, f));
for (const k of ['ground', 'dirt', 'flag', 'grass', 'decals']) { if (!M[k]) continue; const s = L(`Tiles/tiles_${k === 'ground' ? 'cobble' : k}.png`), n = s.w / T; for (let i = 0; i < M[k].length; i++) if (M[k][i] >= 0) im.blit(s, i % M.width * T - ox, (i / M.width | 0) * T - oy, M[k][i] % n * T, (M[k][i] / n | 0) * T, T, T); if (k === 'ground' && M.mosaicX > 0) { const m = L('Props/plaza_mosaic.png'); im.blit(m, M.mosaicX - m.w / 2 - ox, M.mosaicY - m.h / 2 - oy); } }
const D = o => { const m = O[o.id]; im.blit(L(m.file), o.x - m.ax - ox, o.y - m.ay - oy, 0, 0, m.w, m.h); };
M.objects.filter(o => O[o.id].flat).forEach(D);
for (const o of M.objects) { const m = O[o.id]; if (m.shadow) sh.blit(L(m.shadow), o.x - m.sax - ox, o.y - m.say - oy); } const P = [{ sprite: 'hero', x: M.spawnX, y: M.spawnY, dir: 0 }, ...M.npcs]; for (const p of P) sh.blit(L('Effects/char_shadow.png'), p.x - 14 - ox, p.y - 8 - oy);
const sa = M.shadowAlpha || 0.36; for (let i = 0; i < sh.d.length; i += 4) if (sh.d[i + 3]) for (let q = 0; q < 3; q++) im.d[i + q] = im.d[i + q] * (1 - sa) + sh.d[i + q] * sa;
for (const o of [...M.objects.filter(o => !O[o.id].flat && !O[o.id].upper), ...P].sort((a, b) => a.y - b.y)) if (o.id) D(o); else { const k = C[o.sprite]; im.blit(L(k.anims[0].file), o.x - k.ax - ox, o.y - k.ay - oy, 0, o.dir * k.fh, k.fw, k.fh); }
M.objects.filter(o => O[o.id].upper).forEach(D);
if (M.ambient) for (let i = 0; i < im.d.length; i++) if (i % 4 < 3) im.d[i] *= M.ambient[i % 4] / 255;
const g = L('Effects/lamp_glow.png'), gk = M.glow || 1; for (const o of M.objects) { const m = O[o.id]; if (!m.lightY) continue; const gx = o.x + m.lightX - g.w / 2 - ox | 0, gy = o.y - m.lightY - g.h / 2 - oy | 0; for (let y = 0; y < g.h; y++) for (let x = 0; x < g.w; x++) { const a = gx + x, b = gy + y; if (a < 0 || b < 0 || a >= W || b >= H) continue; const i = (b * W + a) * 4, j = (y * g.w + x) * 4, k = g.d[j + 3] / 255 * gk; for (let q = 0; q < 3; q++) im.d[i + q] += g.d[j + q] * k; } }
(+K > 1 ? im.scale(+K) : im).save(out);
