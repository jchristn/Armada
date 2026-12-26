/*
 * A form in an editor tab, drawn with the VS Code theme tokens (modeled on Mux's FormPanel): text, number, select and
 * textarea fields, Submit and Cancel. Resolves with the values, or undefined when cancelled or closed. The host may
 * reject a submit with a message (validate), which the form shows without closing.
 */

import * as crypto from 'crypto';
import * as vscode from 'vscode';
import { activeDirection, activeLocale, t } from '../../i18n';
import { escapeHtml } from './detailHtml';

/** One form field. */
export interface FormField {
  key: string;
  label: string;
  type: 'text' | 'number' | 'select' | 'textarea';
  value?: string;
  options?: Array<{ value: string; label: string }>;
  hint?: string;
  required?: boolean;
  placeholder?: string;
  /** Shown only while another field (a select) has one of these values; hidden fields still submit their value. */
  showWhen?: { key: string; values: string[] };
}

/** A form. */
export interface FormSpec {
  title: string;
  intro?: string;
  submitLabel: string;
  fields: FormField[];
  /** Label of the live line under the fields (for example "Who would run it"); set when the form passes onChange. */
  liveLabel?: string;
}

/** Live feedback while the form is filled: the host's answer to the current values, or undefined to clear it. */
export type FormChangeHandler = (values: Record<string, string>) => Promise<string | undefined>;

/** Renders the form page. Pure, for tests. */
export function renderFormHtml(spec: FormSpec, nonce: string): string {
  const controls = spec.fields.map((f) => {
    const id = `f_${escapeHtml(f.key)}`;
    const required = `${f.required ? ' required aria-required="true"' : ''}${f.hint ? ` aria-describedby="${id}_hint"` : ''}`;
    const placeholder = f.placeholder ? ` placeholder="${escapeHtml(f.placeholder)}"` : '';
    let control: string;
    if (f.type === 'select') {
      control = `<select id="${id}" name="${escapeHtml(f.key)}"${required}>${(f.options ?? []).map((o) => `<option value="${escapeHtml(o.value)}"${o.value === f.value ? ' selected' : ''}>${escapeHtml(o.label)}</option>`).join('')}</select>`;
    } else if (f.type === 'textarea') {
      control = `<textarea id="${id}" name="${escapeHtml(f.key)}"${required}${placeholder}>${escapeHtml(f.value ?? '')}</textarea>`;
    } else {
      control = `<input id="${id}" name="${escapeHtml(f.key)}" type="${f.type}" value="${escapeHtml(f.value ?? '')}"${required}${placeholder}>`;
    }
    const shown = f.showWhen ? ` data-show-key="${escapeHtml(f.showWhen.key)}" data-show-values="${escapeHtml(f.showWhen.values.join('|'))}"` : '';
    return `<div class="field"${shown}><label for="${id}">${escapeHtml(t(f.label))}${f.required ? ' <span class="req" aria-hidden="true">*</span>' : ''}</label>${control}${f.hint ? `<div class="hint" id="${id}_hint">${escapeHtml(t(f.hint))}</div>` : ''}</div>`;
  }).join('\n');
  return `<!DOCTYPE html>
<html lang="${escapeHtml(activeLocale())}" dir="${activeDirection()}">
<head>
<meta charset="UTF-8">
<meta http-equiv="Content-Security-Policy" content="default-src 'none'; style-src 'unsafe-inline'; script-src 'nonce-${nonce}'">
<style>
body { font-family: var(--vscode-font-family); font-size: var(--vscode-font-size); color: var(--vscode-foreground); padding: 16px 20px; max-width: 760px; }
h1 { font-size: 1.35em; font-weight: 600; margin: 0 0 6px; }
.intro, .hint { color: var(--vscode-descriptionForeground); }
.intro { margin-bottom: 18px; }
.field { margin-bottom: 14px; }
label { display: block; margin-bottom: 4px; font-weight: 600; }
.req { color: var(--vscode-errorForeground); }
.hint { font-size: 0.9em; margin-top: 3px; }
input, select, textarea { width: 100%; box-sizing: border-box; padding: 5px 6px; color: var(--vscode-input-foreground); background: var(--vscode-input-background); border: 1px solid var(--vscode-input-border, var(--vscode-panel-border)); border-radius: 2px; font-family: var(--vscode-font-family); font-size: var(--vscode-font-size); }
select { color: var(--vscode-dropdown-foreground); background: var(--vscode-dropdown-background); border-color: var(--vscode-dropdown-border, var(--vscode-panel-border)); }
textarea { min-height: 160px; resize: vertical; font-family: var(--vscode-editor-font-family); }
input:focus, select:focus, textarea:focus { outline: 1px solid var(--vscode-focusBorder); outline-offset: -1px; }
.actions { margin-top: 20px; display: flex; flex-wrap: wrap; gap: 8px; }
button { font-family: inherit; font-size: inherit; color: var(--vscode-button-foreground); background: var(--vscode-button-background); border: 1px solid var(--vscode-button-border, transparent); border-radius: 2px; padding: 5px 14px; cursor: pointer; }
button:hover { background: var(--vscode-button-hoverBackground); }
button.secondary { color: var(--vscode-button-secondaryForeground); background: var(--vscode-button-secondaryBackground); }
button:focus-visible { outline: 1px solid var(--vscode-focusBorder); outline-offset: 2px; }
button:disabled { opacity: 0.6; cursor: default; }
.error { color: var(--vscode-errorForeground); margin-top: 10px; min-height: 18px; }
.field[hidden] { display: none; }
.live { overflow-wrap: anywhere; margin-top: 6px; padding: 8px 10px; border-left: 3px solid var(--vscode-focusBorder); background: var(--vscode-textBlockQuote-background, transparent); }
.live-label { font-weight: 600; margin-right: 6px; }
</style>
</head>
<body>
<h1>${escapeHtml(t(spec.title))}</h1>
${spec.intro ? `<div class="intro">${escapeHtml(t(spec.intro))}</div>` : ''}
<form id="form" novalidate>
${controls}
${spec.liveLabel ? `<div class="live" id="live-box" hidden><span class="live-label">${escapeHtml(t(spec.liveLabel))}:</span> <span id="live" role="status" aria-live="polite"></span></div>` : ''}
<div class="error" id="error" role="alert"></div>
<div class="actions"><button type="submit" id="submit">${escapeHtml(t(spec.submitLabel))}</button><button type="button" class="secondary" id="cancel">${escapeHtml(t('Cancel'))}</button></div>
</form>
<script nonce="${nonce}">
const vscode = acquireVsCodeApi();
const form = document.getElementById('form');
const error = document.getElementById('error');
const submit = document.getElementById('submit');
const REQUIRED = ${JSON.stringify(t('{{field}} is required.')).replace(/</g, '\\u003c')};
document.getElementById('cancel').addEventListener('click', () => vscode.postMessage({ type: 'cancel' }));
form.addEventListener('submit', (event) => {
  event.preventDefault();
  const values = {};
  for (const el of form.querySelectorAll('[name]')) values[el.name] = el.value;
  const missing = Array.from(form.querySelectorAll('[required]')).find((el) => !String(el.value || '').trim());
  if (missing) { error.textContent = REQUIRED.replace('{{field}}', () => (form.querySelector('label[for="' + missing.id + '"]')?.textContent || '').replace(' *', '')); missing.focus(); return; }
  error.textContent = '';
  submit.disabled = true;
  vscode.postMessage({ type: 'submit', values });
});
function currentValues() {
  const values = {};
  for (const el of form.querySelectorAll('[name]')) values[el.name] = el.value;
  return values;
}
function applyVisibility() {
  for (const field of form.querySelectorAll('[data-show-key]')) {
    const source = form.querySelector('[name="' + field.dataset.showKey + '"]');
    field.hidden = !source || !field.dataset.showValues.split('|').includes(source.value);
  }
}
const liveBox = document.getElementById('live-box');
const live = document.getElementById('live');
let liveTimer;
let liveSeq = 0;
function scheduleLive() {
  if (!live) return;
  clearTimeout(liveTimer);
  liveTimer = setTimeout(() => { liveSeq += 1; vscode.postMessage({ type: 'change', seq: liveSeq, values: currentValues() }); }, 400);
}
form.addEventListener('input', () => { applyVisibility(); scheduleLive(); });
form.addEventListener('change', () => { applyVisibility(); scheduleLive(); });
applyVisibility();
scheduleLive();
window.addEventListener('message', (event) => {
  if (event.data && event.data.type === 'error') { error.textContent = event.data.message; submit.disabled = false; }
  if (event.data && event.data.type === 'live' && live && event.data.seq === liveSeq) {
    live.textContent = event.data.text || '';
    liveBox.hidden = !event.data.text;
  }
});
document.querySelector('input, select, textarea')?.focus();
</script>
</body>
</html>`;
}

