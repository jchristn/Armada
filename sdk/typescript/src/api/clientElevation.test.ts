import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { answerInboxItem, ApiError, approveProposal, clearElevation, configureClient, createCredential, createHarnessCredential, ELEVATION_HEADER, listCredentials, sendElevated, setAuthToken, type PasswordFailure } from './client.ts';

const json = (status: number, body: unknown) => new Response(JSON.stringify(body), { status, headers: { 'Content-Type': 'application/json' } });
const refused = (code: string) => json(403, { Error: 'Forbidden', Message: 'Server words', Data: { Code: code } });
const headersOf = (call: unknown[]) => (call[1] as RequestInit).headers as Record<string, string>;

/** An Admiral that wants the elevation `elv_1`, which the password "right" gets. */
function admiral() {
  return vi.fn(async (url: string, init: RequestInit) => {
    if (url.endsWith('/account/elevate')) {
      const { Password: password, ElevationSecret: secret } = JSON.parse(String(init.body)) as { Password?: string; ElevationSecret?: string };
      if (secret) return secret === 'registered' ? json(200, { Elevation: 'elv_1', ExpiresUtc: '2030-01-01T00:00:00Z' }) : json(403, { Error: 'Forbidden' });
      if (password === 'locked') return json(429, { Error: 'SlowDown' });
      return password === 'right' ? json(200, { Elevation: 'elv_1', ExpiresUtc: '2030-01-01T00:00:00Z' }) : json(403, { Error: 'Forbidden' });
    }
    return (init.headers as Record<string, string>)[ELEVATION_HEADER] === 'elv_1' ? json(201, { Id: 'crd_1' }) : refused('ElevationRequired');
  });
}

const count = (mock: ReturnType<typeof admiral>, path: string) => mock.mock.calls.filter(([url]) => url.endsWith(path)).length;

