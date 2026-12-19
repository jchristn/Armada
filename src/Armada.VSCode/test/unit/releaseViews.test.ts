import * as assert from 'assert';
import { afterEach, beforeEach, describe, it } from 'node:test';
import type { Release, ReleaseApproval, ReleaseRun } from 'armada-ai-client/types/models';
import { releaseApprovalPage } from '../../src/surfaces/releases/releasePages';
import { loadReleasePage, registerReleases, ReleasesTreeProvider } from '../../src/surfaces/releases/releasesTree';
import { renderDetailContent } from '../../src/surfaces/ops/detailHtml';
import { MockFetch, page, useMock } from '../fakes/fetch';
import { fake } from '../fakes/vscode';

const NOW = new Date().toISOString();
const line = (ordinal: number, kind: ReleaseApproval['lines'][number]['kind'], label: string, reference: string | null = null): ReleaseApproval['lines'][number] => ({ approvalId: 'rap_1', ordinal, kind, label, detail: kind === 'Package' ? 'nuget.org (NuGet)' : null, reference });

const approval = (over: Partial<ReleaseApproval> = {}): ReleaseApproval => ({
  id: 'rap_1', tenantId: 'ten_1', releaseId: 'rel_1', vesselId: 'vsl_1', kind: 'Version', state: 'Open', currentVersion: '1.4.2', proposedVersion: '1.5.0', proposedBump: 'Minor', reason: '1 feature was added.', firstRelease: false,
  permanenceNote: 'NuGet: as the server says.', createdUtc: NOW, lastUpdateUtc: NOW,
  lines: [line(0, 'Alternative', '1.4.3', 'Patch'), line(1, 'Alternative', '1.5.0', 'Minor'), line(2, 'Alternative', '2.0.0', 'Major'), line(3, 'Package', 'Acme.Widgets', 'reg_1'), line(4, 'Fix', 'fix: <b>red</b>'), line(5, 'Breaking', 'feat!: drop v1')], ...over,
});

const release = { id: 'rel_1', title: 'Widgets 1.5.0', version: '1.5.0', tagName: 'v1.5.0', status: 'Candidate', summary: null, notes: '', createdUtc: NOW, lastUpdateUtc: NOW, publishedUtc: null, voyageIds: [], missionIds: [], checkRunIds: [], artifacts: [] } as unknown as Release;

const run = (over: Partial<ReleaseRun> = {}): ReleaseRun => ({
  releaseId: 'rel_1', tenantId: 'ten_1', vesselId: 'vsl_1', stage: 'ApproveVersion', state: 'WaitingForPerson', dryRun: false, proposedVersion: '1.5.0', approvalId: 'rap_1', message: 'Waits for the version.', createdUtc: NOW, lastUpdateUtc: NOW, stageEnteredUtc: NOW,
  publishAttempts: 0, publishConsent: false, confirmAttempts: 0, packages: [{ releaseId: 'rel_1', ordinal: 0, registryId: 'reg_1', package: 'Acme.Widgets', fileName: 'a.nupkg', sizeBytes: 1, verified: true }], ...over,
});

/** An Admiral with one release. */
const admiral = (over: Partial<ReleaseRun> = {}, intents: unknown[] = []): MockFetch => new MockFetch()
  .on('GET', '/api/v1/releases', { json: page([release]) })
  .on('GET', '/api/v1/releases/rel_1', { json: release })
  .on('GET', '/api/v1/releases/rel_1/run', { json: run(over) })
  .on('GET', '/api/v1/releases/rel_1/workflow', { status: 404, json: { Message: 'none' } })
  .on('POST', '/api/v1/publish-intents/enumerate', { json: page(intents) })
  .on('POST', '/api/v1/registries/enumerate', { json: page([{ id: 'reg_1', name: 'nuget.org', kind: 'NuGet' }]) })
  .on('POST', '/api/v1/propagations/enumerate', { json: page([]) })
  .on('GET', '/api/v1/release-approvals/rap_1', { json: approval() });

const hooks = (calls: string[]): Parameters<typeof registerReleases>[1] => ({
  requireConnected: async () => true, openRelease: async (id) => { calls.push(`release ${id}`); }, openApproval: async (id) => { calls.push(`approval ${id}`); }, onChanged: () => { calls.push('changed'); },
});

