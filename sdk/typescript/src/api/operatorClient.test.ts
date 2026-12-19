import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { callAdmiral, configureClient, setAuthToken } from './client.ts';
import { deleteMissions, downloadTenantExport, getModelScorecard, getTenantEntitlements, getTenantUsage } from './operator.ts';
import { onlyCallArgs } from '../test/mockCalls.ts';

function answer(body: BodyInit, init: ResponseInit = {}) {
  const fetchMock = vi.fn().mockImplementation(async () => new Response(body, { status: 200, ...init }));
  vi.stubGlobal('fetch', fetchMock);
  return fetchMock;
}

describe('calls for programs that run an Admiral', () => {
  beforeEach(() => { configureClient({ checkContract: false }); setAuthToken('tok'); });
  afterEach(() => { vi.unstubAllGlobals(); configureClient({ checkContract: true, platform: null }); setAuthToken(null); });

  it('reads a tenant with the names in camelCase and escapes its id', async () => {
    const fetchMock = answer(JSON.stringify({ TenantId: 'a/b', MaxUsers: 3 }));
    expect(await getTenantEntitlements('a/b')).toMatchObject({ tenantId: 'a/b', maxUsers: 3 });
    expect(new URL(onlyCallArgs(fetchMock)[0], 'http://localhost').pathname).toBe('/api/v1/tenants/a%2Fb/entitlements');
  });

  it('leaves out what a query does not name', async () => {
    const fetchMock = answer('{}');
    await getTenantUsage('ten_1', { fromUtc: '2026-12-01T00:00:00Z' });
    expect(new URL(onlyCallArgs(fetchMock)[0], 'http://localhost').search).toBe('?fromUtc=2026-12-01T00%3A00%3A00Z');
    const all = answer('{}');
    await getModelScorecard('mpf_1');
    expect(new URL(onlyCallArgs(all)[0], 'http://localhost').search).toBe('');
  });

  it('names what a delete of many skipped', async () => {
    const fetchMock = answer(JSON.stringify({ Status: 'PartiallyDeleted', Deleted: 1, Skipped: [{ Id: 'msn_2', Reason: 'Running' }] }));
    expect((await deleteMissions(['msn_1', 'msn_2'])).skipped).toEqual([{ id: 'msn_2', reason: 'Running' }]);
    expect(JSON.parse(String(onlyCallArgs(fetchMock)[1].body))).toEqual({ Ids: ['msn_1', 'msn_2'] });
  });

  it('hands an export to the platform adapter under the name the server gave', async () => {
    answer('zip', { headers: { 'Content-Disposition': 'attachment; filename="acme.zip"', 'Content-Type': 'application/zip' } });
    const saveFile = vi.fn().mockResolvedValue(undefined);
    configureClient({ platform: { saveFile } });
    await downloadTenantExport('ten_1', 'tex_1');
    expect(saveFile.mock.calls[0][0]).toMatchObject({ filename: 'acme.zip', contentType: 'application/zip' });
  });

  it('reaches any route by its address, and fails as the named calls do', async () => {
    answer(JSON.stringify({ Error: 'NotFound', Message: 'No such thing.' }), { status: 404 });
    await expect(callAdmiral('GET', '/api/v1/tenants/ten_9')).rejects.toMatchObject({ status: 404, message: 'No such thing.' });
  });
});
