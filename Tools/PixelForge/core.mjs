// PixelForge - nucleo: imagem RGBA, PNG, ruido, paletas. Sem dependencias externas.
import zlib from 'node:zlib';
import fs from 'node:fs';
import path from 'node:path';
import { fileURLToPath } from 'node:url';

export const ROOT = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..', '..');
export const ART = path.join(ROOT, 'Assets', 'Sprites');
export const TILE = 32;

// ---------- PNG ----------
const CRC = new Uint32Array(256).map((_, n) => {
  let c = n;
  for (let k = 0; k < 8; k++) c = c & 1 ? 0xedb88320 ^ (c >>> 1) : c >>> 1;
  return c >>> 0;
});
function crc(buf) {
  let c = 0xffffffff;
  for (let i = 0; i < buf.length; i++) c = CRC[(c ^ buf[i]) & 255] ^ (c >>> 8);
  return (c ^ 0xffffffff) >>> 0;
}
function chunk(type, data) {
  const len = Buffer.alloc(4); len.writeUInt32BE(data.length);
  const body = Buffer.concat([Buffer.from(type, 'ascii'), data]);
  const c = Buffer.alloc(4); c.writeUInt32BE(crc(body));
  return Buffer.concat([len, body, c]);
}

export class Img {
  constructor(w, h) { this.w = w; this.h = h; this.d = new Uint8ClampedArray(w * h * 4); }
  set(x, y, c, a = 255) {
    x |= 0; y |= 0;
    if (x < 0 || y < 0 || x >= this.w || y >= this.h) return;
    const i = (y * this.w + x) * 4;
    this.d[i] = c[0]; this.d[i + 1] = c[1]; this.d[i + 2] = c[2]; this.d[i + 3] = a;
  }
  alpha(x, y) { return x < 0 || y < 0 || x >= this.w || y >= this.h ? 0 : this.d[(y * this.w + x) * 4 + 3]; }
  get(x, y) { const i = (y * this.w + x) * 4; return [this.d[i], this.d[i + 1], this.d[i + 2], this.d[i + 3]]; }
  // copia com teste de alfa (pixel art nao usa meio-tom de alfa, exceto sombras)
  blit(src, dx, dy, sx = 0, sy = 0, w = src.w, h = src.h) {
    for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) {
      const X = dx + x, Y = dy + y;
      if (X < 0 || Y < 0 || X >= this.w || Y >= this.h) continue;
      const i = ((sy + y) * src.w + sx + x) * 4, a = src.d[i + 3];
      if (!a) continue;
      const j = (Y * this.w + X) * 4;
      if (a === 255 || !this.d[j + 3]) { this.d[j] = src.d[i]; this.d[j + 1] = src.d[i + 1]; this.d[j + 2] = src.d[i + 2]; this.d[j + 3] = Math.max(a, this.d[j + 3]); }
      else { const k = a / 255; for (let q = 0; q < 3; q++) this.d[j + q] = this.d[j + q] * (1 - k) + src.d[i + q] * k; }
    }
  }
  crop(x, y, w, h) { const o = new Img(w, h); o.blit(this, 0, 0, x, y, w, h); return o; }
  scale(k) {
    const o = new Img(this.w * k, this.h * k);
    for (let y = 0; y < o.h; y++) for (let x = 0; x < o.w; x++) { const c = this.get((x / k) | 0, (y / k) | 0); o.set(x, y, c, c[3]); }
    return o;
  }
  bg(c) { const o = new Img(this.w, this.h); for (let y = 0; y < o.h; y++) for (let x = 0; x < o.w; x++) o.set(x, y, c); o.blit(this, 0, 0); return o; }
  save(file) {
    const raw = Buffer.alloc((this.w * 4 + 1) * this.h);
    for (let y = 0; y < this.h; y++) Buffer.from(this.d.buffer, y * this.w * 4, this.w * 4).copy(raw, y * (this.w * 4 + 1) + 1);
    const ihdr = Buffer.alloc(13);
    ihdr.writeUInt32BE(this.w, 0); ihdr.writeUInt32BE(this.h, 4); ihdr[8] = 8; ihdr[9] = 6;
    fs.mkdirSync(path.dirname(file), { recursive: true });
    fs.writeFileSync(file, Buffer.concat([Buffer.from([137, 80, 78, 71, 13, 10, 26, 10]), chunk('IHDR', ihdr), chunk('IDAT', zlib.deflateSync(raw, { level: 9 })), chunk('IEND', Buffer.alloc(0))]));
  }
}

