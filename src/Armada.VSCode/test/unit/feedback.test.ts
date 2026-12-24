import * as assert from 'assert';
import { beforeEach, describe, it } from 'node:test';
import type { Finding, InboxItem } from 'armada-ai-client/types/models';
import { answerFeedback, isFeedbackItem } from '../../src/surfaces/feedback/feedbackAnswers';
import { FindingActions, findingActs, findingText, OPEN_FINDING_COMMAND, registerFindings } from '../../src/surfaces/feedback/findingCommands';
import { findingDiagnostic, FindingDiagnostics, findingPath } from '../../src/surfaces/feedback/findingDiagnostics';
import { plainLine } from '../../src/surfaces/feedback/plainText';
import { answerOption } from '../../src/surfaces/ops/inboxOptions';
import { domainsForEvent } from '../../src/surfaces/ops/opsStore';
import { NeedsYouTreeProvider, OpsNode } from '../../src/surfaces/ops/opsTrees';
import { MockFetch, useMock } from '../fakes/fetch';
import { DiagnosticSeverity, fake, problems } from '../fakes/vscode';

const page = (objects: unknown[], token?: string): Record<string, unknown> => ({ Success: true, TotalRecords: objects.length, Objects: objects, ContinuationToken: token ?? null });

/** What a hostile agent would write: a command link, an icon and a line break that hides the rest. */
const HOSTILE = '[Fix it](command:workbench.action.terminal.new) $(check)\n<img src=x>';

const FINDING = {
  id: 'fnd_1', state: 'Open', severity: 'Blocking', scenario: HOSTILE, requiredFix: 'Add a timeout.', file: 'src/http.cs', line: 12, authorEmployeeName: 'Judge', disposition: null, disputeUpheld: null, vesselId: 'vsl_1', subjectMissionId: 'msn_1',
} as unknown as Finding;

const pascal = (value: Record<string, unknown>): Record<string, unknown> => Object.fromEntries(Object.entries(value).map(([key, inner]) => [key[0].toUpperCase() + key.slice(1), inner]));
const wire = (over: Record<string, unknown> = {}): Record<string, unknown> => pascal({ ...FINDING, ...over });

const item = (over: Record<string, unknown>): InboxItem => ({ severity: 'Warning', title: 'x', detail: '', entityType: '', href: '/inbox', tier: 'Decision', ...over }) as unknown as InboxItem;
const ESCALATION = item({
  id: 'esc_1', entityId: 'esc_1', kind: 'escalation', title: 'Ada asks: Which?', askedBy: 'Ada',
  escalation: { id: 'esc_1', question: 'Which?', context: HOSTILE, options: [{ label: 'One' }, { label: '$(check) Two', detail: 'Faster.' }], recommendation: 2, severity: 'Normal' },
});
const DISPUTE = item({
  id: 'fnd_1', entityId: 'fnd_1', kind: 'dispute', messageParams: { author: 'Judge', addressee: 'Worker' },
  dispute: { id: 'fnd_1', subject: 'A timeout is missing', blocking: true, author: { employeeId: 'emp_j', text: 'It can hang.', evidence: 'http.cs:12' }, addressee: { employeeId: null, text: 'It has a default.' } },
});
const FREEZE = item({ id: 'frz_1', entityId: 'frz_1', kind: 'guard_freeze', messageKey: 'k', messageParams: { guard: 'LineageWork', used: '200', limit: '200' }, options: ['release', 'raise_limit', 'close_lineage'], href: '/lineages/lin_1' });

const answers = (): MockFetch => useMock(new MockFetch().otherwise((req) => (req.path.endsWith('/answer') ? { json: { ItemId: 'x', Kind: 'x', Option: 'x' } } : req.path.startsWith('/api/v1/employees/') ? { json: { Id: 'emp_j', Name: 'Judge' } } : undefined)));
const sent = (mock: MockFetch): unknown[] => mock.requests.filter((r) => r.path.endsWith('/answer')).map((r) => ({ path: r.path, option: r.body.Option ?? r.body.option, choice: r.body.Choice ?? r.body.choice, reason: r.body.Reason ?? r.body.reason }));
const choose = (label: RegExp): void => { fake.quickPick.push((rows: Array<{ label: string }>) => rows.find((row) => label.test(row.label))); };
const noPage = async (): Promise<void> => undefined;

beforeEach(() => { fake.reset(); problems.clear(); });

