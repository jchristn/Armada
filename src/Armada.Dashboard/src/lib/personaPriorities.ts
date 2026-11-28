import type { Captain, CaptainSelectionStrategy, ModelEndpoint, Persona, PersonaCaptainPriority, PersonaPriorityAvailability, PersonaPriorityExhaustion } from '../types/models';
import { CAPTAIN_RUNTIMES, CAPTAIN_TIERS } from './captainForm';
import { parseMuxCaptainOptions } from './mux';
import { runtimeLabel } from './runtimeLogins';

export const PERSONA_PRIORITY_RUNTIMES = [...CAPTAIN_RUNTIMES, { value: 'Custom', label: 'Custom' }];

export interface PersonaRoutingForm {
  captainPriorities: PersonaCaptainPriority[];
  /** Escalation ladder, lowest rung first (RS-5.6). */
  escalationLadder: PersonaCaptainPriority[];
  priorityAvailability: PersonaPriorityAvailability;
  priorityExhaustion: PersonaPriorityExhaustion;
  /** Selection strategy for this persona's missions (1.6.0); null follows the server setting. Saves send it as is. */
  selectionStrategy: CaptainSelectionStrategy | null;
}

export function personaRoutingForm(persona?: Partial<Persona>): PersonaRoutingForm {
  return {
    captainPriorities: (persona?.captainPriorities ?? []).map(p => ({ ...p })),
    escalationLadder: (persona?.escalationLadder ?? []).map(p => ({ ...p })),
    priorityAvailability: persona?.priorityAvailability ?? 'FallThrough',
    priorityExhaustion: persona?.priorityExhaustion ?? 'Wait',
    selectionStrategy: persona?.selectionStrategy ?? null,
  };
}

/** Validate before submission; returns a localization key, or null. */
export function validatePersonaPriorities(priorities: PersonaCaptainPriority[]): string | null {
  for (const p of priorities) {
    if (!p || (!p.runtime && !p.model?.trim() && !p.endpoint?.trim() && !p.minimumTier && !p.captainId && !p.loginId)) return 'Each priority needs at least one matching field.';
    if (p.runtime && !PERSONA_PRIORITY_RUNTIMES.some(r => r.value === p.runtime)) return 'Invalid captain runtime.';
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

export function prioritySummary(priority: PersonaCaptainPriority, names: PrioritySummaryNames = {}): string {
  const captain = priority.captainId ? (names.captainName?.(priority.captainId) || priority.captainId) : null;
  const login = priority.loginId ? (names.loginName?.(priority.loginId) || priority.loginId) : null;
  return [runtimeLabel(priority.runtime), priority.model, priority.endpoint, priority.minimumTier, captain, login].filter(Boolean).join(' / ');
}

/** Stable UI selection tokens; endpoint IDs, never names or providers, identify API priorities. */
export function priorityTarget(priority: PersonaCaptainPriority): string {
  return priority.runtime === 'ApiEndpoint' && priority.endpoint ? `endpoint:${priority.endpoint}` : priority.runtime ?? '';
}

export function priorityTargetPatch(target: string, previous?: PersonaCaptainPriority): Partial<PersonaCaptainPriority> {
  return target.startsWith('endpoint:')
    ? { runtime: 'ApiEndpoint', endpoint: target.slice('endpoint:'.length) }
    : { runtime: target || null, ...(previous ? { endpoint: target === 'Mux' && previous.runtime === 'Mux' ? previous.endpoint : null } : {}) };
}

export function personaPriorityTargets(endpoints: ModelEndpoint[]): { value: string; label: string }[] {
  return [
    ...PERSONA_PRIORITY_RUNTIMES.filter(r => r.value !== 'ApiEndpoint'),
    ...endpoints.filter(e => e.kind === 'Inference').map(e => ({ value: `endpoint:${e.id}`, label: `API Endpoint: ${e.name} (${e.provider}${e.model ? ` / ${e.model}` : ''})` })),
  ];
}

/** Persona strategy choices (1.6.0): '' is the server setting, the rest are CaptainSelectionStrategy values. */
export const PERSONA_STRATEGIES: readonly CaptainSelectionStrategy[] = ['FirstAvailable', 'MostRemainingAllowance', 'MostUsedAllowance'];

/** The `selectionStrategy` a persona save sends: null returns the persona to the server setting. */
export function personaStrategyPayload(value: string): CaptainSelectionStrategy | null {
  return (PERSONA_STRATEGIES as readonly string[]).includes(value) ? value as CaptainSelectionStrategy : null;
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
export function captainMatchesPriority(captain: Captain, priority: PersonaCaptainPriority): boolean {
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

/** How many configured, active captains a priority matches now (not whether they are free). */
export function countPriorityMatches(captains: Captain[], priority: PersonaCaptainPriority): number {
  return captains.filter((captain) => captainMatchesPriority(captain, priority)).length;
}
