import { afterEach, describe, expect, it, vi } from 'vitest';
import { createFleet, listFleets, NetworkError } from './client.ts';

const ok = () => new Response(JSON.stringify({ Id: 'flt_1', Objects: [] }), { status: 201, headers: { 'Content-Type': 'application/json' } });
const keyOf = (call: unknown[]) => ((call[1] as RequestInit).headers as Record<string, string>)['Idempotency-Key'];

describe('idempotency keys', () => {
  afterEach(() => {
    vi.unstubAllGlobals();
  });

  it('sends a creating call again with the same key after a lost connection', async () => {
    const fetchMock = vi.fn().mockRejectedValueOnce(new TypeError('connection lost')).mockImplementation(async () => ok());
    vi.stubGlobal('fetch', fetchMock);
    await createFleet({ name: 'Web' });
    expect(fetchMock).toHaveBeenCalledTimes(2);
    expect(keyOf(fetchMock.mock.calls[0])).toMatch(/^[0-9a-f-]{32,36}$/);
    expect(keyOf(fetchMock.mock.calls[1])).toBe(keyOf(fetchMock.mock.calls[0]));
  });

  it('gives each call its own key', async () => {
    const fetchMock = vi.fn().mockImplementation(async () => ok());
    vi.stubGlobal('fetch', fetchMock);
    await createFleet({ name: 'Web' });
    await createFleet({ name: 'Web' });
    expect(keyOf(fetchMock.mock.calls[1])).not.toBe(keyOf(fetchMock.mock.calls[0]));
  });

  it('sends no key with a page and does not repeat it', async () => {
    const fetchMock = vi.fn().mockRejectedValue(new TypeError('connection lost'));
    vi.stubGlobal('fetch', fetchMock);
    await expect(listFleets()).rejects.toBeInstanceOf(NetworkError);
    expect(fetchMock).toHaveBeenCalledTimes(1);
    expect(keyOf(fetchMock.mock.calls[0])).toBeUndefined();
  });
});
