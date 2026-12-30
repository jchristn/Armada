/// <reference lib="dom" />
/// <reference lib="dom.iterable" />
import * as assert from 'assert';
import * as path from 'path';
import { createRequire } from 'module';
import { afterEach, describe, it } from 'node:test';
import * as vscode from 'vscode';
import { ConnectionManager } from '../../src/connection/connectionManager';
import { useCatalog } from '../../src/i18n';
import { AskViewProvider } from '../../src/surfaces/ask/askView';
import { ConversationsChat, registerConversations } from '../../src/surfaces/ask/conversationsTree';
import { hostHandledRoute } from '../../src/surfaces/dashboard/protocol';
import { OpsCommandDeps, registerOpsCommands } from '../../src/surfaces/ops/opsCommands';
import { domainsForEvent } from '../../src/surfaces/ops/opsStore';
import { ArmadaEventBus } from '../../src/transport/eventBus';
import { MockFetch, MockResponse, page as listPage, useMock } from '../fakes/fetch';
import { FakeMemento, fake } from '../fakes/vscode';
import { sharedCatalog } from './sharedCatalog';

/*
 * The question card of the chat, from the Admiral's answers to what the person sees and presses: the real host and the
 * real page script, which runs in the jsdom of the dashboard (the build needs the dashboard's packages anyway).
 */

const ROOT = path.resolve(__dirname, '..', '..', '..');
interface JsdomWindow extends Window { MessageEvent: typeof MessageEvent; Event: typeof Event; acquireVsCodeApi: unknown }
const { JSDOM } = createRequire(path.resolve(ROOT, '..', 'Armada.Dashboard', 'package.json'))('jsdom') as {
  JSDOM: new (html: string, options: { runScripts: string; beforeParse: (window: JsdomWindow) => void }) => { window: JsdomWindow };
};

const DATABASE = { Question: 'Which database?', Kind: 'SingleChoice', Header: 'Storage', Recommendation: 2, Options: [{ Label: 'SQLite' }, { Label: 'PostgreSQL', Detail: 'For several Admirals' }] };
const PLATFORMS = { Question: 'Which platforms?', Kind: 'MultiChoice', Options: [{ Label: 'Linux' }, { Label: 'macOS' }, { Label: 'Windows' }] };
const SHIP = { Question: 'Ship today?', Kind: 'YesNo', Options: [], Recommendation: 1 };
const NAME = { Question: 'What is it called?', Kind: 'OpenText', Options: [] };

type Body = Record<string, unknown>;
const setOf = (questions: Body[], extra: Body = {}): Body => ({ Id: 'cqs_1', ConversationId: 'ath_1', MessageId: 'amg_9', EmployeeId: 'emp_1', State: 'Open', Questions: questions, Answers: [], ...extra });
const messageOf = (set: Body, extra: Body = {}): Body => ({ Id: 'amg_9', ConversationId: 'ath_1', Sequence: 9, Role: 'Assistant', Kind: 'Question', ContentText: '1. listed as text', QuestionSet: set, ...extra });
const CLOSED: MockResponse = { status: 409, json: { Error: 'Conflict', Message: 'These questions were answered.', Data: { Code: 'QuestionClosed' } } };

const nothing = { dispose: (): void => undefined };
const cleanups: Array<() => void> = [];
const until = async (done: () => boolean, what: string): Promise<void> => {
  for (let i = 0; i < 400 && !done(); i++) await new Promise((resolve) => setTimeout(resolve, 5));
  assert.ok(done(), what);
};

interface Chat {
  document: Document;
  chat: AskViewProvider;
  mock: MockFetch;
  /** What the page keeps through a reload. */
  state: () => unknown;
  emit: (type: string, data: unknown) => void;
  /** What the page's script threw. */
  errors: string[];
  /** The connection is back after events were missed. */
  poll: () => void;
  card: () => HTMLElement;
  button: (name: string) => HTMLButtonElement;
  pick: (label: string) => void;
  write: (index: number, text: string) => void;
}

