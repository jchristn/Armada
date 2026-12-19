import * as assert from 'assert';
import { afterEach, beforeEach, describe, it } from 'node:test';
import type { Report, StandingOrder, StandingOrderDetail, Wake } from 'armada-ai-client/types/models';
import { registerOneTimeWakes } from '../../src/surfaces/executive/oneTimeWakes';
import { orderPage, reportPage, wakePage } from '../../src/surfaces/executive/executivePages';
import { registerReports, reportItem, ReportsTreeProvider } from '../../src/surfaces/executive/reportsTree';
import { orderItem, registerStandingOrders, StandingOrdersTreeProvider } from '../../src/surfaces/executive/standingOrdersTree';
import { renderDetailContent } from '../../src/surfaces/ops/detailHtml';
import { MockFetch, page, useMock } from '../fakes/fetch';
import { fake } from '../fakes/vscode';

const inMinutes = (minutes: number): string => new Date(Date.now() + minutes * 60_000).toISOString();

const order = (over: Partial<StandingOrder> = {}): StandingOrder => ({
  id: 'sor_1', tenantId: 'ten_1', employeeId: 'emp_1', employeeName: 'Ada', state: 'Active', revision: 1, origin: 'Person', requestedByUserId: null, createdByEmployeeId: null,
  currentIntervalMinutes: 30, nextDueUtc: inMinutes(20.5), lastWakeUtc: inMinutes(-10), lastOutcome: 'Quiet', lastWakeId: 'wak_5', consecutiveFailures: 0, heldByWakeId: null, heldCondition: null,
  heldItemId: null, pausedReason: null, isHeld: false, createdUtc: inMinutes(-900), lastUpdateUtc: inMinutes(-10), ...over,
  definition: { title: 'Keep the build green', objective: 'Look at the nightly build.', healthy: 'It passed.', mayDo: null, escalateTo: null, schedule: 'Interval', minIntervalMinutes: 30, maxIntervalMinutes: 240, cronExpression: null, timeZone: null, action: 'Wake', vesselId: null, pipeline: null, instructions: null, catchUp: 'Skip' },
});

const wake = (id: string, over: Partial<Wake> = {}): Wake => ({
  id, tenantId: 'ten_1', standingOrderId: 'sor_1', employeeId: 'emp_1', dueUtc: inMinutes(-60), source: 'Schedule', sourceReference: null, note: null, askedUtc: null, conversationId: null, missionId: null, isPrivate: false, state: 'Ended', outcome: 'Quiet', summary: null, condition: null,
  requestedNextUtc: null, attempt: 1, claimedBy: null, inboxItemId: null, turnId: null, voyageId: null, lineageId: null, requestedByUserId: null, intervalMinutes: 30, createdUtc: inMinutes(-60), startedUtc: inMinutes(-60), endedUtc: inMinutes(-59), lastUpdateUtc: inMinutes(-59), ...over,
});

/** One repair, then a calm stretch. */
const NIGHT = [wake('wak_5', { outcome: 'Acted', summary: 'Repaired the build.', source: 'GitHub' }), wake('wak_4'), wake('wak_3'), wake('wak_2')];

const report = (over: Partial<Report> = {}): Report => ({
  id: 'rpt_1', tenantId: 'ten_1', employeeId: 'emp_1', employeeName: 'Ada', kind: 'Brief', health: 'AtRisk', audience: 'Owner', title: 'A calm night, one repair', body: 'The build broke and is **green** again. <script>', issues: ['The mirror is slow.'],
  decisions: ['Ship on Friday?'], locale: 'en', lineageId: null, turnId: null, wakeId: 'wak_5', periodStartUtc: inMinutes(-900), createdUtc: inMinutes(-5), metrics: [
    { name: 'acts', label: 'Notices waiting for you', value: 1204, unit: null, source: '/inbox?tier=Notice', counted: true },
    { name: 'coverage', label: 'Test coverage', value: 81.5, unit: '%', source: 'https://ci.example.com/coverage', counted: false },
    { name: 'odd', label: 'Odd', value: 1, unit: null, source: '/no-such-page', counted: false },
  ], ...over,
});

