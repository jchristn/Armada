// Layout-stability walk of the Armada dashboard (docs/DASHBOARD_NAVIGATION.md, "The sidebar").
//
// Signs in to a running Admiral, clicks every sidebar entry and every tab of the top tab strip of each page, and
// records the bounding boxes of the top bar, the sidebar, the content column, the page title and the tab strip, and the
// browser's layout-shift entries. It fails (exit 1) when one of those moves: a jumping scrollbar gutter, a top bar
// that narrows, an active entry or tab that changes size, or a tab strip that moves while its page loads. Shifts of the
// content below the tab strip (a table filling in) are counted and listed with --verbose, but do not fail the run.
//
// Run it against a throwaway Admiral with demo data (docs/DEMO_ADMIRAL.md), never against one in use:
//
//   PLAYWRIGHT_CORE=<path to playwright-core> ARMADA_PASSWORD=<admin password> \
//     node scripts/dashboard/layout-stability.mjs --base http://127.0.0.1:17960 [--locale de] [--width 390] \
//       [--out <folder>] [--shots] [--label after] [--verbose]
//
//   PLAYWRIGHT_CORE  the playwright-core module folder (not a dependency of the repository)
//   --width          the window width; below 769 the sidebar is opened from the top bar for each click
//   --shots          also writes a screenshot of every page and tab into <out>/shots
//
// Real scrollbars are drawn (headless Chromium hides them by default, which would hide a jumping gutter).
import fs from 'node:fs';
import path from 'node:path';
import { createRequire } from 'node:module';

if (!process.env.PLAYWRIGHT_CORE) { console.error('Set PLAYWRIGHT_CORE to the playwright-core module folder.'); process.exit(2); }
const { chromium } = createRequire(import.meta.url)(path.resolve(process.env.PLAYWRIGHT_CORE));

const args = Object.fromEntries(process.argv.slice(2).reduce((acc, a, i, all) => {
  if (a.startsWith('--')) acc.push([a.slice(2), all[i + 1] && !all[i + 1].startsWith('--') ? all[i + 1] : true]);
  return acc;
}, []));
const base = args.base || 'http://127.0.0.1:17960';
const locale = args.locale || 'en';
const width = Number(args.width || 1440);
const height = width < 600 ? 844 : 900;
const out = args.out || '.';
const label = args.label || 'run';
const phone = width < 769;
const TOL = 0.5;

async function token() {
  const res = await fetch(`${base}/api/v1/authenticate`, {
    method: 'POST', headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify({ Email: args.email || 'admin@armada', Password: args.password || process.env.ARMADA_PASSWORD, TenantId: 'default' }),
  });
  const body = await res.json();
  if (!body.Token) throw new Error('sign-in failed');
  return body.Token;
}

const tok = await token();
// Real scrollbars: headless Chromium hides them by default, which would hide a jumping scrollbar gutter.
const browser = await chromium.launch({ ignoreDefaultArgs: ['--hide-scrollbars'] });
const context = await browser.newContext({ viewport: { width, height }, deviceScaleFactor: 1, reducedMotion: 'reduce' });
await context.addInitScript(([t, loc]) => {
  localStorage.setItem('armada_session_token', t);
  localStorage.setItem('armada_setup_completed', 'true');
  localStorage.setItem('armada_sidebar_collapsed', 'false');
  localStorage.setItem('armada_locale', loc);
  localStorage.setItem('armada_theme', 'light');
  window.__shifts = [];
  try {
    new PerformanceObserver((list) => {
      for (const e of list.getEntries()) {
        window.__shifts.push({
          value: e.value,
          sources: (e.sources || []).map((s) => {
            const n = s.node;
            let name = n ? (n.nodeType === 1 ? n.tagName.toLowerCase() + (n.id ? '#' + n.id : '') + (n.className && typeof n.className === 'string' ? '.' + n.className.trim().split(/\s+/).slice(0, 3).join('.') : '') : '#text') : '?';
            const el = n && n.nodeType === 1 ? n : n && n.parentElement;
            const marks = 'header.top-bar, aside.sidebar, [role="tablist"], .page-header h2';
            // main and its .view are measured frame by frame below; Chrome also reports main when its display changes.
            const landmark = !!el && !el.matches('main, main > .view') && (!!el.closest(marks) || !!el.querySelector(marks));
            return { node: name, landmark, from: [s.previousRect.x, s.previousRect.y, s.previousRect.width, s.previousRect.height].map(Math.round), to: [s.currentRect.x, s.currentRect.y, s.currentRect.width, s.currentRect.height].map(Math.round) };
          }),
        });
      }
    }).observe({ type: 'layout-shift', buffered: true });
  } catch { /* not supported */ }
}, [tok, locale]);

