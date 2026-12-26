import * as assert from 'assert';
import * as vscode from 'vscode';
import { afterEach, describe, it } from 'node:test';
import type { I18nCatalog } from '@dashboard/i18n/catalog';
import { ConnectionManager } from '../../src/connection/connectionManager';
import { useCatalog } from '../../src/i18n';
import { AskViewProvider } from '../../src/surfaces/ask/askView';
import { DashboardPages } from '../../src/surfaces/dashboard/dashboardPages';
import { relabelViews, titleView, viewTitle } from '../../src/surfaces/nav/viewTitles';
import { ArmadaEventBus } from '../../src/transport/eventBus';
import { FakeMemento } from '../fakes/vscode';

/** Just the German words these tests look for. */
const GERMAN = {
  defaultLocale: 'en',
  supportedLocales: [{ code: 'en', label: 'English', nativeLabel: 'English', dir: 'ltr' }, { code: 'de', label: 'German', nativeLabel: 'Deutsch', dir: 'ltr' }],
  locales: { de: { terms: {}, phrases: { Executives: 'Führungskräfte', Send: 'Senden', 'Needs You': 'Braucht Sie' }, sections: {} } },
} as unknown as I18nCatalog;

const nothing = { dispose: () => undefined };

interface FakePanel {
  title: string;
  webview: { html: string; posted: unknown[] };
}

/** createWebviewPanel answering with panels the test can read. */
function capturePanels(): FakePanel[] {
  const panels: FakePanel[] = [];
  (vscode.window as unknown as { createWebviewPanel: unknown }).createWebviewPanel = (_type: string, title: string) => {
    const posted: unknown[] = [];
    const panel = {
      title,
      webview: { html: '', options: {}, cspSource: '', posted, asWebviewUri: (uri: unknown) => uri, postMessage: async (message: unknown) => posted.push(message) > 0, onDidReceiveMessage: () => nothing },
      reveal: () => undefined, onDidDispose: () => nothing, dispose: () => undefined,
    };
    panels.push(panel);
    return panel;
  };
  return panels;
}

const connection = { active: { baseUrl: 'http://127.0.0.1:1', dashboardUrl: '' }, connected: false, state: { phase: 'disconnected' }, onDidChange: () => nothing } as unknown as ConnectionManager;
const bus = { subscribe: () => nothing, onPoll: () => nothing, onModeChange: () => nothing } as unknown as ArmadaEventBus;

describe('a change of armada.language reaches what is already open (AG-13.2)', () => {
  const original = vscode.window.createWebviewPanel;
  afterEach(() => {
    (vscode.window as unknown as { createWebviewPanel: unknown }).createWebviewPanel = original;
    useCatalog(null, 'en');
  });

  it('the Executives editor tab takes the new title and the chat its new words', () => {
    const panels = capturePanels();
    const chat = new AskViewProvider({ extensionUri: vscode.Uri.file('/ext'), connection, bus, globalState: new FakeMemento() as unknown as vscode.Memento });
    chat.openInEditor();
    assert.strictEqual(panels[0].title, 'Executives');
    useCatalog(GERMAN, 'de');
    chat.relabel();
    assert.strictEqual(panels[0].title, 'Führungskräfte');
    const state = panels[0].webview.posted.at(-1) as { controls: { words: Record<string, string>; locale: string } };
    assert.strictEqual(state.controls.locale, 'de');
    assert.strictEqual(state.controls.words.send, 'Senden');
    chat.dispose();
  });

  it('an open dashboard page loads again in the new language, once', () => {
    const panels = capturePanels();
    const pages = new DashboardPages(vscode.Uri.file('/ext'), connection, bus);
    pages.open('/organization');
    const init = (): { locale?: string; path: string } => JSON.parse(/data-armada-init="([^"]*)"/.exec(panels[0].webview.html)![1].replace(/&quot;/g, '"').replace(/&lt;/g, '<').replace(/&amp;/g, '&')) as { locale?: string; path: string };
    assert.strictEqual(init().locale, 'en');
    const english = panels[0].webview.html;
    pages.relabel();
    assert.strictEqual(panels[0].webview.html, english, 'the same language does not load the page again');
    useCatalog(GERMAN, 'de');
    pages.relabel();
    assert.strictEqual(init().locale, 'de');
    assert.strictEqual(init().path, '/organization');
    assert.match(panels[0].webview.html, /<html lang="de" dir="ltr">/);
    pages.dispose();
  });

  it('the section headers follow armada.language, and a name the catalog lacks keeps VS Code\'s own', () => {
    const needs = titleView('armadaNeedsYou', {} as { title?: string });
    const missions = titleView('armadaMissions', {} as { title?: string });
    assert.strictEqual(needs.title, 'Needs You');
    useCatalog(GERMAN, 'de');
    relabelViews();
    assert.strictEqual(needs.title, 'Braucht Sie');
    assert.strictEqual(missions.title, undefined, 'VS Code shows its contributed name');
    assert.strictEqual(viewTitle('unknownView'), undefined);
    useCatalog(null, 'en');
    relabelViews();
    assert.strictEqual(missions.title, 'Missions');
  });
});