describe('briefs and reports view', () => {
  beforeEach(() => fake.reset());
  afterEach(() => useMock(new MockFetch()));

  it('names the report, what is wrong before who wrote it, and stays plain when all is well', () => {
    assert.match(String(reportItem(report()).description), /^At risk \u00b7 Brief \u00b7 Ada \u00b7 /);
    const calm = reportItem(report({ health: 'Healthy' }));
    assert.match(String(calm.description), /^Brief \u00b7 Ada \u00b7 /);
    assert.strictEqual((calm.iconPath as { color?: unknown }).color, undefined);
    assert.deepStrictEqual(calm.command, { command: 'armada.report.open', title: 'Open', arguments: ['rpt_1'] });
  });

  it('reads as a page whose counted figures open their source, and lets no markup through', () => {
    const html = renderDetailContent(reportPage(report()));
    assert.ok(html.includes('<strong>green</strong>') && html.includes('&lt;script&gt;') && !html.includes('<script>'));
    assert.ok(html.indexOf('green') < html.indexOf('In numbers'), 'what the author says comes before the figures');
    assert.ok(html.includes('armada.page.open" data-args="[&quot;/inbox?tier=Notice&quot;]"'));
    assert.ok(html.includes('armada.openUrl" data-args="[&quot;https://ci.example.com/coverage&quot;]"'));
    assert.ok(html.includes('1,204') && html.includes('81.5 %') && html.includes('Counted by Armada') && html.includes('Reported by Ada'));
    assert.ok(!html.includes('/no-such-page'), 'a source that is no page is no link');
    assert.ok(html.includes('armada.wake.open'), 'a brief says which wake wrote it');
  });

  it('pages, filters to briefs, says when there is nothing or the load failed, and forgets on disconnect', async () => {
    const mock = new MockFetch().on('POST', '/api/v1/reports/enumerate', (request) => ({ json: request.body.ContinuationToken ?? request.body.continuationToken ? page([report({ id: 'rpt_2' })]) : page([report()], 2, { ContinuationToken: 'next' }) }));
    useMock(mock);
    let connected = true;
    const tree = new ReportsTreeProvider(() => connected);
    const commands = registerReports(tree, async () => true, async () => undefined);
    tree.refreshIfLoaded();
    assert.strictEqual(mock.requests.length, 0, 'nothing is read before the view is shown');
    const rows = await tree.getChildren();
    assert.deepStrictEqual(rows.map((row) => tree.getTreeItem(row).label), ['A calm night, one repair', 'Load more']);
    await fake.registered.get('armada.reports.more')!();
    assert.strictEqual((await tree.getChildren()).length, 2);
    await fake.registered.get('armada.reports.briefsOnly')!();
    assert.strictEqual(JSON.stringify(mock.requests[mock.requests.length - 1].body).includes('Brief'), true);
    assert.strictEqual(fake.contextKeys().get('armada.reports.briefsOnly'), true);
    useMock(new MockFetch().on('POST', '/api/v1/reports/enumerate', { json: page([]) }));
    await tree.reload();
    assert.deepStrictEqual((await tree.getChildren()).map((row) => tree.getTreeItem(row).label), ['No briefs yet. A standing order can ask for one every morning.']);
    useMock(new MockFetch().on('POST', '/api/v1/reports/enumerate', { status: 500, json: { Message: 'broken' } }));
    await tree.reload();
    assert.match(String(tree.getTreeItem((await tree.getChildren())[0]).label), /^Could not load the reports: /);
    connected = false;
    tree.clear();
    assert.deepStrictEqual(await tree.getChildren(), []);
    commands.forEach((command) => command.dispose());
  });
});

