// Verifica consistencia entre JSONs, PNGs e mapa: node Tools/PixelForge/check.mjs
import fs from 'node:fs'; import path from 'node:path'; import { ART, ROOT } from './core.mjs'; import { load } from './png.mjs';
const J = f => JSON.parse(fs.readFileSync(f, 'utf8')), O = J(path.join(ART, 'objects.json')).objects, C = J(path.join(ART, 'characters.json')).characters, MAPS = ['solverde', 'campos_do_sul'].map(m => J(path.join(ROOT, `Assets/Resources/Maps/${m}.json`))), err = []; let n = 0;
const size = (f, w, h) => { n++; const i = load(path.join(ART, f)); if (i.w !== w || i.h !== h) err.push(`${f}: ${i.w}x${i.h}, esperado ${w}x${h}`); return i; };
for (const o of O) { size(o.file, o.w * o.frames, o.h); if (o.shadow) size(o.shadow, o.sw, o.sh); if (!o.upper && !o.flat && (o.ax < 0 || o.ax > o.w || o.ay < 0 || o.ay > o.h)) err.push(o.id + ': ancora fora do sprite'); }
for (const c of C) { for (const a of c.anims) { const i = size(a.file, c.fw * a.frames, c.fh * 8); for (let d = 0; d < 8; d++) for (let k = 0; k < a.frames; k++) { let px = 0, cut = 0; for (let y = 0; y < c.fh; y++) for (let x = 0; x < c.fw; x++) if (i.alpha(k * c.fw + x, d * c.fh + y)) { px++; if (!x || !y || x === c.fw - 1 || y === c.fh - 1) cut++; } if (px < 300) err.push(`${c.id}/${a.name} dir ${d} quadro ${k}: vazio`); if (cut) err.push(`${c.id}/${a.name} dir ${d} quadro ${k}: ${cut} px na borda`); } } }
for (const M of MAPS) {
const T = M.width * M.height; for (const [k, max] of [['ground', 64], ['dirt', 256], ['flag', 256], ['curb', 256], ['water', 256], ['grass', 256], ['sun', 512], ['decals', 32]]) if (M[k] && M[k].length !== T || M[k]?.some(v => v < -1 || v >= max)) err.push('camada ' + k);
const ids = new Set(O.map(o => o.id)), cs = new Set(C.map(c => c.id)); M.objects.forEach(o => ids.has(o.id) || err.push('objeto ' + o.id)); M.npcs.forEach(p => cs.has(p.sprite) || err.push('npc ' + p.sprite));
if (M.collision.length !== M.height * 2 || M.collision.some(r => r.length !== M.width * 2)) err.push('colisao');
M.zones.forEach(z => cs.has(z.monster) || err.push('monstro ' + z.monster)); M.exits.forEach(e => MAPS.some(o => o.scene === e.to) || err.push('saida para ' + e.to));
}
console.log(`${n} PNGs, ${O.length} objetos, ${C.length} personagens`); console.log(err.length ? err.join('\n') : 'OK'); process.exit(err.length ? 1 : 0);