/** Opens the conversation in the chat, with the given messages (newest last) and the detail's open questions. */
async function open(messages: Body[], answers: { answer?: MockResponse; dismiss?: MockResponse; older?: Body[]; pageState?: unknown; reveal?: string; ownerId?: string } = {}): Promise<Chat> {
  const mock = new MockFetch()
    .on('POST', '/api/v1/conversations/ath_1/questions/cqs_1/answer', () => answers.answer)
    .on('POST', '/api/v1/conversations/ath_1/questions/cqs_1/dismiss', () => answers.dismiss)
    .otherwise((req) => {
      if (/\/messages(\/enumerate)?$/.test(req.path)) {
        const before = Number(req.query.get('beforeSequence') ?? req.body?.BeforeSequence ?? 0);
        const all = [...(answers.older ?? []), ...messages];
        const wanted = before ? all.filter((m) => Number(m.Sequence) < before) : messages;
        const size = Number(req.query.get('maxResults') ?? req.body?.MaxResults ?? 30);
        const shown = wanted.slice(-size);
        return { json: { Messages: shown, HasMore: !!answers.older && !before } };
      }
      if (req.path === '/api/v1/conversations/ath_1') {
        const waiting = [...(answers.older ?? []), ...messages].map((m) => m.QuestionSet as Body | undefined).find((set) => set?.State === 'Open') ?? null;
        return { json: { Conversation: { Id: 'ath_1', Title: 'Release', EmployeeId: 'emp_1', UserId: answers.ownerId ?? 'usr_1' }, OpenQuestions: waiting } };
      }
      if (req.path === '/api/v1/employees/emp_1' || req.path === '/api/v1/executives/emp_1') return { json: { Id: 'emp_1', Name: 'Ada', Status: 'Active' } };
      if (req.path.endsWith('/readiness')) return { json: { State: 'Ready' } };
      return { json: listPage([]) };
    });
  useMock(mock);
  let host: (message: unknown) => void = () => undefined;
  let window: JsdomWindow | undefined;
  let state = answers.pageState;
  const errors: string[] = [];
  const webview = {
    options: {}, cspSource: '', html: '',
    postMessage: async (data: unknown) => { window?.dispatchEvent(new window.MessageEvent('message', { data: structuredClone(data) })); return true; },
    onDidReceiveMessage: (handler: (message: unknown) => void) => { host = handler; return nothing; },
  };
  const original = vscode.window.createWebviewPanel;
  (vscode.window as unknown as { createWebviewPanel: unknown }).createWebviewPanel = () => ({ webview, title: '', reveal: () => undefined, onDidDispose: () => nothing, dispose: () => undefined });
  let emit: (event: unknown) => void = () => undefined;
  let poll: () => void = () => undefined;
  const bus = { subscribe: (listener: (event: unknown) => void) => { emit = listener; return nothing; }, onPoll: (listener: () => void) => { poll = listener; return nothing; } } as unknown as ArmadaEventBus;
  const connection = { active: { baseUrl: 'http://armada.test:7890', dashboardUrl: '' }, state: { phase: 'connected', identity: { userId: 'usr_1' } }, connected: true, onDidChange: () => nothing } as unknown as ConnectionManager;
  const chat = new AskViewProvider({ extensionUri: vscode.Uri.file('/ext'), connection, bus, globalState: new FakeMemento() as unknown as vscode.Memento });
  chat.openInEditor();
  const dom = new JSDOM(webview.html, {
    runScripts: 'dangerously',
    beforeParse: (w) => {
      window = w;
      w.addEventListener('error', (event) => errors.push(event.message));
      (w as unknown as { Element: { prototype: Element } }).Element.prototype.scrollIntoView = function reached(this: Element) { this.setAttribute('data-reached', 'yes'); };
      w.acquireVsCodeApi = () => ({ postMessage: (message: unknown) => host(structuredClone(message)), getState: () => state, setState: (next: unknown) => { state = structuredClone(next); } });
    },
  });
  const { document } = dom.window;
  cleanups.push(() => { chat.dispose(); dom.window.close(); (vscode.window as unknown as { createWebviewPanel: unknown }).createWebviewPanel = original; });
  await chat.openConversation('ath_1', answers.reveal);
  await until(() => !!document.querySelector('.msg'), 'the conversation shows');
  const card = (): HTMLElement => document.querySelector('[data-questions="cqs_1"]') as HTMLElement;
  return {
    document, chat, mock, card, errors,
    state: () => state,
    emit: (type, data) => emit({ type, data }),
    poll: () => poll(),
    button: (name) => {
      const found = Array.from(card().querySelectorAll('button')).find((b) => b.textContent === name && !b.hidden);
      assert.ok(found, `no button ${name}`);
      return found;
    },
    pick: (label) => {
      const choice = Array.from(card().querySelectorAll('.choice')).find((l) => l.textContent?.includes(label)) as HTMLElement | undefined;
      assert.ok(choice, `no option ${label}`);
      (choice.querySelector('input') as HTMLInputElement).click();
    },
    write: (index, text) => {
      const field = card().querySelectorAll('textarea')[index];
      field.focus();
      field.value = text;
      field.dispatchEvent(new dom.window.Event('input', { bubbles: true }));
    },
  };
}

const sentBody = (chat: Chat): unknown => chat.mock.calls('POST', '/api/v1/conversations/ath_1/questions/cqs_1/answer')[0]?.body;
const answered = (questions: Body[], given: Body[], by = 'usr_1'): MockResponse => ({ json: { QuestionSet: setOf(questions, { State: 'Answered', ClosedByUserId: by, Answers: given }), MessageId: 'amg_10', TurnId: 'trn_2', QueuePosition: null } });

