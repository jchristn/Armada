import type { TenantEntitlements, TenantUsage } from '../api/types';
import { formatNumber } from '../lib/format';

interface UsageRowsProps {
  usage: TenantUsage | null | undefined;
  entitlements: TenantEntitlements | null | undefined;
}

function against(used: number | null | undefined, limit: number | null | undefined, per: string): string {
  const count = used === null || used === undefined ? 'Not known' : formatNumber(used);
  return limit === null || limit === undefined ? `${count} (no limit)` : `${count} (limit ${formatNumber(limit)} ${per})`;
}

/** Rows of a details list for work whose limit is a rate: the count of the last 30 days, and the rate beside it. */
export function UsageRows({ usage, entitlements }: UsageRowsProps) {
  return (
    <>
      <dt>Wakes, last 30 days</dt><dd>{against(usage?.WakesInRange, entitlements?.MaxWakesPerDay, 'a day')}</dd>
      <dt>Tasks with other agents (A2A), last 30 days</dt><dd>{against(usage?.A2ATasksInRange, entitlements?.MaxPeerTasksPerHour, 'an hour from each peer')}</dd>
    </>
  );
}
