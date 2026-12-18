import type { EmployeeRevision, EmployeeRevisionOrigin } from 'armada-ai-client/types/models';

/** Who or what wrote a revision (English, translate with t()). */
export const REVISION_ORIGIN_TEXT: Record<EmployeeRevisionOrigin, string> = {
  Person: 'A person',
  PersonDirected: 'An agent, directed by a person',
  SelfInitiated: 'An employee, on its own',
  Manifest: 'A manifest',
  Upgrade: 'Armada (installation or upgrade)',
};

/** What each revision state means (English, translate with t()). */
export const REVISION_STATE_TEXT: Record<EmployeeRevision['state'], string> = {
  Draft: 'Written but never in use.',
  Trial: 'In use for part of the work, to compare it with the active one.',
  Active: 'The definition in use now.',
  Superseded: 'In use until a later revision replaced it.',
  RolledBack: 'In use until somebody went back to an earlier definition.',
};
