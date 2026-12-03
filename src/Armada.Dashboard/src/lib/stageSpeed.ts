import type { CaptainStageSpeed, StageDurationObservation, StageSpeedReport } from '../types/models';

/**
 * Observed stage speed (R17-5.17, R17-5.20): a duration in the same words the Admiral uses in its routing explanations
 * ("45 s", "1.2 min", "2.5 h"), and which captains are slow for which persona.
 */

/** A duration for display: seconds under a minute, minutes with one decimal under an hour, then hours. */
export function formatStageDuration(ms: number | null | undefined): string {
  if (ms == null || !Number.isFinite(ms)) return '-';
  if (ms < 60000) return `${Math.max(0, Math.round(ms / 1000))} s`;
  if (ms < 3600000) return `${trimDecimal(ms / 60000)} min`;
  return `${trimDecimal(ms / 3600000)} h`;
}

function trimDecimal(value: number): string {
  const rounded = Math.round(value * 10) / 10;
  return Number.isInteger(rounded) ? String(rounded) : rounded.toFixed(1);
}

/** Personas a captain is slow for, in the report's order. */
export function slowPersonas(speed: CaptainStageSpeed | null | undefined): StageDurationObservation[] {
  return (speed?.personas ?? []).filter(p => p.slow);
}

/** Slow captains of a report, by captain id. */
export function slowCaptainMap(report: StageSpeedReport | null | undefined): Map<string, StageDurationObservation[]> {
  const map = new Map<string, StageDurationObservation[]>();
  for (const captain of report?.captains ?? []) {
    const slow = slowPersonas(captain);
    if (slow.length > 0) map.set(captain.captainId, slow);
  }
  return map;
}
