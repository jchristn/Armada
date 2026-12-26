/*
 * Renders the native detail pages (mission, voyage, captain, merge entry) as VS Code-themed HTML: the editor's fonts,
 * colors, buttons and focus rings from the --vscode-* tokens, no web framework. A page is data (DetailPage); buttons
 * and links run extension commands through the host, which accepts only armada.* commands. Pure, for tests.
 */

import { activeDirection, activeLocale, t, tf } from '../../i18n';
import { renderMarkdown } from '../ask/markdown';

/** Tone of a status pill. */
export type Tone = 'info' | 'ok' | 'warn' | 'error' | 'muted';

/** A command a button or link runs. */
export interface DetailLink {
  command: string;
  args?: unknown[];
}

/** A toolbar button. */
export interface DetailAction extends DetailLink {
  label: string;
  primary?: boolean;
}

/** One row of a fields table. */
export interface DetailField {
  label: string;
  value: string;
  code?: boolean;
  link?: DetailLink;
}

/** One row of a list. */
export interface DetailListItem {
  label: string;
  description?: string;
  /** A sentence that explains the item, on a line of its own. */
  detail?: string;
  status?: { label: string; tone: Tone };
  link?: DetailLink;
}

/** One cell of a table. `hint` is read out and shown when the cell is pointed at. */
export interface DetailTableCell {
  text: string;
  hint?: string;
  link?: DetailLink;
}

/** A page section. */
export type DetailSection =
  | { kind: 'fields'; title?: string; rows: DetailField[] }
  | { kind: 'text'; title: string; text: string; tone?: Tone }
  | { kind: 'markdown'; text: string }
  | { kind: 'pre'; title: string; text: string; note?: string }
  | { kind: 'list'; title: string; items: DetailListItem[]; empty?: string }
  | { kind: 'table'; title: string; /** Already in the display language. */ head: string[]; rows: DetailTableCell[][]; note?: string; empty?: string }
  | { kind: 'progress'; title?: string; done: number; failed: number; running: number; total: number }
  | { kind: 'bars'; title: string; note?: string; bars: Array<{ label: string; parts: Array<{ value: number; tone: Tone; name: string }> }> };

/** A detail page. */
export interface DetailPage {
  title: string;
  /** What the page is, over its title; already in the display language. */
  kicker?: string;
  status?: { label: string; tone: Tone };
  subtitle?: string;
  actions: DetailAction[];
  sections: DetailSection[];
}

/** A message from the page's buttons and links. */
export interface DetailMessage {
  command: string;
  args: unknown[];
}

/** True for a message the host may run: an armada.* command with an argument array. */
export function isDetailMessage(value: unknown): value is DetailMessage {
  if (!value || typeof value !== 'object') return false;
  const { command, args } = value as { command?: unknown; args?: unknown };
  return typeof command === 'string' && /^armada\.[A-Za-z.]+$/.test(command) && Array.isArray(args);
}