const page = await context.newPage();
page.on('dialog', (d) => d.dismiss().catch(() => {}));

// Boxes of the landmarks, in page coordinates.
async function boxes() {
  return page.evaluate(() => {
    const r = (el) => { if (!el) return null; const b = el.getBoundingClientRect(); if (b.width === 0 && b.height === 0) return null; return [b.x, b.y, b.width, b.height].map((v) => Math.round(v * 10) / 10); };
    const view = document.querySelector('main .view');
    const title = view && [...view.querySelectorAll('.page-header h2')].find((h) => h.offsetParent !== null);
    const strip = view && view.querySelector('[role="tablist"]');
    const main = document.querySelector('main.main');
    return {
      header: r(document.querySelector('header.top-bar')),
      sidebar: r(document.querySelector('aside.sidebar')),
      content: r(view),
      contentInner: main ? [main.clientWidth] : null,
      title: r(title),
      titleText: title ? title.textContent.trim().slice(0, 40) : null,
      strip: r(strip),
      stripTabs: strip ? [...strip.querySelectorAll('[role="tab"]')].map((tab) => ({ key: tab.id || tab.textContent.trim(), sel: tab.getAttribute('aria-selected') === 'true', box: r(tab) })) : [],
      navItems: [...document.querySelectorAll('aside.sidebar a.sidebar-nav-item')].map((a) => ({ href: a.getAttribute('href'), active: a.classList.contains('active'), box: r(a) })),
      docScroll: [document.documentElement.scrollWidth, document.documentElement.clientWidth],
    };
  });
}

async function settle() {
  await page.waitForLoadState('networkidle', { timeout: 8000 }).catch(() => {});
  // Wait until the landmarks stop changing (two equal readings 250 ms apart), at most 6 s.
  let last = JSON.stringify(await boxes());
  for (let i = 0; i < 24; i++) {
    await page.waitForTimeout(250);
    const now = JSON.stringify(await boxes());
    if (now === last) return;
    last = now;
  }
}

const same = (a, b) => (a === null && b === null) || (a && b && a.length === b.length && a.every((v, i) => Math.abs(v - b[i]) <= TOL));
const fmt = (b) => (b ? `[${b.join(', ')}]` : 'none');

const records = [];
const shifts = [];
const contentShifts = [];
function shift(kind, where, detail) { shifts.push({ kind, where, detail }); }

async function takeShifts() { return page.evaluate(() => { const s = window.__shifts || []; window.__shifts = []; return s; }); }

async function shot(name) {
  if (!args.shots) return;
  const dir = path.join(out, 'shots');
  fs.mkdirSync(dir, { recursive: true });
  await page.screenshot({ path: path.join(dir, `${label}-${locale}-${width}-${name}.png`) });
}

async function openNavIfPhone() {
  if (!phone) return;
  const open = await page.$('aside.sidebar.sidebar-open');
  if (!open) await page.click('header.top-bar .top-bar-collapse-btn');
  await page.waitForTimeout(150);
}

