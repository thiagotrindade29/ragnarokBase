// Folha de personagens: node csheet.mjs saida.png escala
import path from 'node:path'; import fs from 'node:fs'; import { Img, ART } from './core.mjs'; import { load } from './png.mjs';
const cs = JSON.parse(fs.readFileSync(path.join(ART, 'characters.json'))).characters, h = cs.find(c => c.id === 'hero'), o = new Img(900, 640);
for (let j = 0; j < o.h; j++) for (let i = 0; i < o.w; i++) o.set(i, j, [216, 207, 196]);
for (let d = 0; d < 8; d++) o.blit(load(path.join(ART, h.anims[0].file)), d * 72 - 20, -14, 0, d * h.fh, h.fw, h.fh);
const w = load(path.join(ART, h.anims[1].file)); for (let i = 0; i < 8; i++) { o.blit(w, i * 56 - 28, 58, i * h.fw, 0, h.fw, h.fh); o.blit(w, i * 56 + 424, 58, i * h.fw, 2 * h.fh, h.fw, h.fh); }
let x = -10; for (const [a, d] of [[2, 1], [5, 0]]) { const s = load(path.join(ART, h.anims[a].file)); for (let i = 0; i < 6; i++) { o.blit(s, x, 140, i * h.fw, d * h.fh, h.fw, h.fh); x += 72; } } x = -10; for (const a of [3, 4]) { const s = load(path.join(ART, h.anims[a].file)); for (let i = 0; i < h.anims[a].frames; i++) { o.blit(s, x, 236, i * h.fw, 6 * h.fh, h.fw, h.fh); x += 86; } }
cs.filter(c => c !== h).forEach((c, i) => { const s = load(path.join(ART, c.anims[0].file)); [0, 7, 2, 4].forEach((d, q) => o.blit(s, (i % 4) * 224 + q * 54, 340 + (i >> 2) * 94, 0, d * c.fh, c.fw, c.fh)); });
o.scale(+process.argv[3]).save(process.argv[2]);