describe('every option an item declares', () => {
  const LANDING = item({ id: 'msn_1', entityId: 'msn_1', kind: 'landing_failed', tier: 'Problem', title: 'Landing failed: Ship it', entityName: 'Ship it', options: ['retry_landing', 'cancel'] });

  it('a closed pull request offers the retry, the cancel of its mission and its page, and asks before it cancels', async () => {
    const mock = answers();
    fake.quickPick.push((rows: Array<{ label: string }>) => {
      assert.deepStrictEqual(rows.map((row) => row.label.replace(/^\$\([a-z-]+\) /, '')), ['Retry Landing', 'Cancel Mission', 'Open Mission']);
      return rows[1];
    });
    fake.warning.push('Cancel Mission');
    assert.strictEqual(await answerOption(LANDING), 'answered');
    assert.deepStrictEqual(sent(mock).map((s) => (s as { option: string }).option), ['cancel']);
  });

  it('sends nothing when the question is dismissed, and leaves other items to their page', async () => {
    const mock = answers();
    choose(/Cancel Mission/);
    assert.strictEqual(await answerOption(LANDING), 'dismissed');
    assert.strictEqual(await answerOption(item({ id: 'mrg_1', kind: 'merge_failed', options: [] })), 'open');
    assert.deepStrictEqual(sent(mock), []);
  });
});

describe('questions, disputes and freezes in Needs You (AG-7.27)', () => {
  it('a question offers its options with the recommended one marked, and shows its background as plain text', async () => {
    const mock = answers();
    fake.quickPick.push((rows: Array<{ label: string; description?: string }>) => {
      assert.strictEqual(rows[0].description, undefined);
      assert.match(String(rows[1].description), /Recommended/);
      assert.strictEqual(rows[1].label, '$ (check) Two', 'an agent draws no icon');
      return rows[1];
    });
    assert.ok(isFeedbackItem(ESCALATION));
    fake.warning.push('Send the answer');
    assert.strictEqual(await answerFeedback(ESCALATION, noPage), true);
    assert.deepStrictEqual(sent(mock), [{ path: '/api/v1/inbox/esc_1/answer', option: 'choose', choice: '2', reason: undefined }]);
    const asked = fake.messages.find((m) => m.level === 'warning');
    assert.ok(asked, 'it asks before it sends');
    assert.deepStrictEqual(asked!.items, ['Send the answer']);
    assert.strictEqual((asked!.options as { modal?: boolean }).modal, true);
    assert.strictEqual(fake.documents[0].language, 'plaintext');
    assert.match(String(fake.documents[0].content), /2\. \$\(check\) Two \(Recommended\)\n {3}Faster\./);
  });

  it('a chosen option is sent only after Send the answer: Cancel sends nothing, as on the dashboard and the phone', async () => {
    const mock = answers();
    choose(/One/);
    fake.warning.push(undefined);
    assert.strictEqual(await answerFeedback(ESCALATION, noPage), false);
    assert.deepStrictEqual(sent(mock), []);
  });

  it('a question takes an answer in words, and leaving the box sends nothing', async () => {
    const mock = answers();
    choose(/Answer in words/);
    fake.inputBox.push(' Both. ');
    await answerFeedback(ESCALATION, noPage);
    choose(/Answer in words/);
    fake.inputBox.push(undefined);
    assert.strictEqual(await answerFeedback(ESCALATION, noPage), false);
    assert.deepStrictEqual(sent(mock), [{ path: '/api/v1/inbox/esc_1/answer', option: 'answer', choice: undefined, reason: 'Both.' }]);
  });

  it('a dispute shows both sides, then takes a decision with its reason', async () => {
    const mock = answers();
    choose(/The finding is dropped/);
    fake.inputBox.push('The default is 30 seconds.');
    await answerFeedback(DISPUTE, noPage);
    assert.strictEqual(fake.documents[0].language, 'plaintext');
    assert.match(String(fake.documents[0].content), /Raised the finding: Judge\nIt can hang\.[\s\S]*http\.cs:12[\s\S]*Does not agree: Worker|Does not agree/);
    assert.deepStrictEqual(sent(mock), [{ path: '/api/v1/inbox/fnd_1/answer', option: 'overrule', choice: undefined, reason: 'The default is 30 seconds.' }]);
  });

  it('a freeze says what tripped, is released or raised above what it used, and is ended only after a question', async () => {
    const mock = answers();
    fake.quickPick.push((rows: Array<{ label: string }>, options: { placeHolder: string }) => {
      assert.strictEqual(options.placeHolder, 'One request has caused 200 missions and answers. The limit is 200.');
      return rows[0];
    });
    await answerFeedback(FREEZE, noPage);
    choose(/higher limit/);
    fake.inputBox.push((options: { validateInput: (text: string) => string | undefined }) => {
      assert.match(String(options.validateInput('200')), /above 200/);
      assert.strictEqual(options.validateInput('500'), undefined);
      return '500';
    });
    await answerFeedback(FREEZE, noPage);
    choose(/End this work/);
    fake.warning.push(undefined);
    assert.strictEqual(await answerFeedback(FREEZE, noPage), false);
    choose(/End this work/);
    fake.warning.push('End this work');
    await answerFeedback(FREEZE, noPage);
    assert.deepStrictEqual(sent(mock).map((one) => [(one as { option: string }).option, (one as { choice?: string }).choice]), [['release', undefined], ['raise_limit', '500'], ['close_lineage', undefined]]);
  });

  it('each kind has its own icon and words in the view, and its events refresh it', () => {
    const tree = new NeedsYouTreeProvider({ onDidChange: () => ({ dispose: () => undefined }) } as never);
    const look = (entry: InboxItem): [string, string] => {
      const row = tree.getTreeItem({ kind: 'inbox', item: entry, index: 0, idPrefix: 'p' } as unknown as OpsNode) as unknown as { iconPath: { id: string }; description: string };
      return [row.iconPath.id, row.description];
    };
    const rows = [ESCALATION, DISPUTE, FREEZE, item({ ...FREEZE, kind: 'lineage_renewal' })].map(look);
    assert.strictEqual(new Set(rows.map(([icon]) => icon)).size, 4);
    assert.match(rows[0][1], /Question that went up/);
    assert.match(rows[2][1], /Stopped by a limit/);
    for (const type of ['escalation.changed', 'dispute.changed', 'guard.tripped']) assert.deepStrictEqual(domainsForEvent(type), ['inbox']);
  });
});

