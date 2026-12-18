import { listDeployments, listEnvironments, listReleases, listWorkflowProfiles } from 'armada-ai-client';
import { listAll } from 'armada-ai-client/paging';
import type { Deployment, DeploymentEnvironment, Release, WorkflowProfile } from 'armada-ai-client/types/models';
import { useReference } from '../../resource/lookups';

/** Reference lists the delivery screens use for pickers and names, read to the end. */
export function useWorkflowProfiles(): WorkflowProfile[] {
  return useReference<WorkflowProfile>(() => listAll(listWorkflowProfiles));
}

export function useEnvironments(): DeploymentEnvironment[] {
  return useReference<DeploymentEnvironment>(() => listAll(listEnvironments));
}

export function useReleases(): Release[] {
  return useReference<Release>(() => listAll(listReleases));
}

export function useDeployments(): Deployment[] {
  return useReference<Deployment>(() => listAll(listDeployments), ['deployment.']);
}
