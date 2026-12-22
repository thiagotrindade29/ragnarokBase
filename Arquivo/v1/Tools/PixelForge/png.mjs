// Leitor minimo dos PNGs gerados por core.mjs (RGBA8, filtro 0)
import fs from 'node:fs'; import zlib from 'node:zlib'; import { Img } from './core.mjs';
export function load(f) {
  const b = fs.readFileSync(f); let p = 8, w, h; const id = [];
  while (p < b.length) { const l = b.readUInt32BE(p), t = b.toString('ascii', p + 4, p + 8), d = b.subarray(p + 8, p + 8 + l); if (t === 'IHDR') { w = d.readUInt32BE(0); h = d.readUInt32BE(4); } if (t === 'IDAT') id.push(d); p += 12 + l; }
  const r = zlib.inflateSync(Buffer.concat(id)), o = new Img(w, h); for (let y = 0; y < h; y++) o.d.set(r.subarray(y * (w * 4 + 1) + 1, (y + 1) * (w * 4 + 1)), y * w * 4); return o;
}
