#!/usr/bin/env node
// Capture the store screenshots of assets/store-screenshots/ from the web build of the phone app, in headless Chromium,
// against a review environment of scripts/common/start-review.sh (the seeded organization of docs/REVIEW_2.0.md).
// Nothing is built for a store and nothing is signed: these are the web screens at each device's size and density.
//
//   ARMADA_REVIEW_DIR=<review folder> scripts/common/start-review.sh       a throwaway review environment
//   scripts/mobile/build-web-for-screenshots.sh <work folder> <web>   the web build, with a stand-in secure store
//   REVIEW_DIR=<review folder> WEB_DIR=<web> PLAYWRIGHT_CORE=<path to playwright-core> \
//     node scripts/mobile/capture-web-store-screenshots.cjs [target ...]
//
// Targets: ios-6.9 ipad-13 android-phone android-tablet (default: all four).
// Environment:
//   REVIEW_DIR       the review folder: review.env gives the port and the password, data/db/armada.db the ids (read only)
//   WEB_DIR          the output folder of build-web-for-screenshots.sh
//   PLAYWRIGHT_CORE  the playwright-core module folder (not a dependency of the repository)
//   CHROMIUM         a Chromium or headless shell executable (default: the one playwright-core knows)
//   OUT              where the PNGs go (default: assets/store-screenshots)
//   ONLY             comma-separated shot names to take, for example 01-needs-you,02-conversation
//   FREEZE           keep: do not release the seeded freeze first (the tour's first step, which the shots assume)
//
// The app reaches the Admiral through a local HTTPS relay under the made-up address https://armada.example.com, so no
// local address or "Not encrypted" mark shows, and every other host is blocked. The server is saved as "Larkspur", the
// admin of the review organization signs in. Each PNG is written as 24-bit RGB without alpha, as both stores require.
'use strict';

const childProcess = require('child_process');
const fs = require('fs');
const http = require('http');
const https = require('https');
const net = require('net');
const os = require('os');
const path = require('path');
const zlib = require('zlib');

const ROOT = path.resolve(__dirname, '..', '..');
const HOST = 'armada.example.com';
const ORIGIN = 'https://' + HOST;
const TARGETS = {
  'ios-6.9': { width: 440, height: 956, scale: 3 },
  'ipad-13': { width: 1032, height: 1376, scale: 2 },
  'android-phone': { width: 440, height: 880, scale: 1080 / 440 },
  'android-tablet': { width: 800, height: 1280, scale: 2 },
};

function need(name) {
  const value = process.env[name];
  if (!value) { console.error(`set ${name} (see the top of this file)`); process.exit(2); }
  return value;
}

function readEnvFile(file) {
  const result = {};
  for (const line of fs.readFileSync(file, 'utf8').split('\n')) {
    const at = line.indexOf('=');
    if (at > 0) result[line.slice(0, at)] = line.slice(at + 1);
  }
  return result;
}

function sql(db, query) {
  return childProcess.execFileSync('sqlite3', [`file:${db}?mode=ro`, query], { encoding: 'utf8' }).trim().split('\n')[0];
}

// Each shot: name, route in the app, and what to do on the screen before it is taken.
function shotList(db) {
  const one = (query, what) => { const v = sql(db, query); if (!v) throw new Error('not in the seeded data: ' + what); return v; };
  const vp = one("select id from employees where name='VP of Product'", 'VP of Product');
  const engineer = one("select id from employees where name='Senior Engineer'", 'Senior Engineer');
  const release = one("select id from releases where status='Draft' order by created_utc desc limit 1", 'a draft release');
  const order = one("select id from standing_orders where title='Issues and pull requests'", 'standing order');
  const conversation = one("select id from conversations where title='Partial refunds'", 'conversation');
  const lineage = one("select lineage_id from turns where conversation_id='" + conversation + "' and lineage_id is not null order by created_utc limit 1", 'the lineage of the partial refunds');
  const report = one("select id from reports where employee_id='" + vp + "' order by created_utc desc limit 1", 'weekly brief');
  return [
    { name: '01-needs-you', route: '/inbox' },
    { name: '02-conversation', route: '/conversations/' + conversation },
    { name: '03-brief', route: `/executives/${vp}?tab=reports&report=${report}` },
    { name: '04-organization', route: '/organization', act: 'org' },
    { name: '05-employee', route: '/employees/' + engineer },
    { name: '06-release', route: '/releases/' + release },
    { name: '07-lineage', route: '/lineages/' + lineage, act: 'strip' },
    { name: '08-standing-order', route: '/standing-orders/' + order },
    { name: '09-logins', route: '/captains?tab=logins', act: 'logins' },
    { name: '10-dark', route: '/conversations/' + conversation, dark: true },
  ];
}

