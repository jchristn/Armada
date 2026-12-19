import * as assert from 'assert';
import { beforeEach, describe, it } from 'node:test';
import type { InboxItem } from 'armada-ai-client/types/models';
import { decideCliPermission } from '../../src/surfaces/ops/opsCommands';
import { useAdmiral } from '../../src/transport/hostClient';
import { formatExpiry } from '../../src/util/format';
import { MockFetch } from '../fakes/fetch';
import { fake } from '../fakes/vscode';

const DECIDE = '/api/v1/cli-permissions/requests/cpr_1/decide';

function item(extra: Record<string, unknown> = {}): InboxItem {
  return {
    kind: 'cli_permission', severity: 'Warning', title: 'CLI permission: Bash npm test', detail: 'Captain claude-1 is waiting.',
    cliPermission: { id: 'cpr_1', toolName: 'Bash', summaryText: 'npm test', canDecide: true, canRemember: false, canAllowForConversation: false, ...extra },
  } as unknown as InboxItem;
}

describe('a permission request answered in VS Code', () => {
  beforeEach(() => {
    fake.reset();
    useAdmiral('http://127.0.0.1:19999', { secret: 'tok', header: 'Bearer' });
  });

  it('offers only what this person may do and sends the reason of a denial', async () => {
    const http = new MockFetch().install().on('POST', DECIDE, { json: { Id: 'cpr_1' } });
    let offered: string[] = [];
    fake.quickPick.push((items: Array<{ label: string }>) => {
      offered = items.map((choice) => choice.label);
      return items.find((choice) => choice.label.includes('Deny'));
    });
    fake.inputBox.push(() => 'Use the cache.');
    await decideCliPermission(item());
    assert.deepStrictEqual(offered, ['$(check) Allow once', '$(close) Deny']);
    const sent = http.calls('POST', DECIDE)[0];
    assert.match(JSON.stringify(sent), /Use the cache\./);
  });

  it('says when the request no longer waits', async () => {
    new MockFetch().install().on('POST', DECIDE, { status: 409, json: { Error: 'Conflict', StatusCode: 409, Message: 'Decided.' } });
    fake.quickPick.push((items: unknown[]) => items[0]);
    await decideCliPermission(item());
    assert.match(JSON.stringify(fake.messages), /This no longer waits for an answer\./);
  });

  it('says how long a request still waits', () => {
    const now = new Date('2026-11-20T12:00:00Z');
    assert.strictEqual(formatExpiry('2026-11-20T12:08:30Z', now), 'Expires in 9 min');
    assert.strictEqual(formatExpiry('2026-11-20T11:59:00Z', now), 'Expired');
  });
});
