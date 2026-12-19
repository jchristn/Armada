import * as assert from 'assert';
import { afterEach, describe, it } from 'node:test';
import * as vscode from 'vscode';
import { ConnectionManager } from '../../src/connection/connectionManager';
import { AskViewProvider } from '../../src/surfaces/ask/askView';
import { ConversationsChat, registerConversations } from '../../src/surfaces/ask/conversationsTree';
import { DashboardPages } from '../../src/surfaces/dashboard/dashboardPages';
import { ArmadaEventBus } from '../../src/transport/eventBus';
import { MockFetch, page, useMock } from '../fakes/fetch';
import { FakeMemento, fake } from '../fakes/vscode';

const nothing = { dispose: (): void => undefined };

class FakeSocket {
  public readyState = 0;
  public onopen: ((ev: unknown) => void) | null = null;
  public onmessage: ((ev: { data: unknown }) => void) | null = null;
  public onclose: ((ev: unknown) => void) | null = null;
  public onerror: ((ev: unknown) => void) | null = null;
  public send(): void { /* the subscription */ }
  public close(): void { /* nothing to close */ }
  public open(): void {
    this.readyState = 1;
    this.onopen?.({});
  }
  public drop(): void {
    this.readyState = 3;
    this.onclose?.({});
  }
}

/** The real event bus with a socket that the test opens and drops. */
function liveBus(): { bus: ArmadaEventBus; drop: () => void; comeBack: () => void } {
  const sockets: FakeSocket[] = [];
  const timers: Array<{ fn: () => void; ms: number }> = [];
  const bus = new ArmadaEventBus({
    useWebSocket: true,
    pollIntervalMs: 60000,
    socketFactory: () => {
      const socket = new FakeSocket();
      sockets.push(socket);
      return socket;
    },
    setTimer: (fn, ms) => {
      const timer = { fn, ms };
      timers.push(timer);
      return timer;
    },
    clearTimer: (handle) => {
      const at = timers.indexOf(handle as { fn: () => void; ms: number });
      if (at >= 0) timers.splice(at, 1);
    },
    random: () => 1,
  });
  bus.start({ baseUrl: 'http://armada.test:7890', token: 't' });
  sockets[0].open();
  return {
    bus,
    drop: () => sockets[sockets.length - 1].drop(),
    comeBack: () => {
      const at = timers.findIndex((timer) => timer.ms !== 60000);
      assert.ok(at >= 0, 'no reconnect is waiting');
      timers.splice(at, 1)[0].fn();
      sockets[sockets.length - 1].open();
    },
  };
}

const connection = { active: { baseUrl: 'http://armada.test:7890', dashboardUrl: '' }, state: { phase: 'connected' }, connected: true, onDidChange: () => nothing } as unknown as ConnectionManager;

const until = async (done: () => boolean, what: string): Promise<void> => {
  for (let i = 0; i < 400 && !done(); i++) await new Promise((resolve) => setTimeout(resolve, 5));
  assert.ok(done(), what);
};

describe('after the socket returns', () => {
  const original = vscode.window.createWebviewPanel;
  afterEach(() => {
    (vscode.window as unknown as { createWebviewPanel: unknown }).createWebviewPanel = original;
    fake.reset();
    useMock(new MockFetch());
  });

  it('the open chat reads its messages again and shows the one it missed', async () => {
    const thread = { id: 'ath_1', title: 'Release' };
    const messages = [{ id: 'msg_1', conversationId: 'ath_1', sequence: 1, role: 'User', kind: 'Text', contentText: 'first question' }];
    const mock = new MockFetch().otherwise((req) => {
      if (/\/messages(\/enumerate)?$/.test(req.path)) return { json: { ...page([...messages]), Messages: page(messages).Objects, HasMore: false } };
      if (req.path === '/api/v1/conversations/ath_1') return { json: { Conversation: { Id: thread.id, Title: thread.title }, ...page([]) } };
      return { json: page([]) };
    });
    useMock(mock);
    const posted: unknown[] = [];
    let send: (message: unknown) => void = () => undefined;
    const webview = { html: '', options: {}, cspSource: '', postMessage: async (message: unknown) => { posted.push(message); return true; }, onDidReceiveMessage: (handler: (message: unknown) => void) => { send = handler; return nothing; } };
    (vscode.window as unknown as { createWebviewPanel: unknown }).createWebviewPanel = () => ({ webview, title: '', reveal: () => undefined, onDidDispose: () => nothing, dispose: () => undefined });
    const live = liveBus();
    const chat = new AskViewProvider({ extensionUri: vscode.Uri.file('/ext'), connection, bus: live.bus, globalState: new FakeMemento() as unknown as vscode.Memento });
    chat.openInEditor();
    send({ type: 'ready' });
    await chat.openConversation('ath_1');
    await until(() => JSON.stringify(posted).includes('first question'), 'the chat shows the conversation');

    live.drop();
    messages.push({ id: 'msg_2', conversationId: 'ath_1', sequence: 2, role: 'Assistant', kind: 'Text', contentText: 'the missed answer' });
    assert.ok(!JSON.stringify(posted).includes('the missed answer'));
    live.comeBack();
    await until(() => JSON.stringify(posted).includes('the missed answer'), 'the chat shows what it missed');
    chat.dispose();
    live.bus.dispose();
  });

  it('the conversation list is read again', async () => {
    const mock = useMock(new MockFetch().otherwise(() => ({ json: page([]) })));
    const live = liveBus();
    const chat = { conversationId: null, onDidChangeThread: () => nothing } as unknown as ConversationsChat;
    const parts = registerConversations(chat, () => true, () => nothing, () => nothing, (listener) => live.bus.onPoll(listener));
    live.drop();
    await new Promise((resolve) => setTimeout(resolve, 50));
    const before = mock.requests.length;
    live.comeBack();
    await until(() => mock.requests.slice(before).some((req) => req.path.startsWith('/api/v1/conversations')), 'the list is asked for');
    for (const part of parts) part.dispose();
    live.bus.dispose();
  });

  it('a dashboard page is told that its events stopped, and that they are back', () => {
    const posted: unknown[] = [];
    const webview = { html: '', options: {}, cspSource: '', asWebviewUri: (uri: unknown) => uri, postMessage: async (message: unknown) => { posted.push(message); return true; }, onDidReceiveMessage: () => nothing };
    (vscode.window as unknown as { createWebviewPanel: unknown }).createWebviewPanel = () => ({ webview, title: '', onDidDispose: () => nothing, dispose: () => undefined });
    const live = liveBus();
    const pages = new DashboardPages(vscode.Uri.file('/ext'), connection, live.bus);
    pages.open('/missions');
    live.drop();
    assert.deepStrictEqual(posted.pop(), { type: 'socket', connected: false });
    live.comeBack();
    assert.deepStrictEqual(posted.pop(), { type: 'socket', connected: true });
    pages.dispose();
    live.bus.dispose();
  });
});
