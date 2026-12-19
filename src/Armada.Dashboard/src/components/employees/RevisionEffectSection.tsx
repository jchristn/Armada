import { useEffect, useState } from 'react';
import { apiErrorMessage, getEmployeeRevisionEffect } from 'armada-ai-client';
import type { EmployeeRevision, RevisionEffect } from 'armada-ai-client/types/models';
import { useLocale } from '../../context/LocaleContext';
import { effectSentence, INSIGHT_TONE_TEXT } from '../../lib/insightAnswers';
import { INSIGHT_VERDICT_HELP_TEXT, INSIGHT_VERDICT_TEXT, insightText, RETUNE_EFFECT_CHART } from '../../lib/insights';
import { useInsightDefinitions } from '../../lib/useInsights';
import DotWhiskers from '../insights/DotWhiskers';
import { ErrorState } from '../shared/StateBlocks';

const SIGN = { good: '\u2713', bad: '!', plain: 'i' } as const;

/** Whether a revision helped: the employee's work under it against its work under an earlier one. */
export default function RevisionEffectSection({ revision }: { revision: EmployeeRevision }) {
  const { t } = useLocale();
  const words = useInsightDefinitions();
  const [against, setAgainst] = useState<number | null>(null);
  const [read, setRead] = useState<{ effect: RevisionEffect | null; error: string }>({ effect: null, error: '' });
  const [turn, setTurn] = useState(0);
  const { employeeId, number } = revision;
  useEffect(() => { setAgainst(null); setRead({ effect: null, error: '' }); }, [employeeId, number]);
  useEffect(() => {
    if (number < 2) return undefined;
    let current = true;
    getEmployeeRevisionEffect(employeeId, number, against)
      .then((effect) => { if (current) setRead({ effect, error: '' }); })
      .catch((error: unknown) => { if (current) setRead({ effect: null, error: apiErrorMessage(error, t('The comparison could not be read.')) }); });
    return () => { current = false; };
  }, [employeeId, number, against, turn, t]);

  // The first revision has nothing before it, and "What changed" says so already.
  if (number < 2) return null;
  const { effect, error } = read;
  const said = effect && effectSentence(t, effect, words.name);
  const rates = effect?.measures.filter((item) => item.after.unit === 'Rate' && (item.before.value != null || item.after.value != null)) ?? [];
  return (
    <section className="revision-section" aria-labelledby="revision-effect-heading" data-chart={RETUNE_EFFECT_CHART}>
      <div className="insight-card-head">
        <h4 id="revision-effect-heading" style={{ margin: 0 }}>{t('Did it help?')}<span className="insight-chart-id" title={t('The number of this chart in the reporting matrix.')}>{RETUNE_EFFECT_CHART}</span></h4>
        {number > 2 && (
          <label className="revision-against">{t('Compare with')}{' '}
            <select value={against ?? effect?.previousNumber ?? number - 1} onChange={(event) => setAgainst(Number(event.target.value))}>
              {Array.from({ length: Math.min(number - 1, 50) }, (_, index) => number - 1 - index).map((other) => <option key={other} value={other}>{t('Revision {{number}}', { number: other })}</option>)}
            </select>
          </label>
        )}
      </div>
      {error ? <ErrorState message={error} onRetry={() => setTurn((count) => count + 1)} /> : !effect || !said ? <p className="text-dim">{t('Loading...')}</p> : (
        <>
          <p className="insight-answer revision-effect"><span className={`insight-tone insight-tone-${said.tone}`} role="img" aria-label={t(INSIGHT_TONE_TEXT[said.tone])}>{SIGN[said.tone]}</span>{said.text}</p>
          {rates.length > 0 && <DotWhiskers label={t('Did it help?')} rows={rates.map((item) => ({ key: item.key, label: words.name(item.definitionId), value: item.after, before: item.before }))} />}
          <div className="table-wrap">
            <table className="revision-effect-table" aria-label={t('Before and after')}>
              <thead><tr><th>{t('Measure')}</th><th>{t('Before')}</th><th>{t('After')}</th><th>{t('Difference')}</th></tr></thead>
              <tbody>
                {effect.measures.map((item) => (
                  <tr key={item.key}><th scope="row" title={words.text(item.definitionId) || undefined}>{words.name(item.definitionId)}</th><td>{insightText(t, item.before)}</td><td>{insightText(t, item.after)}</td><td title={t(INSIGHT_VERDICT_HELP_TEXT[item.verdict])}>{t(INSIGHT_VERDICT_TEXT[item.verdict])}</td></tr>
                ))}
              </tbody>
            </table>
          </div>
        </>
      )}
    </section>
  );
}