// The tour's first step in Needs You (docs/REVIEW_2.0.md): the seeded guard freeze is released, so the line "Work is
// frozen" does not cover the top of every screen. FREEZE=keep leaves it.
async function releaseSeededFreeze(port, password, db) {
  const open = sql(db, "select id from freezes where placed_by_kind='Guard' and released_utc is null limit 1");
  if (!open) return;
  const call = async (route, body, token) => {
    const res = await fetch(`http://127.0.0.1:${port}/api/v1${route}`, { method: 'POST', headers: { 'content-type': 'application/json', ...(token ? { authorization: 'Bearer ' + token } : {}) }, body: JSON.stringify(body) });
    if (!res.ok) throw new Error(`${route}: ${res.status}`);
    return res.json();
  };
  const session = await call('/authenticate', { TenantId: 'default', Email: 'admin@armada', Password: password });
  await call(`/freezes/${open}/release`, { Reason: 'Checked the work; it may go on.' }, session.Token);
  console.log('released the seeded freeze ' + open);
}

function freePort() {
  return new Promise((resolve) => { const s = net.createServer(); s.listen(0, '127.0.0.1', () => { const p = s.address().port; s.close(() => resolve(p)); }); });
}

// Serves the web build and relays /api and WebSockets to the Admiral.
function startRelay(webDir, upstream, port, tmp) {
  childProcess.execFileSync('openssl', ['req', '-x509', '-newkey', 'rsa:2048', '-nodes', '-days', '2', '-subj', '/CN=' + HOST,
    '-keyout', path.join(tmp, 'key.pem'), '-out', path.join(tmp, 'cert.pem')], { stdio: 'ignore' });
  const types = { '.js': 'text/javascript', '.html': 'text/html', '.png': 'image/png', '.ttf': 'font/ttf', '.json': 'application/json', '.css': 'text/css' };
  const server = https.createServer({ key: fs.readFileSync(path.join(tmp, 'key.pem')), cert: fs.readFileSync(path.join(tmp, 'cert.pem')) }, (q, r) => {
    if (!q.url.startsWith('/api')) {
      const f = path.join(webDir, path.normalize(decodeURIComponent(q.url.split('?')[0])).replace(/^(\.\.[/\\])+/, ''));
      const file = fs.existsSync(f) && fs.statSync(f).isFile() ? f : path.join(webDir, 'index.html');
      r.writeHead(200, { 'content-type': types[path.extname(file)] || 'application/octet-stream', 'cache-control': 'no-store' });
      fs.createReadStream(file).pipe(r);
      return;
    }
    const x = http.request({ host: '127.0.0.1', port: upstream, path: q.url, method: q.method, headers: { ...q.headers, host: '127.0.0.1:' + upstream } }, (a) => {
      r.writeHead(a.statusCode, a.headers); a.pipe(r);
    });
    x.on('error', () => { r.writeHead(502); r.end(); });
    q.pipe(x);
  });
  server.on('upgrade', (q, socket, head) => {
    const u = net.connect(upstream, '127.0.0.1', () => {
      u.write(`GET ${q.url} HTTP/1.1\r\n` + Object.entries({ ...q.headers, host: '127.0.0.1:' + upstream }).map(([k, v]) => `${k}: ${v}\r\n`).join('') + '\r\n');
      u.write(head); u.pipe(socket); socket.pipe(u);
    });
    u.on('error', () => socket.destroy()); socket.on('error', () => u.destroy());
  });
  return new Promise((resolve) => server.listen(port, '127.0.0.1', () => resolve(server)));
}

