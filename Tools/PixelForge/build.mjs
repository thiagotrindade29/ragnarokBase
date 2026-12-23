// Gera toda a arte em paralelo: node build.mjs [filtro]
import { Worker, isMainThread, parentPort } from 'node:worker_threads';
import os from 'node:os'; import fs from 'node:fs'; import path from 'node:path';
import { ART } from './core.mjs';
import { CATALOG, PLANTS, make } from './objects.mjs';
const chars = await import('./characters.mjs').catch(e => { if (e.code !== 'ERR_MODULE_NOT_FOUND') throw e; return { CAST: {} }; });
// o Guerreiro e quatro moradores agora saem de pixellab.mjs: aqui ficam os monstros, o protagonista anterior e os outros NPCs
for (const id of Object.keys(chars.CAST)) if (/^guerreiro|^npc_(guard|smith|merchant|mage)$/.test(id)) delete chars.CAST[id];
const dirOf = n => PLANTS[n] ? 'Vegetation' : /^(house|shop|inn|guild|chapel|library|windmill|warehouse|stable|fish_house|wall|tower|gate|ruin|terrace|stairs|lowwall)/.test(n) ? 'Buildings' : 'Props';

if (!isMainThread) {
  parentPort.on('message', j => {
    if (j.kind === 'char') { parentPort.postMessage({ j, meta: chars.build(j.name, j.anim) }); return; }
    const r = make(j.name), d = dirOf(j.name), f = path.join(ART, d, j.name + '.png');
    r.im.save(f); r.shadow?.save(path.join(ART, d, j.name + '_shadow.png'));
    parentPort.postMessage({ j, meta: { id: j.name, file: `${d}/${j.name}.png`, w: r.im.w / r.frames, h: r.im.h, ax: r.im.ax, ay: r.im.ay, frames: r.frames, shadow: r.shadow ? `${d}/${j.name}_shadow.png` : '', sw: r.shadow?.w || 0, sh: r.shadow?.h || 0, sax: r.shadow?.ax || 0, say: r.shadow?.ay || 0, colW: r.col?.[0] || 0, colH: r.col?.[1] || 0, upper: r.layer === 'upper', flat: !!r.flat, poly: r.poly || [], lightX: r.light?.[0] || 0, lightY: r.light?.[1] || 0 } });
  });
} else {
  const flt = process.argv[2] ? new RegExp(process.argv[2]) : /./, t0 = Date.now();
  const jobs = [...Object.keys(chars.CAST).flatMap(name => chars.animsOf(name).map(anim => ({ kind: 'char', name, anim }))).sort((a, b) => (b.name === 'hero') - (a.name === 'hero')), ...['guild_hall', 'inn_tavern', 'fountain', ...Object.keys(CATALOG), ...Object.keys(PLANTS)].filter((n, i, a) => a.indexOf(n) === i).map(name => ({ kind: 'obj', name }))].filter(j => flt.test(j.name));
  if (!process.argv[2]) { (await import('./terrain.mjs')).build(); chars.fx(); await import('./items.mjs'); await import('./skills.mjs'); }
  const mf = path.join(ART, 'objects.json'), cf = path.join(ART, 'characters.json'), rd = (f, k) => { try { return Object.fromEntries(JSON.parse(fs.readFileSync(f, 'utf8'))[k].map(o => [o.id, o])); } catch { return {}; } };
  const objs = rd(mf, 'objects'); for (const k in objs) if (!CATALOG[k] && !PLANTS[k]) delete objs[k];
  const cs = rd(cf, 'characters'); let left = jobs.length;
  await new Promise((ok, no) => { for (let i = 0; i < Math.min(jobs.length, Math.max(2, os.cpus().length - 2)); i++) { const w = new Worker(new URL(import.meta.url)); const next = () => { const j = jobs.shift(); j ? w.postMessage(j) : w.terminate(); }; w.on('error', no); w.on('message', ({ j, meta }) => { if (j.kind === 'char') { const old = cs[meta.id]?.anims.filter(a => a.name !== j.anim) || [], ord = chars.animsOf(j.name); meta.anims = [...old, ...meta.anims].sort((a, b) => ord.indexOf(a.name) - ord.indexOf(b.name)); cs[meta.id] = meta; } else objs[meta.id] = meta;
    if (!left || left === 1) console.log('pronto em', ((Date.now() - t0) / 1000).toFixed(1) + 's'); if (!--left) ok(); next(); }); next(); } });
  const srt = o => Object.values(o).sort((a, b) => a.id < b.id ? -1 : 1);
  fs.writeFileSync(mf, JSON.stringify({ objects: srt(objs) }, null, 1)); fs.writeFileSync(cf, JSON.stringify({ characters: srt(cs) }, null, 1));
}
