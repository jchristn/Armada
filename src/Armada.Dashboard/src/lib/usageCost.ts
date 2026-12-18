import type { UsageCost } from 'armada-ai-client/types/models';

/**
 * Cost display helpers for the Usage tab while Weathertop pricing is on. The server prices each record locally from
 * Weathertop rate cards; these helpers only format what it returns. Unpriced usage is never shown as zero.
 */

/** One honest label for the estimate everywhere: subscription logins do not pay per token. */
export const API_EQUIVALENT_LABEL = 'API-equivalent cost';

/** Tooltip that explains the label. */
export const API_EQUIVALENT_TOOLTIP = 'What this usage would cost at the provider\'s published API rates (from Weathertop). Captains on a subscription login such as Claude Max or ChatGPT Plus do not pay per token, so this is a comparison, not a bill. Where a harness reported its own USD cost, that cost is used instead.';

/** Default Weathertop base URL (the public instance). */
export const WEATHERTOP_DEFAULT_BASE_URL = 'https://weathertop.info';

/** Refresh interval bounds in minutes, matching the server clamp. */
export const WEATHERTOP_REFRESH_RANGE = { min: 5, max: 10080, defaultValue: 60 } as const;

/** Request timeout bounds in seconds, matching the server clamp. */
export const WEATHERTOP_TIMEOUT_RANGE = { min: 1, max: 120, defaultValue: 15 } as const;

/**
 * Format a USD amount. Small amounts keep enough digits to be non-zero (a few thousand tokens cost fractions of a
 * cent); larger ones use two decimals. Null is unknown, never zero.
 */
export function formatUsd(amount: number | null | undefined): string | null {
  if (amount === null || amount === undefined || Number.isNaN(amount)) return null;
  const abs = Math.abs(amount);
  const digits = abs === 0 ? 2 : abs < 0.01 ? 4 : abs < 1 ? 3 : 2;
  return new Intl.NumberFormat(undefined, { style: 'currency', currency: 'USD', minimumFractionDigits: digits, maximumFractionDigits: digits }).format(amount);
}

/** The displayed amount of a cost, formatted, or null when nothing was priced. */
export function formatCost(cost: UsageCost | null | undefined): string | null {
  return cost ? formatUsd(cost.amount) : null;
}

/** Coverage as a whole percent (0 to 100). */
export function coveragePercent(cost: UsageCost | null | undefined): number {
  if (!cost) return 0;
  return Math.max(0, Math.min(100, Math.round((cost.coverage ?? 0) * 100)));
}

/** Validate a base URL the way the server does: absolute http or https, no query or fragment. */
export function isValidWeathertopUrl(value: string): boolean {
  const text = value.trim();
  if (!text) return true;
  try {
    const url = new URL(text);
    return (url.protocol === 'http:' || url.protocol === 'https:') && !!url.hostname && !url.search && !url.hash;
  } catch {
    return false;
  }
}

/** Whole number in an inclusive range. */
export function isWholeInRange(value: string, min: number, max: number): boolean {
  if (!/^\d+$/.test(value.trim())) return false;
  const n = Number(value);
  return n >= min && n <= max;
}
