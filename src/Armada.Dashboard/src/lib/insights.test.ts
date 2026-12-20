import { describe, expect, it } from 'vitest';
import type { InboxItem, RevisionEffect } from 'armada-ai-client/types/models';
import { translateTemplate } from '../i18n/runtime';
import { comparison, countValue, insightRow, insightsReport, insightTableOf, rateValue, ratioValue, unavailableValue } from '../test/insightFixtures';
import { allowanceAnswer, attentionAnswer, beforeAfterText, retuneAnswer, strugglingAnswer, waitingAnswer } from './insightAnswers';
import { hasData, insightPart, insightRowName, insightShort, insightText, insightsHref, readInsightsQuery, retuneOf } from './insights';

const t = (text: string, params?: Record<string, string | number | null | undefined>) => translateTemplate('en', text, null, params);
const german = { defaultLocale: 'en', supportedLocales: [], locales: { de: { phrases: { '{{part}} of {{whole}} ({{rate}}%, {{low}} to {{high}})': '{{part}} von {{whole}} ({{rate}} %, {{low}} bis {{high}})', 'Unavailable: {{reason}}': 'Nicht verfügbar: {{reason}}', 'It has no history.': 'Es gibt keinen Verlauf.' } } } };
const de = (text: string, params?: Record<string, string | number | null | undefined>) => translateTemplate('de', text, german, params);

describe('values in words', () => {
  it('names a duty by its own catalog key, so "Plan" is not read as a price plan', () => {
    const german = (text: string): string => ({ 'Duty name: Plan': 'Planen', Plan: 'Tarif' })[text] ?? text;
    expect(insightRowName(german, { id: 'by_duty', columns: ['firstPassRate'] }, insightRow('Plan', {}))).toBe('Planen');
  });

  it('keeps the text of the API, and puts its numbers into the words of another language', () => {
    expect(insightText(t, rateValue(9, 11, 0.52, 0.95))).toBe('9 of 11 (82%, 52 to 95)');
    expect(insightText(de, rateValue(9, 11, 0.52, 0.95))).toBe('9 von 11 (82 %, 52 bis 95)');
    expect(insightText(de, unavailableValue('It has no history.'))).toBe('Nicht verfügbar: Es gibt keinen Verlauf.');
    expect(insightText(t, { ...countValue(5, 'tokens'), estimated: true })).toBe('5 (estimate)');
  });

  it('has a short form with the rounding of the API, counts when a rate is withheld, and none when unavailable', () => {
    expect(insightShort(t, rateValue(9, 11, 0.52, 0.95))).toBe('82%');
    expect(insightShort(t, rateValue(3, 4, 0, 1))).toBe('3 of 4');
    expect(insightShort(t, ratioValue(12, 5, 1.24, 4.19))).toBe('2.40');
    expect(insightShort(t, countValue(184000, 'attentionWait', 'Milliseconds', '3 min 4 s (90th percentile 1 h, 12 measured)'))).toBe('3 min 4 s');
    expect(insightShort(t, unavailableValue())).toBeNull();
  });

  it('counts an unavailable value and a rate over nothing as no data', () => {
    expect([hasData(countValue(0)), hasData(countValue(3)), hasData(unavailableValue()), hasData(undefined), hasData(rateValue(0, 8, 0, 0.3))]).toEqual([false, true, false, false, true]);
  });

  it('names parts and reads the address', () => {
    expect(insightPart(t, 'remoteTasks', 'Inbound:InputRequired')).toBe('From other teams: Needs an answer');
    expect(insightPart(t, 'capacityWait', 'CaptainSlot')).toBe('A free captain');
    expect(readInsightsQuery(new URLSearchParams('range=30d&executiveId=emp_1&nonsense=1'))).toEqual({ range: '30d', executiveId: 'emp_1' });
    expect(readInsightsQuery(new URLSearchParams('range=soon')).range).toBe('7d');
    expect(insightsHref('people', { range: '30d', duty: null })).toBe('/insights?tab=people&range=30d');
    expect(retuneOf(insightRow('rev_1', {}, { name: 'Review Lead r12', group: 'emp_1' }))).toEqual({ employeeId: 'emp_1', number: 12, name: 'Review Lead' });
  });
});