// One click: early reading right after the URL changed, then the settled reading.
async function clickAndMeasure(where, doClick) {
  await takeShifts();
  const before = await boxes();
  await doClick();
  await page.waitForTimeout(60);
  const early = await boxes();
  await settle();
  const late = await boxes();
  const ls = await takeShifts();
  const rec = { where, url: page.url().replace(base, ''), before: strip(before), early: strip(early), late: strip(late), layoutShifts: ls };
  records.push(rec);
  // Content popping in above the fold while the page loads: the title or the tab strip moved after first paint.
  if (early.title && late.title && early.titleText === late.titleText && !same(early.title.slice(0, 2), late.title.slice(0, 2))) shift('title-moved-while-loading', where, `${fmt(early.title)} -> ${fmt(late.title)}`);
  if (early.strip && late.strip && !same(early.strip.slice(0, 2), late.strip.slice(0, 2))) shift('tabstrip-moved-while-loading', where, `${fmt(early.strip)} -> ${fmt(late.strip)}`);
  if (!same(early.header, late.header)) shift('header-moved-while-loading', where, `${fmt(early.header)} -> ${fmt(late.header)}`);
  for (const e of ls) {
    // A source that moved (not one that only appeared or grew in place) within the first screen.
    const moved = e.sources.filter((s) => s.from[1] < height && (s.from[2] > 0 || s.from[3] > 0) && Math.abs(s.from[1] - s.to[1]) + Math.abs(s.from[0] - s.to[0]) >= 1);
    const marks = moved.filter((s) => s.landmark);
    if (marks.length) shift('landmark-layout-shift', where, `${e.value.toFixed(4)} ${marks.map((s) => `${s.node} ${fmt(s.from)}->${fmt(s.to)}`).slice(0, 3).join('; ')}`);
    else if (moved.length) contentShifts.push({ where, value: e.value, sources: moved.slice(0, 3).map((s) => `${s.node} ${fmt(s.from)}->${fmt(s.to)}`) });
  }
  return { before, early, late };
}
function strip(b) { return { header: b.header, sidebar: b.sidebar, content: b.content, contentInner: b.contentInner, title: b.title, titleText: b.titleText, strip: b.strip }; }

await page.goto(`${base}/dashboard/`);
await settle();
const first = await boxes();
const baseline = { header: first.header, sidebar: first.sidebar, content: first.content, contentInner: first.contentInner };
const navHrefs = phone
  ? await (async () => { await openNavIfPhone(); return page.$$eval('aside.sidebar a.sidebar-nav-item', (as) => as.map((a) => a.getAttribute('href'))); })()
  : first.navItems.map((n) => n.href);
if (phone) { await page.keyboard.press('Escape'); await page.goto(`${base}/dashboard/`); await settle(); }
const navBoxes = new Map();
const titleLefts = [];

function checkFrame(where, b) {
  if (!same(b.header, baseline.header)) shift('header', where, `${fmt(baseline.header)} -> ${fmt(b.header)}`);
  if (!phone && !same(b.sidebar, baseline.sidebar)) shift('sidebar', where, `${fmt(baseline.sidebar)} -> ${fmt(b.sidebar)}`);
  if (!same(b.content?.slice(0, 1), baseline.content?.slice(0, 1)) || !same(b.content?.slice(2, 3), baseline.content?.slice(2, 3))) shift('content-column', where, `${fmt(baseline.content)} -> ${fmt(b.content)}`);
  if (!same(b.contentInner, baseline.contentInner)) shift('scrollbar-gutter', where, `main clientWidth ${baseline.contentInner} -> ${b.contentInner}`);
  if (b.title) titleLefts.push({ where, x: b.title[0], y: b.title[1] });
  if (!phone) for (const n of b.navItems) {
    const prev = navBoxes.get(n.href);
    if (prev && !same(prev.box, n.box)) shift(n.active || prev.active ? 'nav-item-size-on-active' : 'nav-item', `${where} item ${n.href}`, `${fmt(prev.box)} (${prev.active ? 'active' : 'idle'}) -> ${fmt(n.box)} (${n.active ? 'active' : 'idle'})`);
    navBoxes.set(n.href, n);
  }
}
checkFrame('/', first);
await shot('home');

