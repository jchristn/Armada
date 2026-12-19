import * as assert from 'assert';
import { afterEach, beforeEach, describe, it } from 'node:test';
import { comparison, countValue, insightRow, insightsReport, insightTableOf, rateValue, ratioValue, unavailableValue } from '@dashboard/test/insightFixtures';
import type { InboxItem, InsightsReport, LineageDetail, LineageSummary, LineageTimelineEntry } from 'armada-ai-client/types/models';
import { AttentionStatusBar } from '../../src/surfaces/insights/attentionStatusBar';
import { registerInsights } from '../../src/surfaces/insights/insightCommands';
import { hrefLink, INSIGHT_VIEWS, insightTableSection, loadInsightsPage, readInsightsId } from '../../src/surfaces/insights/insightPages';
import { lineagePage } from '../../src/surfaces/insights/lineagePage';
import { DetailPanelManager } from '../../src/surfaces/ops/detailPanels';
import { renderDetailContent } from '../../src/surfaces/ops/detailHtml';
import type { OpsStore } from '../../src/surfaces/ops/opsStore';
import { MockFetch, page, useMock } from '../fakes/fetch';
import { fake } from '../fakes/vscode';

const DEFINITIONS = [['cost', 'Cost'], ['tokens', 'Tokens'], ['firstPassRate', 'First-pass rate']].map(([id, name]) => ({ id, name, text: `What ${name} is.` }));
const STATUS = { healthy: true, problem: null, tables: [], timeZone: 'UTC', lastPassUtc: null, lastPassMs: null };

const people = insightsReport('People', { firstPassRate: rateValue(8, 10, 0.5, 0.95), wakes: unavailableValue() }, [
  insightTableOf('by_employee', ['firstPassRate', 'wakes'], [
    insightRow('emp_1', { firstPassRate: rateValue(3, 4, 0, 0), wakes: unavailableValue('It has no history.') }, { name: 'Ada <b>' }),
    insightRow('emp_2', { firstPassRate: rateValue(0, 0, 0, 0), wakes: countValue(0) }, { name: 'Bo', group: 'emp_1' }),
  ], { title: 'Scorecards', totalRows: 5, dropped: 3 }),
], [comparison('firstPassRate', rateValue(2, 10, 0.05, 0.4), rateValue(8, 10, 0.5, 0.95), 'Better')]);

const admiral = (): MockFetch => new MockFetch()
  .on('GET', '/api/v1/insights/status', { json: STATUS })
  .on('GET', '/api/v1/insights/definitions', { json: DEFINITIONS });

