import { describe, expect, it } from 'vitest';
import { usageWindowGroup, usageWindowLabel, windowsForModel } from './usageWindowLabel';
import { translateTemplate } from '../i18n/runtime';

const t = (message: string, params?: Record<string, string | number | null | undefined>) => translateTemplate('en', message, null, params);

describe('usage window labels', () => {
  it.each([
    ['seven_day', null, 'Weekly'],
    ['five_hour', null, '5-hour limit'],
    ['codex:primary', 300, '5-hour limit'],
    ['codex:secondary', 10080, 'Weekly'],
    ['codex:primary', 1440, 'Daily limit'],
    ['codex:primary', 120, '2-hour limit'],
    ['codex:secondary', 2880, '2-day limit'],
    ['codex:primary', 90, '90-minute limit'],
    ['codex:primary', null, 'Primary limit'],
    ['codex:secondary', null, 'Secondary limit'],
    ['codex:primary', -1, 'Primary limit'],
    ['quota_REQUESTS', null, 'Quota requests'],
    ['custom_bucket:extra', null, 'Custom bucket extra'],
    ['', null, 'Usage limit'],
  ])('renders %s with its reported duration (%s)', (name, windowMinutes, expected) => {
    expect(usageWindowLabel({ name, windowMinutes }, t)).toBe(expected);
  });

  it('retains model scope once so a family limit is not mistaken for the whole account', () => {
    expect(usageWindowLabel({ name: 'seven_day_sonnet', model: 'sonnet' }, t)).toBe('Weekly (Sonnet)');
    expect(usageWindowLabel({ name: 'seven_day_opus' }, t)).toBe('Weekly (Opus)');
  });
});

describe('Antigravity model groups', () => {
  const win = (name: string) => ({ name, usedPercent: 1, used: null, limit: null, unit: null, windowMinutes: null, resetsUtc: null, model: null, scope: null, coverageNote: null });

  it.each([
    ['gemini-weekly', 'Weekly (Gemini Models)'],
    ['gemini-5h', '5-hour limit (Gemini Models)'],
    ['3p-weekly', 'Weekly (Claude and GPT models)'],
    ['3p-5h', '5-hour limit (Claude and GPT models)'],
  ])('names the group of %s from its id alone', (name, expected) => {
    expect(usageWindowLabel({ name }, t)).toBe(expected);
  });

  it('gives no group to the windows of other runtimes', () => {
    for (const name of ['seven_day', 'five_hour', 'codex:primary', 'weekly', 'gemini-daily']) expect(usageWindowGroup({ name })).toBeNull();
  });

  it.each([
    ['gemini-4-neon-high', ['gemini-weekly', 'seven_day']],
    ['claude-opus-5-5-high', ['3p-weekly', 'seven_day']],
    ['openai/gpt-oss', ['3p-weekly', 'seven_day']],
    [null, ['gemini-weekly', '3p-weekly', 'seven_day']],
    ['auto', ['gemini-weekly', '3p-weekly', 'seven_day']],
  ])('a captain on %s is limited by %j', (model, expected) => {
    expect(windowsForModel(['gemini-weekly', '3p-weekly', 'seven_day'].map(win), model).map((w) => w.name)).toEqual(expected);
  });
});
