import { afterEach, expect, it } from 'vitest';
import { formatMetricMs } from './chatMetrics';
import { insightShort, insightText } from './insights';
import { atMost, fixed, localizeNumbers, percentOf, setNumberLocale } from './numbers';
import { formatTokens } from './tokenUsage';

const t = (text: string, params?: Record<string, string | number | null | undefined>) => text.replace(/\{\{(\w+)\}\}/g, (_, name: string) => String(params?.[name] ?? ''));
const rate = { definitionId: 'firstPassYield', unit: 'Rate', value: 0.617, numerator: 1234, denominator: 2000, text: '1,234 of 2,000 (61.7%, 59.5 to 63.8)', estimated: false, unavailable: false, withheld: false } as never;

afterEach(() => setNumberLocale(undefined));

it('writes decimals and groups the German way', () => {
  setNumberLocale('de');
  expect(fixed(2.4, 2)).toBe('2,40');
  expect(atMost(3, 1)).toBe('3');
  expect(percentOf(0.1525, 1)).toBe('15,3%');
  expect(formatTokens(1250000)).toBe('1,3M');
  expect(formatMetricMs(1530)).toBe('1,53s');
  expect(insightText(t, rate)).toBe('1.234 of 2.000 (61,7%, 59,5 to 63,8)');
  expect(insightShort(t, rate)).toBe('61,7%');
});

it('leaves English as the API wrote it, and follows a language with spaces between groups', () => {
  setNumberLocale('en');
  expect(localizeNumbers('1,234 of 2,000 (61.7%)')).toBe('1,234 of 2,000 (61.7%)');
  setNumberLocale('fr');
  expect(localizeNumbers('1,234.5')).toMatch(/^1\s234,5$/);
});
