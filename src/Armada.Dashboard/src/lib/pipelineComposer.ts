import type { Employee, JudgeStrengthPolicy, Pipeline, PipelineComposeRequest, PipelineCompositionRule } from 'armada-ai-client/types/models';
import { buildPipelineStagesPayload, emptyStageForm, stageFormFromStage, type StageForm } from './pipelineStageTargets';

// A pipeline put together for one piece of work. The server's composition policy says what is wrong with it; these are its
// rules in words a person can act on. Shared by the clients. Pure; every string is an English catalog key.

export const COMPOSITION_RULE_TEXT: Record<PipelineCompositionRule, string> = {
  Empty: 'Add at least one step.',
  TooManyStages: 'A pipeline has at most 12 steps. Remove some.',
  NoVerifierBeforeLanding: 'Nobody checks this work before it lands. Add a step with the duty Judge after it, done by somebody else.',
  VerifierNotIndependent: 'This step checks work that the same employee did. Choose another employee.',
  DutyRepeats: 'This duty was done in an earlier step already, and nothing in between gives it new work.',
  DutyUnreachable: 'No employee that works now can do this step. Choose another employee or duty.',
  DutyNotAStage: 'This duty is not done in a pipeline. Choose another one.',
};

/** A step while it is edited; `key` stays the same when steps move. */
export type ComposerStage = StageForm & { key: string };

let nextKey = 0;
/** A new step for an employee. */
export function composerStage(employee?: Pick<Employee, 'id' | 'name'> | null): ComposerStage {
  nextKey += 1;
  return { ...emptyStageForm(), key: `s${nextKey}`, employeeName: employee?.name ?? '', employeeId: employee?.id ?? null };
}

/** The steps of an existing pipeline, to start from. */
export function composerStagesFrom(pipeline: Pick<Pipeline, 'stages'>): ComposerStage[] {
  return [...pipeline.stages].sort((a, b) => a.order - b.order).map((stage) => ({ ...composerStage(), ...stageFormFromStage(stage) }));
}

/** The steps with one moved up (-1) or down (1). */
export function moveStage(stages: readonly ComposerStage[], index: number, by: -1 | 1): ComposerStage[] {
  const next = [...stages];
  const to = index + by;
  if (to < 0 || to >= next.length) return next;
  [next[index], next[to]] = [next[to], next[index]];
  return next;
}

/** What the server checks and stores. Steps with no employee yet are left out. */
export function composeRequest(stages: readonly ComposerStage[], description: string, judgeStrength: JudgeStrengthPolicy): PipelineComposeRequest {
  return { stages: buildPipelineStagesPayload([...stages]), description: description.trim() || null, judgeStrength };
}

/** The position on screen of a step the server names: it counts only the steps that have an employee. */
export function stageIndexOf(stages: readonly ComposerStage[], stageOrder: number | null): number | null {
  if (stageOrder == null) return null;
  let order = 0;
  for (let index = 0; index < stages.length; index++) {
    if (stages[index].employeeName.trim()) order += 1;
    if (order === stageOrder && stages[index].employeeName.trim()) return index;
  }
  return null;
}
