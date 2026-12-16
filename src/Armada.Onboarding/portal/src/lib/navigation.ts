import type { PortalConfig, SessionInfo } from '../api/types';

export interface NavItem {
  to: string;
  label: string;
  section: 'Account' | 'Tenant' | 'Billing' | 'Help' | 'Staff';
  /** Shown only to tenant admins. */
  adminOnly?: boolean;
  /** Hidden while the session is restricted (the service answers 403). */
  hiddenWhenRestricted?: boolean;
  /** Hidden when billing is not enabled. */
  billingOnly?: boolean;
}

export const USER_NAV: NavItem[] = [
  { to: '/getting-started', label: 'Getting started', section: 'Account' },
  { to: '/downloads', label: 'Downloads', section: 'Account' },
  { to: '/account', label: 'Account', section: 'Account' },
  { to: '/credentials', label: 'Credentials', section: 'Account', hiddenWhenRestricted: true },
  { to: '/users', label: 'Users', section: 'Tenant', adminOnly: true, hiddenWhenRestricted: true },
  { to: '/subscription', label: 'Subscription', section: 'Tenant' },
  { to: '/data', label: 'Data', section: 'Tenant', adminOnly: true },
  { to: '/billing/payment-methods', label: 'Payment methods', section: 'Billing', adminOnly: true, billingOnly: true },
  { to: '/billing/history', label: 'Billing history', section: 'Billing', adminOnly: true, billingOnly: true },
  { to: '/billing/details', label: 'Billing details', section: 'Billing', adminOnly: true, billingOnly: true },
  { to: '/support', label: 'Support', section: 'Help' },
];

export const STAFF_NAV: NavItem[] = [
  { to: '/staff/codes', label: 'Sign-up codes', section: 'Staff' },
  { to: '/staff/accounts', label: 'Accounts', section: 'Staff' },
  { to: '/staff/support', label: 'Support queue', section: 'Staff' },
  { to: '/staff/audit', label: 'Audit log', section: 'Staff' },
  { to: '/downloads', label: 'Downloads', section: 'Staff' },
];

/** The navigation items this session may use. */
export function navItemsFor(session: SessionInfo | null, config: PortalConfig | null): NavItem[] {
  if (!session?.SignedIn) return [];
  if (session.IsStaff) return STAFF_NAV;
  const isAdmin = Boolean(session.IsTenantAdmin);
  const restricted = Boolean(session.Restricted);
  const billing = Boolean(config?.BillingEnabled);
  return USER_NAV.filter((item) =>
    (!item.adminOnly || isAdmin)
    && (!item.hiddenWhenRestricted || !restricted)
    && (!item.billingOnly || billing));
}