/**
 * Shows a form. onSubmit runs with the values; when it returns an error message the form stays open and shows it,
 * otherwise the form closes and the promise resolves with onSubmit's result. onChange, when given, runs (debounced
 * 400 ms in the page) as the user fills the form, and its text shows in the live line (spec.liveLabel), announced
 * politely to screen readers; stale answers are dropped.
 */
export function showForm<T>(spec: FormSpec, onSubmit: (values: Record<string, string>) => Promise<{ error: string } | { result: T }>, onChange?: FormChangeHandler): Promise<T | undefined> {
  const panel = vscode.window.createWebviewPanel('armada.form', t(spec.title), vscode.ViewColumn.Active, { enableScripts: true, retainContextWhenHidden: true });
  panel.webview.html = renderFormHtml(spec, crypto.randomBytes(16).toString('base64'));
  return new Promise((resolve) => {
    let settled = false;
    panel.webview.onDidReceiveMessage(async (message: { type?: string; seq?: number; values?: Record<string, string> }) => {
      if (message?.type === 'change' && message.values && onChange) {
        let text: string | undefined;
        try {
          text = await onChange(message.values);
        } catch {
          text = undefined;
        }
        if (!settled) void panel.webview.postMessage({ type: 'live', seq: message.seq, text: text ?? '' });
      } else if (message?.type === 'cancel') {
        settled = true;
        resolve(undefined);
        panel.dispose();
      } else if (message?.type === 'submit' && message.values) {
        const outcome = await onSubmit(message.values);
        if ('error' in outcome) {
          void panel.webview.postMessage({ type: 'error', message: outcome.error });
          return;
        }
        settled = true;
        resolve(outcome.result);
        panel.dispose();
      }
    });
    panel.onDidDispose(() => {
      if (!settled) resolve(undefined);
    });
  });
}
