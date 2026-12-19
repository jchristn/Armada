import * as assert from 'assert';
import { afterEach, describe, it } from 'node:test';
import * as vscode from 'vscode';
import { DashboardPages } from '../../src/surfaces/dashboard/dashboardPages';
import { revealsSecret } from '../../src/surfaces/dashboard/secretGuard';
import { ConnectionManager } from '../../src/connection/connectionManager';
import { ArmadaEventBus } from '../../src/transport/eventBus';
import { MockFetch, useMock } from '../fakes/fetch';

const waitFor = async (done: () => boolean): Promise<void> => {
  for (let i = 0; i < 200 && !done(); i++) await new Promise((resolve) => setTimeout(resolve, 5));
  assert.ok(done(), 'the page got no answer');
};

describe('a secret never reaches a webview', () => {
  const original = vscode.window.createWebviewPanel;
  afterEach(() => {
    (vscode.window as unknown as { createWebviewPanel: unknown }).createWebviewPanel = original;
    useMock(new MockFetch());
  });

  it('knows the request in every spelling, and nothing else', () => {
    for (const path of ['/api/v1/secrets/sec_1/reveal', '/api/v1/Secrets/ci%20key/Reveal/', '/api/v1/secrets/sec_1/%72eveal?x=1', '/api/v1/vessels/../secrets/sec_1/reveal', '/api/v1/secrets/%/reveal?x=1']) assert.ok(revealsSecret(path), path);
    for (const path of ['/api/v1/secrets/sec_1', '/api/v1/secrets/enumerate', '/api/v1/credentials/crd_1/reveal-scope', '/api/v1/reveals']) assert.ok(!revealsSecret(path), path);
  });

  it('answers a page that asks for a value without asking the Admiral', async () => {
    const mock = new MockFetch().on('POST', '/api/v1/secrets/sec_1/reveal', { json: { Value: 'canary-value' } }).on('GET', '/api/v1/secrets/sec_1', { json: { Id: 'sec_1' } });
    useMock(mock);
    const replies: Array<{ id?: number; status?: number; body?: string }> = [];
    let send: (message: unknown) => void = () => undefined;
    const nothing = { dispose: () => undefined };
    const webview = { html: '', options: {}, cspSource: '', asWebviewUri: (uri: unknown) => uri, postMessage: async (message: unknown) => { replies.push(message as { id?: number }); return true; }, onDidReceiveMessage: (handler: (message: unknown) => void) => { send = handler; return nothing; } };
    (vscode.window as unknown as { createWebviewPanel: unknown }).createWebviewPanel = () => ({ webview, title: '', onDidDispose: () => nothing, dispose: () => undefined });
    const connection = { active: { baseUrl: 'http://127.0.0.1:1', dashboardUrl: '' }, connected: true, onDidChange: () => nothing };
    const pages = new DashboardPages(vscode.Uri.file('/ext'), connection as unknown as ConnectionManager, { subscribe: () => nothing, onModeChange: () => nothing } as unknown as ArmadaEventBus);
    pages.open('/server?tab=vault');
    send({ type: 'fetch', id: 1, path: '/api/v1/secrets/sec_1/reveal', method: 'POST', headers: [] });
    await waitFor(() => replies.some((reply) => reply.id === 1));
    assert.strictEqual(replies.find((reply) => reply.id === 1)!.status, 403);
    assert.match(Buffer.from(replies.find((reply) => reply.id === 1)!.body ?? '', 'base64').toString(), /in the browser/);
    assert.strictEqual(mock.calls('POST', '/api/v1/secrets/sec_1/reveal').length, 0);
    send({ type: 'fetch', id: 2, path: '/api/v1/secrets/sec_1', method: 'GET', headers: [] });
    await waitFor(() => replies.some((reply) => reply.id === 2));
    assert.strictEqual(replies.find((reply) => reply.id === 2)!.status, 200);
    assert.ok(!JSON.stringify(replies).includes(Buffer.from('canary-value').toString('base64').slice(0, 12)));
    pages.dispose();
  });
});
