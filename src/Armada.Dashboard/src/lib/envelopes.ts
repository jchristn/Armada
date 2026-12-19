import type { CaptainTier, Duty, EmployeeEnvelope, EmployeeEnvelopeRequest, EnvelopeMeasurement } from 'armada-ai-client/types/models';
import { describeCaptainTarget, type TargetNameLookups } from './captainTarget';
import type { Translate } from './deploymentApprovalLabel';
import { dutyName } from './duties';

// The largest task an employee does reliably, as a person set it and as its finished work shows it. Shared by the clients. Pure.

/** The highest limits the server takes. */
export const MAX_ENVELOPE_COUNT = 1000;
export const MAX_ENVELOPE_CONTEXT = 100000000;

/** What a limit may ask of the captain, with its words. */
export const ENVELOPE_CAPABILITY_TEXT: Record<string, string> = { tools: 'Calls tools', mcp: 'Uses Armada tools (MCP)' };

/** What kind of work a limit is for: "Build", "Build, Economy tier" or "All its work". */
export function envelopeScope(row: { duty?: Duty | null; tier?: CaptainTier | null; captainTarget?: EmployeeEnvelope['captainTarget'] }, t: Translate, names: TargetNameLookups = {}): string {
  const parts = [
    row.duty ? dutyName(row.duty, t) : '',
    row.tier ? t('{{tier}} tier', { tier: t(row.tier) }) : '',
    row.captainTarget ? describeCaptainTarget(row.captainTarget, t, names) : '',
  ].filter(Boolean);
  return parts.length > 0 ? parts.join(', ') : t('All its work');
}

/** One kind of work with the limit a person set beside the one its record shows. */
export interface EnvelopeRow {
  key: string;
  duty: Duty | null;
  tier: CaptainTier | null;
  configured: EmployeeEnvelope | null;
  measured: EnvelopeMeasurement | null;
}

/** The limits set and measured, joined by duty and tier. A limit for a captain has no measured one beside it. */
export function envelopeRows(view: { configured: EmployeeEnvelope[]; measured: EnvelopeMeasurement[] }): EnvelopeRow[] {
  const rows: EnvelopeRow[] = view.configured.map((configured, index) => ({
    key: `c${index}`, duty: configured.duty, tier: configured.tier, configured,
    measured: configured.captainTarget ? null : view.measured.find((m) => m.duty === configured.duty && m.tier === configured.tier) ?? null,
  }));
  const shown = new Set(rows.map((row) => row.measured).filter(Boolean));
  view.measured.forEach((measured, index) => {
    if (!shown.has(measured)) rows.push({ key: `m${index}`, duty: measured.duty, tier: measured.tier, configured: null, measured });
  });
  return rows;
}

/** Whether a measured limit says a size that can be taken over. */
export function hasMeasuredLimit(measured: EnvelopeMeasurement | null | undefined): boolean {
  return !!measured && (measured.maxFiles != null || measured.maxSteps != null || measured.maxContextTokens != null);
}

/** What a measured limit rests on: how many finished pieces of work, and how many were right the first time. */
export function measuredBasis(measured: EnvelopeMeasurement, t: Translate): string {
  if (measured.sampleCount === 0) return t('No finished work to measure yet.');
  return t('{count, plural, one {From # finished piece of work} other {From # finished pieces of work}}, {first, plural, one {# right the first time} other {# right the first time}}.', { count: measured.sampleCount, first: measured.firstPassCount });
}

/** What a person types for a limit. Empty is no limit. */
export interface EnvelopeDraft {
  duty: Duty | '';
  tier: CaptainTier | '';
  files: string;
  steps: string;
  contextTokens: string;
  capabilities: string[];
  reason: string;
}

/** The draft of a limit that is set, or an empty one. */
export function envelopeDraft(envelope?: EmployeeEnvelope | null): EnvelopeDraft {
  const text = (value: number | null | undefined) => (value == null ? '' : String(value));
  return {
    duty: envelope?.duty ?? '', tier: envelope?.tier ?? '', files: text(envelope?.maxFiles), steps: text(envelope?.maxSteps), contextTokens: text(envelope?.maxContextTokens),
    capabilities: [...(envelope?.capabilities ?? [])], reason: envelope?.reason ?? '',
  };
}

/** The first problem of a draft as an English catalog key, or null. */
export function envelopeDraftError(draft: EnvelopeDraft): string | null {
  const numbers = [draft.files, draft.steps, draft.contextTokens].map((text) => text.trim()).filter(Boolean);
  if (numbers.some((text) => !/^\d+$/.test(text) || Number(text) < 1)) return 'Type whole numbers above zero.';
  if ([draft.files, draft.steps].some((text) => Number(text) > MAX_ENVELOPE_COUNT)) return 'Files and steps can be at most 1,000.';
  if (Number(draft.contextTokens) > MAX_ENVELOPE_CONTEXT) return 'The context can be at most 100,000,000 tokens.';
  if (numbers.length === 0 && draft.capabilities.length === 0) return 'Set at least one limit.';
  return null;
}

/** What saving a draft sends. */
export function envelopeRequest(draft: EnvelopeDraft, captainTarget: EmployeeEnvelope['captainTarget'] = null): EmployeeEnvelopeRequest {
  const number = (text: string) => (text.trim() ? Number(text.trim()) : null);
  return {
    duty: draft.duty || null, tier: draft.tier || null, ...(captainTarget ? { captainTarget } : {}),
    maxFiles: number(draft.files), maxSteps: number(draft.steps), maxContextTokens: number(draft.contextTokens),
    capabilities: draft.capabilities, reason: draft.reason.trim() || null,
  };
}