// Re-encodes an 8-bit RGBA PNG (what Chromium writes) as RGB, dropping the alpha channel.
function pngWithoutAlpha(buffer) {
  let offset = 8; let width = 0; let height = 0; let colorType = 0; const idat = [];
  while (offset < buffer.length) {
    const length = buffer.readUInt32BE(offset); const type = buffer.toString('ascii', offset + 4, offset + 8);
    const data = buffer.subarray(offset + 8, offset + 8 + length);
    if (type === 'IHDR') { width = data.readUInt32BE(0); height = data.readUInt32BE(4); colorType = data[9]; if (data[8] !== 8 || data[12] !== 0) throw new Error('unexpected PNG'); }
    if (type === 'IDAT') idat.push(data);
    offset += 12 + length;
  }
  if (colorType === 2) return buffer;
  if (colorType !== 6) throw new Error('unexpected PNG color type ' + colorType);
  const raw = zlib.inflateSync(Buffer.concat(idat)); const bpp = 4; const stride = width * bpp;
  const prev = Buffer.alloc(stride); const cur = Buffer.alloc(stride); const out = Buffer.alloc((width * 3 + 1) * height);
  for (let y = 0; y < height; y++) {
    const filter = raw[y * (stride + 1)]; const line = raw.subarray(y * (stride + 1) + 1, (y + 1) * (stride + 1));
    for (let i = 0; i < stride; i++) {
      const a = i >= bpp ? cur[i - bpp] : 0; const b = prev[i]; const c = i >= bpp ? prev[i - bpp] : 0;
      let v = line[i];
      if (filter === 1) v += a; else if (filter === 2) v += b; else if (filter === 3) v += (a + b) >> 1;
      else if (filter === 4) { const p = a + b - c; const pa = Math.abs(p - a); const pb = Math.abs(p - b); const pc = Math.abs(p - c); v += pa <= pb && pa <= pc ? a : pb <= pc ? b : c; }
      cur[i] = v & 255;
    }
    const o = y * (width * 3 + 1); out[o] = 0;
    for (let x = 0; x < width; x++) { out[o + 1 + x * 3] = cur[x * 4]; out[o + 2 + x * 3] = cur[x * 4 + 1]; out[o + 3 + x * 3] = cur[x * 4 + 2]; }
    cur.copy(prev);
  }
  const crcTable = []; for (let n = 0; n < 256; n++) { let c = n; for (let k = 0; k < 8; k++) c = c & 1 ? 0xedb88320 ^ (c >>> 1) : c >>> 1; crcTable[n] = c >>> 0; }
  const crc = (b) => { let c = 0xffffffff; for (const x of b) c = crcTable[(c ^ x) & 255] ^ (c >>> 8); return (c ^ 0xffffffff) >>> 0; };
  const chunk = (type, data) => { const len = Buffer.alloc(4); len.writeUInt32BE(data.length); const td = Buffer.concat([Buffer.from(type, 'ascii'), data]); const c = Buffer.alloc(4); c.writeUInt32BE(crc(td)); return Buffer.concat([len, td, c]); };
  const ihdr = Buffer.alloc(13); ihdr.writeUInt32BE(width, 0); ihdr.writeUInt32BE(height, 4); ihdr[8] = 8; ihdr[9] = 2;
  return Buffer.concat([buffer.subarray(0, 8), chunk('IHDR', ihdr), chunk('IDAT', zlib.deflateSync(out, { level: 9 })), chunk('IEND', Buffer.alloc(0))]);
}

