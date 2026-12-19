import { useLocale } from '../../context/LocaleContext';

/** How a state reads at a glance: somebody must act, work goes on, it ended well, it ended badly, or it no longer matters. */
export type Tone = 'review' | 'working' | 'complete' | 'failed' | 'idle' | 'cancelled';

/** The tones of every state of findings, disputes, escalations, consults and threads. */
const STATE_TONES: Record<string, Tone> = {
  Open: 'review', Answered: 'complete', Reopened: 'review', Disputed: 'failed', Closed: 'complete', Decided: 'complete', Cancelled: 'cancelled', Queued: 'idle', Running: 'working', Unanswered: 'failed', Failed: 'failed', Frozen: 'failed',
};

/** A state with its colour; `label` and `help` are catalog keys. */
export default function StateTag({ state, label, help, tone }: { state: string; label: string; help?: string; tone?: Tone }) {
  const { t } = useLocale();
  return <span className={`tag ${tone ?? STATE_TONES[state] ?? 'idle'}`} title={help ? t(help) : undefined}>{t(label)}</span>;
}
