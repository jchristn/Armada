import type { HostCommandActKind, StandingApprovalScope } from 'armada-ai-client/types/models';

/** What each kind of act lets the employees do without asking. The English text is the translation key. */
export const STANDING_ACT_TEXT: Record<HostCommandActKind, string> = {
  StoreCommand: 'Store commands to run later on your hosts',
  CheckCommand: 'Run checks with a command of their own',
  FleetActionCommand: 'Run fleet actions that run a command',
};

/** Whose proposals a standing approval answers. The English text is the translation key. */
export const STANDING_SCOPE_TEXT: Record<StandingApprovalScope, string> = {
  Tenant: 'Every employee',
  Team: 'An employee and its team',
  Employee: 'One employee',
};

/** The Settings tab where standing approvals are kept. */
export const STANDING_APPROVALS_PATH = '/server?tab=security&part=auto-approve';
