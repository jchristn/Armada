import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { apiErrorCode, ApiError, configureClient, ContractMismatchError, downloadBackup, getCaptainSelection, getHealth, isApiStatus, listFleets, RequestCancelledError, resetContractCheck } from './client.ts';
import { compareContract, CONTRACT_HEADER, CONTRACT_VERSION } from '../contract.ts';

const HEALTH = '/api/v1/status/health';

interface Reply { status?: number; body: unknown }

/** Answers the health route with `health` and every other route with `other`, and records the requests. */
function admiral(health: () => Reply | Promise<Reply>, other: Reply = { body: { Objects: [], TotalRecords: 0 } }) {
  const requests: Array<{ path: string; headers: Record<string, string> }> = [];
  vi.stubGlobal('fetch', vi.fn(async (url: string, init?: RequestInit) => {
    if (init?.signal?.aborted) throw Object.assign(new Error('aborted'), { name: 'AbortError' });
    const path = url.replace('https://a.example', '').replace('https://b.example', '');
    requests.push({ path, headers: init?.headers as Record<string, string> });
    const reply = path === HEALTH ? await health() : other;
    return new Response(JSON.stringify(reply.body), { status: reply.status ?? 200, headers: { 'Content-Type': 'application/json' } });
  }));
  return requests;
}

const healthy = (ContractVersion?: string, Version = '9.9.9') => () => ({ body: { Status: 'healthy', Version, ...(ContractVersion ? { ContractVersion } : {}) } });
const healthReads = (requests: Array<{ path: string }>) => requests.filter((r) => r.path === HEALTH).length;

beforeEach(() => {
  configureClient({ baseUrl: 'https://a.example', checkContract: true, headers: null });
  resetContractCheck();
});
afterEach(() => {
  configureClient({ baseUrl: '', checkContract: false, headers: null });
  vi.unstubAllGlobals();
});

describe('compareContract', () => {
  it('accepts every minor of the same major and names the side to update otherwise', () => {
    expect(compareContract('2.0')).toBeNull();
    expect(compareContract('2.7')).toBeNull();
    expect(compareContract('1.0', '1.8.0')).toMatchObject({ side: 'admiral', serverContract: '1.0', serverVersion: '1.8.0', message: expect.stringContaining('Update the Admiral.') });
    expect(compareContract('3.1')).toMatchObject({ side: 'client', message: expect.stringContaining('Update this client.') });
    expect(compareContract(null)).toMatchObject({ side: 'admiral', serverContract: null });
    expect(compareContract('2x')).toMatchObject({ side: 'unknown' });
  });
});

