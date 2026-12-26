import { useLocale } from '../../context/LocaleContext';
import { BLOCKER_REASON_LABEL, blockerSummary, blockerTagClass } from '../../lib/voyageBlockers';
import type { VoyageBlocker } from 'armada-ai-client/types/models';

interface VoyageBlockerChipProps {
  blocker: VoyageBlocker | undefined;
}

/** The blocker chip on a stage (R17-6.4): why this stage holds the voyage; the sentence is the tooltip. */
export default function VoyageBlockerChip({ blocker }: VoyageBlockerChipProps) {
  const { t } = useLocale();
  if (!blocker) return null;
  return (
    <span className={blockerTagClass(blocker.reason)} style={{ marginInlineStart: 6 }} title={blockerSummary(t, blocker)} data-testid="voyage-blocker-chip">
      {t(BLOCKER_REASON_LABEL[blocker.reason] ?? 'Unknown')}
    </span>
  );
}
