import type { PushCategory } from './types';

/** Settings label and description of each push category (English source strings for t()). */
export const CATEGORY_TEXT: Record<PushCategory, { label: string; description: string }> = {
  Proposal: { label: 'Employees that need an answer', description: 'An employee asks for approval or has a question, two employees disagree, or a limit stopped their work' },
  CliPermission: { label: 'CLI permission requests', description: 'A captain is asking to use a tool' },
  MissionReview: { label: 'Mission reviews', description: 'A mission is waiting for review' },
  DeploymentApproval: { label: 'Deployment approvals', description: 'A deployment is waiting for approval' },
  MissionFailed: { label: 'Failed missions', description: 'A mission failed' },
  LandingFailed: { label: 'Failed landings', description: 'A mission could not land' },
  CaptainStalled: { label: 'Stalled captains', description: 'A captain stopped making progress' },
  VoyageFinished: { label: 'Finished voyages', description: 'A voyage completed or failed' },
  ModelAlert: { label: 'Model alerts', description: 'A model scorecard threshold was crossed' },
  MissionTieredUp: { label: 'Tiered-up missions', description: 'A mission moved to a stronger captain on its tier-up ladder' },
  RecoveryExhausted: { label: 'Recovery exhausted', description: 'A failed mission used up its rescue attempts and needs you' },
  RuntimeLogin: { label: 'Runtime logins', description: 'A runtime login signed out, or its sign-in renewal keeps failing' },
  ReleaseApproval: { label: 'Release approvals', description: 'A release is waiting for its version number' },
  KeyExpiry: { label: 'Registry keys', description: 'The key of a registry expires soon or was refused' },
  ReleaseResult: { label: 'Releases', description: 'A release was published, failed, or stopped until you act' },
  Brief: { label: 'Executive briefs', description: 'An executive finished its brief for you' },
  WakeAttention: { label: 'Wakes that need a person', description: 'A standing order found something you must look at, or was paused' },
};
