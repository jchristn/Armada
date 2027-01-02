import type { UsageWindow } from 'armada-ai-client/types/models';

type Translate = (message: string, params?: Record<string, string | number | null | undefined>) => string;
type WindowLabel = Pick<UsageWindow, 'name'> & Partial<Pick<UsageWindow, 'windowMinutes' | 'model'>>;

/** Catalog keys used by the provider-neutral usage-window presentation. */
export const USAGE_WINDOW_LABELS = [
  'Weekly', 'Daily limit', 'Primary limit', 'Secondary limit', 'Usage limit',
  '{{count}}-hour limit', '{{count}}-day limit', '{{count}}-minute limit',
];

/**
 * Antigravity has one pair of limits per model group. The window ids name the group ("gemini-weekly", "3p-5h"), so the
 * label is right also where only the name is known (a chart series). The group names are the vendor's own.
 */
const GROUP_WINDOW = /^(gemini|3p)-(weekly|5h)$/;
const GROUP_NAMES: Record<string, string> = { gemini: 'Gemini Models', '3p': 'Claude and GPT models' };

/** The model group a window belongs to, or null for a window of the whole account. */
export function usageWindowGroup(quotaWindow: Pick<UsageWindow, 'name'>): { key: string; name: string } | null {
  const key = GROUP_WINDOW.exec(quotaWindow.name.trim().toLowerCase())?.[1];
  return key ? { key, name: GROUP_NAMES[key] } : null;
}

/**
 * The windows that limit a captain on this model: those of its own group and those of no group. With no model, or one of
 * no known group, every window counts, so the tightest group decides (as in the server's AntigravityModelGroups).
 */
export function windowsForModel(windows: UsageWindow[] | null | undefined, model: string | null | undefined): UsageWindow[] {
  const family = /^[a-z]*/.exec((model ?? '').trim().toLowerCase().replace(/^.*\/(?=.)/, ''))?.[0] ?? '';
  const wanted = family === 'gemini' ? 'gemini'
    : /^(claude|anthropic|opus|sonnet|haiku|gpt|chatgpt|openai|codex|o)$/.test(family) ? '3p' : null;
  return (windows ?? []).filter((w) => {
    const group = usageWindowGroup(w);
    return !group || !wanted || group.key === wanted;
  });
}

/** Human-readable window name; duration comes from provider metadata, never an assumed Codex reset. */
export function usageWindowLabel(quotaWindow: WindowLabel, t: Translate): string {
  const name = quotaWindow.name.trim();
  const normalized = name.toLowerCase();
  const group = usageWindowGroup(quotaWindow);
  if (group) return `${normalized.endsWith('weekly') ? t('Weekly') : t('{{count}}-hour limit', { count: 5 })} (${group.name})`;
  let label: string;
  if (/^(seven_day|weekly|7d)(?:_(opus|sonnet))?$/.test(normalized)) label = t('Weekly');
  else if (/^(five_hour|5h)$/.test(normalized)) label = t('{{count}}-hour limit', { count: 5 });
  else if (/^(daily|one_day|24h|1d)$/.test(normalized)) label = t('Daily limit');
  else if (/^(codex[:_])?(primary|secondary)$/.test(normalized)) {
    const minutes = quotaWindow.windowMinutes;
    if (minutes && Number.isFinite(minutes) && minutes > 0) {
      if (minutes === 10080) label = t('Weekly');
      else if (minutes === 1440) label = t('Daily limit');
      else if (minutes % 1440 === 0) label = t('{{count}}-day limit', { count: minutes / 1440 });
      else if (minutes % 60 === 0) label = t('{{count}}-hour limit', { count: minutes / 60 });
      else label = t('{{count}}-minute limit', { count: minutes });
    } else label = t(normalized.endsWith('primary') ? 'Primary limit' : 'Secondary limit');
  } else {
    // Custom/unknown identifiers retain their meaning while separators become spaces. Keep raw IDs in data.
    const words = name.replace(/[_:-]+/g, ' ').replace(/\s+/g, ' ').trim();
    label = words ? words.charAt(0).toUpperCase() + words.slice(1).toLowerCase() : t('Usage limit');
  }
  const model = quotaWindow.model?.trim() || normalized.match(/^seven_day_(opus|sonnet)$/)?.[1];
  if (model) {
    const displayModel = /^(opus|sonnet)$/i.test(model) ? model.charAt(0).toUpperCase() + model.slice(1).toLowerCase() : model;
    label += ` (${displayModel})`;
  }
  return label;
}
