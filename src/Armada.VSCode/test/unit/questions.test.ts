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

/** Whether an element is in the accessibility tree and, when it can have the focus, in the Tab order: no display: none on it or above it. */
const perceivable = (el: Element): boolean => {
  for (let at: Element | null = el; at; at = at.parentElement) {
    const style = at.ownerDocument.defaultView?.getComputedStyle(at);
    if (style?.display === 'none' || style?.visibility === 'hidden') return false;
  }
  return true;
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
  /** Picks an option of the question that shows. */
  pick: (label: string) => void;
  write: (text: string) => void;
  /** The question the person is at: the only one that can be seen, read aloud or reached with Tab. */
  shown: () => HTMLFieldSetElement;
  /** What the person is told about where they are; empty without a position. */
  position: () => string;
}

/** Opens the conversation in the chat, with the given messages (newest last) and the detail's open questions. */
async function open(messages: Body[], answers: { answer?: MockResponse; dismiss?: MockResponse; older?: Body[]; pageState?: unknown; reveal?: string; ownerId?: string; slow?: boolean } = {}): Promise<Chat> {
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
      w.acquireVsCodeApi = () => ({ postMessage: (message: unknown) => { const sent = structuredClone(message); if (answers.slow) setTimeout(() => host(sent), 20); else host(sent); }, getState: () => state, setState: (next: unknown) => { state = structuredClone(next); } });
    },
  });
  const { document } = dom.window;
  cleanups.push(() => { chat.dispose(); dom.window.close(); (vscode.window as unknown as { createWebviewPanel: unknown }).createWebviewPanel = original; });
  await chat.openConversation('ath_1', answers.reveal);
  await until(() => !!document.querySelector('.msg'), 'the conversation shows');
  const card = (): HTMLElement => document.querySelector('[data-questions="cqs_1"]') as HTMLElement;
  const shown = (): HTMLFieldSetElement => {
    const fields = Array.from(card().querySelectorAll('fieldset')).filter(perceivable);
    assert.strictEqual(fields.length, 1, 'one question shows');
    // Nothing of another question is left for Tab or a screen reader, whatever its field set says.
    for (const el of Array.from(card().querySelectorAll('legend, label, input, textarea, button')).filter(perceivable)) assert.ok(!el.closest('fieldset') || el.closest('fieldset') === fields[0], el.outerHTML);
    return fields[0];
  };
  return {
    document, chat, mock, card, errors, shown,
    position: () => shown().querySelector('legend .position')?.textContent ?? '',
    state: () => state,
    emit: (type, data) => emit({ type, data }),
    poll: () => poll(),
    button: (name) => {
      const found = Array.from(card().querySelectorAll('button')).find((b) => b.textContent === name && perceivable(b));
      assert.ok(found, `no button ${name}`);
      return found;
    },
    pick: (label) => {
      const choice = Array.from(shown().querySelectorAll('.choice')).find((l) => l.textContent?.includes(label)) as HTMLElement | undefined;
      assert.ok(choice, `no option ${label}`);
      (choice.querySelector('input') as HTMLInputElement).click();
    },
    write: (text) => {
      const field = shown().querySelector('textarea') as HTMLTextAreaElement;
      field.focus();
      field.value = text;
      field.dispatchEvent(new dom.window.Event('input', { bubbles: true }));
    },
  };
}