// ---------- aleatorio e ruido ----------
export function rng(seed) {
  let a = seed >>> 0;
  return () => { a = (a + 0x6d2b79f5) | 0; let t = Math.imul(a ^ (a >>> 15), 1 | a); t = (t + Math.imul(t ^ (t >>> 7), 61 | t)) ^ t; return ((t ^ (t >>> 14)) >>> 0) / 4294967296; };
}
export function hash(x, y = 0, z = 0) {
  let h = Math.imul(x | 0, 374761393) ^ Math.imul(y | 0, 668265263) ^ Math.imul(z | 0, 2147483647 - 1640531);
  h = Math.imul(h ^ (h >>> 13), 1274126177); h = Math.imul(h ^ (h >>> 15), 1597334677);
  return ((h ^ (h >>> 16)) >>> 0) / 4294967296;
}
const mod = (a, n) => ((a % n) + n) % n;
// ruido de valor; period>0 torna toroidal (em celulas)
export function noise(x, y, seed = 0, period = 0) {
  const X = Math.floor(x), Y = Math.floor(y), fx = x - X, fy = y - Y;
  const u = fx * fx * (3 - 2 * fx), v = fy * fy * (3 - 2 * fy);
  const g = (i, j) => period ? hash(mod(i, period), mod(j, period), seed) : hash(i, j, seed);
  const a = g(X, Y), b = g(X + 1, Y), c = g(X, Y + 1), d = g(X + 1, Y + 1);
  return a + (b - a) * u + (c - a) * v + (a - b - c + d) * u * v;
}
export const clamp = (v, a, b) => v < a ? a : v > b ? b : v;

