import { useLocale } from '../../context/LocaleContext';
import './Feedback.css';

export type FeedbackKind = 'finding' | 'dispute' | 'escalation' | 'guard';

const KIND_MARK_TEXT: Record<FeedbackKind, string> = { finding: 'Finding', dispute: 'Dispute', escalation: 'Question that went up', guard: 'Stopped by a limit' };

/** A flag, two sides that push against each other, a question that goes up, and a stop sign. */
const SIGNS: Record<FeedbackKind, string> = {
  finding: 'M5 21V4 M5 4h13l-3 4.5 3 4.5H5',
  dispute: 'M3 8h8 M8 5l3 3-3 3 M21 16h-8 M16 13l-3 3 3 3 M12 3v2 M12 19v2',
  escalation: 'M12 21V9 M7 13l5-5 5 5 M5 3h14',
  guard: 'M8 2h8l6 6v8l-6 6H8l-6-6V8z M8 12h8',
};

/** The sign and name of a kind, so that a finding, a dispute and a question are told apart without their colours. */
export default function KindMark({ kind, signOnly }: { kind: FeedbackKind; /** Beside a heading that already says what it is. */ signOnly?: boolean }) {
  const { t } = useLocale();
  return <span className={`kind-mark is-${kind}`}><svg viewBox="0 0 24 24" aria-hidden="true"><path d={SIGNS[kind]} /></svg>{!signOnly && t(KIND_MARK_TEXT[kind])}</span>;
}
