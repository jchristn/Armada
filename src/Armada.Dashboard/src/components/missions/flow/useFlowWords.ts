import { useMemo } from 'react';
import { useLocale } from '../../../context/LocaleContext';
import { flowWords, type FlowWords } from '../../../lib/missionFlowWords';

export type { FlowWords };

/** The words of the journey, in the reader's language. What was not recorded says so. */
export function useFlowWords(now: number): FlowWords {
  const { t, locale } = useLocale();
  return useMemo(() => flowWords(t, locale, now), [t, locale, now]);
}
