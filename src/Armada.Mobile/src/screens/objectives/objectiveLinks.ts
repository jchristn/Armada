import type { Employee, Objective, Pipeline } from 'armada-ai-client/types/models';
import {
  buildObjectiveDispatchPrompt,
  buildObjectivePlanningPrompt,
  buildObjectiveReleaseNotes,
} from '@dashboard/lib/backlogUtils';
import { dispatchHref as dispatchLink } from '../operations/w24/dispatchLink';
import { conversationHref } from '../../navigation/hubLinks';
import type { PlanningConversationRequest } from '../../navigation/planningConversation';

/**
 * Where a backlog item leads: its canonical route, the planning conversation, and the prefilled Dispatch and Release
 * drafts the dashboard opens with router state. Mobile routes cannot carry state, so the same prefill travels as query
 * parameters in the receiving screens' formats (Dispatch: operations/w24/dispatchLink.ts).
 */

/** The canonical route of a backlog item (the dashboard links /backlog/:id; /objectives/:id shows the same page). */
export function backlogItemPath(id: string): string {
  return `/backlog/${encodeURIComponent(id)}`;
}

function withQuery(path: string, params: Record<string, string | null | undefined>): string {
  const parts = Object.entries(params)
    .filter((entry): entry is [string, string] => typeof entry[1] === 'string' && entry[1].length > 0)
    .map(([key, value]) => `${encodeURIComponent(key)}=${encodeURIComponent(value)}`);
  return parts.length > 0 ? `${path}?${parts.join('&')}` : path;
}

/** Plan This: a conversation about the item on its primary vessel, with a planning prompt as its draft. */
export function planningRequest(objective: Objective, vesselId: string): PlanningConversationRequest {
  return {
    title: `${objective.title} Planning`,
    vesselId,
    objectiveId: objective.id,
    prompt: buildObjectivePlanningPrompt(objective),
  };
}

/** Pure: who refines a backlog item: the first active employee that holds Specify, or null for the built-in executive. */
export function refiningEmployee(employees: readonly Employee[]): Employee | null {
  return employees.find((employee) => employee.status === 'Active' && employee.duties.includes('Specify')) ?? null;
}

/**
 * Refine: a conversation focused on the item with the employee that holds Specify (or the built-in executive), which
 * writes the summary, acceptance criteria, non-goals and rollout constraints through update_objective. The refinement
 * sessions of 1.x are gone (AG-3.17). The vessel is optional: without one the conversation reads no repository.
 */
export function refinementRequest(objective: Objective, vesselId: string | null, employeeId: string | null): PlanningConversationRequest {
  const lines = [`Backlog item ${objective.id}: ${objective.title}`];
  if (objective.description) lines.push('', objective.description);
  if (objective.refinementSummary) lines.push('', 'Refinement so far', objective.refinementSummary);
  lines.push('', 'Refine this backlog item with me. Ask what you need to know, then write its refinement summary, acceptance criteria, non-goals and rollout constraints with update_objective.');
  return { title: `${objective.title} Refinement`, vesselId, objectiveId: objective.id, employeeId, prompt: lines.join('\n') };
}

/** Open In Dispatch: dispatch prefilled from the item (prompt, pipeline, playbooks), in the Dispatch screen's link format. */
export function dispatchHref(objective: Objective, vesselId: string, pipelines: Pipeline[]): string {
  return dispatchLink('objective', {
    objectiveId: objective.id,
    vesselId,
    pipelineName: pipelines.find((pipeline) => pipeline.id === objective.suggestedPipelineId)?.name,
    selectedPlaybooks: objective.suggestedPlaybooks?.length ? objective.suggestedPlaybooks : undefined,
    prompt: buildObjectiveDispatchPrompt(objective),
    voyageTitle: objective.title,
  });
}

/** Draft Release: a new release prefilled from the item. */
export function releaseHref(objective: Objective, vesselId: string): string {
  return withQuery('/releases/new', {
    objectiveIds: objective.id,
    vesselId,
    title: `${objective.title} Release`,
    summary: objective.description,
    notes: buildObjectiveReleaseNotes(objective),
    status: 'Draft',
  });
}

/** The history timeline filtered to the item (the dashboard's /history?objectiveId=). */
export function historyHref(objective: Objective): string {
  return withQuery('/activity', { source: 'history', objectiveId: objective.id });
}

export interface LinkGroup {
  key: string;
  /** English label, translated by the caller. */
  label: string;
  ids: string[];
  href: (id: string) => string;
}

/** The Armada Links section: records that reference the item, each linking to its page. Empty groups are left out. */
export function armadaLinkGroups(objective: Objective): LinkGroup[] {
  const groups: LinkGroup[] = [
    { key: 'conversations', label: 'Conversations', ids: objective.conversationIds, href: (id) => conversationHref(id) },
    { key: 'voyages', label: 'Voyages', ids: objective.voyageIds, href: (id) => `/voyages/${encodeURIComponent(id)}` },
    { key: 'missions', label: 'Missions', ids: objective.missionIds, href: (id) => `/missions/${encodeURIComponent(id)}` },
    { key: 'checks', label: 'Checks', ids: objective.checkRunIds, href: (id) => `/checks/${encodeURIComponent(id)}` },
    { key: 'releases', label: 'Releases', ids: objective.releaseIds, href: (id) => `/releases/${encodeURIComponent(id)}` },
    { key: 'deployments', label: 'Deployments', ids: objective.deploymentIds, href: (id) => `/deployments/${encodeURIComponent(id)}` },
    { key: 'incidents', label: 'Incidents', ids: objective.incidentIds, href: (id) => `/incidents/${encodeURIComponent(id)}` },
  ];
  return groups.filter((group) => group.ids.length > 0);
}
