// Leitura dos quadros originais do Guerreiro: direcoes, tons e separacao em partes (linha, cabelo, pele, metal...).
import path from 'node:path'; import { Img } from './core.mjs'; import { load } from './png.mjs';
const HERE = path.dirname(new URL(import.meta.url).pathname.replace(/^\/([A-Z]:)/i, '$1')), SRC = path.join(HERE, 'pixellab', 'guerreiro');
export const DIRS = ['south', 'south-west', 'west', 'north-west', 'north', 'north-east', 'east', 'south-east'];
export const LINE = [42, 10, 25], hex = s => s.split(' ').map(h => [0, 2, 4].map(i => parseInt(h.slice(i, i + 2), 16))), lum = c => c[0] * .3 + c[1] * .59 + c[2] * .11;

// tons do escuro ao claro, com a sombra puxada para o roxo como no original
export const T = { aco: hex('45405c 6a6c84 8a93a2 a9b4be cfd8de f9fdfc'),
  loiro: hex('5a2a1e 8a4a22 b8742c dc9f3c f3c862 fde79a'), preto: hex('1c1626 2a2338 3c3450 554b6c 746a8a 9a90a8'), ruivo: hex('5a1420 8a2420 b83c22 da5c2a f0863c fbb060'), rosa: hex('7a2850 ac3c6c d85c88 f084a4 fbacc0 ffd6de'),
  prata: hex('47405e 6a6684 9190a8 b7bac8 d8dde4 f6f9fb'), verdeE: hex('16302c 1f4a38 2f6844 4a8850 72a85c a2c874'), azulC: hex('24386a 325694 4a7cbc 6ea4d8 9ccaee cdeafa'),
  verde: hex('1c3a34 28563e 3c7648 5c9a54 88bc66 bada86'), vinho: hex('4a1230 701c36 98283a bc3e40 d8604c ec8c64'), roxo: hex('2c1a52 45297a 6440a0 865ec0 aa86da d0b4f0'), laranja: hex('6a2420 963a22 c25a28 e07e36 f2a452 fcca7e'),
  linho: hex('5c4a54 8a7468 b09a80 d2be9c e8dcbc faf4e0'), branco: hex('5a5878 8886a2 b0b0c4 d2d4e0 eceef4 ffffff'), couro: hex('3a1620 5c2a22 7e4028 a05c34 c27e46 dca264'), madeira: hex('4a2420 6e3a24 92542c b4743a cc944e e2b670'), marinho: hex('1e2244 2a3462 3a4c86 5068a8 7288c4 9cb0de')
};

// lamina marcada a mao nos quadros em que ela encosta na perneira: x0 y0 x1 y1
const BLADE = { 'walk/west_2': [17, 78, 40, 68], 'walk/east_3': [50, 72, 65, 88], 'walk/east_4': [49, 71, 63, 90], 'rotacoes/south-east': [30, 58, 36, 74], 'walk/south-east_0': [50, 74, 58, 89], 'walk/south-east_3': [51, 76, 58, 88], 'walk/south-east_4': [55, 73, 67, 87], 'walk/south-east_7': [57, 74, 71, 85] };

export const hsv = ([r, g, b]) => { const M = Math.max(r, g, b), d = M - Math.min(r, g, b), h = !d ? 0 : M === r ? ((g - b) / d + 6) % 6 : M === g ? (b - r) / d + 2 : (r - g) / d + 4; return [h * 60, M ? d / M : 0, M]; };
function blobs(w, h, inside, eight = true) { // manchas conexas
  const seen = new Uint8Array(w * h), out = []; for (let i = 0; i < w * h; i++) { if (seen[i] || !inside(i)) continue; const q = [i]; seen[i] = 1; for (let k = 0; k < q.length; k++) { const x = q[k] % w, y = q[k] / w | 0; for (let dy = -1; dy <= 1; dy++) for (let dx = -1; dx <= 1; dx++) { const X = x + dx, Y = y + dy, j = Y * w + X; if ((eight || !dx || !dy) && X >= 0 && Y >= 0 && X < w && Y < h && !seen[j] && inside(j)) { seen[j] = 1; q.push(j); } } } out.push(q); } return out;
}

/** Primeira linha do cabelo (o arco claro do golpe pode ficar mais alto que a cabeca). */
export function crown(im) { for (let y = 0; y < im.h; y++) { let n = 0; for (let x = 0; x < im.w; x++) if (im.alpha(x, y) > 127) { const [H, q, v] = hsv(im.get(x, y)); if ((H < 45 || H > 335) && q > .4 && v > 60) n++; } if (n >= 3) return y; } return 0; }

