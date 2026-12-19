// Reliability surfaces (1.5.0): mission attempt history, structured stage submissions, the reliability summary per
// model and employee, acceptance gate reports, and battery runs. Field names follow the Admiral's camelCase JSON.

import type { CaptainTier, PageParams, PageReply } from './models.ts';

/** Outcome totals for one model and employee over the summary window. Rates are 0..1. */
export interface ReliabilitySummaryRow {
  model: string;
  employeeName: string;
  attempts: number;
  completed: number;
  failed: number;
  relaunched: number;
  repairs: number;
  tierUps: number;
  unclassified: number;
  completionRate: number;
  unclassifiedRate: number;
  failureKinds: Record<string, number>;
  runtimeFailureKinds: Record<string, number>;
  /** Attempts per capability tier of the captain that ran them; attempts without a recorded tier are left out. */
  tiers?: Partial<Record<CaptainTier, number>>;
  medianDurationMs?: number | null;
}

export interface ReliabilitySummary extends PageReply {
  fromUtc: string;
  toUtc: string;
  outcomesRead: number;
  truncated: boolean;
  totals: ReliabilitySummaryRow;
  rows: ReliabilitySummaryRow[];
}

/** Server sort keys for the reliability summary. */
export type ReliabilitySort = 'Attempts' | 'CompletionRate' | 'UnclassifiedRate' | 'Repairs' | 'TierUps' | 'Failures' | 'Model' | 'Employee';

export interface ReliabilitySummaryQuery extends PageParams {
  model?: string;
  employee?: string;
  vesselId?: string;
  includeEvaluation?: boolean;
  fromUtc?: string;
  toUtc?: string;
  sort?: ReliabilitySort;
  descending?: boolean;
}

export interface GateMeasure {
  id: string;
  name: string;
  value: string;
  threshold: string;
  status: string;
  detail: string;
}

export interface GatePipelineResult {
  pipeline: string;
  runId?: string | null;
  status: string;
  passed: number;
  failed: number;
  couldNotRun: number;
  pendingEvaluation: number;
}

/** What the stages of one workspace kind came to during an acceptance gate. */
export interface GateWorkspaceResult {
  workspaceKind: 'Dock' | 'Scratch' | 'None';
  attempts: number;
  completed: number;
  failed: number;
}

/** A stored 1.5.0 acceptance gate report. */
export interface GateReport {
  id?: string | null;
  uploadedUtc?: string | null;
  startedUtc: string;
  finishedUtc: string;
  armadaVersion?: string | null;
  packs: string[];
  pipelines: GatePipelineResult[];
  workspaces?: GateWorkspaceResult[];
  measures: GateMeasure[];
  passed: boolean;
}

/** One battery run (GET /api/v1/battery/runs). */
export interface BatteryRun {
  id: string;
  tenantId?: string | null;
  userId?: string | null;
  captainId?: string | null;
  captainName?: string | null;
  runCount: number;
  status: string;
  isEvaluation: boolean;
  runtime?: string | null;
  model?: string | null;
  modelEndpointId?: string | null;
  totalTasks: number;
  passedCount: number;
  failedCount: number;
  couldNotRunCount: number;
  pendingEvaluationCount: number;
  failureReason?: string | null;
  createdUtc: string;
  startedUtc?: string | null;
  completedUtc?: string | null;
  lastUpdateUtc: string;
}

/** Which employees that check work to measure, on which captains. An empty list means all of them, on the captains they use. */
export interface ReviewerBatteryRequest {
  /** Names or ids. */
  employees?: string[];
  captainIds?: string[];
  /** Pack ids; empty runs the built-in `review` pack. */
  packs?: string[];
  /** Runs of every change, 1 to 10; 3 when missing. */
  runCount?: number | null;
  /** Create the repository of the pack when it does not exist yet. */
  createFixtureVessel?: boolean;
  preview?: boolean;
}

/** One employee on one captain of a reviewer battery. */
export interface ReviewerBatteryRun {
  employeeId: string;
  employeeName: string;
  captainId: string | null;
  captainName: string | null;
  /** Roughly the tokens it will use, from earlier reviews of planted defects on this captain and model; null when there is none. */
  estimatedTokens: number | null;
  /** Earlier reviews the estimate comes from. */
  estimatedFromReviews: number;
  /** The queued run; null in a preview and when nothing was started. */
  runId: string | null;
  /** Why nothing runs for this employee, or null. */
  skippedReason: string | null;
}

export interface ReviewerBatteryResult {
  preview: boolean;
  /** Reviews in each run: the changes of the packs times the run count. */
  reviewsPerRun: number;
  runs: ReviewerBatteryRun[];
}