describe('the five questions', () => {
  it('says there was nothing to compare with when nothing was measured before a retune', () => {
    const name = (id: string) => id === 'firstPassRate' ? 'First-pass rate' : id;
    expect(beforeAfterText(t, comparison('firstPassRate', rateValue(0, 0, 0, 0), rateValue(6, 12, 0.25, 0.75), 'NotCompared'), name)).toBe('First-pass rate: 6 of 12 (50%, 25 to 75) after, nothing to compare with before.');
    expect(beforeAfterText(t, comparison('firstPassRate', rateValue(3, 6, 0.2, 0.8), rateValue(6, 12, 0.25, 0.75), 'NotCompared'), name)).toContain('before, 6 of 12');
  });

  it('attention: says less or more only with the verdict of the API, beside the backlog', () => {
    const report = (verdict: 'Better' | 'NoMeasurableChange') => insightsReport('Attention', { attentionActs: countValue(12), attentionBacklog: countValue(3) }, [], [
      comparison('attentionActs', countValue(20), countValue(12), 'NotCompared'), comparison('attentionPerChange', ratioValue(20, 8, 1.53, 3.86), ratioValue(12, 9, 0.69, 2.33), verdict),
    ]);
    const same = attentionAnswer(t, report('NoMeasurableChange'), '7d');
    expect(same.answer).toBe('People acted 12 times, against 20 in the 7 days before.');
    expect([same.tone, same.evidence[0]]).toEqual(['plain', 'Each shipped change took about as much attention as before.']);
    expect(same.evidence[2]).toBe('3 items wait for you now.');
    expect(attentionAnswer(t, report('Better'), '7d').tone).toBe('good');
  });

  it('struggling: names an employee only when its interval lies wholly below that of everybody', () => {
    const table = (upper: number) => [insightTableOf('by_employee', ['firstPassRate'], [insightRow('emp_1', { firstPassRate: rateValue(4, 20, 0.08, upper) }, { name: 'Builder' }), insightRow('emp_2', { firstPassRate: rateValue(19, 20, 0.76, 0.99) }, { name: 'Architect' })])];
    const all = { firstPassRate: rateValue(80, 100, 0.71, 0.87) };
    const found = strugglingAnswer(t, insightsReport('People', all, table(0.42)), '30d');
    expect(found.answer).toBe('Builder: its work passes the first review less often than that of the others.');
    expect(found.links[0].to).toBe('/employees/emp_1');
    expect(strugglingAnswer(t, insightsReport('People', all, table(0.75)), '30d').answer).toBe('Nobody stands out.');
    expect(strugglingAnswer(t, insightsReport('People', {}, [insightTableOf('by_employee', ['firstPassRate'], [insightRow('emp_1', { firstPassRate: rateValue(1, 2, 0, 1) }, { name: 'Builder' })])]), '7d').answer).toBe('There is too little reviewed work to say.');
  });

  it('retune: the last one, with what the comparison says', () => {
    const report = insightsReport('Organization', {}, [insightTableOf('retunes', ['firstPassRate'], [insightRow('rev_2', {}, { name: 'Builder r4', group: 'emp_1', bucket: '2026-12-15' })])]);
    const effect = (verdict: 'Better' | 'NoMeasurableChange') => ({ measures: [comparison('firstPassRate', rateValue(4, 20, 0.08, 0.42), rateValue(18, 20, 0.7, 0.97), verdict)] }) as unknown as RevisionEffect;
    const names = () => 'First-pass rate';
    const helped = retuneAnswer(t, report, effect('Better'), names, (day) => day);
    expect([helped.answer, helped.evidence[0], helped.evidence[1]]).toEqual(['Yes. Better: First-pass rate.', 'Builder was changed on 2026-12-15 (revision 4).', 'First-pass rate: 4 of 20 (20%, 8 to 42) before, 18 of 20 (90%, 70 to 97) after.']);
    expect(retuneAnswer(t, report, effect('NoMeasurableChange'), names, (day) => day).answer).toBe('It is too early to say. There is no measurable change yet.');
    expect(retuneAnswer(t, insightsReport('Organization', {}), null, names, (day) => day).answer).toBe('Nobody was retuned in the last 30 days.');
  });

  it('waiting and allowance: the oldest item, the largest share and the fullest window', () => {
    const items = [{ title: 'Deploy to production', waitingSinceUtc: '2026-12-17T00:00:00Z' }, { title: 'A vault request', waitingSinceUtc: '2026-12-15T00:00:00Z', askedBy: 'Builder' }, { title: 'No time' }] as unknown as InboxItem[];
    const wait = waitingAnswer(t, insightsReport('Attention', { attentionBacklog: countValue(3), attentionOldest: countValue(1, 'attentionOldest', 'Milliseconds', '2 d 4 h') }), items);
    expect([wait.answer, wait.evidence[0]]).toEqual(['"A vault request" has waited 2 d 4 h.', 'Builder asks.']);
    expect(waitingAnswer(t, insightsReport('Attention', { attentionBacklog: countValue(0) }), []).tone).toBe('good');

    const share = (name: string, percent: number) => insightRow(`emp_${name}`, { allowanceShare: { ...countValue(percent / 100, 'allowanceShare', 'Rate', `${percent}%`), estimated: true } }, { name, group: 'rlg_1' });
    const windows = insightTableOf('allowance', ['allowanceUsed'], [insightRow('rlg_1', { allowanceUsed: { ...countValue(0.8, 'allowanceUsed', 'Rate', '80%') }, windowRunsOutIn: countValue(1, 'windowRunsOutIn', 'Milliseconds', '5 h') }, { name: 'Work account', group: 'Week' })]);
    const capacity = insightsReport('Capacity', {}, [windows, insightTableOf('allowance_share', ['allowanceShare'], [share('Product', 30), share('Engineering', 60)])]);
    expect(allowanceAnswer(t, capacity, '7d')).toMatchObject({ answer: 'The largest part of Work account went to Engineering: 60% (estimate).', evidence: ['Fullest now: Work account, Weekly window, 80% used. At this rate it runs out in 5 h.'] });
  });
});
