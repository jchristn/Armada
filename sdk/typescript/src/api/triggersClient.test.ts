import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import {
  configureClient,
  createTrigger,
  deleteTrigger,
  enumerateTriggerFires,
  enumerateTriggers,
  getTrigger,
  getTriggerFire,
  listTriggers,
  setAuthToken,
  testTrigger,
  updateTrigger,
} from './client.ts';
import { onlyCallArgs } from '../test/mockCalls.ts';

function stub(status: number, body: unknown) {
  const fetchMock = vi.fn().mockImplementation(async () => new Response(JSON.stringify(body), { status, headers: { 'Content-Type': 'application/json' } }));
  vi.stubGlobal('fetch', fetchMock);
  return fetchMock;
}

describe('triggers: what starts work on a webhook, an Armada event or a GitHub delivery', () => {
  beforeEach(() => configureClient({ checkContract: false }));
  afterEach(() => {
    vi.unstubAllGlobals();
    configureClient({ checkContract: true });
    setAuthToken(null);
  });

  const calls: [string, () => Promise<unknown>, string, string][] = [
    ['enumerates triggers', () => enumerateTriggers({ maxResults: 5 }), 'POST', '/api/v1/triggers/enumerate'],
    ['lists triggers', () => listTriggers({ maxResults: 5 }), 'GET', '/api/v1/triggers?maxResults=5'],
    ['reads a trigger by name', () => getTrigger('deploys'), 'GET', '/api/v1/triggers/deploys'],
    ['creates a trigger', () => createTrigger({ name: 'deploys', kind: 'Webhook', targetKind: 'Employee', employee: 'Pager' }), 'POST', '/api/v1/triggers'],
    ['changes a trigger', () => updateTrigger('trg_1', { enabled: false }), 'PUT', '/api/v1/triggers/trg_1'],
    ['deletes a trigger', () => deleteTrigger('trg_1'), 'DELETE', '/api/v1/triggers/trg_1'],
    ['tests a trigger', () => testTrigger('trg_1', '{}'), 'POST', '/api/v1/triggers/trg_1/test'],
    ['enumerates fires', () => enumerateTriggerFires('trg_1', { maxResults: 5 }), 'POST', '/api/v1/triggers/trg_1/fires/enumerate'],
    ['reads a fire', () => getTriggerFire('trg_1', 'tfr_1'), 'GET', '/api/v1/triggers/trg_1/fires/tfr_1'],
  ];

  it.each(calls)('%s', async (_name, call, method, path) => {
    const fetchMock = stub(200, {});
    await call();
    const [url, init] = onlyCallArgs(fetchMock);
    const parsed = new URL(url, 'http://localhost');
    expect(decodeURIComponent(parsed.pathname + parsed.search)).toBe(decodeURIComponent(path));
    expect(init.method).toBe(method);
  });

  it('sends only the fields given, and reads the secret shown once', async () => {
    let fetchMock = stub(201, { Trigger: { Id: 'trg_1', Name: 'issues' }, SigningSecret: 'whsec_abc' });
    const created = await createTrigger({
      name: 'issues', kind: 'GitHub', targetKind: 'IntakeRule', employee: 'Triage', filter: 'acme/web',
      labelMappings: [{ label: 'bug', kind: 'Bug' }],
    });
    expect(JSON.parse(String(onlyCallArgs(fetchMock)[1].body))).toEqual({
      Name: 'issues', Kind: 'GitHub', TargetKind: 'IntakeRule', Employee: 'Triage', Filter: 'acme/web', LabelMappings: [{ Label: 'bug', Kind: 'Bug' }],
    });
    expect(created.signingSecret).toBe('whsec_abc');
    expect(created.trigger.id).toBe('trg_1');
    vi.unstubAllGlobals();
    fetchMock = stub(200, {});
    await updateTrigger('issues', { rotateSecret: true });
    expect(JSON.parse(String(onlyCallArgs(fetchMock)[1].body))).toEqual({ RotateSecret: true });
    vi.unstubAllGlobals();
    fetchMock = stub(200, {});
    await testTrigger('issues', '{"action":"opened"}', 'issues');
    expect(JSON.parse(String(onlyCallArgs(fetchMock)[1].body))).toEqual({ Payload: '{"action":"opened"}', EventName: 'issues', Fire: false });
    vi.unstubAllGlobals();
    fetchMock = stub(200, { Objects: [] });
    await enumerateTriggerFires('issues', { maxResults: 10 }, { outcome: 'Replayed' });
    expect(JSON.parse(String(onlyCallArgs(fetchMock)[1].body))).toMatchObject({ MaxResults: 10, Outcome: 'Replayed' });
  });
});
