import { useState } from 'react';
import { Link } from 'react-router-dom';
import type { Dispute } from 'armada-ai-client/types/models';
import { useLocale } from '../../context/LocaleContext';
import { DISPUTE_STATE_TEXT, findingHref } from '../../lib/feedback';
import ApprovalFrame from '../approvals/ApprovalFrame';
import DisputeView from './DisputeView';

/** Two employees that disagree about a finding, decided in place. */
export default function DisputeCard({ dispute, highlighted, onChanged, onGone }: { dispute: Dispute; highlighted?: boolean; onChanged: () => void; onGone?: () => void }) {
  const { t, formatRelativeTime } = useLocale();
  const [decided, setDecided] = useState<Dispute | null>(null);
  const shown = decided ?? dispute;
  const open = shown.state === 'Open';
  return (
    <ApprovalFrame id={`item-${shown.id}`} name={t('Dispute: {{subject}}', { subject: shown.subject })} kind="dispute" status={open ? 'pending' : 'allowed'} statusLabel={t(DISPUTE_STATE_TEXT[shown.state])} pending={open} highlighted={highlighted}
      headerExtra={<Link className="btn btn-sm" to={findingHref(shown.id)}>{t('Open it')}</Link>}>
      <p className="feedback-lead">{shown.subject}</p>
      <p className="text-dim">{shown.blocking ? t('The work stands still until you decide.') : t('The work goes on meanwhile.')} {t('In dispute since {{when}}.', { when: formatRelativeTime(shown.createdUtc) })}</p>
      <DisputeView dispute={shown} canSnooze onDecided={(saved) => { setDecided(saved); onChanged(); }} onSnoozed={onChanged} onGone={onGone} />
    </ApprovalFrame>
  );
}
