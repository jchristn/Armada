import { useEffect, useState, type ReactNode } from 'react';
import { Link } from 'react-router-dom';
import { getEmployeeRevisionEffect, getInbox } from 'armada-ai-client';
import type { InboxItem, InsightsQuery, RevisionEffect } from 'armada-ai-client/types/models';
import { useLocale } from '../../context/LocaleContext';
import { allowanceAnswer, attentionAnswer, INSIGHT_QUESTION_TEXT, INSIGHT_TONE_TEXT, retuneAnswer, strugglingAnswer, waitingAnswer, type InsightAnswer, type InsightQuestion } from '../../lib/insightAnswers';
import { insightTable, retuneOf } from '../../lib/insights';
import { useInsights, type InsightWords } from '../../lib/useInsights';
import { ErrorState } from '../shared/StateBlocks';
import { useBucketLabel } from './chartParts';
import InsightTiles from './InsightTiles';

interface InsightsOverviewProps { query: InsightsQuery & { range: string }; words: InsightWords; turn: number }

const SIGN: Record<InsightAnswer['tone'], string> = { good: '\u2713', bad: '!', plain: 'i' };

/** The five questions of an owner, each answered in a sentence with what it rests on and a way to the evidence. */
export default function InsightsOverview({ query, words, turn }: InsightsOverviewProps) {
  const { t } = useLocale();
  const day = useBucketLabel();
  const attention = useInsights('Attention', query, turn);
  const people = useInsights('People', query, turn);
  const organization = useInsights('Organization', query, turn);
  const capacity = useInsights('Capacity', query, turn);
  // A retune is rarer than a week: the last one of a month.
  const retunes = useInsights('Organization', { ...query, range: '30d', table: 'retunes' }, turn);
  const [effect, setEffect] = useState<{ key: string; effect: RevisionEffect | null } | null>(null);
  const [inbox, setInbox] = useState<InboxItem[] | null>(null);

  const latest = insightTable(retunes.report, 'retunes')?.rows[0];
  const retune = latest ? retuneOf(latest) : null;
  const retuneKey = retune ? `${retune.employeeId}/${retune.number}` : '';
  useEffect(() => {
    if (!retuneKey) return undefined;
    let current = true;
    const [employee, number] = retuneKey.split('/');
    getEmployeeRevisionEffect(employee, Number(number)).then((found) => { if (current) setEffect({ key: retuneKey, effect: found }); }).catch(() => { if (current) setEffect({ key: retuneKey, effect: null }); });
    return () => { current = false; };
  }, [retuneKey, turn]);
  useEffect(() => {
    let current = true;
    getInbox().then((found) => { if (current) setInbox(found); }).catch(() => { if (current) setInbox([]); });
    return () => { current = false; };
  }, [turn]);

  const effectRead = !retuneKey || effect?.key === retuneKey;
  return (
    <>
      <div className="insight-answers">
        <Question id="attention" error={attention.error} retry={attention.retry} answer={attention.report && attentionAnswer(t, attention.report, query.range)} />
        <Question id="struggling" error={people.error} retry={people.retry} answer={people.report && strugglingAnswer(t, people.report, query.range)} />
        <Question id="retune" error={retunes.error} retry={retunes.retry} answer={retunes.report && effectRead ? retuneAnswer(t, retunes.report, effect?.effect ?? null, words.name, day) : null} />
        <Question id="waiting" error={attention.error} retry={attention.retry} answer={attention.report && inbox ? waitingAnswer(t, attention.report, inbox) : null} />
        <Question id="allowance" error={capacity.error} retry={capacity.retry} answer={capacity.report && allowanceAnswer(t, capacity.report, query.range)} />
      </div>
      {organization.report && (
        <section aria-label={t('In numbers')}>
          <h3 className="insight-section">{t('In numbers')}</h3>
          <InsightTiles report={organization.report} ids={['changesLanded', 'missionsFinished', 'firstPassRate', 'failureRate']} words={words} />
        </section>
      )}
    </>
  );
}

function Question({ id, answer, error, retry }: { id: InsightQuestion; answer: InsightAnswer | null; error: string; retry: () => void }) {
  const { t } = useLocale();
  let body: ReactNode;
  if (error) body = <ErrorState message={error} onRetry={retry} />;
  else if (!answer) body = <p className="text-dim">{t('Loading...')}</p>;
  else {
    body = (
      <>
        <p className="insight-answer"><span className={`insight-tone insight-tone-${answer.tone}`} role="img" aria-label={t(INSIGHT_TONE_TEXT[answer.tone])} title={t(INSIGHT_TONE_TEXT[answer.tone])}>{SIGN[answer.tone]}</span>{answer.answer}</p>
        {answer.evidence.map((line) => <p key={line} className="text-dim">{line}</p>)}
        <p className="insight-links">{answer.links.map((link) => <Link key={link.to} to={link.to}>{t(link.label)}</Link>)}</p>
      </>
    );
  }
  return <section className="card insight-question" aria-label={t(INSIGHT_QUESTION_TEXT[id])} aria-busy={!answer && !error}><h3>{t(INSIGHT_QUESTION_TEXT[id])}</h3>{body}</section>;
}
