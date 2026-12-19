import type { WorkflowProfile } from 'armada-ai-client/types/models';

/** Default profiles that share a scope: the one Armada uses, and the others, which it passes over. */
export interface DuplicateDefaults {
  used: WorkflowProfile;
  others: WorkflowProfile[];
}

/**
 * Pure: the scopes with more than one active default, which an older Armada could store. The one in use is the one the
 * server chooses: the most recently updated. Saving it as the default makes the server clear the others.
 */
export function duplicateDefaults(profiles: WorkflowProfile[]): DuplicateDefaults[] {
  const scopes = new Map<string, WorkflowProfile[]>();
  for (const profile of profiles) {
    if (!profile.isDefault || !profile.active) continue;
    const key = [profile.tenantId, profile.scope, profile.scope === 'Fleet' ? profile.fleetId : profile.scope === 'Vessel' ? profile.vesselId : ''].join('|');
    scopes.set(key, [...(scopes.get(key) ?? []), profile]);
  }
  return [...scopes.values()].filter((same) => same.length > 1).map((same) => {
    const [used, ...others] = [...same].sort((a, b) => Date.parse(b.lastUpdateUtc) - Date.parse(a.lastUpdateUtc) || (a.id < b.id ? -1 : 1));
    return { used, others };
  });
}
