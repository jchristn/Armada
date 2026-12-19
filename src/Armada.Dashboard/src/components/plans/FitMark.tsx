import type { SliceFit } from 'armada-ai-client/types/models';
import { useLocale } from '../../context/LocaleContext';
import type { BadgeIcon } from '../../lib/badgeTypes';
import { fitSentences, fitWord } from '../../lib/sliceFitWords';
import { readableNumber } from '../../lib/planReview';
import CodeStatusBadge from '../shared/CodeStatusBadge';

const ICON: Record<string, BadgeIcon> = { Fits: 'check', TooLarge: 'x', NoCandidate: 'x', Unknown: 'alert' };

interface FitMarkProps {
  slice: SliceFit;
  open: boolean;
  onToggle: () => void;
  /** The element that holds the explanation while it is open. */
  controls: string;
}

/** Whether a slice fits who does it. Hovering it says why; pressing it keeps the explanation on the page. */
export default function FitMark({ slice, open, onToggle, controls }: FitMarkProps) {
  const { t } = useLocale();
  const word = fitWord(slice.result);
  const why = fitSentences(slice, t, readableNumber).join('\n');
  return (
    <button type="button" className="fit-mark" title={why} aria-expanded={open} aria-controls={open ? controls : undefined} onClick={onToggle}
      aria-label={t('Slice {{slice}}: {{fit}}. Show why.', { slice: slice.slice, fit: t(word.text) })}>
      <CodeStatusBadge label={t(word.text)} tone={word.tone} icon={ICON[slice.result] ?? 'alert'} />
    </button>
  );
}
