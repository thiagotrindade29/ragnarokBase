// Folha de contato: node sheet.mjs saida.png largura escala nome...
import fs from 'node:fs'; import path from 'node:path'; import { Img, ART } from './core.mjs'; import { load } from './png.mjs';
const [out, W, k, ...names] = process.argv.slice(2), O = JSON.parse(fs.readFileSync(path.join(ART, 'objects.json'))).objects;
let x = 6, y = 6, row = 0; const im = new Img(+W, 2000), pl = [];
for (const n of names) { const o = O.find(q => q.id === n), s = load(path.join(ART, o.file)), sh = o.shadow && load(path.join(ART, o.shadow)); const w = o.w * o.frames + 30; if (x + w > +W) { x = 6; y += row + 10; row = 0; } pl.push([s, sh, o, x, y]); x += w; row = Math.max(row, o.h); }
const base = new Img(+W, y + row + 24); for (let j = 0; j < base.h; j++) for (let i = 0; i < base.w; i++) base.set(i, j, [150, 176, 120]);
for (const [s, sh, o, X, Y] of pl) { if (sh) base.blit(sh, X + o.ax - o.sax, Y + o.ay - o.say); base.blit(s, X, Y); }
base.scale(+k).save(out);
