/*
 * The optional Weathertop usage cost on the native pages (docs/USAGE_COST.md): the API-equivalent cost of a token usage
 * window by provider and by model, the partial note and the rate attribution, and the Usage Cost (Weathertop) settings
 * form and status. The amounts come from the Admiral, which prices every record locally; nothing here computes cost.
 * The strings are the dashboard's (already in the shared catalog). No `vscode` import, so it is unit tested.
 */

import { formatTokens } from '@dashboard/lib/tokenUsage';
import {
  API_EQUIVALENT_LABEL,
  coveragePercent,
  formatCost,
  isValidWeathertopUrl,
  isWholeInRange,
  WEATHERTOP_DEFAULT_BASE_URL,
  WEATHERTOP_REFRESH_RANGE,
  WEATHERTOP_TIMEOUT_RANGE,
} from '@dashboard/lib/usageCost';
import type { TokenUsageModelBreakdown, TokenUsageSummaryResult, UsageCost, UsagePricingStatus, WeathertopSettingsData } from 'armada-ai-client/types/models';
import { t, tf } from '../../i18n';
import type { DetailField, DetailSection } from './detailHtml';
import type { FormField } from './formPanel';

/** Model key of the server's "(other)" aggregate. */
const OTHER_MODELS_KEY = '(other)';

/** A cost cell: the amount (flagged Partial), or "Not priced" when nothing in the row could be priced. */
export function costText(cost: UsageCost | null | undefined): string {
  const text = formatCost(cost);
  if (!text) return t('Not priced');
  return cost?.partial ? `${text} (${t('Partial')})` : text;
}

/** The window total for a fields row ("$1.23 (Partial)"), or undefined while pricing is off. */
export function costTotalField(summary: TokenUsageSummaryResult | undefined | null): DetailField | undefined {
  if (!summary?.cost || !summary.pricing) return undefined;
  return { label: API_EQUIVALENT_LABEL, value: formatCost(summary.cost) ? costText(summary.cost) : '-' };
}

/** The model rows the cost table lists: the top models, then the "(other)" aggregate. */
function modelRows(summary: TokenUsageSummaryResult): TokenUsageModelBreakdown[] {
  return [...(summary.byModel ?? []), ...(summary.otherModels ? [{ ...summary.otherModels, model: OTHER_MODELS_KEY }] : [])];
}

/** "Prices from Weathertop refreshed ..." with the Stale flag. */
export function pricingAttribution(summary: TokenUsageSummaryResult, formatTime: (iso: string) => string): string {
  const pricing = summary.pricing;
  if (!pricing) return '';
  const parts = [`${t('Prices from')} Weathertop (${pricing.sourceUrl})`];
  if (pricing.retrievedUtc) parts.push(tf('refreshed {{time}}', { time: formatTime(pricing.retrievedUtc) }));
  if (pricing.state === 'Stale') parts.push(`(${t('Stale')})`);
  return parts.join(' ');
}

/**
 * The cost sections of a token usage window: with pricing on, the API-equivalent cost card (attribution, basis and
 * partial notes, cost by provider and by model); with pricing off, the one-line note that points administrators to
 * Server settings. Nothing for a missing summary.
 */
export function usageCostSections(summary: TokenUsageSummaryResult | undefined | null, formatTime: (iso: string) => string = (iso) => new Date(iso).toLocaleString()): DetailSection[] {
  if (!summary) return [];
  if (!summary.pricing || !summary.cost) {
    return [{ kind: 'text', title: API_EQUIVALENT_LABEL, text: t('Cost is not shown. An administrator can turn on Weathertop pricing in Server settings to show the API-equivalent cost of this usage.'), tone: 'muted' }];
  }
  const cost = summary.cost;
  const sections: DetailSection[] = [];
  const attribution = pricingAttribution(summary, formatTime);
  if (!summary.pricing.retrievedUtc) {
    sections.push({ kind: 'text', title: API_EQUIVALENT_LABEL, text: `${attribution}. ${t('Waiting for Weathertop rates. Cost appears after the first refresh.')}`, tone: 'muted' });
    return sections;
  }
  const notes = [attribution];
  if (cost.basis === 'Mixed') notes.push(t('Records whose harness reported a USD cost use that cost; the rest are estimated from published rates.'));
  if (cost.basis === 'Reported') notes.push(t('Every priced record uses the USD cost its harness reported.'));
  sections.push({ kind: 'text', title: API_EQUIVALENT_LABEL, text: notes.join('\n') });
  if (cost.partial) {
    const unpriced = cost.unpricedModels ?? [];
    let text = tf('Partial: {{percent}}% of tokens could be priced. The total leaves out the rest rather than guessing.', { percent: coveragePercent(cost) });
    if (unpriced.length) text += ` ${tf('Not priced: {{models}}', { models: unpriced.join(', ') })}`;
    sections.push({ kind: 'text', title: 'Partial', text, tone: 'warn' });
  }
  sections.push({
    kind: 'fields',
    title: t('Cost by provider'),
    rows: (summary.costByProvider ?? []).map((row) => ({
      label: row.provider === 'unknown' ? t('Unknown provider') : row.provider,
      value: `${costText(row.cost)} · ${formatTokens(row.totalTokens)}`,
    })),
  });
  sections.push({
    kind: 'fields',
    title: t('Cost by model'),
    rows: modelRows(summary).map((row) => ({
      label: row.model === OTHER_MODELS_KEY ? t('Other models') : row.model,
      value: `${costText(row.cost)} · ${formatTokens(row.totalTokens)}`,
    })),
  });
  return sections;
}