// ---------- paletas: escuro -> claro, com hue shift (sombra fria, luz quente) ----------
const hex = s => s.split(' ').map(h => [parseInt(h.slice(0, 2), 16), parseInt(h.slice(2, 4), 16), parseInt(h.slice(4, 6), 16)]);
export const P = Object.fromEntries(Object.entries({
  pave: '6a5f78 8d8191 aca0a5 c5bab5 d8cfc4 e8e1d3 f6f1e4',
  stone: '3b3550 5a5270 7d748c a0979f c0b7b2 dcd5c8 f3eee0',
  slate: '2a2c48 3f4567 5b6788 7f8ea6 a6b5c1 cbd7d8 eaf1ea',
  grass: '1f4f45 2a6a45 3a8545 549f48 74b64c 99cb58 c6e27a',
  leaf: '15323f 1b4d48 25694a 3b8a4b 62ab4d 95cb58 cfe981',
  pine: '122a3e 163f4a 1d5850 2f7655 52965a 82b768 b9d98a',
  blossom: '5a2a52 86406d b45b85 d97f9d f0a5b3 fbcaca fff0e6',
  autumn: '4d2036 7a2f38 a84a35 d06f36 e99a42 f7c55e fdeb98',
  sett: '33283a 52434d 6f5d5e 8a7469 a38b76 bba488 d2bf9f',
  flag: '4a4150 6c6066 8c7f7b a8998c c0b19d d5c8b0 e8dfc8',
  moss: '1c3a3a 2a5440 3c6d3f 578744 78a24a 9fbc5c c9d984',
  terra: '3a1c30 5e2a35 85403c a65c48 c27c5a d9a074 eec99a',
  slateB: '1c2340 2a3a5a 3b5674 52748c 7197a3 99bab8 c9dccd',
  shake: '2a1d2b 45302f 644637 826045 a07e59 bd9f75 d9c49c',
  thatch: '4a2f35 74503c 9d7444 c09a55 dabb6d eed58d faebb8',
  brick: '3c2030 5f3339 824a43 a0654f b98264 d0a380 e6c8a4',
  oakLeaf: '10262f 163f3c 1f5a40 337a42 559a43 88bb4b c5dc71',
  lime: '1b3d38 27603f 3c8440 62a743 8fc34b bddb62 e6f09a',
  fern: '12333a 195048 22704c 36904f 5bae55 8fca66 c8e592',
  dirt: '5a3b45 7a5450 976f5c b38b6b c9a67e dcc197 eedcb8',
  wood: '2d1a2a 48292f 693e34 8c5a3d ae7a4d cd9f66 e8c98f',
  woodDark: '1f1424 33202c 4b2f33 67433b 855c48 a57c5c c6a27a',
  plaster: '80677c a48b93 c6aea4 dfcbb4 eedfc6 f8eedb fffaf0',
  plasterY: '7d5a64 a87f6e cda37b e5c48f f2dba8 faebc6 fff8e4',
  red: '451c37 70263e 9c3540 c54e43 e0734c f1a065 fbd08f',
  blue: '1d2150 283a78 37589e 4c7fc0 70a7d9 a0cfeb d6f1f8',
  teal: '14304a 1a4b5e 226d72 339185 5db596 94d5aa cdf0c6',
  purple: '2b1b4a 44296b 643c8c 875aaa ab81c6 cfaddf efdaf2',
  orange: '58243a 8a3839 b9553a dd7a3f f0a14e f9c76e fdeba6',
  green: '1b3a3f 235645 33764a 4f974f 7ab85a acd473 dcf0a4',
  gold: '4f2b3a 7d4a38 ab733a d5a042 f1cc5a fbe88e fffbd0',
  iron: '232440 383c5c 565d7c 7c879e a7b4c1 d0dbdf f6fbf8',
  silver: '2b2c4e 4d5378 7a84a4 a7b2c6 cdd7e0 eaf1f2 ffffff',
  royal: '161848 1f2c80 2a4bb4 3a6ede 6496ee 9cc2f6 d8ecfc',
  water: '1f4a86 2c6cac 3f92c9 5fb6de 8bd4ea bfeaf3 f4fdfc',
  white: '6d6488 938bab b7b1c8 d4d0de e8e6ec f6f5f5 ffffff',
  black: '16121f 221c2e 322a41 463c57 5f546f 7d7389 a19aa8',
  pink: '5b2450 8c3767 bb5080 dd7599 f1a0b4 facacd fff0ea',
  skin: '7a3f4a a85e56 cf8a6c e9b088 f7cfa4 fee3c0 fff3dc',
  skinTan: '53293a 7c4141 a5634d c98a62 deab7d efc99b fbe4c0',
  skinDark: '2f1a2c 4a2b35 6b413f 8c5a4a ab775b c9987a e3bf9f',
  hairBrown: '2f1a2b 4b2a33 6d3f38 91593f b57a4c d5a063 f0cc8d',
  hairBlond: '6b3f3a 97653f c08f47 dfb656 f2d674 fbeba0 fffbd8',
  hairBlue: '202354 2f3f82 4465ab 6490cb 8fb9e2 bedcf0 eef9fb',
  hairPink: '5f2650 933d6c c25a86 e27f9f f4a8b9 fccfd3 fff2ee',
  hairSilver: '4b4768 6c6989 9190aa b5b6c6 d3d6dd eaedee ffffff',
  hairGreen: '17383f 205648 317a52 509d5a 80bf69 b4db84 e4f3b4',
  hairRed: '47182f 742338 a43640 cf553f ea7f49 f7ac63 fdd996',
  hairBlack: '15111f 211b30 312a47 473f63 655d83 8b85a5 b6b2c7',
  glass: '26305c 35508a 4d7db3 78aed2 aed7e4 dff3ea fffff0',
  glow: 'a8542f d58235 f4b03f fdd35f ffeb8f fff7c4 ffffff',
}).map(([k, v]) => [k, hex(v)]));

export const SHADOW = [38, 28, 74];
export function tone(ramp, t) { return ramp[clamp(Math.round(t), 0, ramp.length - 1)]; }
