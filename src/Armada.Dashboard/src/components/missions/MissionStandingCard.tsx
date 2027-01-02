import type { MissionAssignmentBlocker, MissionStanding } from 'armada-ai-client/types/models';
import { useLocale } from '../../context/LocaleContext';
import type { Translate } from '../../lib/deploymentApprovalLabel';
import { serverWords } from '../../lib/serverWords';
import CopyButton from '../shared/CopyButton';

interface MissionStandingCardProps {
  /** Absent for a finished mission and from a server that does not send it. */
  standing?: MissionStanding | null;
  /** The blocker that AssignmentBlockerCard shows on the same page, or null when that card is not shown. */
  shownBlocker?: MissionAssignmentBlocker | null;
}

/** A sentence in the client's language, or the server's English text when the catalog does not have its key. */
function sentence(t: Translate, english: string, key?: string | null, params?: Record<string, string> | null): string {
  return key && t(key) !== key ? serverWords(t, { key, params }, english) : english;
}

/**
 * Why an unfinished mission stands still, what comes next and the command for it, as the server says it. What the
 * assignment blocker card already says is left out; nothing is shown when nothing is left.
 */
export default function MissionStandingCard({ standing, shownBlocker }: MissionStandingCardProps) {
  const { t } = useLocale();
  if (!standing) return null;

  // The server takes both from the blocker: its summary is the reason, and its first advice is the next step.
  const reason = standing.reason && standing.reason !== shownBlocker?.summary
    ? sentence(t, standing.reason, standing.reasonKey, standing.reasonParams) : null;
  const nextStep = standing.nextStep && !shownBlocker?.advice?.some((advice) => advice.text === standing.nextStep)
    ? sentence(t, standing.nextStep, standing.nextStepKey, standing.nextStepParams) : null;
  if (!reason && !nextStep && !standing.command) return null;

  // The sentences are translated here; the page translator must not rewrite the free text in them.
  const text = { whiteSpace: 'pre-wrap', overflowWrap: 'anywhere' } as const;
  return (
    <div className="card mission-standing-card" style={{ marginBottom: '1rem' }} data-testid="mission-standing">
      {reason && <p style={{ margin: '0.25rem 0' }}><strong>{t('Reason')}</strong>: <span style={text} data-i18n-skip="true">{reason}</span></p>}
      {nextStep && <p style={{ margin: '0.25rem 0' }}><strong>{t('Next step')}</strong>: <span style={text} data-i18n-skip="true">{nextStep}</span></p>}
      {standing.command && <p style={{ margin: '0.25rem 0' }}><strong>{t('Command')}</strong>: <code dir="ltr" style={text}>{standing.command}</code> <CopyButton text={standing.command} /></p>}
    </div>
  );
}
