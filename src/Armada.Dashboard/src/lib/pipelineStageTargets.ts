/**
 * Pure logic of pipeline stage editing with captain targets (1.6.0): the stage form a stage opens as, and the stages
 * payload a pipeline update sends. A stage without a target sends `captainTarget: null`, which keeps 1.5.0 routing.
 */
import type { CaptainTarget, Duty, Employee, PipelineStage } from 'armada-ai-client/types/models';
import { emptyStageTimeForm, stageTimeFormError, stageTimeFormFrom, stageTimePayload, type StageTimeForm } from './stageTime';

export interface StageForm {
  employeeName: string;
  /** Id of the employee; it wins over the name on the server, so it changes with the name. */
  employeeId: string | null;
  /** null is the employee's default duty. */
  duty: Duty | null;
  isOptional: boolean;
  description: string;
  requiresReview: boolean;
  reviewDenyAction: 'RetryStage' | 'FailPipeline';
  captainTarget: CaptainTarget | null;
  /** Stage time settings (1.7.0); blank fields inherit. A form without it sends none, so the stage inherits. */
  stageTime?: StageTimeForm;
}

export function stageFormFromStage(stage: PipelineStage): StageForm {
  return {
    employeeName: stage.employeeName,
    employeeId: stage.employeeId ?? null,
    duty: stage.duty ?? null,
    isOptional: stage.isOptional,
    description: stage.description ?? '',
    requiresReview: stage.requiresReview,
    reviewDenyAction: stage.reviewDenyAction,
    captainTarget: stage.captainTarget ?? null,
    stageTime: stageTimeFormFrom(stage),
  };
}

export function emptyStageForm(): StageForm {
  return { employeeName: '', employeeId: null, duty: null, isOptional: false, description: '', requiresReview: false, reviewDenyAction: 'RetryStage', captainTarget: null, stageTime: emptyStageTimeForm() };
}

/** The stages of a pipeline update: unnamed stages dropped, renumbered from 1, each with its target or null. */
export function buildPipelineStagesPayload(stages: StageForm[]) {
  return stages
    .filter((s) => s.employeeName.trim() !== '')
    .map((s, i) => ({
      employeeName: s.employeeName.trim(),
      employeeId: s.employeeId ?? null,
      duty: s.duty ?? null,
      isOptional: s.isOptional,
      description: s.description || null,
      requiresReview: s.requiresReview,
      reviewDenyAction: s.reviewDenyAction,
      order: i + 1,
      captainTarget: s.captainTarget ?? null,
      ...(s.stageTime ? stageTimePayload(s.stageTime) : {}),
    }));
}

/** The stage with another employee. A duty belongs to its employee, so the stage goes back to the default one. */
export function withStageEmployee<T extends Pick<StageForm, 'employeeName' | 'employeeId' | 'duty'>>(stage: T, name: string, employee: Pick<Employee, 'id'> | null): T {
  return { ...stage, employeeName: name, employeeId: employee?.id ?? null, duty: null };
}

/** Why the stages cannot be saved (English, translate with t()), with the 1-based stage number, or null. */
export function pipelineStagesError(stages: StageForm[]): { index: number; message: string } | null {
  for (let i = 0; i < stages.length; i++) {
    const stageTime = stages[i].stageTime;
    const message = stageTime ? stageTimeFormError(stageTime) : null;
    if (message) return { index: i + 1, message };
  }
  return null;
}

/** The stages of a saved pipeline with one stage's target replaced (the table's Edit target action). */
export function stagesWithTarget(stages: PipelineStage[], stageId: string, target: CaptainTarget | null) {
  const forms = stages.slice().sort((a, b) => a.order - b.order).map((s) => (s.id === stageId ? { ...stageFormFromStage(s), captainTarget: target } : stageFormFromStage(s)));
  return buildPipelineStagesPayload(forms);
}