const ANSWER = '/api/v1/conversations/ath_1/questions/cqs_1/answer';
const DISMISS = '/api/v1/conversations/ath_1/questions/cqs_1/dismiss';
const sentBody = (chat: Chat): unknown => chat.mock.calls('POST', ANSWER)[0]?.body;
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

  const FOUR = [DATABASE, PLATFORMS, SHIP, NAME];
  const has = (chat: Chat, name: string): boolean => Array.from(chat.card().querySelectorAll('button')).some((b) => b.textContent === name && perceivable(b));
  const asks = (chat: Chat): string => chat.shown().querySelector('legend .qt')?.textContent ?? '';
  /** The focus is on the question that shows, and its name, which a screen reader says, has the position and the question. */
  const saysWhere = (chat: Chat, position: string, question: string): void => {
    assert.strictEqual(chat.document.activeElement, chat.shown());
    assert.strictEqual(chat.shown().firstElementChild?.tagName, 'LEGEND', 'the legend names the field set');
    assert.ok((chat.shown().querySelector('legend')?.textContent ?? '').startsWith(position), 'the position comes first');
    assert.deepStrictEqual([chat.position(), asks(chat)], [position, question]);
  };
  /** How often the person's side wrote something: an answer, a dismissal or a message. */
  const requests = (chat: Chat): number => chat.mock.requests.filter((r) => r.method === 'POST' && /\/(answer|dismiss|messages)$/.test(r.path)).length;

  it('Q1: one question is shown without a position, and one answer sends it', async () => {
    const chat = await open([messageOf(setOf([NAME]))], { answer: answered([NAME], [{ Question: 1, Choices: [], Text: 'Harbor' }]) });
    assert.strictEqual(asks(chat), 'What is it called?');
    assert.strictEqual(chat.position(), '');
    assert.ok(!/Question 1 of 1/.test(chat.card().textContent ?? ''));
    assert.deepStrictEqual([has(chat, 'Next'), has(chat, 'Back'), has(chat, 'Dismiss')], [false, false, true]);
    chat.write('Harbor');
    chat.button('Send the answer').click();
    await until(() => chat.card().classList.contains('closed'), 'the card closes');
    assert.deepStrictEqual(chat.mock.calls('POST', ANSWER).map((call) => call.body), [{ Answers: [{ Question: 1, Choices: [], Text: 'Harbor' }] }]);
  });

  it('Q2: four questions, one of each kind, come one at a time and go out in one request', async () => {
    const chat = await open([messageOf(setOf(FOUR))], { answer: answered(FOUR, []) });
    const before = requests(chat);
    assert.deepStrictEqual([chat.position(), asks(chat), has(chat, 'Back')], ['Question 1 of 4', 'Which database?', false]);
    const next = (): HTMLButtonElement => chat.button('Next');
    assert.strictEqual(next().disabled, true, 'Next waits for an answer');
    chat.write('  Whatever you run already ');
    next().click();
    saysWhere(chat, 'Question 2 of 4', 'Which platforms?');
    assert.strictEqual(next().disabled, true);
    chat.pick('Windows');
    chat.pick('Linux');
    next().click();
    saysWhere(chat, 'Question 3 of 4', 'Ship today?');
    assert.strictEqual(next().disabled, true);
    chat.pick('No');
    assert.strictEqual(has(chat, 'Send the answer'), false, 'nothing can be sent before the last question');
    next().click();
    saysWhere(chat, 'Question 4 of 4', 'What is it called?');
    assert.strictEqual(has(chat, 'Next'), false, 'on the last question Next is Send');
    assert.strictEqual(chat.button('Send the answer').disabled, true);
    assert.ok(has(chat, 'Dismiss'));
    chat.write('Harbor');
    assert.strictEqual(requests(chat), before, 'nothing is sent on the way');
    chat.button('Send the answer').click();
    await until(() => chat.card().classList.contains('closed'), 'the card closes');
    assert.deepStrictEqual(chat.mock.calls('POST', ANSWER).map((call) => call.body), [{ Answers: [
      { Question: 1, Choices: [], Text: 'Whatever you run already' }, { Question: 2, Choices: [1, 3] }, { Question: 3, Choices: [2] }, { Question: 4, Choices: [], Text: 'Harbor' },
    ] }]);
    assert.strictEqual(requests(chat), before + 1, 'and the count above sees a request');
    assert.strictEqual(chat.card().querySelectorAll('dt').length, 4, 'a closed card shows every question');
  });

  /** Fills in the first two of the four questions and goes on to the third. */
  const toThird = (chat: Chat): void => {
    chat.pick('SQLite');
    chat.write('for now');
    chat.button('Next').click();
    chat.pick('Linux');
    chat.button('Next').click();
  };

  it('Q3: back from question 3, answer 2 is changed, and every other answer is still there', async () => {
    const chat = await open([messageOf(setOf(FOUR))], { answer: answered(FOUR, []) });
    toThird(chat);
    chat.pick('Yes');
    chat.button('Back').click();
    saysWhere(chat, 'Question 2 of 4', 'Which platforms?');
    const checked = (): boolean[] => Array.from(chat.shown().querySelectorAll('input')).map((i) => i.checked);
    assert.deepStrictEqual(checked(), [true, false, false]);
    chat.button('Back').click();
    saysWhere(chat, 'Question 1 of 4', 'Which database?');
    assert.deepStrictEqual([checked(), chat.shown().querySelector('textarea')?.value, has(chat, 'Back')], [[true, false], 'for now', false]);
    chat.button('Next').click();
    chat.pick('Linux');
    assert.strictEqual(chat.button('Next').disabled, true, 'an answer that was taken back is none');
    chat.pick('macOS');
    chat.button('Next').click();
    assert.deepStrictEqual(checked(), [true, false], 'the answer that was not sent on is there too');
    chat.button('Next').click();
    chat.write('Harbor');
    chat.button('Send the answer').click();
    await until(() => !!sentBody(chat), 'the answer is sent');
    assert.deepStrictEqual(sentBody(chat), { Answers: [
      { Question: 1, Choices: [1], Text: 'for now' }, { Question: 2, Choices: [2] }, { Question: 3, Choices: [1] }, { Question: 4, Choices: [], Text: 'Harbor' },
    ] });
  });

  it('Q4: Dismiss on question 2 closes the set, sends no answer and starts no turn', async () => {
    const chat = await open([messageOf(setOf(FOUR))], { dismiss: { json: setOf(FOUR, { State: 'Dismissed', ClosedByUserId: 'usr_1' }) } });
    const before = requests(chat);
    chat.pick('SQLite');
    chat.button('Next').click();
    chat.pick('Linux');
    chat.button('Dismiss').click();
    await until(() => chat.card().classList.contains('closed'), 'the card closes');
    assert.match(chat.card().textContent ?? '', /These questions were dismissed without an answer\./);
    assert.strictEqual(chat.mock.calls('POST', DISMISS).length, 1);
    assert.strictEqual(requests(chat), before + 1, 'the dismissal is all that was sent');
    assert.strictEqual((chat.document.getElementById('stop') as HTMLElement).hidden, true, 'no turn runs');
    assert.ok(!JSON.stringify(chat.state()).includes('cqs_1'), 'the draft is gone');
  });

  for (const [state, said] of [['Answered', 'Somebody else answered these questions.'], ['Superseded', 'A message was written instead, so these questions are closed.']]) {
    it(`Q5: the set is closed elsewhere (${state}) on question 2, and nothing of the person is sent`, async () => {
      const messages = [messageOf(setOf(FOUR))];
      const chat = await open(messages);
      const before = requests(chat);
      chat.pick('SQLite');
      chat.button('Next').click();
      chat.pick('Linux');
      messages[0] = messageOf(setOf(FOUR, { State: state, ClosedByUserId: 'usr_2', Answers: state === 'Answered' ? [{ Question: 1, Choices: [2] }, { Question: 2, Choices: [3] }, { Question: 3, Choices: [1] }, { Question: 4, Choices: [], Text: 'Dock' }] : [] }));
      chat.poll();
      await until(() => chat.card().classList.contains('closed'), 'the card closes');
      assert.strictEqual(chat.card().querySelector('.outcome')?.textContent, said);
      if (state === 'Answered') assert.match(chat.card().textContent ?? '', /PostgreSQL.*Windows.*Yes.*Dock/);
      assert.strictEqual(requests(chat), before);
      assert.ok(!JSON.stringify(chat.state()).includes('cqs_1'), 'the draft is gone');
    });
  }

  it('Q5: a dismissal on question 2 that comes after an answer from elsewhere says so and shows that answer', async () => {
    const messages = [messageOf(setOf([DATABASE, NAME]))];
    const chat = await open(messages, { dismiss: CLOSED });
    chat.pick('SQLite');
    chat.button('Next').click();
    messages[0] = messageOf(setOf([DATABASE, NAME], { State: 'Answered', ClosedByUserId: 'usr_2', Answers: [{ Question: 1, Choices: [2] }, { Question: 2, Choices: [], Text: 'Dock' }] }));
    chat.button('Dismiss').click();
    await until(() => chat.card().classList.contains('closed'), 'the card closes');
    assert.match(chat.card().textContent ?? '', /Nothing was sent, because the questions were already closed\. Somebody else answered these questions\..*PostgreSQL.*Dock/);
  });

  it('Q6: a new page over the kept state is at question 3, with the answers', async () => {
    const first = await open([messageOf(setOf(FOUR))]);
    toThird(first);
    const pageState = first.state();
    cleanups.splice(0).forEach((clean) => clean());
    const chat = await open([messageOf(setOf(FOUR))], { pageState, answer: answered(FOUR, []) });
    assert.deepStrictEqual([chat.position(), asks(chat)], ['Question 3 of 4', 'Ship today?']);
    assert.notStrictEqual(chat.document.activeElement, chat.shown(), 'a page that opens does not take the focus');
    chat.pick('No');
    chat.button('Next').click();
    chat.write('Harbor');
    chat.button('Send the answer').click();
    await until(() => !!sentBody(chat), 'the answer is sent');
    assert.deepStrictEqual(sentBody(chat), { Answers: [
      { Question: 1, Choices: [1], Text: 'for now' }, { Question: 2, Choices: [1] }, { Question: 3, Choices: [2] }, { Question: 4, Choices: [], Text: 'Harbor' },
    ] });
  });

  for (const [what, kept, position] of [
    ['no step', { drafts: [{ choices: [1], text: '' }, { choices: [], text: 'Harbor' }] }, 'Question 1 of 2'],
    ['a step past a question without an answer', { drafts: [{ choices: [], text: ' ' }, { choices: [], text: 'Harbor' }], step: 2 }, 'Question 1 of 2'],
    ['a step outside the set', { drafts: [{ choices: [1], text: '' }, { choices: [], text: 'Harbor' }], step: 9 }, 'Question 2 of 2'],
    ['answers that are broken', { drafts: [null, { choices: 'x' }], step: 2 }, 'Question 1 of 2'],
  ] as Array<[string, unknown, string]>) {
    it(`kept state with ${what} loads at ${position}`, async () => {
      const chat = await open([messageOf(setOf([DATABASE, NAME]))], { pageState: { draft: '', questions: { cqs_1: kept } } });
      assert.strictEqual(chat.position(), position);
      assert.deepStrictEqual(chat.errors, []);
    });
  }

  it('goes one question on for two quick clicks, and a double click on Next does not send what is there already', async () => {
    const questions = [DATABASE, PLATFORMS, NAME];
    const chat = await open([messageOf(setOf(questions))], { slow: true, answer: answered(questions, []), pageState: { draft: '', questions: { cqs_1: { drafts: [{ choices: [1], text: '' }, { choices: [1], text: '' }, { choices: [], text: 'Harbor' }], step: 1 } } } });
    await until(() => has(chat, 'Next'), 'the question shows');
    const next = chat.button('Next');
    next.click();
    next.click();
    await until(() => chat.position() === 'Question 2 of 3', 'the next question shows');
    await new Promise((resolve) => setTimeout(resolve, 60));
    saysWhere(chat, 'Question 2 of 3', 'Which platforms?');
    chat.button('Next').click();
    await until(() => chat.position() === 'Question 3 of 3', 'the last question shows');
    const click = (detail: number): void => { chat.button('Send the answer').dispatchEvent(new (chat.document.defaultView as unknown as { MouseEvent: typeof MouseEvent }).MouseEvent('click', { bubbles: true, detail })); };
    click(2);
    await new Promise((resolve) => setTimeout(resolve, 60));
    assert.strictEqual(chat.mock.calls('POST', ANSWER).length, 0);
    click(1);
    await until(() => chat.mock.calls('POST', ANSWER).length === 1, 'a click of its own sends');
  });

  it('on every question: Dismiss is there, Tab reaches only what belongs to the question, and the others are marked hidden', async () => {
    const chat = await open([messageOf(setOf(FOUR))]);
    /** What Tab can reach in the card, in its order. A radio group counts with each of its buttons. */
    const tabbable = (): string[] => Array.from(chat.card().querySelectorAll<HTMLInputElement>('input, textarea, button, a[href], [tabindex]'))
      .filter((el) => perceivable(el) && !el.disabled && el.tabIndex >= 0).map((el) => el.tagName === 'BUTTON' ? el.textContent ?? '' : el.tagName === 'TEXTAREA' ? 'text' : el.closest('.choice')?.querySelector('[dir]')?.textContent ?? el.outerHTML);
    const steps: Array<[() => void, string[], string[]]> = [
      [() => chat.pick('SQLite'), ['SQLite', 'PostgreSQL', 'text', 'Dismiss'], ['SQLite', 'PostgreSQL', 'Clear the choice', 'text', 'Next', 'Dismiss']],
      [() => chat.pick('Linux'), ['Linux', 'macOS', 'Windows', 'text', 'Back', 'Dismiss'], ['Linux', 'macOS', 'Windows', 'text', 'Back', 'Next', 'Dismiss']],
      [() => chat.pick('Yes'), ['Yes', 'No', 'text', 'Back', 'Dismiss'], ['Yes', 'No', 'Clear the choice', 'text', 'Back', 'Next', 'Dismiss']],
      [() => chat.write('Harbor'), ['text', 'Back', 'Dismiss'], ['text', 'Back', 'Send the answer', 'Dismiss']],
    ];
    steps.forEach(([fill, empty, filled], index) => {
      assert.deepStrictEqual(tabbable(), empty, `question ${index + 1} without an answer`);
      assert.deepStrictEqual(Array.from(chat.card().querySelectorAll('fieldset')).map((f) => f.hidden), steps.map((_, other) => other !== index));
      fill();
      assert.deepStrictEqual(tabbable(), filled, `question ${index + 1} with an answer`);
      if (index < steps.length - 1) chat.button('Next').click();
    });
  });

  it('an answer taken back right before the click counts as none, for Next and for Send', async () => {
    const chat = await open([messageOf(setOf([NAME, NAME]))], { slow: true, answer: answered([NAME, NAME], []) });
    await until(() => has(chat, 'Next'), 'the question shows');
    const settle = (): Promise<void> => new Promise((resolve) => setTimeout(resolve, 60));
    for (const [name, position] of [['Next', 'Question 1 of 2'], ['Send the answer', 'Question 2 of 2']]) {
      chat.write('Harbor');
      await until(() => !chat.button(name).disabled, `${name} works`);
      chat.write(' ');
      // The page has not heard yet that the answer is gone, so the button still takes the click.
      assert.strictEqual(chat.button(name).disabled, false);
      chat.button(name).click();
      await settle();
      assert.deepStrictEqual([chat.position(), chat.button(name).disabled, chat.mock.calls('POST', ANSWER).length], [position, true, 0]);
      chat.write('Dock');
      await until(() => !chat.button(name).disabled, `${name} works again`);
      chat.button(name).click();
      await settle();
    }
    assert.deepStrictEqual(sentBody(chat), { Answers: [{ Question: 1, Choices: [], Text: 'Dock' }, { Question: 2, Choices: [], Text: 'Dock' }] });
  });

  it('a step on its way does not take the focus from where the person went meanwhile', async () => {
    const chat = await open([messageOf(setOf([DATABASE, NAME]))], { slow: true });
    await until(() => has(chat, 'Next'), 'the question shows');
    chat.pick('SQLite');
    await until(() => !chat.button('Next').disabled, 'Next works');
    chat.button('Next').focus();
    chat.button('Next').click();
    const message = chat.document.getElementById('input') as HTMLElement;
    message.focus();
    await until(() => chat.position() === 'Question 2 of 2', 'the next question shows');
    assert.strictEqual(chat.document.activeElement, message);
  });

  it('what is written right after the click on Next is kept, and does not lead back to the question before', async () => {
    const chat = await open([messageOf(setOf([DATABASE, NAME]))], { slow: true });
    await until(() => has(chat, 'Next'), 'the question shows');
    chat.pick('SQLite');
    await until(() => !chat.button('Next').disabled, 'Next works');
    chat.button('Next').click();
    chat.write('for now');
    assert.strictEqual(chat.position(), 'Question 1 of 2', 'the step is still on its way');
    await until(() => chat.position() === 'Question 2 of 2', 'the next question shows');
    await new Promise((resolve) => setTimeout(resolve, 60));
    assert.strictEqual(chat.position(), 'Question 2 of 2');
    assert.deepStrictEqual(chat.state(), { draft: '', questions: { cqs_1: { drafts: [{ choices: [1], text: 'for now' }, { choices: [], text: '' }], step: 2 } } });
  });

  it('a step that is on its way when the set closes elsewhere leaves the card closed and no draft behind', async () => {
    const messages = [messageOf(setOf([DATABASE, NAME]))];
    const chat = await open(messages, { slow: true });
    await until(() => has(chat, 'Next'), 'the question shows');
    chat.pick('SQLite');
    await until(() => !chat.button('Next').disabled, 'Next works');
    assert.ok(JSON.stringify(chat.state()).includes('cqs_1'), 'there is a draft to lose');
    const page = chat.document.defaultView as unknown as JsdomWindow;
    const at = { drafts: [{ choices: [1], text: '' }, { choices: [], text: '' }], step: 2, back: true, ready: false, last: true };
    messages[0] = messageOf(setOf([DATABASE, NAME], { State: 'Superseded', ClosedByUserId: 'usr_2' }));
    chat.button('Next').click();
    chat.poll();
    await until(() => chat.card().classList.contains('closed'), 'the card closes');
    // The reply that the extension sent just before it heard of the close.
    page.dispatchEvent(new page.MessageEvent('message', { data: { type: 'questionStep', id: 'cqs_1', from: 0, move: 'next', at } }));
    await new Promise((resolve) => setTimeout(resolve, 60));
    assert.ok(chat.card().classList.contains('closed'));
    assert.ok(!JSON.stringify(chat.state()).includes('cqs_1'), 'the draft is gone');
    assert.deepStrictEqual(chat.errors, []);
  });

  it('a step goes to the page that asked, and not to the other page that shows the same conversation', async () => {
    const chat = await open([messageOf(setOf([DATABASE, NAME]))]);
    const heard: Array<{ type: string }> = [];
    let ask: (message: unknown) => void = () => undefined;
    const webview = { options: {}, cspSource: '', html: '', postMessage: async (data: { type: string }) => { heard.push(data); return true; }, onDidReceiveMessage: (handler: (message: unknown) => void) => { ask = handler; return nothing; } };
    chat.chat.resolveWebviewView({ webview, visible: true, onDidDispose: () => nothing, onDidChangeVisibility: () => nothing, show: () => undefined } as unknown as vscode.WebviewView);
    const steps = (): unknown[] => heard.filter((one) => one.type === 'questionStep');
    chat.pick('SQLite');
    chat.button('Next').click();
    assert.strictEqual(chat.position(), 'Question 2 of 2');
    assert.deepStrictEqual(steps(), []);
    // The other page is heard and answered when it asks, from its own answers, and the first one stays where it is.
    ask({ type: 'questionStep', id: 'cqs_1', from: 0 });
    assert.deepStrictEqual(steps(), [{ type: 'questionStep', id: 'cqs_1', from: 0, move: undefined, at: { drafts: [{ choices: [], text: '' }, { choices: [], text: '' }], step: 1, back: false, ready: false, last: false } }]);
    ask({ type: 'questionStep', id: 'cqs_gone', from: 0 });
    assert.strictEqual(steps().length, 1, 'a set that is not there has no step');
    assert.strictEqual(chat.position(), 'Question 2 of 2');
  });

  it('keeps the question and the answers when the request on the last question fails', async () => {
    const chat = await open([messageOf(setOf([DATABASE, NAME]))], { answer: { status: 500, json: { Error: 'InternalError', Message: 'The database is locked.' } } });
    chat.pick('SQLite');
    chat.button('Next').click();
    chat.write('Harbor');
    chat.button('Send the answer').click();
    await until(() => !(chat.card().querySelector('.error') as HTMLElement).hidden, 'the failure is said');
    assert.deepStrictEqual([chat.position(), chat.shown().querySelector('textarea')?.value, chat.button('Send the answer').disabled], ['Question 2 of 2', 'Harbor', false]);
    chat.button('Back').click();
    assert.strictEqual(chat.shown().querySelector('input')?.checked, true);
  });

  it('stays at its question when the card is made anew', async () => {
    const chat = await open([messageOf(setOf([DATABASE, NAME]))]);
    chat.pick('SQLite');
    chat.button('Next').click();
    chat.write('Harbor');
    const before = chat.card();
    useCatalog(sharedCatalog(path.resolve(ROOT, '..', 'Armada.Core', 'Resources')), 'de');
    chat.chat.relabel();
    await until(() => chat.card() !== before && chat.position() === 'Frage 2 von 2', 'the card is there in the new language');
    assert.strictEqual(chat.shown().querySelector('textarea')?.value, 'Harbor');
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
    chat.write('Harbor');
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
    chat.write('half an ans');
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
    // The list alone is what a page kept before there were steps.
    assert.strictEqual(chat.position(), 'Question 1 of 2');
    chat.button('Next').click();
    assert.strictEqual(chat.position(), 'Question 2 of 2');
    assert.strictEqual((chat.document.getElementById('input') as HTMLTextAreaElement).value, 'a message');
    assert.strictEqual(chat.button('Send the answer').disabled, false);
    const later = await open([messageOf(setOf([DATABASE], { State: 'Dismissed', ClosedByUserId: 'usr_2' }))]);
    assert.ok(later.card().classList.contains('closed'));
    assert.strictEqual(later.card().querySelectorAll('input, button').length, 0);
  });

  it('a person the conversation is shared with can answer too', async () => {
    const chat = await open([messageOf(setOf([NAME]))], { ownerId: 'usr_9' });
    assert.strictEqual((chat.document.getElementById('guest') as HTMLElement).hidden, false);
    chat.write('Harbor');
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
    chat.write('half an ans');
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
    chat.write('x');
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
    chat.write('for now');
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
    assert.strictEqual(chat.button('Next').disabled, false);
    chat.pick('Linux');
    assert.strictEqual(chat.button('Next').disabled, true);
    chat.pick('Linux');
    chat.button('Next').click();
    chat.write('Harbor');
    assert.strictEqual(chat.button('Send the answer').disabled, false);
    chat.write(' \n ');
    assert.strictEqual(chat.button('Send the answer').disabled, true);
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
    chat.write('half an ans');
    messages[0] = messageOf(setOf([NAME], { State: 'Superseded', ClosedByUserId: 'usr_2' }));
    chat.poll();
    await until(() => chat.card().classList.contains('closed'), 'the card closes');
    assert.strictEqual(outcome(chat), 'A message was written instead, so these questions are closed.');
    assert.ok(!JSON.stringify(chat.state()).includes('half an ans'), 'the draft is gone');
  });

  it('keeps the message a page of the version before had saved', async () => {
    const chat = await open([messageOf(setOf([NAME]))], { pageState: { draft: 'a message' } });
    assert.strictEqual((chat.document.getElementById('input') as HTMLTextAreaElement).value, 'a message');
    chat.write('Harbor');
    assert.deepStrictEqual(chat.state(), { draft: 'a message', questions: { cqs_1: { drafts: [{ choices: [], text: 'Harbor' }], step: 1 } } });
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