describe('the questions of an executive in the chat', () => {
  afterEach(() => {
    cleanups.splice(0).forEach((clean) => clean());
    useCatalog(null, 'en');
    fake.reset();
    useMock(new MockFetch());
  });

  it('one choice: shows details, marks the recommendation without choosing it, and sends what is picked', async () => {
    const given = [{ Question: 1, Choices: [2] }];
    const chat = await open([messageOf(setOf([DATABASE]))], { answer: answered([DATABASE], given) });
    await until(() => chat.card().getAttribute('aria-label') === 'Questions from Ada', 'the card names who asks');
    assert.strictEqual(chat.card().getAttribute('role'), 'group');
    assert.ok(!chat.document.body.textContent?.includes('1. listed as text'), 'the card stands in place of the text');
    assert.match(chat.card().querySelector('legend')?.textContent ?? '', /Storage.*Which database\?.*Choose one/);
    const radios = Array.from(chat.card().querySelectorAll<HTMLInputElement>('input[type="radio"]'));
    assert.deepStrictEqual(radios.map((r) => r.checked), [false, false]);
    assert.deepStrictEqual(radios.map((r) => /Recommended/.test(r.closest('label')?.textContent ?? '')), [false, true]);
    assert.ok(chat.card().textContent?.includes('For several Admirals'));
    assert.strictEqual(chat.button('Send the answer').disabled, true);
    chat.pick('SQLite');
    chat.button('Clear the choice').click();
    assert.strictEqual(chat.button('Send the answer').disabled, true, 'a cleared choice is no answer');
    chat.pick('SQLite');
    chat.pick('PostgreSQL');
    assert.deepStrictEqual(radios.map((r) => r.checked), [false, true]);
    chat.button('Send the answer').click();
    await until(() => chat.card().classList.contains('closed'), 'the card closes');
    assert.deepStrictEqual(sentBody(chat), { Answers: [{ Question: 1, Choices: [2] }] });
    assert.match(chat.card().textContent ?? '', /Answered.*You answered these questions\./);
    assert.deepStrictEqual(Array.from(chat.card().querySelectorAll('li')).map((l) => l.textContent), ['PostgreSQL']);
    assert.strictEqual(chat.card().querySelectorAll('input, textarea, button').length, 0, 'a closed card is read-only');
    assert.ok(chat.document.activeElement?.classList.contains('outcome'), 'the focus goes on at what became of it');
  });

  it('several questions on one card: every kind, the Other text, and Send only when each has an answer', async () => {
    const questions = [DATABASE, PLATFORMS, SHIP, NAME];
    const chat = await open([messageOf(setOf(questions))], { answer: answered(questions, []) });
    assert.deepStrictEqual(Array.from(chat.card().querySelectorAll('fieldset')).map((f) => f.querySelectorAll('input[type="radio"]').length + 10 * f.querySelectorAll('input[type="checkbox"]').length), [2, 30, 2, 0]);
    chat.write(0, '  Whatever you run already ');
    chat.pick('Windows');
    chat.pick('Linux');
    chat.pick('No');
    assert.strictEqual(chat.card().querySelector('[role="status"]')?.textContent, '3 of 4 questions answered');
    assert.strictEqual(chat.button('Send the answer').disabled, true);
    chat.write(3, 'Harbor');
    chat.button('Send the answer').click();
    await until(() => !!sentBody(chat), 'the answer is sent');
    assert.deepStrictEqual(sentBody(chat), { Answers: [
      { Question: 1, Choices: [], Text: 'Whatever you run already' }, { Question: 2, Choices: [1, 3] }, { Question: 3, Choices: [2] }, { Question: 4, Choices: [], Text: 'Harbor' },
    ] });
  });

  it('dismisses, also after a dismissal that failed', async () => {
    const answers: { dismiss: MockResponse } = { dismiss: { status: 500, json: { Error: 'InternalError', Message: 'The database is locked.' } } };
    const chat = await open([messageOf(setOf([DATABASE]))], answers);
    chat.pick('SQLite');
    chat.button('Dismiss').click();
    await until(() => !(chat.card().querySelector('.error') as HTMLElement).hidden, 'the failure is said');
    assert.match(chat.card().querySelector('[role="alert"]')?.textContent ?? '', /database is locked/);
    assert.strictEqual(chat.card().querySelector<HTMLInputElement>('input')?.checked, true, 'what was filled in stays');
    answers.dismiss = { json: setOf([DATABASE], { State: 'Dismissed', ClosedByUserId: 'usr_1' }) };
    chat.button('Dismiss').click();
    await until(() => /These questions were dismissed without an answer\./.test(chat.card().textContent ?? ''), 'the card closes');
    assert.deepStrictEqual(Array.from(chat.card().querySelectorAll('li')).map((l) => l.textContent), ['SQLite', 'PostgreSQL']);
  });

  it('somebody else answered first (409): shows their answer and says that nothing was sent', async () => {
    const messages = [messageOf(setOf([DATABASE]))];
    const chat = await open(messages, { answer: CLOSED });
    chat.pick('SQLite');
    messages[0] = messageOf(setOf([DATABASE], { State: 'Answered', ClosedByUserId: 'usr_2', Answers: [{ Question: 1, Choices: [2], Text: 'as in production' }] }));
    chat.button('Send the answer').click();
    await until(() => chat.card().classList.contains('closed'), 'the card closes');
    assert.match(chat.card().textContent ?? '', /Nothing was sent, because the questions were already closed\. Somebody else answered these questions\./);
    assert.match(chat.card().textContent ?? '', /PostgreSQL.*as in production/);
    assert.ok(!JSON.stringify(chat.state()).includes('cqs_1'), 'the draft is gone');
  });

  it('another conflict leaves the card open with what was filled in', async () => {
    const chat = await open([messageOf(setOf([NAME]))], { answer: { status: 409, json: { Error: 'Conflict', Message: 'The executive is retired.', Data: null } } });
    chat.write(0, 'Harbor');
    chat.button('Send the answer').click();
    await until(() => !(chat.card().querySelector('.error') as HTMLElement).hidden, 'the reason is said');
    assert.match(chat.card().querySelector('.error')?.textContent ?? '', /retired/);
    assert.strictEqual(chat.card().querySelector('textarea')?.value, 'Harbor');
    assert.strictEqual(chat.button('Send the answer').disabled, false);
  });

  it('updates live: a card appears, keeps its field while other messages arrive, and closes when a message supersedes it', async () => {
    const chat = await open([{ Id: 'amg_1', ConversationId: 'ath_1', Sequence: 1, Role: 'User', Kind: 'Text', ContentText: 'hello' }]);
    assert.strictEqual(chat.card(), null);
    const camel = (value: unknown): unknown => Array.isArray(value) ? value.map(camel) : value && typeof value === 'object' ? Object.fromEntries(Object.entries(value).map(([k, v]) => [k[0].toLowerCase() + k.slice(1), camel(v)])) : value;
    const set = setOf([NAME]);
    chat.emit('conversation.message', { conversationId: 'ath_1', message: camel(messageOf(set)) });
    chat.emit('question.asked', { conversationId: 'ath_1', questionSet: camel(set) });
    await until(() => !!chat.card(), 'the card appears');
    chat.write(0, 'half an ans');
    const field = chat.card().querySelector('textarea');
    chat.emit('conversation.message', { conversationId: 'ath_1', message: { id: 'amg_10', conversationId: 'ath_1', sequence: 10, role: 'Assistant', kind: 'WorkUpdate', contentText: 'A mission landed' } });
    await until(() => /A mission landed/.test(chat.document.body.textContent ?? ''), 'the other message shows');
    assert.strictEqual(chat.card().querySelector('textarea'), field, 'the field is the same one');
    assert.strictEqual(chat.document.activeElement, field);
    assert.strictEqual(field?.value, 'half an ans');
    chat.emit('question.closed', { conversationId: 'ath_1', questionSet: camel(setOf([NAME], { State: 'Superseded', ClosedByUserId: 'usr_1' })) });
    await until(() => chat.card().classList.contains('closed'), 'the card closes');
    assert.match(chat.card().textContent ?? '', /Superseded.*A message was written instead, so these questions are closed\./);
    chat.emit('question.asked', { conversationId: 'ath_1', questionSet: camel(set) });
    await new Promise((resolve) => setTimeout(resolve, 100));
    assert.ok(chat.card().classList.contains('closed'), 'a late event does not open it again');
  });

  it('after a restart: an open card is there with what was filled in, and a closed one is read-only', async () => {
    const chat = await open([messageOf(setOf([DATABASE, NAME]))], { pageState: { draft: 'a message', questions: { cqs_1: [{ choices: [2], text: 'x' }, { choices: [], text: 'Harbor' }] } } });
    assert.deepStrictEqual(Array.from(chat.card().querySelectorAll<HTMLInputElement>('input')).map((i) => i.checked), [false, true]);
    assert.deepStrictEqual(Array.from(chat.card().querySelectorAll('textarea')).map((f) => f.value), ['x', 'Harbor']);
    assert.strictEqual((chat.document.getElementById('input') as HTMLTextAreaElement).value, 'a message');
    assert.strictEqual(chat.button('Send the answer').disabled, false);
    const later = await open([messageOf(setOf([DATABASE], { State: 'Dismissed', ClosedByUserId: 'usr_2' }))]);
    assert.ok(later.card().classList.contains('closed'));
    assert.strictEqual(later.card().querySelectorAll('input, button').length, 0);
  });

  it('a person the conversation is shared with can answer too', async () => {
    const chat = await open([messageOf(setOf([NAME]))], { ownerId: 'usr_9' });
    assert.strictEqual((chat.document.getElementById('guest') as HTMLElement).hidden, false);
    chat.write(0, 'Harbor');
    assert.strictEqual(chat.button('Send the answer').disabled, false);
  });

  it('a link opens the conversation at the card, also when newer messages pushed it off the first page', async () => {
    const newer = Array.from({ length: 3 }, (_, i) => ({ Id: `amg_${20 + i}`, ConversationId: 'ath_1', Sequence: 20 + i, Role: 'Assistant', Kind: 'Text', ContentText: `later ${i}` }));
    const chat = await open(newer, { older: [messageOf(setOf([DATABASE]))], reveal: 'cqs_1' });
    await until(() => chat.card()?.getAttribute('data-reached') === 'yes', 'the card is in view');
    assert.strictEqual(chat.document.activeElement, chat.card());
    assert.deepStrictEqual(hostHandledRoute('/conversations/ath_1?question=cqs_1'), { command: 'armada.conversations.open', args: ['ath_1', 'cqs_1'] });
    assert.deepStrictEqual(domainsForEvent('question.asked'), ['inbox'], 'Needs You is read again');
  });

  /** Gives the transcript a height, which jsdom has not, and moves the reader in it. */
  const measured = (chat: Chat, height: number): { box: HTMLElement; grow: (next: number) => void; scroll: (top: number) => void } => {
    const box = chat.document.getElementById('messages') as HTMLElement;
    const grow = (next: number): void => { Object.defineProperty(box, 'scrollHeight', { configurable: true, value: next }); };
    const scroll = (top: number): void => { box.scrollTop = top; box.dispatchEvent(new (chat.document.defaultView as unknown as JsdomWindow).Event('scroll')); };
    Object.defineProperty(box, 'clientHeight', { configurable: true, value: 100 });
    grow(height);
    scroll(height - 100);
    return { box, grow, scroll };
  };
  const says = async (chat: Chat, sequence: number, contentText: string): Promise<void> => {
    chat.emit('conversation.message', { conversationId: 'ath_1', message: { id: `amg_${sequence}`, conversationId: 'ath_1', sequence, role: 'Assistant', kind: 'WorkUpdate', contentText } });
    await until(() => (chat.document.body.textContent ?? '').includes(contentText), `${contentText} shows`);
  };
  const streams = async (chat: Chat, text: string): Promise<void> => {
    chat.emit('conversation.chunk', { conversationId: 'ath_1', turnId: 'trn_2', delta: text });
    await until(() => (chat.document.body.textContent ?? '').includes(text), 'the reply streams');
  };

  it('follows the reply once the answer is sent and the card closes', async () => {
    const chat = await open([messageOf(setOf([DATABASE]))], { answer: answered([DATABASE], [{ Question: 1, Choices: [2] }]) });
    const { box, grow } = measured(chat, 500);
    chat.pick('PostgreSQL');
    chat.button('Send the answer').focus();
    chat.button('Send the answer').click();
    await until(() => chat.card().classList.contains('closed'), 'the card closes');
    assert.strictEqual(chat.document.activeElement, chat.card().querySelector('.outcome'), 'the focus goes to what became of it');
    grow(900);
    await streams(chat, 'Then PostgreSQL it is.');
    assert.strictEqual(box.scrollTop, 900);
  });

  it('holds the transcript while a card is filled in, and follows again after a dismissal', async () => {
    const chat = await open([messageOf(setOf([NAME]))], { dismiss: { json: setOf([NAME], { State: 'Dismissed', ClosedByUserId: 'usr_1' }) } });
    const { box, grow } = measured(chat, 500);
    chat.write(0, 'half an ans');
    grow(700);
    await says(chat, 10, 'A mission landed');
    assert.strictEqual(box.scrollTop, 400, 'held');
    chat.button('Dismiss').focus();
    chat.button('Dismiss').click();
    await until(() => chat.card().classList.contains('closed'), 'the card closes');
    grow(900);
    await says(chat, 11, 'Another landed');
    assert.strictEqual(box.scrollTop, 900);
  });

  it('leaves a reader who scrolled up where they are when a card closes and no turn runs', async () => {
    const chat = await open([messageOf(setOf([NAME]))], { dismiss: { json: setOf([NAME], { State: 'Dismissed', ClosedByUserId: 'usr_1' }) } });
    const { box, grow, scroll } = measured(chat, 500);
    chat.write(0, 'x');
    scroll(50);
    chat.button('Dismiss').click();
    await until(() => chat.card().classList.contains('closed'), 'the card closes');
    grow(900);
    await says(chat, 11, 'Another landed');
    assert.strictEqual(box.scrollTop, 50);
  });

  /** Serves a second conversation, ath_2, whose messages arrive only when released. */
  const second = (chat: Chat, messages: Body[]): (() => void) => {
    let release: () => void = () => undefined;
    const arrived = new Promise<void>((resolve) => { release = resolve; });
    const other = new MockFetch().otherwise((req) => {
      if (/\/messages(\/enumerate)?$/.test(req.path)) return { json: { Messages: messages, HasMore: false } };
      if (req.path === '/api/v1/conversations/ath_2') return { json: { Conversation: { Id: 'ath_2', Title: 'Next', EmployeeId: 'emp_1', UserId: 'usr_1' }, OpenQuestions: null } };
      if (req.path.endsWith('/readiness')) return { json: { State: 'Ready' } };
      return { json: listPage([]) };
    });
    useMock(other);
    const answer = globalThis.fetch;
    globalThis.fetch = async (input, init) => {
      if (/\/messages(\/enumerate)?(\?|$)/.test(String(input))) await arrived;
      return answer(input, init);
    };
    return release;
  };
  const inSecond = (extra: Body = {}): Body => ({ Id: 'amg_21', ConversationId: 'ath_2', Sequence: 1, Role: 'Assistant', Kind: 'Text', ContentText: 'The second one', ...extra });

  for (const slow of [true, false]) {
    it(`opens another conversation at its newest message for a reader at the top of the last one (${slow ? 'slow' : 'quick'} to load)`, async () => {
      const chat = await open([messageOf(setOf([NAME], { State: 'Dismissed', ClosedByUserId: 'usr_1' }))]);
      const { box, grow, scroll } = measured(chat, 500);
      scroll(0);
      const release = second(chat, [inSecond()]);
      if (!slow) release();
      const opened = chat.chat.openConversation('ath_2');
      if (slow) {
        await until(() => !chat.document.querySelector('.msg'), 'the page is empty meanwhile');
        assert.strictEqual(box.scrollTop, 0);
      }
      grow(900);
      release();
      await opened;
      await until(() => (chat.document.body.textContent ?? '').includes('The second one'), 'the second conversation shows');
      assert.strictEqual(box.scrollTop, 900);
    });
  }

  it('opens the next conversation at its newest message after a link that opened a card', async () => {
    const chat = await open([messageOf(setOf([DATABASE]))], { reveal: 'cqs_1' });
    await until(() => chat.document.activeElement === chat.card(), 'the card is reached');
    const box = chat.document.getElementById('messages') as HTMLElement;
    const release = second(chat, [inSecond()]);
    const opened = chat.chat.openConversation('ath_2');
    await until(() => !chat.document.querySelector('.msg'), 'the page is empty meanwhile');
    // Too short to scroll before: no scroll event ever came.
    Object.defineProperty(box, 'scrollHeight', { configurable: true, value: 900 });
    release();
    await opened;
    await until(() => (chat.document.body.textContent ?? '').includes('The second one'), 'the second conversation shows');
    assert.strictEqual(box.scrollTop, 900);
  });

  it('opens another conversation at the card of a link, and stays there as messages arrive', async () => {
    const chat = await open([messageOf(setOf([NAME], { State: 'Dismissed', ClosedByUserId: 'usr_1' }))]);
    const { box, grow, scroll } = measured(chat, 500);
    scroll(0);
    const set = setOf([DATABASE], { Id: 'cqs_2', ConversationId: 'ath_2', MessageId: 'amg_21' });
    const release = second(chat, [inSecond({ Kind: 'Question', QuestionSet: set })]);
    const opened = chat.chat.openConversation('ath_2', 'cqs_2');
    grow(900);
    release();
    await opened;
    const card = (): HTMLElement | null => chat.document.querySelector('[data-questions="cqs_2"]');
    await until(() => card()?.dataset.reached === 'yes', 'the card is reached');
    (chat.document.getElementById('input') as HTMLElement).focus();
    const at = box.scrollTop;
    grow(1200);
    chat.emit('conversation.message', { conversationId: 'ath_2', message: { id: 'amg_22', conversationId: 'ath_2', sequence: 2, role: 'Assistant', kind: 'WorkUpdate', contentText: 'A mission landed' } });
    await until(() => (chat.document.body.textContent ?? '').includes('A mission landed'), 'the message shows');
    assert.strictEqual(box.scrollTop, at);
  });

  for (const state of ['Open', 'Dismissed']) {
    it(`keeps a card (${state}) that a link opened in place while a reply streams, until the focus moves on`, async () => {
      const chat = await open([messageOf(setOf([DATABASE], state === 'Open' ? {} : { State: state, ClosedByUserId: 'usr_2' }))], { reveal: 'cqs_1' });
      // The name arrives after the card was shown, and the card is made anew with it.
      await until(() => /Questions from Ada/.test(chat.card()?.textContent ?? ''), 'the card names who asks');
      assert.strictEqual(chat.document.activeElement, state === 'Open' ? chat.card() : chat.card().querySelector('.outcome'), 'the focus stays on the card');
      const { box, grow, scroll } = measured(chat, 500);
      scroll(20);
      grow(900);
      await streams(chat, 'First words.');
      assert.strictEqual(box.scrollTop, 20);
      (chat.document.getElementById('input') as HTMLElement).focus();
      await streams(chat, 'More words.');
      assert.strictEqual(box.scrollTop, 900);
    });
  }

  it('shows markup in a question as text, and speaks the display language, from right to left where it is read so', async () => {
    const catalog = sharedCatalog(path.resolve(ROOT, '..', 'Armada.Core', 'Resources'));
    useCatalog(catalog, 'ar');
    const chat = await open([messageOf(setOf([{ ...SHIP, Question: '<img src=x onerror=alert(1)>"now"?' }]))]);
    assert.strictEqual(chat.document.documentElement.dir, 'rtl');
    assert.strictEqual(chat.card().querySelector('img'), null);
    assert.ok(chat.card().textContent?.includes('<img src=x onerror=alert(1)>"now"?'));
    const words = catalog.locales.ar.phrases ?? {};
    assert.ok(chat.card().textContent?.includes(words['Choose one']));
    assert.ok(!/Yes|No\b|Recommended|Dismiss/.test(chat.card().textContent ?? ''), chat.card().textContent ?? '');
    useCatalog(catalog, 'de');
    chat.chat.relabel();
    await until(() => chat.document.documentElement.dir === 'ltr', 'the direction follows the language');
  });
});

