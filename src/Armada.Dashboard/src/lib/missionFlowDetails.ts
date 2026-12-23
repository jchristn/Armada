import type { Mission, MissionFlow, MissionFlowRun, MissionFlowStage, MissionPlaybookSnapshot, StageSubmission } from 'armada-ai-client/types/models';
import type { HandoffArtifact, HandoffFinding, StageCheckResult } from 'armada-ai-client/types/operator';
import { upstreamStage } from './missionFlow';
import { submissionFindings, submissionHeadline } from './reliability';

/** A finding as a step's details list it, from a submission or a handoff. */
export type FlowFinding = Pick<HandoffFinding, 'file' | 'line' | 'summary' | 'requiredFix'> & { severity: string };

/** What the details of one run are read from. Each is null until it has been read. */
export interface FlowRunSources {
  mission: Mission | null;
  submissions: readonly StageSubmission[] | null;
  /** This stage's handoff rows, newest first. */
  handoffs: readonly HandoffArtifact[] | null;
  /** The handoff rows of the stage it received from, newest first. */
  received: readonly HandoffArtifact[] | null;
}

/** What one run was given, made and ended with, for the dashboard's step dialog and the phone's step sheet. */
export interface FlowRunDetails {
  upstream: MissionFlowStage | null;
  /** The last run of its stage: only it may claim what the stage as a whole handed over. */
  isLast: boolean;
  brief: string | null;
  playbooks: readonly MissionPlaybookSnapshot[];
  handoff: HandoffArtifact | null;
  upstreamHandoff: HandoffArtifact | null;
  submission: StageSubmission | null;
  /** The run summary as the employee wrote it (markdown). */
  summary: string | null;
  commit: string | null;
  findings: FlowFinding[];
  verdict: string | null;
  reason: string | null;
  checks: readonly StageCheckResult[];
}

/** The details of one run of a stage, from what has been read so far. */
export function flowRunDetails(flow: MissionFlow, stage: MissionFlowStage, run: MissionFlowRun, sources: FlowRunSources): FlowRunDetails {
  const upstream = upstreamStage(flow, stage);
  const isLast = run === stage.runs[stage.runs.length - 1] || stage.runs.length === 0;
  // Rows come newest first: the newest of this run.
  const handoff = sources.handoffs?.find((row) => row.attempt === run.attempt) ?? null;
  const upstreamHandoff = sources.received?.[0] ?? null;
  // A submission does not say its run, so only the last run may claim the newest one.
  const submission = isLast ? sources.submissions?.[0] ?? null : null;
  const headline = submission ? submissionHeadline(submission) : null;
  const fromSubmission = submission ? submissionFindings(submission) : [];
  const findings: FlowFinding[] = fromSubmission.length > 0
    ? fromSubmission.map((finding) => ({ file: finding.file, line: finding.line, severity: finding.severity, summary: finding.scenario, requiredFix: finding.requiredFix }))
    : handoff?.findings ?? [];
  return {
    upstream,
    isLast,
    brief: sources.mission?.description ?? null,
    playbooks: sources.mission?.playbookSnapshots ?? [],
    handoff,
    upstreamHandoff,
    submission,
    summary: headline?.summary || (isLast ? stage.submissionSummary : null) || null,
    commit: (isLast ? stage.commitHash : handoff?.commitHash) ?? null,
    findings,
    verdict: run.verdict ?? (isLast ? stage.verdict : null) ?? null,
    reason: run.failureReason ?? (isLast ? stage.failureReason : null) ?? null,
    checks: handoff?.checkResults ?? [],
  };
}

/** Whether a finding stops the work. */
export const isBlockingFlowFinding = (finding: FlowFinding): boolean => finding.severity.toLowerCase() === 'blocking';

/** Catalog keys of a check's outcome. */
export const FLOW_CHECK_TEXT: Record<StageCheckResult['status'], string> = { Passed: 'Passed', Failed: 'Failed', Skipped: 'Skipped', CouldNotRun: 'Could not run' };
