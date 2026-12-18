import { readPages, type PageParams } from 'armada-ai-client/paging';
import type { TenantListEntry, TenantLookupResult } from 'armada-ai-client/types/models';

/** Page size the login tenant pickers read with (POST /api/v1/tenants/lookup allows 1 to 1000). */
export const TENANT_LOOKUP_PAGE_SIZE = 100;

export type TenantLookupPage = (email: string, page: PageParams) => Promise<TenantLookupResult>;

/**
 * Every tenant where the email exists, read one bounded page at a time. The login pickers need the whole list, so
 * they follow the continuation tokens to the end instead of trusting the first page.
 */
export async function lookupAllTenants(email: string, lookup: TenantLookupPage): Promise<TenantListEntry[]> {
  const pages = await readPages((page) => lookup(email, page), { maxResults: TENANT_LOOKUP_PAGE_SIZE });
  return pages.flatMap((page) => page?.tenants ?? []);
}
