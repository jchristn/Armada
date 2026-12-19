import * as assert from 'assert';
import { beforeEach, describe, it } from 'node:test';
import { extendCatalog, resourceCatalogExtras } from '../../src/surfaces/resources/resourceCatalogExtras';
import { resourceCatalog } from '../../src/surfaces/resources/resourceCatalog';
import type { ResourceRecord, ResourceSpec } from '../../src/surfaces/resources/resourceSpec';
import { useAdmiral } from '../../src/transport/hostClient';
import { MockFetch } from '../fakes/fetch';
import { fake } from '../fakes/vscode';

const none = async (): Promise<undefined> => undefined;

function specs(): Map<string, ResourceSpec> {
  const all = resourceCatalog({ pickVessels: none, pickCaptain: none, pickVessel: none, openPlanningConversation: none });
  all.push(...resourceCatalogExtras());
  extendCatalog(all);
  return new Map(all.map((s) => [s.key, s]));
}

/** Runs an action by its label, whichever kind has it. */
async function run(label: string, record: ResourceRecord): Promise<unknown> {
  const action = [...specs().values()].flatMap((s) => s.actions ?? []).find((a) => a.label === label);
  assert.ok(action, label);
  return action.run(record);
}

let admiral: MockFetch;

describe('resource actions that delete or change', () => {
  beforeEach(() => {
    fake.reset();
    useAdmiral('http://armada.test', { secret: 'tok', header: 'Bearer' });
    admiral = new MockFetch().install();
  });

  for (const remove of [false, true]) it(`moves black box storage where it is told and ${remove ? 'deletes' : 'keeps'} the source as it says`, async () => {
    admiral.on('POST', '/api/v1/blackbox/storage/migrate', { json: { Id: 'bbm_1', State: 'Pending' } });
    fake.quickPick = [(items: Array<{ value: string }>) => items.find((i) => i.value === 'S3'), (items: Array<{ remove: boolean }>) => items.find((i) => i.remove === remove)];
    fake.warning = ['Migrate'];
    await run('Migrate Black Box Storage...', { id: 'storage' });
    const question = fake.messages.find((m) => m.level === 'warning')?.text ?? '';
    assert.ok(question.includes(remove ? 'Each source copy is deleted once its copy is verified.' : 'The source copies are kept.'), question);
    assert.deepStrictEqual(admiral.calls('POST', '/api/v1/blackbox/storage/migrate').map((r) => r.body), [{ To: 'S3', DeleteSource: remove }]);
  });

  it('purges only entries older than the days given, and not as a dry run', async () => {
    admiral.on('POST', '/api/v1/blackbox/purge', { json: { DryRun: false, Matched: 1, Deleted: 1 } });
    fake.inputBox = ['30'];
    fake.warning = [(_text: string, _options: unknown, items: string[]) => items[0]];
    await run('Purge Entries...', { id: 'storage' });
    const body = admiral.calls('POST', '/api/v1/blackbox/purge')[0].body;
    assert.strictEqual(body.DryRun, false);
    assert.ok(Math.abs(Date.now() - 30 * 86400000 - Date.parse(body.CreatedBefore)) < 60000, body.CreatedBefore);
  });

  it('applies a black box recommendation with the token of its dry run', async () => {
    const path = '/api/v1/blackbox/bbx_1/recommendations/rec_1/apply';
    admiral.on('POST', path, (r) => ({ json: r.body.DryRun ? { DryRun: true, ConfirmToken: 'tok_1', Succeeded: true, Message: 'Would run it.' } : { DryRun: false, Succeeded: true } }));
    fake.quickPick = [(items: unknown[]) => items[0]];
    fake.warning = ['Apply'];
    const recommendation = { id: 'rec_1', setting: 'stageBudgetMinutes', suggestedValue: '60', applyAction: { tool: 'update_vessel' } };
    await run('Apply a Recommendation...', { id: 'bbx_1', record: { entryId: 'bbx_1', schemaVersion: 1, analysis: { configRecommendations: [{ id: 'rec_0', setting: 'advice' }, recommendation] } } });
    assert.deepStrictEqual(admiral.calls('POST', path).map((r) => [r.body.DryRun, r.body.ConfirmToken]), [[true, undefined], [false, 'tok_1']]);
  });

  it('keeps the employee a fleet action is edited to', async () => {
    admiral.on('PUT', '/api/v1/fleet-actions/fac_1', { json: { Id: 'fac_1' } });
    await specs().get('fleetAction')?.update?.('fac_1', { id: 'fac_1', name: 'Audit', employeeName: 'Judge' });
    const body = admiral.calls('PUT', '/api/v1/fleet-actions/fac_1')[0].body;
    assert.strictEqual(body.Employee ?? body.employee, 'Judge');
  });
});