describe('standing orders view', () => {
  beforeEach(() => fake.reset());
  afterEach(() => useMock(new MockFetch()));

  it('says when an order wakes next, and what it waits for when it does not', () => {
    assert.match(String(orderItem(order()).description), /^Ada \u00b7 Next wake in 2\d minutes$/);
    assert.match(String(orderItem(order()).contextValue), /pausable.*wakeable/);
    const held = orderItem(order({ isHeld: true, heldCondition: 'The token expired.' }));
    assert.strictEqual(held.description, 'Waits for an answer \u00b7 Ada');
    assert.match((held.tooltip as unknown as { value: string }).value, /The token expired/);
    assert.match(String(held.contextValue), /pausable.*resumable/);
    assert.strictEqual(orderItem(order({ state: 'Paused' })).description, 'Paused \u00b7 Ada');
    assert.ok(!/pausable|wakeable/.test(String(orderItem(order({ state: 'Paused' })).contextValue)));
    assert.match(String(orderItem(order({ state: 'Frozen' })).contextValue), /pausable/);
  });

  it('opens to its wakes, with a calm stretch on one line that opens too', async () => {
    useMock(new MockFetch().on('POST', '/api/v1/standing-orders/enumerate', { json: page([order()]) }).on('POST', '/api/v1/wakes/enumerate', { json: page(NIGHT) }));
    const tree = new StandingOrdersTreeProvider(() => true);
    const [row] = await tree.getChildren();
    const wakes = await tree.getChildren(row);
    const labels = wakes.map((child) => String(tree.getTreeItem(child).label));
    assert.strictEqual(labels.length, 2);
    assert.strictEqual(labels[0], 'Repaired the build.');
    assert.match(labels[1], /^3 quiet wakes, nothing to do\. The first was /);
    assert.strictEqual((await tree.getChildren(wakes[1])).length, 3);
    useMock(new MockFetch().on('POST', '/api/v1/wakes/enumerate', { status: 500, json: { Message: 'broken' } }));
    assert.match(String(tree.getTreeItem((await tree.getChildren(row))[0]).label), /^Could not load the wakes: /);
  });

  it('pauses with a reason, resumes and wakes; Escape changes nothing, and a refusal is shown in the server\'s words', async () => {
    const changed: string[] = [];
    const mock = new MockFetch().on('POST', '/api/v1/standing-orders/enumerate', { json: page([order()]) });
    for (const verb of ['pause', 'resume', 'wake']) mock.on('POST', `/api/v1/standing-orders/sor_1/${verb}`, { json: verb === 'wake' ? wake('wak_6') : order() });
    useMock(mock);
    const tree = new StandingOrdersTreeProvider(() => true);
    const commands = registerStandingOrders(tree, { requireConnected: async () => true, openOrder: async () => undefined, openWake: async () => undefined, onChanged: (id) => changed.push(id) });
    const run = (command: string): Promise<unknown> => fake.registered.get(command)!({ recordKind: 'order', order: order() });
    fake.inputBox.push(undefined);
    await run('armada.order.pause');
    assert.strictEqual(mock.calls('POST', '/api/v1/standing-orders/sor_1/pause').length, 0);
    fake.inputBox.push(' Release week ', '');
    await run('armada.order.pause');
    await run('armada.order.resume');
    assert.strictEqual(mock.calls('POST', '/api/v1/standing-orders/sor_1/pause').length, 1);
    assert.match(JSON.stringify(mock.calls('POST', '/api/v1/standing-orders/sor_1/pause')[0].body), /Release week"/);
    assert.strictEqual(mock.calls('POST', '/api/v1/standing-orders/sor_1/resume').length, 1);
    fake.info.push('Wake now');
    await run('armada.order.wake');
    assert.strictEqual(mock.calls('POST', '/api/v1/standing-orders/sor_1/wake').length, 1);
    assert.deepStrictEqual(changed, ['sor_1', 'sor_1', 'sor_1']);
    mock.on('POST', '/api/v1/standing-orders/sor_1/pause', { status: 403, json: { Error: 'Forbidden', Message: 'Only its owner may pause it.' } });
    fake.inputBox.push('');
    await run('armada.order.pause');
    assert.match(fake.messages[fake.messages.length - 1].text, /Only its owner may pause it/);
    commands.forEach((command) => command.dispose());
  });

  it('reads as a page: what it waits for, why each wake started and what came of it', () => {
    const detail: StandingOrderDetail = { order: order({ isHeld: true, heldCondition: 'The token expired.' }), employeeName: 'Ada', minIntervalMinutes: 30, maxIntervalMinutes: 240, openWake: null, recentWakes: NIGHT };
    const html = renderDetailContent(orderPage(detail));
    assert.ok(html.includes('Waits for an answer') && html.includes('The token expired.') && html.includes('Every 30 minutes') && html.includes('3 quiet wakes'));
    assert.ok(html.includes('GitHub \u00b7 1 hour ago'), 'a wake says why it started');
    assert.deepStrictEqual(orderPage(detail).actions.map((a) => a.label), ['Resume the order', 'Pause the order']);
    const woken = renderDetailContent(wakePage(wake('wak_5', { source: 'GitHub', note: 'Run 12 failed', lineageId: 'lin_1' }), 'Keep the build green'));
    assert.ok(woken.includes('GitHub: Run 12 failed') && woken.includes('/lineages/lin_1'));
  });
});

describe('one-time wakes', () => {
  beforeEach(() => fake.reset());
  afterEach(() => useMock(new MockFetch()));
  const ada = { id: 'emp_ada', name: 'Ada', title: 'Executive', duties: [], status: 'Active', runtimeKind: 'Captain' };
  const once = (over: Partial<Wake> = {}): Wake => wake('wak_9', { source: 'Once', state: 'Waiting', outcome: null, standingOrderId: '', employeeId: 'emp_ada', sourceReference: 'emp_ada', note: 'Check release 4.', startedUtc: null, endedUtc: null, conversationId: 'cnv_1', ...over });

  it('are set with a note and a delay, found again and cancelled; the employee says what wakes it', async () => {
    const changed: string[] = [];
    const opened: string[] = [];
    const mock = new MockFetch().on('POST', '/api/v1/employees/enumerate', { json: page([ada]) }).on('POST', '/api/v1/wakes/enumerate', { json: page([once()]) })
      .on('POST', '/api/v1/wakes', { json: once() }).on('GET', '/api/v1/wakes/wak_9', { json: once() }).on('POST', '/api/v1/wakes/wak_9/cancel', { json: once({ state: 'Ended', outcome: 'Skipped' }) })
      .on('GET', '/api/v1/employees/emp_ada/next-wake', { json: { employeeId: 'emp_ada', dueUtc: null, source: null, standingOrderId: null, title: null, wakeId: null, frozen: false, triggers: 0, drafts: 1, paused: 0 } });
    useMock(mock);
    const commands = registerOneTimeWakes({ requireConnected: async () => true, openWake: async (id) => { opened.push(id); }, onChanged: (id) => changed.push(id) });
    const run = (command: string, arg?: unknown): Promise<unknown> => fake.registered.get(command)!(arg);
    fake.inputBox.push(undefined);
    await run('armada.wake.schedule', 'emp_ada');
    assert.strictEqual(mock.calls('POST', '/api/v1/wakes').length, 0, 'Escape sets nothing');
    fake.inputBox.push(' Check release 4. ');
    fake.quickPick.push((items: Array<{ after: string }>) => items.find((i) => i.after === '180'));
    await run('armada.wake.schedule', 'emp_ada');
    assert.deepStrictEqual(JSON.parse(JSON.stringify(mock.calls('POST', '/api/v1/wakes')[0].body)), { employeeId: 'emp_ada', note: 'Check release 4.', afterMinutes: 180 });
    fake.quickPick.push((items: unknown[]) => items[0]);
    await run('armada.wake.waiting');
    assert.deepStrictEqual(opened, ['wak_9']);
    await run('armada.wake.next', 'emp_ada');
    assert.match(fake.messages[fake.messages.length - 1].text, /Ada: Nothing wakes it\. It works only when somebody asks\. 1 standing order is a draft/);
    fake.warning.push('Cancel the wake');
    await run('armada.wake.cancel', 'wak_9');
    assert.strictEqual(mock.calls('POST', '/api/v1/wakes/wak_9/cancel').length, 1);
    assert.deepStrictEqual(changed, ['wak_9', 'wak_9']);
    commands.forEach((command) => command.dispose());
  });

  it('read as a page without a standing order', () => {
    const detail = wakePage(once());
    assert.deepStrictEqual(detail.actions.map((a) => a.label), ['Cancel the wake']);
    const html = renderDetailContent(detail);
    assert.ok(html.includes('One-time wake') && html.includes('It asked for this itself: Check release 4.') && html.includes('/conversations/cnv_1'));
  });
});