for (const href of navHrefs) {
  const where = `nav ${href}`;
  const { late } = await clickAndMeasure(where, async () => {
    await openNavIfPhone();
    await page.click(`aside.sidebar a.sidebar-nav-item[href="${href}"]`);
  });
  checkFrame(where, late);
  await shot('nav' + href.replace(/^\/dashboard/, '').replace(/[^a-z0-9]+/gi, '_'));

  // Every top-level tab of this page.
  const tabs = late.stripTabs.map((tab) => tab.key);
  if (!tabs.length) continue;
  const stripAt = late.strip;
  const tabSizes = new Map(late.stripTabs.map((tab) => [tab.key, tab]));
  for (const key of tabs) {
    const sel = key.startsWith('tab-') || key.startsWith('storage-tab-') ? `[id="${key}"]` : null;
    const w = `${where} tab ${key}`;
    const prevUrl = page.url();
    const res = await clickAndMeasure(w, async () => {
      if (sel) await page.click(`main .view ${sel}`);
      else await page.locator('main .view [role="tablist"]').first().getByRole('tab', { name: key, exact: true }).click();
    });
    const b = res.late;
    checkFrame(w, b);
    if (stripAt && b.strip && !same(stripAt.slice(0, 2), b.strip.slice(0, 2))) shift('tabstrip-position', w, `${fmt(stripAt)} -> ${fmt(b.strip)}`);
    if (stripAt && !b.strip) shift('tabstrip-gone', w, 'tab strip disappeared after choosing a tab');
    for (const tb of b.stripTabs) {
      const prev = tabSizes.get(tb.key);
      if (prev && prev.box && tb.box && Math.abs(prev.box[2] - tb.box[2]) > TOL) shift('tab-size-on-select', `${w} tab ${tb.key}`, `width ${prev.box[2]} (${prev.sel ? 'selected' : 'idle'}) -> ${tb.box[2]} (${tb.sel ? 'selected' : 'idle'})`);
      if (tb.box) tabSizes.set(tb.key, tb);
    }
    if (page.url() === prevUrl && tabs.indexOf(key) > 0) shift('tab-not-in-url', w, page.url().replace(base, ''));
    await shot(('nav' + href + '_' + key).replace(/^nav\/dashboard/, 'nav').replace(/[^a-z0-9]+/gi, '_'));
  }
}

// Title position across pages: the left edge should be the same on every page.
const xs = new Set(titleLefts.map((t) => t.x));
if (xs.size > 1) {
  const common = [...titleLefts.reduce((m, t) => m.set(t.x, (m.get(t.x) || 0) + 1), new Map())].sort((a, b) => b[1] - a[1])[0][0];
  for (const t of titleLefts) if (Math.abs(t.x - common) > TOL) shift('title-left-edge', t.where, `x ${t.x} (most pages ${common})`);
}

await browser.close();
const contentCls = Math.round(contentShifts.reduce((n, c) => n + c.value, 0) * 1000) / 1000;
const summary = { label, locale, width, clicks: records.length, shifts: shifts.length, contentShiftEvents: contentShifts.length, contentShiftScore: contentCls, byKind: shifts.reduce((m, s) => ((m[s.kind] = (m[s.kind] || 0) + 1), m), {}) };
fs.mkdirSync(out, { recursive: true });
fs.writeFileSync(path.join(out, `${label}-${locale}-${width}.json`), JSON.stringify({ summary, shifts, contentShifts, records }, null, 1));
console.log(JSON.stringify(summary));
for (const s of shifts) console.log(`SHIFT ${s.kind} | ${s.where} | ${s.detail}`);
if (args.verbose) for (const c of contentShifts) console.log(`content ${c.value.toFixed(4)} | ${c.where} | ${c.sources.join('; ')}`);
process.exit(shifts.length ? 1 : 0);