describe('findings as problems (AG-7.27)', () => {
  const diagnostics = (over: { connected?: () => boolean; enabled?: () => boolean } = {}): FindingDiagnostics => new FindingDiagnostics({
    isConnected: over.connected ?? ((): boolean => true), isEnabled: over.enabled ?? ((): boolean => true), folders: () => [{ folderPath: '/repo', vessel: { id: 'vsl_1' } }],
  });

  it('puts each unsettled finding on its file and line with its state, as plain text', async () => {
    const mock = useMock(new MockFetch().on('POST', '/api/v1/findings/enumerate', (req) => ({
      json: (req.body.ContinuationToken ?? req.body.continuationToken) ? page([wire({ id: 'fnd_2', severity: 'NonBlocking', line: null, state: 'Answered', disposition: 'Fixed' })]) : page([wire(), wire({ id: 'fnd_3', file: '../../etc/passwd' }), wire({ id: 'fnd_4', file: null })], 'next'),
    })));
    const view = diagnostics();
    await view.refresh();
    const body = mock.requests[0].body;
    assert.deepStrictEqual([body.VesselId ?? body.vesselId, body.UnsettledOnly ?? body.unsettledOnly], ['vsl_1', true]);
    assert.deepStrictEqual([...problems.keys()], ['/repo/src/http.cs'], 'nothing outside the folder');
    const [first, second] = problems.get('/repo/src/http.cs')!;
    assert.deepStrictEqual([first.range.start.line, first.severity, first.source, first.code], [11, DiagnosticSeverity.Warning, 'Armada', 'fnd_1']);
    assert.match(first.message, /^Waits for an answer: \[Fix it\]\(command:workbench\.action\.terminal\.new\) \$ \(check\) <img src=x>\nWhat would settle it: Add a timeout\.\nRaised by: Judge$/);
    assert.deepStrictEqual([second.range.start.line, second.severity], [0, DiagnosticSeverity.Information]);
    assert.match(second.message, /^Fixed\. Waits for a check: /);
    assert.strictEqual(view.findings.length, 4, 'the list keeps the ones without a place');
  });

  it('clears with the connection and with the setting, and keeps what it shows when a read fails', async () => {
    let connected = true;
    let enabled = true;
    let broken = false;
    useMock(new MockFetch().on('POST', '/api/v1/findings/enumerate', () => (broken ? { status: 500, json: { Error: 'x' } } : { json: page([wire()]) })));
    const view = diagnostics({ connected: () => connected, enabled: () => enabled });
    await view.refresh();
    broken = true;
    await view.refresh();
    assert.strictEqual(problems.size, 1);
    broken = false;
    enabled = false;
    await view.refresh();
    assert.strictEqual(problems.size, 0);
    assert.strictEqual(view.findings.length, 1);
    connected = false;
    await view.refresh();
    assert.strictEqual(view.findings.length, 0);
  });

  it('refuses a path that leaves the folder', () => {
    assert.strictEqual(findingPath('./src\\a.cs'), 'src/a.cs');
    for (const bad of [null, '', '../a', 'src/../../a', 'C:\\a', '\\\\host\\share', 'a\nb']) assert.strictEqual(findingPath(bad), null, String(bad));
    assert.strictEqual(plainLine('a\u202eb\tc', 400), 'a b c');
    assert.strictEqual(plainLine('abcdefgh', 6), 'abc...');
  });

  it('a problem sits on the finding\'s line, taken from its evidence when the line field is empty', () => {
    assert.strictEqual(findingDiagnostic(FINDING).range.start.line, 11);
    assert.strictEqual(findingDiagnostic({ ...FINDING, line: null, evidence: 'src/http.cs:42\n  await client.GetAsync(url);' } as unknown as Finding).range.start.line, 41);
    assert.strictEqual(findingDiagnostic({ ...FINDING, line: null, evidence: 'other.cs:42\nx' } as unknown as Finding).range.start.line, 0, 'another file\'s line is not this one');
    assert.strictEqual(findingDiagnostic({ ...FINDING, line: null, evidence: null } as unknown as Finding).range.start.line, 0);
  });

  it('a problem offers the finding by its id only', () => {
    const mine = findingDiagnostic(FINDING);
    const other = { ...mine, source: 'eslint' };
    const actions = new FindingActions().provideCodeActions({} as never, {} as never, { diagnostics: [mine, other] } as never);
    assert.deepStrictEqual(actions.map((action) => [action.command?.command, action.command?.arguments]), [[OPEN_FINDING_COMMAND, ['fnd_1']]]);
  });

  it('opens a finding with who decided it, and takes the answer its state allows', async () => {
    const mock = useMock(new MockFetch()
      .on('GET', '/api/v1/findings/fnd_1', { json: { Finding: wire({ state: 'Answered', disposition: 'Fixed', disputeUpheld: true }), Events: [pascal({ id: 'fne_1', act: 'Decided', createdUtc: '2026-12-01T00:00:00Z' })] } })
      .on('GET', '/api/v1/disputes/fnd_1', { json: pascal({ id: 'fnd_1', state: 'Decided', decision: 'Uphold', decisionReason: 'It hangs.', decidedByEmployeeId: 'emp_m' }) })
      .on('GET', '/api/v1/employees/emp_m', { json: { Id: 'emp_m', Name: 'Director' } })
      .on('POST', '/api/v1/findings/enumerate', { json: page([]) })
      .on('POST', '/api/v1/findings/fnd_1/reopen', { json: wire() }));
    registerFindings(diagnostics(), async () => true);
    choose(/Send it back/);
    fake.inputBox.push('It still hangs.');
    await fake.registered.get(OPEN_FINDING_COMMAND)!('fnd_1');
    assert.strictEqual(fake.documents[0].language, 'plaintext');
    assert.strictEqual(fake.documents[0].uri.scheme, 'armada-text', 'a text to read, which asks nothing when it is closed');
    assert.match(String(fake.documents[0].content), /Decided by Director\nThe finding stands\. It hangs\./);
    assert.deepStrictEqual(mock.calls('POST', '/api/v1/findings/fnd_1/reopen').map((r) => r.body.Evidence ?? r.body.evidence), ['It still hangs.']);
    assert.strictEqual(mock.calls('POST', '/api/v1/findings/enumerate').length, 1, 'the problems are read again');
  });

  it('lists what is open when no finding is named', async () => {
    useMock(new MockFetch().on('POST', '/api/v1/findings/enumerate', { json: page([]) }));
    registerFindings(diagnostics(), async () => true);
    await fake.registered.get(OPEN_FINDING_COMMAND)!({ evil: true });
    assert.match(fake.messages[0].text, /No open findings in this workspace/);
  });

  it('offers only what the state allows', () => {
    const labels = (state: string): string[] => findingActs({ ...FINDING, state } as Finding).map((act) => act.label.replace(/^\$\([\w-]+\) /, ''));
    assert.deepStrictEqual(labels('Open'), ['Fixed', 'Rejected', 'Put off', 'Open Mission']);
    assert.deepStrictEqual(labels('Answered'), ['Accept the answer', 'Send it back', 'Open Mission']);
    assert.deepStrictEqual(labels('Closed'), ['Open Mission']);
    assert.match(findingText({ finding: FINDING, events: [] }, null, null), /Blocks the work\nsrc\/http\.cs:12/);
  });
});