async function main() {
  const reviewDir = need('REVIEW_DIR'); const webDir = need('WEB_DIR');
  const { chromium } = require(need('PLAYWRIGHT_CORE'));
  const env = readEnvFile(path.join(reviewDir, 'review.env'));
  const shots = shotList(path.join(reviewDir, 'data', 'db', 'armada.db'));
  const only = process.env.ONLY ? process.env.ONLY.split(',') : null;
  const targets = process.argv.slice(2).length ? process.argv.slice(2) : Object.keys(TARGETS);
  const outRoot = process.env.OUT || path.join(ROOT, 'assets', 'store-screenshots');
  if (process.env.FREEZE !== 'keep') await releaseSeededFreeze(Number(env.REVIEW_PORT), env.REVIEW_PASSWORD, path.join(reviewDir, 'data', 'db', 'armada.db'));
  const tmp = fs.mkdtempSync(path.join(os.tmpdir(), 'armada-store-'));
  const port = await freePort();
  const relay = await startRelay(webDir, Number(env.REVIEW_PORT), port, tmp);
  const browser = await chromium.launch({
    executablePath: process.env.CHROMIUM || undefined,
    args: [`--host-resolver-rules=MAP ${HOST}:443 127.0.0.1:${port}`, '--ignore-certificate-errors'],
  });
  let failed = 0;
  try {
    for (const target of targets) {
      const size = TARGETS[target]; if (!size) throw new Error('unknown target ' + target);
      fs.mkdirSync(path.join(outRoot, target), { recursive: true });
      for (const dark of [false, true]) {
        const list = shots.filter((s) => !!s.dark === dark && (!only || only.includes(s.name)));
        if (!list.length) continue;
        const context = await browser.newContext({
          ignoreHTTPSErrors: true, isMobile: true, hasTouch: true, locale: 'en-US', colorScheme: dark ? 'dark' : 'light',
          viewport: { width: size.width, height: size.height }, deviceScaleFactor: size.scale,
        });
        await context.route((u) => u.hostname !== HOST, (r) => r.abort());
        const page = await context.newPage(); page.setDefaultTimeout(10000);
        page.on('pageerror', (e) => console.log(`[${target}] page error: ${e.message.slice(0, 200)}`));
        const tid = (id) => page.locator(`[data-testid="${id}"]:visible`).first();
        await page.goto(ORIGIN + '/'); await page.waitForTimeout(3500);
        if (await tid('profile-url').count()) {
          await tid('profile-url').fill(ORIGIN); await tid('profile-name').fill('Larkspur'); await tid('profile-save').click();
        }
        await tid('sign-in-email').waitFor(); await tid('sign-in-email').fill('admin@armada'); await tid('sign-in-continue').click();
        await tid('sign-in-password').waitFor(); await tid('sign-in-password').fill(env.REVIEW_PASSWORD); await tid('sign-in-submit').click();
        await tid('sign-in-submit').waitFor({ state: 'detached', timeout: 20000 }); await page.waitForTimeout(3000);
        for (const shot of list) {
          await page.evaluate((route) => globalThis.__storeShotsRouter.push(route), shot.route); await page.waitForTimeout(4500);
          if (shot.act === 'logins') {
            await page.getByText('Logins', { exact: true }).first().click({ timeout: 20000 }); await page.waitForTimeout(2500);
            // A tablet shows a detail beside the list: open there the login that runs as the host's own sign-in, whose detail shows no folder of the host.
            if (size.width >= 768) {
              await page.getByText(process.env.TABLET_LOGIN || 'reviews', { exact: true }).first().click(); await page.waitForTimeout(3000);
              await page.evaluate(() => { for (const e of document.querySelectorAll('*')) if (e.scrollTop > 0) e.scrollTop = 0; }); await page.waitForTimeout(500);
            }
          }
          if (shot.act === 'org' && size.width >= 768) {
            // A tablet shows a detail beside the chart: fill it with the executive, and open the team under it.
            await page.getByText(/^Reports to VP of Product/).first().click(); await page.waitForTimeout(800);
            await page.getByText('VP of Product', { exact: true }).first().click(); await page.waitForTimeout(3000);
          }
          if (shot.act === 'strip') {
            // The step strip opens at the current step; show the one before it too.
            await page.evaluate(() => { for (const e of document.querySelectorAll('*')) if (e.scrollLeft > 0 && e.scrollWidth > e.clientWidth) { const kids = [...(e.firstElementChild?.children || [])]; const left = e.getBoundingClientRect().left; const k = kids.find((c) => c.getBoundingClientRect().left >= left); const prev = k && kids[kids.indexOf(k) - 1]; if (prev) e.scrollLeft -= (left - prev.getBoundingClientRect().left) + 8; } });
            await page.waitForTimeout(400);
          }
          if (await tid('sign-in-password').count() || await tid('profile-url').count()) {
            console.log(`[${target}] ${shot.name}: the sign-in screen shows`); failed++;
          }
          const file = path.join(outRoot, target, shot.name + '.png');
          fs.writeFileSync(file, pngWithoutAlpha(await page.screenshot()));
          console.log(`[${target}] ${shot.name} ${shot.route}`);
        }
        await context.close();
      }
    }
  } finally {
    await browser.close(); relay.close(); fs.rmSync(tmp, { recursive: true, force: true });
  }
  process.exit(failed ? 1 : 0);
}

if (require.main === module) main().catch((e) => { console.error(e); process.exit(1); });
module.exports = { startRelay, pngWithoutAlpha };
