import { pageOf } from '../test/asPage';
import { lookupAllTenants, TENANT_LOOKUP_PAGE_SIZE } from './tenantLookup';
import type { PageParams, TenantLookupResult } from 'armada-ai-client/types/models';

describe('lookupAllTenants', () => {
  it('reads every page until no token is left instead of trusting the first page', async () => {
    const pages: TenantLookupResult[] = [
      { tenants: [{ id: 'ten_a', name: 'Alpha' }], continuationToken: 'page_2', totalRecords: 3 },
      { tenants: [{ id: 'ten_b', name: 'Bravo' }], continuationToken: 'page_3', totalRecords: 3 },
      { tenants: [{ id: 'ten_c', name: 'Charlie' }], totalRecords: 3 },
    ];
    const lookup = vi.fn(async (_email: string, page: PageParams) => pages[pageOf(page) - 1]);
    const tenants = await lookupAllTenants('me@x.com', lookup);
    expect(tenants.map(t => t.id)).toEqual(['ten_a', 'ten_b', 'ten_c']);
    expect(lookup).toHaveBeenCalledTimes(3);
    expect(lookup).toHaveBeenNthCalledWith(1, 'me@x.com', { maxResults: TENANT_LOOKUP_PAGE_SIZE });
  });

  it('stops on an empty page', async () => {
    const lookup = vi.fn(async () => ({ tenants: [], totalRecords: 0 }));
    expect(await lookupAllTenants('nobody@x.com', lookup)).toEqual([]);
    expect(lookup).toHaveBeenCalledTimes(1);
  });
});
