import type { Mission } from 'armada-ai-client/types/models';
import { useLocale } from '../../context/LocaleContext';
import { answerText } from '../../lib/workspaceKinds';
import Markdown from '../shared/Markdown';
import '../artifacts/Artifacts.css';

/** The answer of work that has no repository, first on its page. An agent wrote it, so nothing in it is loaded from outside. */
export default function MissionAnswerCard({ mission }: { mission: Pick<Mission, 'agentOutput' | 'completedUtc' | 'status'> }) {
  const { t } = useLocale();
  const answer = answerText(mission.agentOutput);
  const ended = !!mission.completedUtc || ['Complete', 'Failed', 'Cancelled'].includes(mission.status);
  return (
    <section className="card artifact-card" aria-label={t('Answer')}>
      <h3>{t('Answer')}</h3>
      {answer ? <div className="artifact-viewer"><Markdown untrusted>{answer}</Markdown></div> : <p className="text-dim">{ended ? t('It ended without an answer. The log shows what happened.') : t('The answer appears here when the work ends.')}</p>}
    </section>
  );
}