/** Quadro separado em partes: linha, cabelo, pele, metal, lamina, capa, ouro, calca, couro, olho. */
export function split(key) {
  const im = load(path.join(SRC, key + '.png')), { w, h } = im, R = new Array(w * h).fill(''), dir = key.split('/')[1].replace(/_\d+$/, ''); const top = crown(im);
  for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) { if (im.alpha(x, y) < 128) continue; const [H, s, v] = hsv(im.get(x, y)), head = y < top + 31;
    R[y * w + x] = v < 50 ? 'linha' : H >= 195 && H <= 278 && s > .27 ? head && y > top + 17 && y < top + 29 && !dir.startsWith('north') ? 'olho' : 'capa' : s <= .27 || H > 180 && H < 262 ? head && y < top + 29 && !dir.startsWith('north') ? 'olho' : 'metal' : v > 205 && s < .62 && H < 32 ? 'pele' : H >= 32 && s > .55 && v > 170 && !(head && y < top + 24) ? 'ouro' : H > 34 && s < .45 ? 'calca' : head ? 'cabelo' : 'couro'; }
  let sx = 0, n = 0; for (let i = 0; i < w * h; i++) if (R[i] === 'cabelo' || R[i] === 'pele' && (i / w | 0) < top + 31) { sx += i % w; n++; }
  // ombreira mais alta que o queixo: o que toca metal abaixo da cabeca e metal
  for (const b of blobs(w, h, i => R[i] === 'metal' || R[i] === 'olho')) if (b.length > 30) for (const i of b) R[i] = 'metal';
  const seg = BLADE[key]; let best = [];
  if (seg) { const [a, b, c, d] = seg, L = (c - a) ** 2 + (d - b) ** 2; for (let i = 0; i < w * h; i++) if (R[i] === 'metal') { const x = i % w, y = i / w | 0, t = Math.max(0, Math.min(1, ((x - a) * (c - a) + (y - b) * (d - b)) / L)); if (Math.hypot(x - a - t * (c - a), y - b - t * (d - b)) <= 2.7) best.push(i); } }
  else if (dir !== 'north-west') { let long = 0; for (const q of blobs(w, h, i => R[i] === 'metal')) { let mx = 0, my = 0, a = 0, b = 0, c = 0; for (const j of q) { mx += j % w / q.length; my += (j / w | 0) / q.length; } for (const j of q) { const X = j % w - mx, Y = (j / w | 0) - my; a += X * X; b += X * Y; c += Y * Y; } const t = Math.hypot(a - c, 2 * b), l1 = Math.sqrt(6 * (a + c + t) / q.length), l2 = Math.sqrt(6 * Math.max(.1, a + c - t) / q.length); if (my > top + 38 && l1 > 11 && l1 / l2 > 2.2 && l1 > long) { long = l1; best = q; } } }
  for (const i of best) R[i] = 'lamina';
  const cx = Math.round(sx / n); let hand = { 'north-west': [cx - 13, top + 52] }[dir] || [cx + (dir.includes('west') || dir === 'south' ? -15 : 13), top + 50]; if (best.length) { const c = best.reduce((a, i) => Math.abs(i % w - cx) * 1.2 + (i / w | 0) < Math.abs(a % w - cx) * 1.2 + (a / w | 0) ? i : a); hand = [c % w, c / w | 0]; }
  // o metal do corpo vira partes: peito, joelho e manga (ombro e braco), para vestir civis
  const [mid, half] = { south: [0, 8], 'south-west': [-2, 8], 'south-east': [2, 8], west: [-6, 4], east: [6, 4] }[dir] || [0, -1];
  for (let i = 0; i < w * h; i++) { if (R[i] !== 'metal') continue; const x = i % w - cx, y = (i / w | 0) - top; if (y > 53 && Math.abs(x) < 14) R[i] = 'joelho'; else if (y > 30 && y < 50 && Math.abs(x - mid) <= half) R[i] = 'peito'; }
  for (const q of blobs(w, h, i => R[i] === 'ouro')) { const my = q.reduce((t, i) => t + (i / w | 0), 0) / q.length - top; if (my > 28 && my < 45 && !dir.startsWith('north')) for (const i of q) R[i] = 'emblema'; }
  return { im, w, h, R, top, cx, dir, key, hand };
}
