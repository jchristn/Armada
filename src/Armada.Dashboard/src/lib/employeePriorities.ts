import type { Captain, CaptainSelectionStrategy, ModelEndpoint, Employee, EmployeeCaptainPriority, EmployeePriorityAvailability, EmployeePriorityExhaustion } from 'armada-ai-client/types/models';
import { CAPTAIN_RUNTIMES, CAPTAIN_TIERS } from './captainForm';
import { parseMuxCaptainOptions } from './mux';
import { runtimeLabel } from './runtimeLogins';

export const EMPLOYEE_PRIORITY_RUNTIMES = [...CAPTAIN_RUNTIMES, { value: 'Custom', label: 'Custom' }];

export interface EmployeeRoutingForm {
  captainPriorities: EmployeeCaptainPriority[];
  /** Tier-up ladder, lowest rung first (RS-5.6). */
  ladder: EmployeeCaptainPriority[];
  priorityAvailability: EmployeePriorityAvailability;
  priorityExhaustion: EmployeePriorityExhaustion;
  /** Selection strategy for this employee's missions (1.6.0); null follows the server setting. Saves send it as is. */
  selectionStrategy: CaptainSelectionStrategy | null;
}

export function employeeRoutingForm(employee?: Partial<Employee>): EmployeeRoutingForm {
  return {
    captainPriorities: (employee?.captainPriorities ?? []).map(p => ({ ...p })),
    ladder: (employee?.ladder ?? []).map(p => ({ ...p })),
    priorityAvailability: employee?.priorityAvailability ?? 'FallThrough',
    priorityExhaustion: employee?.priorityExhaustion ?? 'Wait',
    selectionStrategy: employee?.selectionStrategy ?? null,
  };
}

/** True when the employee answers conversation turns and names no captain, so the server setting for conversations applies. */
export function usesServerCaptains(employee: Pick<Employee, 'hasOffice' | 'duties' | 'captainPriorities' | 'defaultCaptainId'>): boolean {
  const answers = !!employee.hasOffice || (employee.duties ?? []).some((duty) => duty === 'Manage' || duty === 'Converse');
  return answers && !(employee.captainPriorities ?? []).length && !employee.defaultCaptainId;
}

/** Validate before submission; returns a localization key, or null. */
export function validateEmployeePriorities(priorities: EmployeeCaptainPriority[]): string | null {
  for (const p of priorities) {
    if (!p || (!p.runtime && !p.model?.trim() && !p.endpoint?.trim() && !p.minimumTier && !p.captainId && !p.loginId)) return 'Each priority needs at least one matching field.';
    if (p.runtime && !EMPLOYEE_PRIORITY_RUNTIMES.some(r => r.value === p.runtime)) return 'Invalid captain runtime.';
    if (p.minimumTier && !CAPTAIN_TIERS.includes(p.minimumTier)) return 'Invalid captain tier.';
    if (p.endpoint && p.runtime !== 'Mux' && p.runtime !== 'ApiEndpoint') return 'An endpoint requires the Mux or API Endpoint runtime.';
    if ((p.model != null && !p.model.trim()) || (p.endpoint != null && !p.endpoint.trim())) return 'Matching fields must not be blank.';
  }
  return null;
}

/** Names shown instead of captain and login ids in a summary. */
export interface PrioritySummaryNames {
  captainName?: (id: string) => string | null | undefined;
  loginName?: (id: string) => string | null | undefined;
}

export function prioritySummary(priority: EmployeeCaptainPriority, names: PrioritySummaryNames = {}): string {
  const captain = priority.captainId ? (names.captainName?.(priority.captainId) || priority.captainId) : null;
  const login = priority.loginId ? (names.loginName?.(priority.loginId) || priority.loginId) : null;
  return [runtimeLabel(priority.runtime), priority.model, priority.endpoint, priority.minimumTier, captain, login].filter(Boolean).join(' / ');
}

/** Stable UI selection tokens; endpoint IDs, never names or providers, identify API priorities. */
export function priorityTarget(priority: EmployeeCaptainPriority): string {
  return priority.runtime === 'ApiEndpoint' && priority.endpoint ? `endpoint:${priority.endpoint}` : priority.runtime ?? '';
}