describe('releases view', () => {
  beforeEach(() => fake.reset());
  afterEach(() => useMock(new MockFetch()));

  it('lists releases, opens one to its steps and packages, and the waiting step to its question', async () => {
    useMock(admiral());
    const tree = new ReleasesTreeProvider(() => true);
    const [row] = await tree.getChildren();
    assert.match(String(tree.getTreeItem(row).description), /^1\.5\.0 /);
    const items = (await tree.getChildren(row)).map((child) => tree.getTreeItem(child));
    assert.strictEqual(items.length, 9);
    assert.match(`${String(items[1].label)}: ${String(items[1].description)}`, /^Approve the version: Waits for a person /);
    assert.deepStrictEqual(items[1].command?.arguments, ['rap_1']);
    assert.strictEqual(items[0].description, 'Done');
    assert.strictEqual(items[8].label, 'Acme.Widgets');
    assert.strictEqual(items[8].description, 'nuget.org');
  });

  it('says that a release without a pipeline is only a record', async () => {
    useMock(admiral().on('GET', '/api/v1/releases/rel_1/run', { status: 404, json: { Message: 'none' } }));
    const tree = new ReleasesTreeProvider(() => true);
    const [row] = await tree.getChildren();
    const only = await tree.getChildren(row);
    assert.match(String(tree.getTreeItem(only[0]).label), /is a record/);
  });

  it('shows why a release stopped and what can be done about it', async () => {
    useMock(admiral({ stage: 'Publish', state: 'WaitingForPerson', message: 'The registry holds <another> file.' }, [{ id: 'pin_1', registryId: 'reg_1', package: 'Acme.Widgets', state: 'Partial', reason: 'One part is missing.' }]));
    const built = await loadReleasePage('rel_1');
    const html = renderDetailContent(built);
    assert.ok(html.includes('The registry holds &lt;another&gt; file.') && html.includes('Partly pushed') && html.includes('One part is missing.'));
    assert.deepStrictEqual(built.actions.map((action) => action.command), ['armada.release.retry', 'armada.release.accept', 'armada.release.cancel', 'armada.release.withdraw', 'armada.page.open']);
  });
});

describe('release approval', () => {
  beforeEach(() => fake.reset());
  afterEach(() => useMock(new MockFetch()));

  it('shows the number, the alternatives, what breaks callers first, where it goes and what cannot be undone', () => {
    const html = renderDetailContent(releaseApprovalPage(approval(), [{ id: 'reg_1', name: 'nuget.org', kind: 'NuGet' } as never]));
    for (const text of ['1.5.0', '1.4.3', '2.0.0', 'If something breaks callers.', 'Acme.Widgets', 'nuget.org', 'This cannot be undone', 'NuGet: A version of this package can never be replaced', 'fix: &lt;b&gt;red&lt;/b&gt;']) assert.ok(html.includes(text), text);
    assert.ok(html.indexOf('drop v1') < html.indexOf('red'), 'what breaks callers comes first');
    const stale = releaseApprovalPage(approval({ state: 'Stale' }));
    assert.deepStrictEqual(stale.actions.map((action) => action.command), ['armada.release.open']);
    assert.ok(renderDetailContent(releaseApprovalPage(approval())).includes('as the server says'), 'without the registries the note of the Admiral stands');
  });

  it('approves the picked version after a warning that names the packages; Escape sends nothing', async () => {
    const mock = admiral().on('POST', '/api/v1/release-approvals/rap_1/approve', { json: approval({ state: 'Approved' }) });
    useMock(mock);
    const calls: string[] = [];
    const commands = registerReleases(new ReleasesTreeProvider(() => true), hooks(calls));
    const approve = (): Promise<unknown> => fake.registered.get('armada.release.approve')!('rap_1');
    fake.quickPick.push(undefined);
    await approve();
    fake.quickPick.push((items: Array<{ label: string }>) => { assert.strictEqual(items[0].label, '1.5.0', 'the proposal comes first'); return items.find((item) => item.label === '2.0.0'); });
    fake.warning.push(undefined);
    await approve();
    assert.strictEqual(mock.calls('POST', '/api/v1/release-approvals/rap_1/approve').length, 0);
    fake.quickPick.push((items: Array<{ label: string }>) => items.find((item) => item.label === '2.0.0'));
    fake.warning.push('Approve');
    await approve();
    assert.deepStrictEqual(mock.calls('POST', '/api/v1/release-approvals/rap_1/approve').map((request) => request.body.Version ?? request.body.version), ['2.0.0']);
    assert.ok(calls.includes('changed'));
    commands.forEach((command) => command.dispose());
  });
});
