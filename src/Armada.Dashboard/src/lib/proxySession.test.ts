const api = vi.hoisted(() => ({ getProxySessionContext: vi.fn(() => Promise.resolve({ selectedInstanceId: 'ins_1' })) }));
vi.mock('armada-ai-client', () => api);

import { readProxySessionContext, servedByProxy } from './proxySession';

describe('the proxy session of the page', () => {
  afterEach(() => { document.head.querySelectorAll('meta[name="armada-proxy"]').forEach((meta) => meta.remove()); vi.clearAllMocks(); });

  it('is not asked for on a page an Admiral served, so no request answers 404', async () => {
    expect(servedByProxy()).toBe(false);
    await expect(readProxySessionContext()).resolves.toBeNull();
    expect(api.getProxySessionContext).not.toHaveBeenCalled();
  });

  it('is read on a page the remote-access Proxy marked', async () => {
    const meta = document.createElement('meta');
    meta.name = 'armada-proxy';
    meta.content = '1';
    document.head.appendChild(meta);
    expect(servedByProxy()).toBe(true);
    await expect(readProxySessionContext()).resolves.toEqual({ selectedInstanceId: 'ins_1' });
    expect(api.getProxySessionContext).toHaveBeenCalledTimes(1);
  });
});
