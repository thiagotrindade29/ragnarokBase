// Preview jogavel: usa exatamente os mesmos PNGs e o mesmo mapa do projeto Unity.
(() => {
  const A = '../Assets/Sprites/', C = window.CITY, T = C.tile, OBJ = Object.fromEntries(OBJECTS.map(o => [o.id, o])), CH = Object.fromEntries(CHARS.map(c => [c.id, c]));
  let VH = 540, VW = 960; const cv = document.getElementById('c'), g = cv.getContext('2d'), sh = document.createElement('canvas'), sg = sh.getContext('2d');
  let ui = 2; // textos em resolucao nativa sobre a cena
  const scene = document.createElement('canvas'), s = scene.getContext('2d');
  const fit = () => { const d = window.devicePixelRatio || 1; ui = Math.max(1, Math.round(innerHeight * d / 500)); VW = Math.min(C.width * T, Math.ceil(innerWidth * d / ui)); VH = Math.min(C.height * T, Math.ceil(innerHeight * d / ui)); scene.width = sh.width = VW; scene.height = sh.height = VH; cv.width = Math.round(VW * ui); cv.height = Math.round(VH * ui); cv.style.width = cv.width / (window.devicePixelRatio || 1) + 'px'; cv.style.height = cv.height / (window.devicePixelRatio || 1) + 'px'; }; addEventListener('resize', fit); fit();
  const cache = {}, wait = []; const img = p => cache[p] || (cache[p] = (() => { const i = new Image(); wait.push(new Promise((ok, no) => { i.onload = ok; i.onerror = () => no(new Error('Falha ao carregar ' + p)); })); i.src = A + p; return i; })());
  const ts = ['cobble', 'dirt', 'flag', 'curb', 'water', 'grass', 'sun', 'decals'].map(n => img(`Tiles/tiles_${n}.png`)), cs = img('Effects/char_shadow.png'), mk = img('Effects/click_marker.png'), glow = img('Effects/lamp_glow.png');
  C.objects.forEach(o => { const m = OBJ[o.id]; o.m = m; o.img = img(m.file); if (m.shadow) o.sh = img(m.shadow); });
  const actor = (sprite, x, y, dir) => { const c = CH[sprite], im = {}; c.anims.forEach(a => im[a.name] = { ...a, img: img(a.file) }); return { c, im, x, y, dir, anim: 'idle', t: Math.random() * 3, path: [], speed: 125 }; };
  const hero = actor('hero', C.spawnX, C.spawnY, 0); hero.name = 'Aventureiro'; const npcs = C.npcs.map(n => Object.assign(actor(n.sprite, n.x, n.y, n.dir), n, { hx: n.x, hy: n.y, home: n.dir, rest: 1 + Math.random() * 4, speed: 48 })), all = [hero, ...npcs];
  // ---- A* na grade de colisao (8 direcoes, sem cortar quinas) ----
  const cell = C.collisionCell, cw = C.collision[0].length, ch = C.collision.length, bl = (x, y) => x < 0 || y < 0 || x >= cw || y >= ch || C.collision[y][x] !== '0';
  function path(ax, ay, bx, by) {
    const sx = ax / cell | 0, sy = ay / cell | 0; let ex = bx / cell | 0, ey = by / cell | 0, moved = false;
    if (bl(ex, ey)) { let best = null, bd = 1e9; for (let r = 1; r < 16 && !best; r++) for (let j = -r; j <= r; j++) for (let i = -r; i <= r; i++) if (!bl(ex + i, ey + j)) { const d = i * i + j * j; if (d < bd) { bd = d; best = [ex + i, ey + j]; } } if (!best) return []; [ex, ey] = best; moved = true; }
    const N = cw * ch, G = new Float32Array(N).fill(1e9), P = new Int32Array(N).fill(-1), st = sy * cw + sx, en = ey * cw + ex, open = [[0, st]]; G[st] = 0; const h = (x, y) => { const a = Math.abs(x - ex), b = Math.abs(y - ey); return Math.max(a, b) + 0.414 * Math.min(a, b); };
    while (open.length) { let bi = 0; for (let i = 1; i < open.length; i++) if (open[i][0] < open[bi][0]) bi = i; const c = open[bi][1]; open[bi] = open[open.length - 1]; open.pop(); if (c === en) break; const x = c % cw, y = c / cw | 0; for (let j = -1; j <= 1; j++) for (let i = -1; i <= 1; i++) { if ((!i && !j) || bl(x + i, y + j) || (i && j && (bl(x + i, y) || bl(x, y + j)))) continue; const n = (y + j) * cw + x + i, q = G[c] + (i && j ? 1.414 : 1); if (q < G[n] - 1e-4) { G[n] = q; P[n] = c; open.push([q + h(x + i, y + j), n]); } } }
    if (P[en] < 0 && en !== st) return []; const o = []; for (let c = en; c !== st && c >= 0; c = P[c]) o.push([(c % cw + 0.5) * cell, ((c / cw | 0) + 0.5) * cell]); o.reverse(); if (!moved && o.length) o[o.length - 1] = [bx, by];
    const clear = (a, b) => { const n = Math.ceil(Math.hypot(b[0] - a[0], b[1] - a[1]) / 4); for (let i = 0; i <= n; i++) for (const [q, w] of [[-5, 0], [5, 0], [0, -4], [0, 4]]) if (bl((a[0] + (b[0] - a[0]) * i / n + q) / cell | 0, (a[1] + (b[1] - a[1]) * i / n + w) / cell | 0)) return false; return true; };
    const r = []; let cur = [ax, ay], i = 0; while (i < o.length) { let k = o.length - 1; while (k > i && !clear(cur, o[k])) k--; r.push(o[k]); cur = o[k]; i = k + 1; } return r;
  }
  const dirOf = (dx, dy) => (Math.round(Math.atan2(-dx, dy) / (Math.PI / 4)) + 8) % 8, play = (a, n) => { if (a.anim !== n) { a.anim = n; a.t = 0; } };
  let mouse = { x: -1, y: -1 }, marker = null, target = null, talk = null, hover = null, cam = { x: 0, y: 0 };
  const world = e => { const r = cv.getBoundingClientRect(); return { x: (e.clientX - r.left) / r.width * VW + cam.x, y: (e.clientY - r.top) / r.height * VH + cam.y }; };
  const pick = p => npcs.filter(n => Math.abs(p.x - n.x) < 15 && p.y < n.y + 4 && p.y > n.y - 54).sort((a, b) => b.y - a.y)[0] || null;
  const go = p => { hero.path = path(hero.x, hero.y, p.x, p.y); if (hero.path.length) { const e = hero.path.at(-1); marker = { x: e[0], y: e[1], t: 0 }; } };
  let held = false; cv.onmousemove = e => { mouse = { x: e.clientX, y: e.clientY }; }; addEventListener('mouseup', () => held = false);
  cv.onmousedown = e => { if (e.button) return; if (talk) { if (++talk.i >= talk.n.lines.length) talk = null; return; } const p = world(e), n = pick(p); target = n; held = !n; go(n ? { x: n.x, y: n.y + 26 } : p); };
  addEventListener('keydown', e => { const a = { 1: 'attack', 2: 'skill', 3: 'hit', 4: 'death' }[e.key]; if (a) { hero.path = []; play(hero, a); hero.t = 0; } if (e.key === 'Escape') talk = null; });
  let holdT = 0;
  function step(dt) {
    if (held && (holdT += dt) > 0.22) { holdT = 0; const r = world({ clientX: mouse.x, clientY: mouse.y }); go(r); }
    for (const a of all) {
      a.t += dt; const an = a.im[a.anim]; if (!an.loop) { if (a.t > an.frames / an.fps + (a.anim === 'death' ? 1.2 : 0)) play(a, 'idle'); else continue; }
      if (a !== hero && a.wander && !a.path.length && (!talk || talk.n !== a) && (a.rest -= dt) < 0) { a.rest = 2 + Math.random() * 6; const q = Math.random() * 6.28, r = a.wander * Math.random(), x = a.hx + Math.cos(q) * r, y = a.hy + Math.sin(q) * r * 0.7; if (!bl(x / cell | 0, y / cell | 0)) a.path = path(a.x, a.y, x, y).slice(0, 6); }
      if (a.path.length && !(talk && talk.n === a)) { let m = a.speed * dt; const [tx, ty] = a.path[0], dx = tx - a.x, dy = ty - a.y, d = Math.hypot(dx, dy); if (d > 0.5) a.dir = dirOf(dx, dy); if (d <= m) { a.x = tx; a.y = ty; a.path.shift(); } else { a.x += dx / d * m; a.y += dy / d * m; } play(a, 'walk'); } else play(a, 'idle');
    }
    if (target) { const d = Math.hypot(target.x - hero.x, target.y - hero.y); if (d < 46 || (!hero.path.length && d < 80)) { hero.path = []; hero.dir = dirOf(target.x - hero.x, target.y - hero.y); target.dir = dirOf(hero.x - target.x, hero.y - target.y); talk = { n: target, i: 0 }; target = null; } else if (!hero.path.length) target = null; }
    for (const o of C.objects) { const m = o.m; if (m.h < 90 || m.flat) continue; const hide = hero.y < o.y - 4 && hero.y - 18 > o.y - m.ay && hero.y > o.y - m.ay + 24 && hero.x > o.x - m.ax + 12 && hero.x < o.x - m.ax + m.w - 12; o.fade = Math.max(.42, Math.min(1, (o.fade ?? 1) + (hide ? -dt : dt) * 4)); }
    if (marker && (marker.t += dt) > 0.6) marker = null;
    cam.x = Math.round(Math.max(0, Math.min(C.width * T - VW, hero.x - VW / 2))); cam.y = Math.round(Math.max(0, Math.min(C.height * T - VH, hero.y - 24 - VH / 2)));
    hover = pick(world({ clientX: mouse.x, clientY: mouse.y }));
  }
  let clock = 0;
  function draw() {
    const x0 = cam.x / T | 0, y0 = cam.y / T | 0, x1 = Math.min(C.width - 1, (cam.x + VW) / T | 0), y1 = Math.min(C.height - 1, (cam.y + VH) / T | 0); s.imageSmoothingEnabled = false;
    [C.ground, C.dirt, C.flag, C.curb, C.water, C.grass, C.sun, C.decals].forEach((L, k) => { if (!L) return; const w = ts[k].width / T; for (let y = y0; y <= y1; y++) for (let x = x0; x <= x1; x++) { const i = L[y * C.width + x]; if (i >= 0) s.drawImage(ts[k], i % w * T, (i / w | 0) * T, T, T, x * T - cam.x, y * T - cam.y, T, T); } });
    const D = o => { const m = o.m, X = o.x - m.ax - cam.x, Y = o.y - m.ay - cam.y; if (X > VW || Y > VH || X + m.w < 0 || Y + m.h < 0) return; if (o.fade < 1) s.globalAlpha = o.fade; s.drawImage(o.img, (clock * 7 % m.frames | 0) * m.w, 0, m.w, m.h, X, Y, m.w, m.h); s.globalAlpha = 1; };
    C.objects.filter(o => o.m.flat).forEach(D);
    if (marker) s.drawImage(mk, Math.min(3, marker.t * 8 | 0) * 40, 0, 40, 24, Math.round(marker.x - 20 - cam.x), Math.round(marker.y - 12 - cam.y), 40, 24);
    sg.clearRect(0, 0, VW, VH); for (const o of C.objects) if (o.sh) sg.drawImage(o.sh, o.x - o.m.sax - cam.x, o.y - o.m.say - cam.y); for (const a of all) sg.drawImage(cs, Math.round(a.x - 14 - cam.x), Math.round(a.y - 8 - cam.y)); s.globalAlpha = C.shadowAlpha || 0.36; s.drawImage(sh, 0, 0); s.globalAlpha = 1;
    const L = [...C.objects.filter(o => !o.m.upper && !o.m.flat), ...all].sort((a, b) => a.y - b.y || a.x - b.x);
    for (const o of L) { if (o.m) { D(o); continue; } const a = o.im[o.anim], c = o.c, f = a.loop ? (o.t * a.fps | 0) % a.frames : Math.min(a.frames - 1, o.t * a.fps | 0); s.drawImage(a.img, f * c.fw, o.dir * c.fh, c.fw, c.fh, Math.round(o.x - c.ax - cam.x), Math.round(o.y - c.ay - cam.y), c.fw, c.fh); }
    C.objects.filter(o => o.m.upper).forEach(D);
    if (C.ambient) { s.globalCompositeOperation = 'multiply'; s.fillStyle = `rgb(${C.ambient})`; s.fillRect(0, 0, VW, VH); }
    s.globalCompositeOperation = 'lighter'; for (let i = 0; i < 2; i++) { s.globalAlpha = i ? (C.glow || 1) - 1 : 1; if (s.globalAlpha) for (const o of C.objects) if (o.m.lightY) s.drawImage(glow, o.x + o.m.lightX - 64 - cam.x, o.y - o.m.lightY - 64 - cam.y); } s.globalAlpha = 1; s.globalCompositeOperation = 'source-over';
    g.imageSmoothingEnabled = false; g.drawImage(scene, 0, 0, cv.width, cv.height); labels();
  }
  const F = (px, w = 600) => g.font = `${w} ${Math.round(px * ui)}px "Trebuchet MS", "Segoe UI", sans-serif`;
  function text(t, x, y, col) { g.lineJoin = 'round'; g.lineWidth = 3 * ui; g.strokeStyle = '#241a33'; g.strokeText(t, x, y); g.fillStyle = col; g.fillText(t, x, y); }
  function panel(x, y, w, h, r) { g.beginPath(); g.roundRect(x, y, w, h, r); g.fillStyle = '#fbf3df'; g.fill(); g.lineWidth = 1.5 * ui; g.strokeStyle = '#5b3a3f'; g.stroke(); }
  function labels() {
    g.textBaseline = 'middle'; g.textAlign = 'center'; F(10);
    for (const a of all) { const X = (a.x - cam.x) * ui, Y = (a.y - cam.y) * ui; if (X < -99 || Y < -20 || X > cv.width + 99 || Y > cv.height + 99) continue; if (a === hero || a === hover) text(a.name, X, Y + 11 * ui, a === hero ? '#ffffff' : '#ffe39a'); if (a.sign && !(talk && talk.n === a)) { const w = g.measureText(a.sign).width + 14 * ui, h = 16 * ui, y = Y - 74 * ui; panel(X - w / 2, y, w, h, 4 * ui); g.fillStyle = '#5b3a3f'; g.fillText(a.sign, X, y + h / 2 + ui * 0.5); } }
    if (talk) { const w = Math.min(520, VW - 40) * ui, h = 92 * ui, x = (cv.width - w) / 2, y = cv.height - h - 22 * ui; panel(x, y, w, h, 8 * ui); g.textAlign = 'left'; F(14, 700); g.fillStyle = '#a03a3f'; g.fillText(talk.n.name, x + 18 * ui, y + 22 * ui); F(14, 500); g.fillStyle = '#3b2a3f'; g.fillText(talk.n.lines[talk.i], x + 18 * ui, y + 48 * ui); F(10.5, 500); g.fillStyle = '#80677c'; g.fillText(talk.i < talk.n.lines.length - 1 ? 'Clique para continuar' : 'Clique para fechar', x + 18 * ui, y + 74 * ui); }
    const help = 'Clique para andar ou falar.  Animações: 1 ataque, 2 habilidade, 3 dano, 4 queda'; F(10.5, 500); const w = g.measureText(help).width + 24 * ui; panel(10 * ui, 10 * ui, w, 44 * ui, 6 * ui); g.textAlign = 'left'; g.fillStyle = '#3b2a3f'; g.fillText(help, 22 * ui, 41 * ui); F(15, 700); g.fillStyle = '#a03a3f'; g.fillText(C.name, 22 * ui, 24 * ui);
  }
  let last = 0; const loop = t => { const dt = Math.min(0.05, (t - last) / 1000 || 0); last = t; clock += dt; step(dt); draw(); requestAnimationFrame(loop); };
  Promise.all(wait).then(() => requestAnimationFrame(loop)).catch(e => { document.body.style.color = '#fff'; document.body.textContent = e.message; });
  window.DEMO = { hero, npcs, path, bl, tick: (sec = 1) => { for (let i = 0; i < sec * 60; i++) { clock += 1 / 60; step(1 / 60); } draw(); }, tp: (x, y) => { hero.x = x * T; hero.y = y * T; hero.path = []; } , get talk() { return talk; } };
})();