describe('the questions of an executive in the chat when things go wrong', () => {
  afterEach(() => {
    cleanups.splice(0).forEach((clean) => clean());
    useCatalog(null, 'en');
    fake.reset();
    useMock(new MockFetch());
  });
  const ANSWER = '/api/v1/conversations/ath_1/questions/cqs_1/answer';
  const DISMISS = '/api/v1/conversations/ath_1/questions/cqs_1/dismiss';
  const outcome = (chat: Chat): string => chat.card().querySelector('.outcome')?.textContent ?? '';
  const failed = (chat: Chat): Promise<void> => until(() => !!chat.card().querySelector('.error') && !(chat.card().querySelector('.error') as HTMLElement).hidden, 'the reason is said');
  const later = (sequence: number): Body => ({ Id: `amg_${sequence}`, ConversationId: 'ath_1', Sequence: sequence, Role: 'Assistant', Kind: 'Text', ContentText: `later ${sequence}` });

  it('the own answer arrived although its response was lost: says so without "Nothing was sent"', async () => {
    const messages = [messageOf(setOf([DATABASE]))];
    const chat = await open(messages, { answer: CLOSED });
    chat.pick('SQLite');
    messages[0] = messageOf(setOf([DATABASE], { State: 'Answered', ClosedByUserId: 'usr_1', Answers: [{ Question: 1, Choices: [1] }] }));
    chat.button('Send the answer').click();
    await until(() => chat.card().classList.contains('closed'), 'the card closes');
    assert.strictEqual(outcome(chat), 'You answered these questions.');
  });

  it('closed, but what became of it cannot be read: the reason shows, the input stays, and Send works again', async () => {
    const answers: { answer: MockResponse } = { answer: CLOSED };
    const messages = [messageOf(setOf([DATABASE]))];
    const chat = await open(messages, answers);
    chat.pick('SQLite');
    chat.write(0, 'for now');
    const read = globalThis.fetch;
    globalThis.fetch = (async (input: string, init?: RequestInit) => { if (/\/messages(\/|\?|$)/.test(input)) throw new Error('offline'); return read(input, init); }) as typeof fetch;
    chat.button('Send the answer').click();
    await failed(chat);
    globalThis.fetch = read;
    assert.ok(!chat.card().classList.contains('closed'));
    assert.strictEqual(chat.card().querySelector<HTMLInputElement>('input')?.checked, true);
    assert.strictEqual(chat.card().querySelector('textarea')?.value, 'for now');
    assert.ok(JSON.stringify(chat.state()).includes('for now'), 'the draft is kept');
    const given = [{ Question: 1, Choices: [1], Text: 'for now' }];
    answers.answer = answered([DATABASE], given);
    messages[0] = messageOf(setOf([DATABASE], { State: 'Answered', ClosedByUserId: 'usr_1', Answers: given }));
    chat.button('Send the answer').click();
    await until(() => chat.card().classList.contains('closed'), 'the second try closes the card');
    assert.deepStrictEqual(chat.mock.calls('POST', ANSWER).map((call) => call.body), [{ Answers: given }, { Answers: given }]);
  });

  it('a dismissal that comes after an answer shows that answer', async () => {
    const messages = [messageOf(setOf([DATABASE]))];
    const chat = await open(messages, { dismiss: CLOSED });
    messages[0] = messageOf(setOf([DATABASE], { State: 'Answered', ClosedByUserId: 'usr_2', Answers: [{ Question: 1, Choices: [2] }] }));
    chat.button('Dismiss').click();
    await until(() => chat.card().classList.contains('closed'), 'the card closes');
    assert.strictEqual(outcome(chat), 'Nothing was sent, because the questions were already closed. Somebody else answered these questions.');
    assert.deepStrictEqual(Array.from(chat.card().querySelectorAll('li')).map((l) => l.textContent), ['PostgreSQL']);
  });

  it('sends once: while the answer is on its way nothing on the card can be used, and an event that overtakes the 409 is explained', async () => {
    const messages = [messageOf(setOf([DATABASE]))];
    const chat = await open(messages, { answer: CLOSED });
    let release: () => void = () => undefined;
    const held = new Promise<void>((resolve) => { release = resolve; });
    const send = globalThis.fetch;
    globalThis.fetch = (async (input: string, init?: RequestInit) => { const response = await send(input, init); if (input.endsWith(ANSWER)) await held; return response; }) as typeof fetch;
    chat.pick('SQLite');
    const button = chat.button('Send the answer');
    button.click();
    button.click();
    await until(() => button.textContent === 'Sending...', 'the card says that it sends');
    assert.deepStrictEqual([button.disabled, chat.button('Dismiss').disabled, chat.card().querySelector('fieldset')?.disabled], [true, true, true]);
    button.click();
    chat.button('Dismiss').click();
    messages[0] = messageOf(setOf([DATABASE], { State: 'Answered', ClosedByUserId: 'usr_2', Answers: [{ Question: 1, Choices: [2] }] }));
    chat.emit('question.closed', { conversationId: 'ath_1', questionSet: { id: 'cqs_1', conversationId: 'ath_1', messageId: 'amg_9', employeeId: 'emp_1', state: 'Answered', closedByUserId: 'usr_2', questions: [{ question: 'Which database?', kind: 'SingleChoice', options: [{ label: 'SQLite' }, { label: 'PostgreSQL' }] }], answers: [{ question: 1, choices: [2] }] } });
    await until(() => outcome(chat) === 'Somebody else answered these questions.', 'the event closes the card');
    release();
    await until(() => outcome(chat) === 'Nothing was sent, because the questions were already closed. Somebody else answered these questions.', 'the refusal is explained');
    assert.strictEqual(chat.mock.calls('POST', ANSWER).length, 1);
    assert.strictEqual(chat.mock.calls('POST', DISMISS).length, 0);
  });

  it('blanks are no answer, nor are several choices that were all taken back', async () => {
    const chat = await open([messageOf(setOf([PLATFORMS, NAME]))]);
    chat.pick('Linux');
    chat.write(1, 'Harbor');
    assert.strictEqual(chat.button('Send the answer').disabled, false);
    chat.write(1, ' \n ');
    assert.strictEqual(chat.button('Send the answer').disabled, true);
    chat.write(1, 'Harbor');
    chat.pick('Linux');
    assert.strictEqual(chat.button('Send the answer').disabled, true);
    assert.strictEqual(chat.card().querySelector('[role="status"]')?.textContent, '1 of 2 questions answered');
  });

  it('an answered card reads each kind of answer back, and only what was chosen', async () => {
    const chat = await open([messageOf(setOf([DATABASE, PLATFORMS, SHIP, NAME], { State: 'Answered', ClosedByUserId: 'usr_1', Answers: [
      { Question: 4, Choices: [], Text: 'Harbor' }, { Question: 1, Choices: [], Text: 'Whatever you run' }, { Question: 2, Choices: [1, 3], Text: 'Linux first' }, { Question: 3, Choices: [2] },
    ] }))]);
    assert.deepStrictEqual(Array.from(chat.card().querySelectorAll('dd')).map((d) => [Array.from(d.querySelectorAll('li')).map((l) => l.textContent), d.querySelector('.said')?.textContent ?? '']), [
      [[], 'Whatever you run'], [['Linux', 'Windows'], 'Linux first'], [['No'], ''], [[], 'Harbor'],
    ]);
  });

  it('questions closed while the connection was down are closed when it is back', async () => {
    const messages = [messageOf(setOf([NAME]))];
    const chat = await open(messages);
    chat.write(0, 'half an ans');
    messages[0] = messageOf(setOf([NAME], { State: 'Superseded', ClosedByUserId: 'usr_2' }));
    chat.poll();
    await until(() => chat.card().classList.contains('closed'), 'the card closes');
    assert.strictEqual(outcome(chat), 'A message was written instead, so these questions are closed.');
    assert.ok(!JSON.stringify(chat.state()).includes('half an ans'), 'the draft is gone');
  });

  it('keeps the message a page of the version before had saved', async () => {
    const chat = await open([messageOf(setOf([NAME]))], { pageState: { draft: 'a message' } });
    assert.strictEqual((chat.document.getElementById('input') as HTMLTextAreaElement).value, 'a message');
    chat.write(0, 'Harbor');
    assert.deepStrictEqual(chat.state(), { draft: 'a message', questions: { cqs_1: [{ choices: [], text: 'Harbor' }] } });
    assert.deepStrictEqual(chat.errors, []);
  });

  it('a link to questions that are gone opens the conversation and does not page through its history', async () => {
    const pagedBack = (chat: Chat): number => chat.mock.requests.filter((r) => /\/messages(\/enumerate)?$/.test(r.path) && (r.query.get('beforeSequence') ?? r.body?.BeforeSequence)).length;
    const gone = await open([later(20)], { older: [later(3)], reveal: 'cqs_other' });
    assert.match(gone.document.body.textContent ?? '', /later 20/);
    assert.strictEqual(pagedBack(gone), 0);
    // The same setup does page back for questions that wait, so the count above can see it.
    const waiting = await open([later(20)], { older: [messageOf(setOf([NAME]))], reveal: 'cqs_1' });
    assert.ok(pagedBack(waiting) > 0);
  });

  it('the Needs You item opens the conversation at the card, and asks nothing itself', async () => {
    const opened: unknown[][] = [];
    const chat = { conversationId: null, onDidChangeThread: () => nothing, openConversation: async (...args: unknown[]) => { opened.push(args); } } as unknown as ConversationsChat;
    const mock = useMock(new MockFetch().otherwise(() => ({ json: listPage([]) })));
    const event = (): vscode.Disposable => nothing;
    const registered = [
      ...registerConversations(chat, () => true, event as never, event, event),
      ...registerOpsCommands({ store: { inbox: [], refresh: async () => undefined } } as unknown as OpsCommandDeps),
    ];
    cleanups.push(() => registered.forEach((one) => one.dispose()));
    fake.executeHandlers.set('armada.conversations.open', (...args: unknown[]) => fake.registered.get('armada.conversations.open')?.(...args));
    const item = { id: 'cqs_1', kind: 'question', entityType: 'conversation_question_set', entityId: 'cqs_1', title: 'Ada asks: Which database?', href: '/conversations/ath_1', questionSet: { id: 'cqs_1', conversationId: 'ath_1', questions: [], state: 'Open' } };
    await fake.registered.get('armada.inbox.open')?.(item);
    assert.deepStrictEqual(opened, [['ath_1', 'cqs_1']]);
    assert.strictEqual(mock.requests.filter((r) => /answer|dismiss/.test(r.path)).length, 0);
  });
});