describe('elevation', () => {
  beforeEach(() => {
    configureClient({ askPassword: null, refusalMessage: null, checkContract: false });
    clearElevation();
    setAuthToken('session-1');
  });
  afterEach(() => {
    vi.unstubAllGlobals();
    configureClient({ askPassword: null, refusalMessage: null, checkContract: true });
    setAuthToken(null);
  });

  it('asks once, sends the refused request again, and keeps the elevation for the next one', async () => {
    const fetchMock = admiral();
    vi.stubGlobal('fetch', fetchMock);
    const ask = vi.fn(async () => 'right');
    configureClient({ askPassword: ask });
    await expect(createCredential({ name: 'CI' })).resolves.toMatchObject({ id: 'crd_1' });
    await createHarnessCredential({ name: 'Claude' });
    expect(ask).toHaveBeenCalledTimes(1);
    expect(count(fetchMock, '/credentials')).toBe(2);
    expect(count(fetchMock, '/credentials/harness')).toBe(1);
    expect(fetchMock.mock.calls.every(([url]) => !url.includes('right') && !url.includes('elv_1'))).toBe(true);
  });

  it('asks once for requests that are refused together', async () => {
    vi.stubGlobal('fetch', admiral());
    let answer: (password: string) => void = () => {};
    const ask = vi.fn(() => new Promise<string>((resolve) => { answer = resolve; }));
    configureClient({ askPassword: ask });
    const both = Promise.all([createCredential({ name: 'a' }), createCredential({ name: 'b' })]);
    await vi.waitFor(() => expect(ask).toHaveBeenCalled());
    await new Promise((resolve) => setTimeout(resolve, 10));
    answer('right');
    await both;
    expect(ask).toHaveBeenCalledTimes(1);
  });

  it('asks once for requests that are refused together when the person gives up', async () => {
    vi.stubGlobal('fetch', admiral());
    let answer: (password: string | null) => void = () => {};
    const ask = vi.fn(() => new Promise<string | null>((resolve) => { answer = resolve; }));
    configureClient({ askPassword: ask });
    const both = Promise.allSettled([createCredential({ name: 'a' }), createCredential({ name: 'b' })]);
    await vi.waitFor(() => expect(ask).toHaveBeenCalled());
    await new Promise((resolve) => setTimeout(resolve, 10));
    answer(null);
    for (const result of await both) expect(result).toMatchObject({ status: 'rejected', reason: { status: 403, data: { code: 'ElevationRequired' } } });
    expect(ask).toHaveBeenCalledTimes(1);
  });

  it('says why it asks again after a wrong password and after too many', async () => {
    vi.stubGlobal('fetch', admiral());
    const answers = ['nope', 'locked', 'right'];
    const failures: Array<PasswordFailure | null> = [];
    configureClient({ askPassword: async (failure) => { failures.push(failure); return answers.shift() ?? null; } });
    await createCredential({ name: 'CI' });
    expect(failures).toEqual([null, 'wrong', 'locked']);
  });

  it('takes the secret the device registered at sign-in, and asks again when the Admiral does not know it', async () => {
    const fetchMock = admiral();
    vi.stubGlobal('fetch', fetchMock);
    configureClient({ askPassword: async (failure) => (failure ? 'right' : { elevationSecret: 'forgotten' }) });
    await createCredential({ name: 'CI' });
    expect(count(fetchMock, '/account/elevate')).toBe(2);
    clearElevation();
    configureClient({ askPassword: async () => ({ elevationSecret: 'registered' }) });
    await createCredential({ name: 'CI' });
    expect(JSON.parse(String(fetchMock.mock.calls.filter(([url]) => url.endsWith('/account/elevate')).at(-1)![1].body))).toEqual({ ElevationSecret: 'registered' });
  });

  it('forgets the elevation when the session changes', async () => {
    const fetchMock = admiral();
    vi.stubGlobal('fetch', fetchMock);
    configureClient({ askPassword: async () => 'right' });
    await createCredential({ name: 'CI' });
    setAuthToken('session-2');
    await listCredentials().catch(() => undefined);
    const afterChange = fetchMock.mock.calls.filter(([, init]) => headersOf(['', init])['X-Token'] === 'session-2');
    expect(headersOf(afterChange[0])[ELEVATION_HEADER]).toBeUndefined();
  });

  it('never asks for PersonOnly, and shows the host words for it', async () => {
    vi.stubGlobal('fetch', vi.fn(async () => refused('PersonOnly')));
    const ask = vi.fn(async () => 'right');
    configureClient({ askPassword: ask, refusalMessage: (code) => (code === 'PersonOnly' ? 'Sign in first.' : null) });
    const error = await createCredential({ name: 'CI' }).catch((err: unknown) => err);
    expect(error).toBeInstanceOf(ApiError);
    expect((error as ApiError).message).toBe('Sign in first.');
    expect(ask).not.toHaveBeenCalled();
  });

  it('asks for the password when a Needs You answer or an approval runs a command on a host, and sends the answer again', async () => {
    const fetchMock = admiral();
    vi.stubGlobal('fetch', fetchMock);
    const ask = vi.fn(async () => 'right');
    configureClient({ askPassword: ask });
    await expect(answerInboxItem('aap_1', { option: 'approve' })).resolves.toMatchObject({ id: 'crd_1' });
    expect(count(fetchMock, '/inbox/aap_1/answer')).toBe(2);
    clearElevation();
    await approveProposal('ath_1', 'aap_2');
    expect(count(fetchMock, '/proposals/aap_2/approve')).toBe(2);
    expect(ask).toHaveBeenCalledTimes(2);
  });

  it('sends the basis the person read with an answer, so an approval runs only what was shown', async () => {
    const fetchMock = vi.fn(async (_url: string, _init?: RequestInit) => json(200, { Id: 'aap_1' }));
    vi.stubGlobal('fetch', fetchMock);
    await answerInboxItem('aap_1', { option: 'approve', argumentsBasis: '0A1B2C3D4E5F6071', seenUtc: '2026-12-22T10:00:00Z' });
    await approveProposal('ath_1', 'aap_2', null, '0A1B2C3D4E5F6071');
    const bodies = fetchMock.mock.calls.map(([, init]) => JSON.parse(String(init?.body)));
    expect(bodies[0]).toEqual({ Option: 'approve', SeenUtc: '2026-12-22T10:00:00Z', ArgumentsBasis: '0A1B2C3D4E5F6071' });
    expect(bodies[1]).toEqual({ ArgumentsBasis: '0A1B2C3D4E5F6071' });
  });

  it('elevates for a request the host sends itself, and returns the refusal unread when the person gives up', async () => {
    const fetchMock = admiral();
    vi.stubGlobal('fetch', fetchMock);
    const send = (headers: Record<string, string>) => fetch('/api/v1/credentials', { method: 'POST', headers });
    configureClient({ askPassword: async () => null });
    const given = await sendElevated(send);
    expect(given.status).toBe(403);
    expect(await given.json()).toMatchObject({ Data: { Code: 'ElevationRequired' } });
    configureClient({ askPassword: async () => 'right' });
    expect((await sendElevated(send)).status).toBe(201);
  });
});
