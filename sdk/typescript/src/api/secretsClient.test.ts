import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import {
  configureClient,
  createSecret,
  deleteSecret,
  enumerateSecrets,
  getOutboundAllowedNetworks,
  getRevealScope,
  getSecret,
  listSecrets,
  revealSecret,
  setAuthToken,
  setOutboundAllowedNetworks,
  setRevealScope,
  updateSecret,
} from './client.ts';
import { onlyCallArgs } from '../test/mockCalls.ts';

function stub(status: number, body: unknown) {
  const fetchMock = vi.fn().mockImplementation(async () => new Response(JSON.stringify(body), { status, headers: { 'Content-Type': 'application/json' } }));
  vi.stubGlobal('fetch', fetchMock);
  return fetchMock;
}

describe('the vault: secrets, reveal, reveal scopes and allowed networks', () => {
  beforeEach(() => configureClient({ checkContract: false }));
  afterEach(() => {
    vi.unstubAllGlobals();
    configureClient({ checkContract: true });
    setAuthToken(null);
  });

  const calls: [string, () => Promise<unknown>, string, string][] = [
    ['enumerates secrets', () => enumerateSecrets({ maxResults: 5 }), 'POST', '/api/v1/secrets/enumerate'],
    ['lists secrets', () => listSecrets({ maxResults: 5 }), 'GET', '/api/v1/secrets?maxResults=5'],
    ['reads a secret by name', () => getSecret('registry-key'), 'GET', '/api/v1/secrets/registry-key'],
    ['creates a secret', () => createSecret('registry-key', 'v'), 'POST', '/api/v1/secrets'],
    ['changes a secret', () => updateSecret('sec_1', { value: 'w' }), 'PUT', '/api/v1/secrets/sec_1'],
    ['deletes a secret', () => deleteSecret('sec_1'), 'DELETE', '/api/v1/secrets/sec_1'],
    ['reveals a secret', () => revealSecret('sec_1', 'Rotate the CI key'), 'POST', '/api/v1/secrets/sec_1/reveal'],
    ['reads a reveal scope', () => getRevealScope('crd_1'), 'GET', '/api/v1/credentials/crd_1/reveal-scope'],
    ['sets a reveal scope', () => setRevealScope('crd_1', ['registry-key']), 'PUT', '/api/v1/credentials/crd_1/reveal-scope'],
    ['reads allowed networks', () => getOutboundAllowedNetworks(), 'GET', '/api/v1/outbound/allowed-networks'],
    ['sets allowed networks', () => setOutboundAllowedNetworks([{ network: '10.1.0.0/16' }]), 'PUT', '/api/v1/outbound/allowed-networks'],
  ];

  it.each(calls)('%s', async (_name, call, method, path) => {
    const fetchMock = stub(200, {});
    await call();
    const [url, init] = onlyCallArgs(fetchMock);
    const parsed = new URL(url, 'http://localhost');
    expect(decodeURIComponent(parsed.pathname + parsed.search)).toBe(decodeURIComponent(path));
    expect(init.method).toBe(method);
  });

  it('sends a value only when writing one, and a reason only when given', async () => {
    let fetchMock = stub(201, {});
    await createSecret('registry-key', 'v4lue', 'Password', 'npm');
    expect(JSON.parse(String(onlyCallArgs(fetchMock)[1].body))).toEqual({ Name: 'registry-key', Value: 'v4lue', Kind: 'Password', Description: 'npm' });
    vi.unstubAllGlobals();
    fetchMock = stub(200, {});
    await updateSecret('sec_1', { description: 'npm token' });
    expect(JSON.parse(String(onlyCallArgs(fetchMock)[1].body))).toEqual({ Description: 'npm token' });
    vi.unstubAllGlobals();
    fetchMock = stub(200, { RevealId: 'rvl_1', SecretId: 'sec_1', Name: 'registry-key', Value: 'v4lue' });
    const shown = await revealSecret('sec_1');
    expect(JSON.parse(String(onlyCallArgs(fetchMock)[1].body))).toEqual({});
    expect(shown.value).toBe('v4lue');
    vi.unstubAllGlobals();
    fetchMock = stub(200, { CredentialId: 'crd_1', Secrets: [] });
    await setRevealScope('crd_1', ['registry-key', 'sec_2']);
    expect(JSON.parse(String(onlyCallArgs(fetchMock)[1].body))).toEqual({ Secrets: ['registry-key', 'sec_2'] });
  });
});
