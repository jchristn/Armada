import { humanize } from '../lib/format';

const TONES: Record<string, string> = {
  Active: 'good', Trialing: 'good', Completed: 'good', Paid: 'good', paid: 'good', Open: 'info',
  PastDue: 'warn', Unpaid: 'bad', Canceled: 'muted', Suspended: 'bad', PendingDeletion: 'bad', Deleted: 'muted',
  Pending: 'muted', Running: 'info', Failed: 'bad', Expired: 'muted', WaitingOnCustomer: 'warn',
  WaitingOnSupport: 'info', Closed: 'muted', Inactive: 'muted', Accepted: 'good', Revoked: 'muted',
};

export function StatusTag({ value }: { value: string | null | undefined }) {
  if (!value) return null;
  return <span className={`tag tag-${TONES[value] ?? 'muted'}`}>{humanize(value)}</span>;
}