export function priorityTargetPatch(target: string, previous?: EmployeeCaptainPriority): Partial<EmployeeCaptainPriority> {
  return target.startsWith('endpoint:')
    ? { runtime: 'ApiEndpoint', endpoint: target.slice('endpoint:'.length) }
    : { runtime: target || null, ...(previous ? { endpoint: target === 'Mux' && previous.runtime === 'Mux' ? previous.endpoint : null } : {}) };
}

export function employeePriorityTargets(endpoints: ModelEndpoint[]): { value: string; label: string }[] {
  return [
    ...EMPLOYEE_PRIORITY_RUNTIMES.filter(r => r.value !== 'ApiEndpoint'),
    ...endpoints.filter(e => e.kind === 'Inference').map(e => ({ value: `endpoint:${e.id}`, label: `API Endpoint: ${e.name} (${e.provider}${e.model ? ` / ${e.model}` : ''})` })),
  ];
}

/** Employee strategy choices (1.6.0): '' is the server setting, the rest are CaptainSelectionStrategy values. */
export const EMPLOYEE_STRATEGIES: readonly CaptainSelectionStrategy[] = ['FirstAvailable', 'MostRemainingAllowance', 'MostUsedAllowance', 'Fastest'];

/** The `selectionStrategy` an employee save sends: null returns the employee to the server setting. */
export function employeeStrategyPayload(value: string): CaptainSelectionStrategy | null {
  return (EMPLOYEE_STRATEGIES as readonly string[]).includes(value) ? value as CaptainSelectionStrategy : null;
}

const TIER_RANK: Record<string, number> = { Economy: 0, Standard: 1, Premium: 2 };
const FLAGSHIP_DEFAULT_RUNTIMES = ['ClaudeCode', 'Codex', 'Gemini'];

/**
 * The tier floor a captain meets, following the routing rules in docs/CAPTAIN_ROUTING.md (Effective tier): the
 * explicit tier; else a Claude Code, Codex or Gemini captain with no model meets any floor; else a model-name guess
 * (small and fast families Economy; Opus, GPT-5 and later, o3, o4 and Gemini Pro Premium; anything else Standard).
 * The server also applies model profile tiers, which this client-side estimate does not see.
 */
export function captainTierRank(captain: Pick<Captain, 'tier' | 'model' | 'runtime'>): number {
  if (captain.tier && captain.tier in TIER_RANK) return TIER_RANK[captain.tier];
  const model = (captain.model ?? '').trim().toLowerCase();
  if (!model) return FLAGSHIP_DEFAULT_RUNTIMES.includes(captain.runtime) ? TIER_RANK.Premium : TIER_RANK.Standard;
  if (/(^|[:\-_])([1-8](\.\d+)?)b\b/.test(model) || /(haiku|mini|nano|flash|gpt-oss)/.test(model)) return TIER_RANK.Economy;
  if (/opus/.test(model) || /gpt-([5-9]|\d{2,})/.test(model) || /^o[34]\b/.test(model) || /gemini.*-pro/.test(model)) return TIER_RANK.Premium;
  return TIER_RANK.Standard;
}

/** True when an active captain satisfies every field the priority sets (AND), as the router matches them. */
export function captainMatchesPriority(captain: Captain, priority: EmployeeCaptainPriority): boolean {
  if (captain.active === false) return false;
  if (priority.captainId && captain.id !== priority.captainId) return false;
  if (priority.loginId && (captain.loginId ?? '') !== priority.loginId) return false;
  if (priority.runtime && captain.runtime !== priority.runtime) return false;
  if (priority.model?.trim() && (captain.model ?? '').trim().toLowerCase() !== priority.model.trim().toLowerCase()) return false;
  if (priority.endpoint?.trim()) {
    if (priority.runtime === 'ApiEndpoint') {
      if ((captain.modelEndpointId ?? '') !== priority.endpoint.trim()) return false;
    } else if (priority.runtime === 'Mux') {
      const endpoint = parseMuxCaptainOptions(captain.runtimeOptionsJson)?.endpoint ?? '';
      if (endpoint.toLowerCase() !== priority.endpoint.trim().toLowerCase()) return false;
    }
  }
  if (priority.minimumTier && captainTierRank(captain) < (TIER_RANK[priority.minimumTier] ?? 0)) return false;
  return true;
}