describe('the contract check on first use', () => {
  it('reads the Admiral contract once before the first call, and sends the contract on every request', async () => {
    const requests = admiral(healthy('2.0'));
    configureClient({ headers: { [CONTRACT_HEADER]: '1.0', 'X-Extra': 'kept' } });
    await Promise.all([listFleets(), listFleets()]);
    await listFleets();
    expect(requests.map((r) => r.path === HEALTH)).toEqual([true, false, false, false]);
    for (const request of requests) expect(request.headers).toMatchObject({ [CONTRACT_HEADER]: CONTRACT_VERSION, 'X-Extra': 'kept' });
  });

  it.each([['1.0', 'admiral'], [undefined, 'admiral'], ['3.0', 'client']])('refuses contract %s before the call is sent (update the %s)', async (contract, side) => {
    const requests = admiral(healthy(contract));
    const error = await listFleets().catch((err: unknown) => err);
    expect(error).toBeInstanceOf(ContractMismatchError);
    expect(error).toBeInstanceOf(ApiError);
    expect(error).toMatchObject({ side, status: 0, clientContract: CONTRACT_VERSION, serverContract: contract ?? null, serverVersion: '9.9.9' });
    expect(apiErrorCode(error)).toBe('ContractMismatch');
    await expect(downloadBackup()).rejects.toBeInstanceOf(ContractMismatchError);
    expect(requests.map((r) => r.path)).toEqual([HEALTH, HEALTH]);
  });

  it('checks again after a mismatch, so an updated Admiral works without a restart', async () => {
    let contract = '1.0';
    admiral(() => healthy(contract)());
    await expect(listFleets()).rejects.toBeInstanceOf(ContractMismatchError);
    contract = '2.0';
    await expect(listFleets()).resolves.toBeDefined();
  });

  it('checks each server, and forgets an answer that arrives after the server changed', async () => {
    let release: (reply: Reply) => void = () => {};
    const requests = admiral(() => new Promise<Reply>((resolve) => { release = resolve; }));
    const first = listFleets().catch(() => undefined);
    configureClient({ baseUrl: 'https://b.example' });
    release(healthy('2.0')());
    await first;
    const second = listFleets();
    expect(healthReads(requests)).toBe(2);
    release(healthy('2.0')());
    await second;
  });

  it('takes a health read by the host as the check, and leaves its answer to the host', async () => {
    const requests = admiral(healthy('2.0'));
    await getHealth();
    await listFleets();
    expect(healthReads(requests)).toBe(1);
    resetContractCheck();
    admiral(healthy('1.0'));
    await expect(getHealth()).resolves.toMatchObject({ contractVersion: '1.0' });
    await expect(listFleets()).rejects.toBeInstanceOf(ContractMismatchError);
  });

  it('does not call an unreadable health a mismatch: the call itself reports what is wrong', async () => {
    const requests = admiral(() => ({ status: 401, body: {} }), { status: 404, body: { Message: 'no such route' } });
    const error = await listFleets().catch((err: unknown) => err);
    expect(isApiStatus(error, 404)).toBe(true);
    await listFleets().catch(() => undefined);
    expect(healthReads(requests)).toBe(2);
  });

  it('lets a cancelled caller go without ending the check for the others', async () => {
    let release: (reply: Reply) => void = () => {};
    const requests = admiral(() => new Promise<Reply>((resolve) => { release = resolve; }));
    const stop = new AbortController();
    const cancelled = getCaptainSelection('msn_1', stop.signal).catch((err: unknown) => err);
    const waiting = listFleets();
    stop.abort();
    expect(await cancelled).toBeInstanceOf(RequestCancelledError);
    release(healthy('2.0')());
    await waiting;
    expect(healthReads(requests)).toBe(1);
  });

  it('turns an Admiral refusal into the same error, with the Admiral message', async () => {
    configureClient({ checkContract: false });
    admiral(healthy('3.0'), { status: 400, body: { Message: 'Update the client.', Data: { Code: 'ContractMismatch', ClientContract: '2.0', AdmiralContract: '3.0', Update: 'Client' } } });
    const error = await listFleets().catch((err: unknown) => err);
    expect(error).toBeInstanceOf(ContractMismatchError);
    expect(error).toMatchObject({ side: 'client', status: 400, message: 'Update the client.', serverContract: '3.0' });
  });
});

describe('mapResponse', () => {
  it('rewrites every JSON answer before the caller sees it, until it is cleared', async () => {
    admiral(healthy('2.0'), { body: { Objects: [{ Persona: 'Worker' }], TotalRecords: 1 } });
    configureClient({ mapResponse: (data) => JSON.parse(JSON.stringify(data).replace('"persona"', '"employeeName"')) as unknown });
    expect((await listFleets()).objects).toEqual([{ employeeName: 'Worker' }]);
    configureClient({ mapResponse: null });
    expect((await listFleets()).objects).toEqual([{ persona: 'Worker' }]);
  });
});

describe('mapRequest', () => {
  it('rewrites the path of every request until it is cleared', async () => {
    const requests = admiral(healthy('2.0'), { body: { Objects: [], TotalRecords: 0 } });
    configureClient({ mapRequest: (path, body) => ({ path: path.replace('maxResults', 'pageSize'), body }) });
    await listFleets({ maxResults: 5 });
    configureClient({ mapRequest: null });
    await listFleets({ maxResults: 5 });
    const lists = requests.filter((sent) => sent.path.includes('/fleets'));
    expect(lists.map((sent) => sent.path.split('?')[1])).toEqual(['pageSize=5', 'maxResults=5']);
  });
});