describe('Insights in an editor tab (AG-9.17)', () => {
  beforeEach(() => fake.reset());
  afterEach(() => useMock(new MockFetch()));

  it('shows a view with the numbers in the words of the Admiral, and never draws an unknown number as zero', async () => {
    useMock(admiral().on('GET', '/api/v1/insights/people', { json: people }));
    const html = renderDetailContent(await loadInsightsPage('People@30d'));
    assert.match(html, /Insights \u00b7 Last 30 days/);
    assert.match(html, /8 of 10 \(80%, 50 to 95\)<\/td><td>2 of 10 \(20%, 5 to 40\)<\/td><td>Better/);
    assert.match(html, /Compared with the 30 days before/);
    assert.match(html, /3 of 4 \(too few for a rate\)/);
    assert.match(html, /title="It has no history\." aria-label="Unavailable: It has no history\."[^>]*>Unavailable/);
    assert.match(html, /Showing 2 of 5\. The export has every row\./);
    assert.match(html, /data-command="armada\.employee\.open" data-args="\[&quot;emp_1&quot;\]">Ada &lt;b&gt;/);
    assert.ok(!html.includes('>emp_1<'), 'the id of a manager is not shown as a part');
    assert.match(html, /<th scope="col">First-pass rate<\/th>/);
  });

  it('puts usage and cost by employee first, and says when the numbers may be old', async () => {
    const cost = insightsReport('Cost', { cost: unavailableValue('None of these tokens has a known price. Turn on Weathertop pricing in the settings.') }, [
      insightTableOf('trend', ['cost'], [insightRow('2026-12-17', { cost: countValue(1, 'cost') }, { bucket: '2026-12-17' })]),
      insightTableOf('by_employee', ['cost', 'tokens'], [insightRow('emp_1', { cost: countValue(2, 'cost', 'Usd', '$2.00'), tokens: countValue(1200, 'tokens') }, { name: 'Ada' })], { title: 'By employee' }),
    ]);
    useMock(admiral().on('GET', '/api/v1/insights/cost', { json: cost }).on('GET', '/api/v1/insights/status', { json: { ...STATUS, healthy: false, problem: 'The last pass was 5 hours ago.' } }));
    const built = await loadInsightsPage('Cost@7d');
    const titles = built.sections.map((section) => ('title' in section ? section.title : ''));
    assert.strictEqual(titles[0], 'These numbers may be out of date');
    assert.ok(titles.indexOf('By employee') < titles.indexOf('trend'));
    assert.match(renderDetailContent(built), /The last pass was 5 hours ago\..*Unavailable: None of these tokens has a known price/s);
  });

  it('answers five questions on the overview, and one that cannot be read leaves the others', async () => {
    const attention = insightsReport('Attention', { attentionActs: countValue(4, 'attentionActs'), attentionBacklog: countValue(1, 'attentionBacklog'), attentionOldest: countValue(1, 'attentionOldest', 'Milliseconds', '2 h 5 min') }, [], [
      comparison('attentionActs', countValue(9, 'attentionActs'), countValue(4, 'attentionActs'), 'NotCompared'),
      comparison('attentionPerChange', ratioValue(9, 3, 1, 5), ratioValue(4, 8, 0.2, 0.9), 'Better'),
    ]);
    useMock(admiral()
      .on('GET', '/api/v1/insights/attention', { json: attention })
      .on('GET', '/api/v1/insights/people', { status: 500, json: { Message: 'The database is busy.' } })
      .on('GET', '/api/v1/insights/organization', { json: insightsReport('Organization', {}, [insightTableOf('retunes', ['firstPassRate'], [])]) })
      .on('GET', '/api/v1/insights/capacity', { json: insightsReport('Capacity', {}) })
      .on('POST', '/api/v1/inbox/enumerate', { json: page([{ id: 'esc_1', kind: 'escalation', title: 'Ada asks', waitingSinceUtc: '2026-12-18T07:00:00Z' }]) }));
    const built = await loadInsightsPage('Overview@7d');
    const html = renderDetailContent(built);
    assert.match(html, /How much of my attention did it take\?.*Good news.*People acted 4 times, against 9 in the 7 days before\./s);
    assert.match(html, /has waited 2 h 5 min/);
    assert.match(html, /Which employee is struggling\?<\/h2><div class="text error">/);
    assert.match(html, /Nobody was retuned in the last 30 days\./);
    assert.strictEqual((html.match(/data-command="armada\.insights\.open"/g) ?? []).length >= INSIGHT_VIEWS.length, true);
  });

  it('reads an unknown page as the overview and turns links into commands', () => {
    assert.deepStrictEqual(readInsightsId('Nothing@1y'), { name: 'Overview', range: '7d' });
    assert.deepStrictEqual(hrefLink('/employees/emp_1'), { command: 'armada.employee.open', args: ['emp_1'] });
    assert.deepStrictEqual(hrefLink('/insights?tab=people&range=30d'), { command: 'armada.insights.open', args: ['People', '30d'] });
    assert.deepStrictEqual(hrefLink('/lineages/lin_1'), { command: 'armada.lineage.open', args: ['lin_1'] });
    assert.deepStrictEqual(hrefLink('/inbox'), { command: 'armada.page.open', args: ['/inbox'] });
  });

  it('leaves out the hours in which nobody acted, and says so', () => {
    const section = insightTableSection(insightTableOf('heatmap', ['attentionActs'], [insightRow('09', { attentionActs: countValue(2) }, { group: 'Monday' }), insightRow('10', { attentionActs: countValue(0) }, { group: 'Monday' })]), (id) => id);
    assert.ok(section.kind === 'table');
    assert.deepStrictEqual(section.rows.map((row) => row.map((cell) => cell.text)), [['09:00', 'Monday', '2']]);
    assert.match(section.note ?? '', /nobody acted are left out/);
  });

  it('is one tab that moves between its views, and shows the one asked for last', async () => {
    useMock(admiral().on('GET', '/api/v1/insights/people', { json: people }).on('GET', '/api/v1/insights/wakes', { json: insightsReport('Wakes', {}) }));
    const details = new DetailPanelManager({ onDidChange: () => ({ dispose: () => undefined }) } as unknown as OpsStore, 1_000_000);
    try {
      await Promise.all([details.open('insights', 'People@7d'), details.open('insights', 'Wakes@7d')]);
      assert.strictEqual(details.openCount, 1);
      const [panel] = fake.webviewPanels;
      assert.strictEqual(panel.title, 'Wakes');
    } finally {
      details.dispose();
    }
  });
});

