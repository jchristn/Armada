import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import {
  configureClient,
  createSecret,
  createSecretReference,
  deleteSecret,
  enumerateSecretGrants,
  enumerateSecretUses,
  enumerateSecrets,
  getOutboundAllowedNetworks,
  getRevealScope,
  getSecret,
  getSecretGrant,
  grantSecret,
  listSecretGrants,
  listSecretUses,
  listSecrets,
  previewSecretGrant,
  revealSecret,
  revokeSecretGrant,
  rotateMasterKey,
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
    ['enumerates secret grants', () => enumerateSecretGrants({ employeeId: 'emp_1' }), 'POST', '/api/v1/secret-grants/enumerate'],
    ['lists secret grants', () => listSecretGrants({ maxResults: 5 }), 'GET', '/api/v1/secret-grants?maxResults=5'],
    ['reads a secret grant', () => getSecretGrant('sgr_1'), 'GET', '/api/v1/secret-grants/sgr_1'],
    ['grants a secret', () => grantSecret({ secret: 'registry-key', employee: 'emp_1', scopes: [{ kind: 'Vessel', value: '*' }], variableName: 'NPM_TOKEN' }), 'POST', '/api/v1/secret-grants'],
    ['previews a secret grant', () => previewSecretGrant({ secret: 'registry-key', scopes: [] }), 'POST', '/api/v1/secret-grants/preview'],
    ['takes a secret grant back', () => revokeSecretGrant('sgr_1'), 'DELETE', '/api/v1/secret-grants/sgr_1'],
    ['enumerates secret uses', () => enumerateSecretUses({ runId: 'msn_1' }), 'POST', '/api/v1/secret-uses/enumerate'],
    ['lists secret uses', () => listSecretUses({ maxResults: 5 }), 'GET', '/api/v1/secret-uses?maxResults=5'],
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

describe('secrets that live elsewhere', () => {
  beforeEach(() => configureClient({ checkContract: false }));
  afterEach(() => {
    vi.unstubAllGlobals();
    configureClient({ checkContract: true });
  });

  it('creates a reference without a value and changes the master key', async () => {
    const fetchMock = stub(201, { Id: 'sec_1', Name: 'npm' });
    await createSecretReference({ name: 'npm', kind: 'RegistryKey', harborId: 'hbr_1', lease: { arguments: ['a'] } });
    const [url, init] = onlyCallArgs(fetchMock);
    expect(String(url)).toContain('/api/v1/secrets');
    const sent = JSON.parse(init.body as string);
    expect(sent).toMatchObject({ Name: 'npm', Kind: 'RegistryKey', HarborId: 'hbr_1', Lease: { Arguments: ['a'] } });
    expect(sent.Value).toBeUndefined();
    const rotated = stub(200, { Secrets: 2, Tokens: 1, Unreadable: 0, Location: 'file' });
    expect((await rotateMasterKey()).secrets).toBe(2);
    expect(String(onlyCallArgs(rotated)[0])).toContain('/api/v1/vault/rotate-key');
  });
});
