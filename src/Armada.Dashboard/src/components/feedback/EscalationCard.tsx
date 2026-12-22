import { useId, useState } from 'react';
import { Link } from 'react-router-dom';
import type { Escalation } from 'armada-ai-client/types/models';
import { useLocale } from '../../context/LocaleContext';
import { ESCALATION_SEVERITY_TEXT, ESCALATION_STATE_TEXT, escalationAnswerText, escalationHref } from '../../lib/feedback';
import { lineageHref } from '../../lib/lineages';
import ApprovalFacts, { type ApprovalFact } from '../approvals/ApprovalFacts';
import ApprovalFrame from '../approvals/ApprovalFrame';
import Actor, { useActorNames } from './Actor';
import EscalationAnswerForm from './EscalationAnswerForm';

interface EscalationCardProps {
  escalation: Escalation;
  highlighted?: boolean;
  onChanged: () => void;
  /** It was answered elsewhere first. */
  onGone?: () => void;
}

/** A question that reached a person, with everything needed to answer it in place. */
export default function EscalationCard({ escalation, highlighted, onChanged, onGone }: EscalationCardProps) {
  const { t, formatRelativeTime } = useLocale();
  const questionId = useId();
  const names = useActorNames([escalation.employeeId, escalation.holderEmployeeId]);
  const [answered, setAnswered] = useState<Escalation | null>(null);
  const shown = answered ?? escalation;
  const open = shown.state === 'Open';

  const facts: ApprovalFact[] = [
    { key: 'asker', label: t('Asked by'), value: <Actor employeeId={shown.employeeId} names={names} /> },
    { key: 'since', label: t('Asked'), value: formatRelativeTime(shown.createdUtc) },
    { key: 'waits', label: t('What waits'), value: shown.blocking ? t('The work stands still until you answer.') : t('Nothing stands still. The work goes on, and the answer helps it.') },
  ];
  if (shown.severity !== 'Normal') facts.push({ key: 'severity', label: t('How urgent'), value: t(ESCALATION_SEVERITY_TEXT[shown.severity]) });
  if (shown.missionId) facts.push({ key: 'mission', label: t('Mission'), value: <Link to={`/missions/${encodeURIComponent(shown.missionId)}`}>{t('Open Mission')}</Link> });
  if (shown.lineageId) facts.push({ key: 'lineage', label: t('Part of'), value: <Link to={lineageHref(shown.lineageId)}>{t('Everything this piece of work caused')}</Link> });

  return (
    <ApprovalFrame id={`item-${shown.id}`} name={t('Question: {{question}}', { question: shown.question })} kind="escalation" status={open ? 'pending' : 'allowed'} statusLabel={t(ESCALATION_STATE_TEXT[shown.state])} pending={open} highlighted={highlighted}
      headerExtra={<Link className="btn btn-sm" to={escalationHref(shown.id)}>{t('Open it')}</Link>}>
      <p id={questionId} className="feedback-lead">{shown.question}</p>
      {shown.context && <p className="feedback-text">{shown.context}</p>}
      <ApprovalFacts facts={facts} />
      {open
        ? <EscalationAnswerForm escalation={shown} describedBy={questionId} canSnooze onAnswered={(saved) => { setAnswered(saved); onChanged(); }} onSnoozed={onChanged} onGone={onGone} />
        : <p className="feedback-text" role="status">{t('Answered: {{answer}}', { answer: escalationAnswerText(shown) ?? '' })}</p>}
    </ApprovalFrame>
  );
}
