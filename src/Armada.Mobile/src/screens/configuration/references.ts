import { listPipelines, listWorkflowProfiles } from 'armada-ai-client';
import { listAll } from 'armada-ai-client/paging';
import type { Pipeline, WorkflowProfile } from 'armada-ai-client/types/models';
import { useFleets, useReference, useVessels } from '../../resource/lookups';

/** Reference lists the project profile forms pick from (fleets, vessels, pipelines, workflow profiles). */
export function useProjectReferences() {
  const fleets = useFleets();
  const vessels = useVessels();
  const pipelines = useReference<Pipeline>(() => listAll(listPipelines));
  const workflowProfiles = useReference<WorkflowProfile>(() => listAll(listWorkflowProfiles));
  return { fleets, vessels, pipelines, workflowProfiles };
}
