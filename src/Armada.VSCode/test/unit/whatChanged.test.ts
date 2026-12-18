import * as assert from 'assert';
import { describe, it } from 'node:test';
import type { CredentialClient, UpgradeReportPage } from 'armada-ai-client/types/models';
import { openWhatChangedOnce, WHAT_CHANGED_ROUTE } from '../../src/surfaces/nav/whatChanged';

function page(show: boolean): UpgradeReportPage {
  return { report: null, show, restricted: false, harbors: [] } as unknown as UpgradeReportPage;
}

describe('What Changed after an upgrade', () => {
  it('opens the page once when the Admiral says this person has not seen it in VS Code', async () => {
    const asked: CredentialClient[] = [];
    const opened: string[] = [];
    assert.strictEqual(await openWhatChangedOnce((route) => opened.push(route), async (client) => { asked.push(client); return page(true); }), true);
    assert.deepStrictEqual(opened, [WHAT_CHANGED_ROUTE]);
    assert.deepStrictEqual(asked, ['VSCode']);
  });

  it('opens nothing when it was seen, and when the Admiral cannot say', async () => {
    const opened: string[] = [];
    assert.strictEqual(await openWhatChangedOnce((route) => opened.push(route), async () => page(false)), false);
    assert.strictEqual(await openWhatChangedOnce((route) => opened.push(route), async () => { throw new Error('offline'); }), false);
    assert.deepStrictEqual(opened, []);
  });
});