describe('commands of Insights and lineages (AG-9.17)', () => {
  beforeEach(() => fake.reset());
  afterEach(() => useMock(new MockFetch()));

  const run = async (id: string, ...args: unknown[]): Promise<string[]> => {
    const opened: string[] = [];
    const disposables = registerInsights({
      requireConnected: async () => true, openInsights: async (one) => { opened.push(one); }, openLineage: async (one) => { opened.push(one); },
      workspaceMissions: async () => ({ vesselName: 'api', missions: [] }),
    });
    try {
      await fake.registered.get(id)?.(...args);
    } finally {
      for (const disposable of disposables) disposable.dispose();
    }
    return opened;
  };

  it('opens a view, usage and cost by employee, and the lineage of a mission', async () => {
    useMock(new MockFetch().on('GET', '/api/v1/missions/msn_1', { json: { id: 'msn_1', title: 'One', lineageId: 'lin_9' } }).on('GET', '/api/v1/missions/msn_2', { json: { id: 'msn_2', title: 'Old' } }));
    assert.deepStrictEqual(await run('armada.insights.open', 'Guards', '30d'), ['Guards@30d']);
    assert.deepStrictEqual(await run('armada.insights.open'), ['Overview@7d']);
    assert.deepStrictEqual(await run('armada.insights.cost'), ['Cost@30d']);
    assert.deepStrictEqual(await run('armada.lineage.open', 'lin_1'), ['lin_1']);
    assert.deepStrictEqual(await run('armada.lineage.open', { mission: { id: 'msn_1' } }), ['lin_9']);
    assert.deepStrictEqual(await run('armada.lineage.open', 'msn_2'), [], 'work from before lineages has none');
    assert.deepStrictEqual(await run('armada.lineage.open'), [], 'a repository without missions offers nothing');
  });
});

describe('a lineage beside its code (AG-9.17)', () => {
  const detail = {
    lineage: { id: 'lin_1', rootKind: 'Person', state: 'Open' }, rootTotals: {}, hold: null, caused: [], guardEvents: [], missions: [{ id: 'msn_1', title: 'Fix the login', status: 'Complete' }],
  } as unknown as LineageDetail;
  const summary = {
    durationMs: 3_720_000, missions: 3, missionsFailed: 1, landed: 1, humanActs: 2, employees: 4, highestHop: 2, reworkRounds: 1, findings: 2, guardTrips: 0, tokens: 1000, coordinationTokens: 100, costMicros: 0, unpricedTokens: 1000, outcome: 'Landed',
  } as unknown as LineageSummary;
  const entries: LineageTimelineEntry[] = [
    { kind: 'Mission', id: 'msn_1', lineageId: 'lin_1', employeeId: 'emp_1', employeeName: 'Ada', label: 'Fix the login', state: 'Complete', hop: 1, depth: 1, startUtc: '2026-12-18T07:00:00Z', endUtc: '2026-12-18T07:10:00Z' },
    { kind: 'HumanAct', id: 'ate_1', lineageId: 'lin_1', employeeId: null, employeeName: null, label: 'MissionReview', state: 'Approved', hop: null, depth: null, startUtc: '2026-12-18T07:12:00Z', endUtc: null },
  ];

  it('tells what it took, says an unknown price, and links its missions', () => {
    const html = renderDetailContent(lineagePage(detail, summary, entries, 9));
    assert.match(html, /What it took so far/);
    assert.ok(!html.includes('How it ended'), 'an open lineage has no end');
    assert.match(html, /3, of which 1 failed/);
    assert.match(html, /Unknown, because none of these tokens has a known price/);
    assert.match(html, /data-command="armada\.mission\.open" data-args="\[&quot;msn_1&quot;\]">Fix the login/);
    assert.match(html, /Mission reviews.*Decision by a person/s);
    assert.match(html, /the first 2 of 9/);
  });

  it('says how a closed one ended', () => {
    assert.match(renderDetailContent(lineagePage({ ...detail, lineage: { ...detail.lineage, state: 'Closed' } }, summary, [], 0)), /How it ended.*A change landed/s);
  });
});

describe('the attention count in the status bar (AG-9.17)', () => {
  beforeEach(() => fake.reset());

  it('counts everything in Needs You, names the oldest item, and hides when nothing waits', async () => {
    let listener: (domain: string) => void = () => undefined;
    const items = [{ id: 'a', kind: 'failed', tier: 'Problem', title: 'Failed' }, { id: 'b', kind: 'proposal', tier: 'Decision', title: 'Ada asks', waitingSinceUtc: '2026-12-18T07:00:00Z' }] as unknown as InboxItem[];
    const store = { inbox: items, state: () => 'ready', onDidChange: (one: typeof listener) => { listener = one; return { dispose: () => undefined }; } };
    let reads = 0;
    const report: InsightsReport = insightsReport('Attention', { attentionActs: countValue(1, 'attentionActs'), attentionBacklog: countValue(2, 'attentionBacklog'), attentionOldest: countValue(1, 'attentionOldest', 'Milliseconds', '3 h') });
    const bar = new AttentionStatusBar(store as unknown as OpsStore, async () => { reads += 1; return report; });
    await bar.refresh();
    const [item] = fake.statusBarItems;
    assert.strictEqual(item.text, '$(bell-dot) 2');
    assert.match(String(item.tooltip), /1 request waits for your answer\n1 other item needs you\n"Ada asks" has waited 3 h\.\nLast 7 days: People acted once\./);
    await bar.refresh();
    assert.strictEqual(reads, 1, 'the same list does not read the numbers again at once');
    store.inbox = [];
    listener('inbox');
    assert.strictEqual(item.visible, false);
    bar.dispose();
  });
});