/** The Usage Cost (Weathertop) settings form (Settings.Weathertop), filled with the saved values. */
export function weathertopFormFields(settings: WeathertopSettingsData | null | undefined): FormField[] {
  return [
    {
      key: 'enabled', label: 'Show usage cost', type: 'select', value: settings?.enabled ? 'true' : 'false',
      options: [{ value: 'false', label: t('No') }, { value: 'true', label: t('Yes') }],
      hint: t('Show the API-equivalent cost of token usage on the Usage tab, priced from Weathertop rate cards. Armada downloads the rate cards and computes cost itself; usage is never sent to Weathertop.'),
    },
    {
      key: 'baseUrl', label: 'Weathertop URL', type: 'text', value: settings?.baseUrl ?? WEATHERTOP_DEFAULT_BASE_URL, placeholder: WEATHERTOP_DEFAULT_BASE_URL,
      hint: t('Absolute http or https URL of the Weathertop instance. The default is the public instance; a local container is usually http://weathertop:8000.'),
    },
    {
      key: 'refreshIntervalMinutes', label: 'Refresh interval (minutes)', type: 'number', value: String(settings?.refreshIntervalMinutes ?? WEATHERTOP_REFRESH_RANGE.defaultValue),
      hint: tf('Minutes between rate card refreshes ({{min}}-{{max}}, default {{def}}).', { min: WEATHERTOP_REFRESH_RANGE.min, max: WEATHERTOP_REFRESH_RANGE.max, def: WEATHERTOP_REFRESH_RANGE.defaultValue }),
    },
    {
      key: 'requestTimeoutSeconds', label: 'Request timeout (seconds)', type: 'number', value: String(settings?.requestTimeoutSeconds ?? WEATHERTOP_TIMEOUT_RANGE.defaultValue),
      hint: tf('Seconds to wait for one Weathertop request ({{min}}-{{max}}, default {{def}}).', { min: WEATHERTOP_TIMEOUT_RANGE.min, max: WEATHERTOP_TIMEOUT_RANGE.max, def: WEATHERTOP_TIMEOUT_RANGE.defaultValue }),
    },
  ];
}

/** The outcome of validating the Weathertop form: the settings group to save, or the first error to show. */
export interface WeathertopFormResult {
  settings?: WeathertopSettingsData;
  error?: string;
}

/** Validates the form the way the dashboard and the server do and builds the group to save (the whole group is replaced). */
export function weathertopFromForm(values: Record<string, string>): WeathertopFormResult {
  const baseUrl = (values.baseUrl ?? '').trim();
  if (!isValidWeathertopUrl(baseUrl)) return { error: t('Must be an absolute http or https URL without a query.') };
  const refresh = values.refreshIntervalMinutes ?? '';
  if (!isWholeInRange(refresh, WEATHERTOP_REFRESH_RANGE.min, WEATHERTOP_REFRESH_RANGE.max)) {
    return { error: tf('Minutes between rate card refreshes ({{min}}-{{max}}, default {{def}}).', { min: WEATHERTOP_REFRESH_RANGE.min, max: WEATHERTOP_REFRESH_RANGE.max, def: WEATHERTOP_REFRESH_RANGE.defaultValue }) };
  }
  const timeout = values.requestTimeoutSeconds ?? '';
  if (!isWholeInRange(timeout, WEATHERTOP_TIMEOUT_RANGE.min, WEATHERTOP_TIMEOUT_RANGE.max)) {
    return { error: tf('Seconds to wait for one Weathertop request ({{min}}-{{max}}, default {{def}}).', { min: WEATHERTOP_TIMEOUT_RANGE.min, max: WEATHERTOP_TIMEOUT_RANGE.max, def: WEATHERTOP_TIMEOUT_RANGE.defaultValue }) };
  }
  return {
    settings: {
      enabled: values.enabled === 'true',
      baseUrl: baseUrl || WEATHERTOP_DEFAULT_BASE_URL,
      refreshIntervalMinutes: Number(refresh),
      requestTimeoutSeconds: Number(timeout),
    },
  };
}

/** The Weathertop status as the dashboard words it, keyed by state. */
export function pricingStateText(state: string): string {
  const text: Record<string, string> = {
    Disabled: 'Off. No requests are made to Weathertop.',
    Pending: 'Waiting for the first refresh.',
    Ready: 'Rates loaded.',
    Stale: 'The last refresh failed; the previous rates are still used.',
    Error: 'No rates could be fetched yet.',
  };
  return t(text[state] ?? state);
}

/**
 * The status readout for a result page (English labels; the page translates them): state, URL, last refresh, priced
 * models and the last error.
 */
export function pricingStatusRecord(status: UsagePricingStatus, formatTime: (iso: string) => string = (iso) => new Date(iso).toLocaleString()): Record<string, string> {
  const record: Record<string, string> = { Status: pricingStateText(status.state), 'Weathertop URL': status.baseUrl };
  if (status.enabled && status.lastSuccessUtc) record['Last refresh'] = formatTime(status.lastSuccessUtc);
  if (status.enabled && status.modelCount > 0) record['Priced models'] = status.modelCount.toLocaleString();
  if (status.enabled && status.lastError) record['Last error'] = status.lastError;
  return record;
}

/** The message after Test connection: connected with the model count, or why Weathertop could not be reached. */
export function testConnectionMessage(status: UsagePricingStatus): { ok: boolean; message: string } {
  if (status.state === 'Ready') return { ok: true, message: tf('Connected to Weathertop: {{count}} priced models.', { count: status.modelCount }) };
  return { ok: false, message: tf('Weathertop could not be reached: {{message}}', { message: status.lastError ?? pricingStateText(status.state) }) };
}
