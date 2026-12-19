import type { Employee, PlanFitReport, SliceFit } from 'armada-ai-client/types/models';

// What a plan review needs beside the words of lib/sliceFitWords.ts. Shared by the clients. Pure.

/** The fit report a refused dispatch carries (Data.Report of PlanDoesNotFit), or null for any other error. */
export function refusedPlanReport(error: unknown): PlanFitReport | null {
  const body = (error as { data?: { data?: { report?: PlanFitReport }; report?: PlanFitReport } } | null)?.data;
  const report = body?.data?.report ?? body?.report;
  return report && Array.isArray(report.slices) ? report : null;
}

/** Who can be given a slice: the employees that work and hold its duty, the one it has first. */
export function sliceCandidates(slice: Pick<SliceFit, 'duty' | 'employeeId'>, employees: readonly Employee[]): Employee[] {
  return employees
    .filter((employee) => employee.status !== 'Retired' && employee.duties.includes(slice.duty))
    .sort((a, b) => Number(b.id === slice.employeeId) - Number(a.id === slice.employeeId) || a.name.localeCompare(b.name));
}

/** Whether a plan can still change: its Plan stage has submitted it and nothing is dispatched from it. The server has the last word. */
export function planCanChange(status: string | null | undefined): boolean {
  return status === 'Review' || status === 'WorkProduced';
}

/** A number as the reader's language writes it: "12,000". */
export function readableNumber(value: number): string {
  return value.toLocaleString();
}
