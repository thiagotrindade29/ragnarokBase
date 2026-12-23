// Leitor de PNG de 8 bits por canal (RGBA, RGB ou paleta) com todos os filtros: le os de core.mjs e os do PixelLab
import fs from 'node:fs'; import zlib from 'node:zlib'; import { Img } from './core.mjs';
export function load(file) {
  const b = fs.readFileSync(file), data = []; let p = 8, w, h, type, palette, clear;
  while (p < b.length) {
    const n = b.readUInt32BE(p), t = b.toString('latin1', p + 4, p + 8), c = b.subarray(p + 8, p + 8 + n);
    if (t === 'IHDR') { w = c.readUInt32BE(0); h = c.readUInt32BE(4); type = c[9]; if (c[8] !== 8 || c[12] || ![2, 3, 6].includes(type)) throw new Error('PNG nao suportado: ' + file); }
    if (t === 'PLTE') palette = c; if (t === 'tRNS') clear = c; if (t === 'IDAT') data.push(c); p += 12 + n;
  }
  const k = { 6: 4, 2: 3, 3: 1 }[type], s = w * k, r = zlib.inflateSync(Buffer.concat(data)), o = Buffer.alloc(s * h), im = new Img(w, h);
  for (let y = 0; y < h; y++) {
    const filter = r[y * (s + 1)];
    if (!filter) { r.copy(o, y * s, y * (s + 1) + 1, (y + 1) * (s + 1)); continue; }
    for (let x = 0; x < s; x++) {
      const left = x >= k ? o[y * s + x - k] : 0, up = y ? o[(y - 1) * s + x] : 0, corner = x >= k && y ? o[(y - 1) * s + x - k] : 0; let q = 0;
      if (filter === 1) q = left; else if (filter === 2) q = up; else if (filter === 3) q = left + up >> 1;
      else { const e = left + up - corner, a = Math.abs(e - left), c = Math.abs(e - up), d = Math.abs(e - corner); q = a <= c && a <= d ? left : c <= d ? up : corner; }
      o[y * s + x] = r[y * (s + 1) + 1 + x] + q;
    }
  }
  if (type === 6) { im.d.set(o); return im; }
  for (let i = 0; i < w * h; i++) type === 2 ? im.d.set([o[i * 3], o[i * 3 + 1], o[i * 3 + 2], 255], i * 4) : im.d.set([palette[o[i] * 3], palette[o[i] * 3 + 1], palette[o[i] * 3 + 2], clear?.[o[i]] ?? 255], i * 4);
  return im;
}
