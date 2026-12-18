import type { Duty } from 'armada-ai-client/types/models';
import { useLocale } from '../../context/LocaleContext';
import { dutyDescription, dutyName } from '../../lib/duties';

interface DutyBadgesProps {
  duties: readonly Duty[] | null | undefined;
  /** Shown when there are none. */
  empty?: string;
}

/** Duties as tags. Hovering one says what it does and what it has to submit. */
export default function DutyBadges({ duties, empty = '-' }: DutyBadgesProps) {
  const { t } = useLocale();
  if (!duties || duties.length === 0) return <span className="text-dim">{empty}</span>;
  return (
    <span className="duty-badges">
      {duties.map((duty) => <span key={duty} className="tag duty" title={t(dutyDescription(duty))}>{dutyName(duty, t)}</span>)}
    </span>
  );
}