/** Escapes text for HTML. */
export function escapeHtml(value: unknown): string {
  return String(value ?? '').replace(/[&<>"']/g, (c) => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' })[c] ?? c);
}

function linkAttrs(link: DetailLink): string {
  return `data-command="${escapeHtml(link.command)}" data-args="${escapeHtml(JSON.stringify(link.args ?? []))}"`;
}

function pill(status: { label: string; tone: Tone }): string {
  return `<span class="pill ${status.tone}">${escapeHtml(t(status.label))}</span>`;
}

function renderSection(section: DetailSection): string {
  switch (section.kind) {
    case 'fields': {
      const rows = section.rows.filter((r) => r.value).map((r) => {
        const value = r.code ? `<code>${escapeHtml(r.value)}</code>` : escapeHtml(r.value);
        return `<tr><th scope="row">${escapeHtml(t(r.label))}</th><td>${r.link ? `<a href="#" ${linkAttrs(r.link)}>${value}</a>` : value}</td></tr>`;
      }).join('');
      return `<section>${section.title ? `<h2>${escapeHtml(t(section.title))}</h2>` : ''}<table class="fields">${rows}</table></section>`;
    }
    case 'text':
      return `<section>${section.title ? `<h2>${escapeHtml(t(section.title))}</h2>` : ''}<div class="text ${section.tone ?? ''}">${escapeHtml(section.text)}</div></section>`;
    case 'markdown':
      return `<section class="prose">${renderMarkdown(section.text)}</section>`;
    case 'pre':
      return `<section><h2>${escapeHtml(t(section.title))}${section.note ? ` <span class="muted">${escapeHtml(t(section.note))}</span>` : ''}</h2><pre class="pre">${escapeHtml(section.text)}</pre></section>`;
    case 'list': {
      if (!section.items.length) return `<section><h2>${escapeHtml(t(section.title))}</h2><p class="muted">${escapeHtml(t(section.empty ?? 'None.'))}</p></section>`;
      const items = section.items.map((item) => {
        const label = item.link ? `<a href="#" ${linkAttrs(item.link)}>${escapeHtml(item.label)}</a>` : escapeHtml(item.label);
        return `<li>${item.status ? `${pill(item.status)} ` : ''}${label}${item.description ? ` <span class="muted">${escapeHtml(item.description)}</span>` : ''}${item.detail ? `<div class="detail">${escapeHtml(item.detail)}</div>` : ''}</li>`;
      }).join('');
      return `<section><h2>${escapeHtml(t(section.title))}</h2><ul class="list">${items}</ul></section>`;
    }
    case 'table': {
      const title = escapeHtml(t(section.title));
      const note = section.note ? `<p class="muted">${escapeHtml(section.note)}</p>` : '';
      if (!section.rows.length) return `<section><h2>${title}</h2>${note || `<p class="muted">${escapeHtml(t(section.empty ?? 'None.'))}</p>`}</section>`;
      const cell = (value: DetailTableCell, index: number): string => {
        const text = value.link ? `<a href="#" ${linkAttrs(value.link)}>${escapeHtml(value.text)}</a>` : escapeHtml(value.text);
        const hint = value.hint ? ` title="${escapeHtml(value.hint)}" aria-label="${escapeHtml(`${value.text}: ${value.hint}`)}"` : '';
        return index === 0 ? `<th scope="row"${hint}>${text}</th>` : `<td${hint}>${text}</td>`;
      };
      // Wide or long tables scroll inside their own frame, which the keyboard can reach.
      return `<section><h2>${title}</h2>${note}<div class="grid-frame" tabindex="0" role="region" aria-label="${title}"><table class="grid"><thead><tr>${section.head.map((head) => `<th scope="col">${escapeHtml(head)}</th>`).join('')}</tr></thead><tbody>${section.rows.map((row) => `<tr>${row.map(cell).join('')}</tr>`).join('')}</tbody></table></div></section>`;
    }
    case 'bars': {
      const max = Math.max(1, ...section.bars.map((b) => b.parts.reduce((sum, p) => sum + p.value, 0)));
      const rows = section.bars.map((b) => {
        const total = b.parts.reduce((sum, p) => sum + p.value, 0);
        const parts = b.parts.filter((p) => p.value > 0).map((p) => `<span class="${p.tone}" style="width:${(p.value / max) * 100}%" title="${escapeHtml(`${t(p.name)}: ${p.value.toLocaleString()}`)}"></span>`).join('');
        return `<div class="bar-row"><span class="bar-label">${escapeHtml(b.label)}</span><span class="bar-track">${parts}</span><span class="bar-value">${total.toLocaleString()}</span></div>`;
      }).join('');
      const legend = Array.from(new Map(section.bars.flatMap((b) => b.parts).map((p) => [p.name, p.tone])).entries()).map(([name, tone]) => `<span class="legend"><span class="swatch ${tone}"></span>${escapeHtml(t(name))}</span>`).join('');
      return `<section><h2>${escapeHtml(t(section.title))}${section.note ? ` <span class="muted">${escapeHtml(t(section.note))}</span>` : ''}</h2><div class="legends">${legend}</div><div class="bars">${rows || `<p class="muted">${escapeHtml(t('No data.'))}</p>`}</div></section>`;
    }
    case 'progress': {
      const total = Math.max(section.total, 1);
      const counts = tf('{{done}} complete · {{running}} running · {{failed}} failed · {{total}} total', { done: section.done, running: section.running, failed: section.failed, total: section.total });
      const pct = (n: number): string => `${Math.round((n / total) * 1000) / 10}%`;
      return `<section>${section.title ? `<h2>${escapeHtml(t(section.title))}</h2>` : ''}<div class="progress" role="img" aria-label="${escapeHtml(counts)}"><span class="ok" style="width:${pct(section.done)}"></span><span class="error" style="width:${pct(section.failed)}"></span><span class="info" style="width:${pct(section.running)}"></span></div><p class="muted">${escapeHtml(counts)}</p></section>`;
    }
  }
}

/** The page body (everything that live updates replace). */
export function renderDetailContent(page: DetailPage): string {
  const actions = page.actions.map((a) => `<button class="${a.primary ? '' : 'secondary'}" ${linkAttrs(a)}>${escapeHtml(t(a.label))}</button>`).join('');
  return `<header>${page.kicker ? `<div class="kicker">${escapeHtml(page.kicker)}</div>` : ''}<h1 tabindex="-1">${escapeHtml(page.title)} ${page.status ? pill(page.status) : ''}</h1>${page.subtitle ? `<div class="subtitle"><code>${escapeHtml(page.subtitle)}</code> <a href="#" ${linkAttrs({ command: 'armada.copyText', args: [page.subtitle] })} title="${escapeHtml(t('Copy'))}">${escapeHtml(t('Copy'))}</a></div>` : ''}</header>
<div class="toolbar" role="toolbar" aria-label="${escapeHtml(t('Actions'))}">${actions}</div>
${page.sections.map(renderSection).join('\n')}`;
}

/** The whole page. Updates arrive as {type:'update', html} messages and replace #content in place. */
export function renderDetailHtml(page: DetailPage, nonce: string): string {
  return `<!DOCTYPE html>
<html lang="${escapeHtml(activeLocale())}" dir="${activeDirection()}">
<head>
<meta charset="UTF-8">
<meta http-equiv="Content-Security-Policy" content="default-src 'none'; style-src 'unsafe-inline'; script-src 'nonce-${nonce}'">
<meta name="viewport" content="width=device-width, initial-scale=1.0">
<title>${escapeHtml(page.title)}</title>
<style>
body { font-family: var(--vscode-font-family); font-size: var(--vscode-font-size); color: var(--vscode-foreground); padding: 0 20px 24px; line-height: 1.5; overflow-wrap: anywhere; }
header { padding-top: 16px; }
h1 { font-size: 1.35em; font-weight: 600; margin: 0 0 2px; display: flex; align-items: center; gap: 10px; flex-wrap: wrap; }
h2 { font-size: 0.85em; text-transform: uppercase; letter-spacing: 0.04em; color: var(--vscode-descriptionForeground); font-weight: 600; margin: 22px 0 6px; }
.kicker { color: var(--vscode-descriptionForeground); font-size: 0.92em; }
.prose { max-width: 70ch; line-height: 1.6; margin-top: 16px; }
.prose h3, .prose h4, .prose h5, .prose h6 { font-size: 1.05em; margin: 18px 0 4px; }
.prose table { border-collapse: collapse; } .prose th, .prose td { border: 1px solid var(--vscode-panel-border); padding: 3px 8px; text-align: left; }
.prose blockquote { margin: 8px 0; padding: 2px 12px; border-left: 3px solid var(--vscode-textBlockQuote-border); background: var(--vscode-textBlockQuote-background); }
.prose pre { overflow: auto; background: var(--vscode-textCodeBlock-background); padding: 8px 10px; }
.text.warn { border-left-color: var(--vscode-charts-yellow); }
.subtitle { color: var(--vscode-descriptionForeground); font-size: 0.92em; }
a { color: var(--vscode-textLink-foreground); text-decoration: none; cursor: pointer; }
ul.list a, .subtitle a, .prose a { text-decoration: underline; }
a:hover { text-decoration: underline; color: var(--vscode-textLink-activeForeground); }
h1:focus { outline: none; }
a:focus-visible, button:focus-visible { outline: 1px solid var(--vscode-focusBorder); outline-offset: 2px; }
code, .pre { font-family: var(--vscode-editor-font-family); font-size: var(--vscode-editor-font-size); }
.toolbar { position: sticky; top: 0; z-index: 1; background: var(--vscode-editor-background); padding: 10px 0; border-bottom: 1px solid var(--vscode-panel-border); display: flex; flex-wrap: wrap; gap: 6px; margin-top: 8px; }
button { font-family: inherit; font-size: inherit; line-height: 1.4; background: var(--vscode-button-background); color: var(--vscode-button-foreground); border: 1px solid var(--vscode-button-border, transparent); border-radius: 2px; padding: 4px 12px; cursor: pointer; }
button:hover { background: var(--vscode-button-hoverBackground); }
button.secondary { background: var(--vscode-button-secondaryBackground); color: var(--vscode-button-secondaryForeground); }
button.secondary:hover { background: var(--vscode-button-secondaryHoverBackground); }
table.fields { border-collapse: collapse; }
section + section > table.fields:first-child { margin-top: 14px; }
table.fields th { text-align: left; font-weight: normal; color: var(--vscode-descriptionForeground); padding: 3px 18px 3px 0; vertical-align: top; white-space: nowrap; }
table.fields td { padding: 3px 0; }
.grid-frame { overflow: auto; max-height: 460px; border: 1px solid var(--vscode-panel-border); }
.grid-frame:focus-visible { outline: 1px solid var(--vscode-focusBorder); }
table.grid { border-collapse: collapse; min-width: 100%; font-variant-numeric: tabular-nums; }
table.grid th, table.grid td { text-align: left; vertical-align: top; padding: 4px 12px; border-bottom: 1px solid var(--vscode-panel-border); font-weight: normal; min-width: 7em; max-width: 26em; overflow-wrap: break-word; }
table.grid thead th { position: sticky; top: 0; background: var(--vscode-editor-background); color: var(--vscode-descriptionForeground); font-weight: 600; white-space: nowrap; }
.text { white-space: pre-wrap; background: var(--vscode-textBlockQuote-background); border-left: 3px solid var(--vscode-textBlockQuote-border); padding: 8px 12px; }
.text.error { border-left-color: var(--vscode-errorForeground); }
.pre { white-space: pre; overflow: auto; max-height: 360px; background: var(--vscode-textCodeBlock-background); padding: 8px 10px; margin: 0; }
.muted { color: var(--vscode-descriptionForeground); font-weight: normal; text-transform: none; letter-spacing: 0; }
ul.list { list-style: none; padding: 0; margin: 0; }
ul.list .detail { margin-top: 2px; }
ul.list li { overflow-wrap: anywhere; padding: 4px 0; border-bottom: 1px solid var(--vscode-widget-border, transparent); }
.pill { font-size: 0.72rem; font-weight: 600; padding: 1px 8px; border-radius: 10px; white-space: nowrap; border: 1px solid; vertical-align: middle; }
.pill.info { color: var(--vscode-charts-blue); border-color: var(--vscode-charts-blue); }
/* The charts' colors are made for shapes. Mixed with the text color they can be read as words on a light page too. */
.pill.ok { color: color-mix(in srgb, var(--vscode-testing-iconPassed) 40%, var(--vscode-foreground)); border-color: var(--vscode-testing-iconPassed); }
.pill.warn { color: color-mix(in srgb, var(--vscode-charts-yellow) 55%, var(--vscode-foreground)); border-color: var(--vscode-charts-yellow); }
.pill.error { color: color-mix(in srgb, var(--vscode-errorForeground) 60%, var(--vscode-foreground)); border-color: var(--vscode-errorForeground); }
.pill.muted { color: var(--vscode-descriptionForeground); border-color: var(--vscode-descriptionForeground); }
.progress { display: flex; height: 8px; border-radius: 4px; overflow: hidden; background: var(--vscode-progressBar-background, var(--vscode-panel-border)); opacity: 0.9; max-width: 560px; }
.bars { max-width: 760px; }
.bar-row { display: grid; grid-template-columns: 110px 1fr 80px; align-items: center; gap: 8px; margin: 2px 0; font-size: 0.9em; }
.bar-label { color: var(--vscode-descriptionForeground); white-space: nowrap; }
.bar-value { text-align: right; font-variant-numeric: tabular-nums; }
.bar-track { display: flex; height: 12px; background: var(--vscode-editorWidget-background); border-radius: 2px; overflow: hidden; }
.bar-track span.ok, .swatch.ok { background: var(--vscode-testing-iconPassed); } .bar-track span.error, .swatch.error { background: var(--vscode-errorForeground); }
.bar-track span.info, .swatch.info { background: var(--vscode-charts-blue); } .bar-track span.warn, .swatch.warn { background: var(--vscode-charts-yellow); }
.bar-track span.muted, .swatch.muted { background: var(--vscode-descriptionForeground); }
.legends { display: flex; gap: 14px; margin-bottom: 6px; font-size: 0.85em; color: var(--vscode-descriptionForeground); }
.swatch { display: inline-block; width: 10px; height: 10px; border-radius: 2px; margin-right: 5px; vertical-align: middle; }
.progress span.ok { background: var(--vscode-testing-iconPassed); } .progress span.error { background: var(--vscode-errorForeground); } .progress span.info { background: var(--vscode-charts-blue); }
</style>
</head>
<body>
<main id="content">${renderDetailContent(page)}</main>
<script nonce="${nonce}">
const vscode = acquireVsCodeApi();
document.addEventListener('click', (event) => {
  const target = event.target instanceof Element ? event.target.closest('[data-command]') : null;
  if (!target) return;
  event.preventDefault();
  let args = [];
  try { args = JSON.parse(target.getAttribute('data-args') || '[]'); } catch { args = []; }
  vscode.postMessage({ command: target.getAttribute('data-command'), args });
});
window.addEventListener('message', (event) => {
  const message = event.data;
  if (!message || message.type !== 'update') return;
  const pres = Array.from(document.querySelectorAll('.pre')).map((p) => ({ top: p.scrollTop, atEnd: p.scrollTop + p.clientHeight >= p.scrollHeight - 4 }));
  document.getElementById('content').innerHTML = message.html;
  Array.from(document.querySelectorAll('.pre')).forEach((p, i) => { const s = pres[i]; p.scrollTop = !s || s.atEnd ? p.scrollHeight : s.top; });
  // Another page in the same tab starts at its top, and a screen reader hears its title.
  if (message.moved) { window.scrollTo(0, 0); document.querySelector('h1').focus(); }
});
Array.from(document.querySelectorAll('.pre')).forEach((p) => { p.scrollTop = p.scrollHeight; });
</script>
</body>
</html>`;
}
