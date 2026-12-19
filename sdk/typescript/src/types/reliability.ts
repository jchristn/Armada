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
