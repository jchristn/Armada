import type { PortalConfig, SessionInfo } from '../api/types';

export interface BannerLink {
  to: string;
  label: string;
}

export interface AccountBannerInfo {
  kind: 'suspended' | 'pendingDeletion' | 'pastDue' | 'reopened';
  tone: 'error' | 'warning';
  title: string;
  detail: string | null;
  links: BannerLink[];
}

/** Which account banner to show, if any. Suspension and deletion outrank a past-due payment. */
export function accountBanner(session: SessionInfo | null, config: PortalConfig | null): AccountBannerInfo | null {
  if (!session?.SignedIn || session.IsStaff) return null;
  const isAdmin = Boolean(session.IsTenantAdmin);
  const billing = Boolean(config?.BillingEnabled);

  if (session.AccountState === 'PendingDeletion') {
    return {
      kind: 'pendingDeletion',
      tone: 'error',
      title: 'This account is scheduled for deletion.',
      detail: isAdmin
        ? 'You can cancel the deletion until the purge date.'
        : 'Ask a tenant admin to cancel it before the purge date.',
      links: isAdmin ? [{ to: '/data', label: 'Cancel deletion' }] : [],
    };
  }

  if (session.AccountState === 'Suspended') {
    const links: BannerLink[] = [{ to: '/subscription', label: 'Subscription' }];
    if (isAdmin && billing) links.push({ to: '/billing/payment-methods', label: 'Payment methods' });
    return {
      kind: 'suspended',
      tone: 'error',
      title: 'Your account is suspended.',
      detail: session.StateReason
        ? `Reason: ${session.StateReason}`
        : (isAdmin ? 'Check the subscription and payment method to restore access.' : 'Ask a tenant admin to restore access.'),
      links,
    };
  }

  // The session was opened while the account was closed and stays limited: only a new sign-in opens every page.
  if (session.Restricted) {
    return { kind: 'reopened', tone: 'warning', title: 'Your account is active again.', detail: 'Sign in again to open every page.', links: [] };
  }

  if (session.SubscriptionStatus === 'PastDue' || session.SubscriptionStatus === 'Unpaid') {
    return {
      kind: 'pastDue',
      tone: 'warning',
      title: 'Your payment is past due.',
      detail: isAdmin ? 'Update the payment method to keep the account active.' : 'Ask a tenant admin to update the payment method.',
      links: isAdmin && billing
        ? [{ to: '/billing/payment-methods', label: 'Update payment method' }]
        : [{ to: '/subscription', label: 'Subscription' }],
    };
  }

  return null;
}
