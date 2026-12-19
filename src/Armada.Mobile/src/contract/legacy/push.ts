import type { PushKind } from '../../push/payload';
import type { PushCategory } from '../../push/types';

/** Every category a 1.x Admiral sends, by its present name, with the name it has there. */
const CATEGORIES: Partial<Record<PushCategory, string>> = {
  Proposal: 'AskProposal',
  CliPermission: 'CliPermission',
  MissionReview: 'MissionReview',
  DeploymentApproval: 'DeploymentApproval',
  MissionFailed: 'MissionFailed',
  LandingFailed: 'LandingFailed',
  CaptainStalled: 'CaptainStalled',
  VoyageFinished: 'VoyageFinished',
  ModelAlert: 'ModelAlert',
  MissionTieredUp: 'MissionEscalated',
  RecoveryExhausted: 'RecoveryExhausted',
  RuntimeLogin: 'RuntimeLogin',
};

/** What a 1.x Admiral calls a kind of push that 2.0 renamed. */
export const LEGACY_PUSH_KINDS: Record<string, PushKind> = { escalated: 'tiered_up', ask_proposal: 'proposal' };

/** Pure: whether a 1.x Admiral sends this category. */
export function isLegacyCategory(category: PushCategory): boolean {
  return category in CATEGORIES;
}

/** Pure: the categories as a 1.x Admiral names them. It refuses the whole list for one name it does not know, so those go. */
export function legacyCategories(categories: readonly PushCategory[]): string[] {
  return categories.flatMap((category) => CATEGORIES[category] ?? []);
}

/** Pure: the present name of a category as a 1.x Admiral, or a registration stored by a 1.x app, has it. */
export function modernCategory(value: unknown): unknown {
  return (Object.keys(CATEGORIES) as PushCategory[]).find((category) => CATEGORIES[category] === value) ?? value;
}
