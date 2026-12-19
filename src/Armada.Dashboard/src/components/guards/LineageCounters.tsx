import type { GuardsInForce } from 'armada-ai-client/types/models';
import { useLocale } from '../../context/LocaleContext';
import { GUARD_HELP_TEXT, guardShare, lineageCounters } from '../../lib/guards';
import GuardMeter from './GuardMeter';

/** How far one piece of work is from the limits that would stop it: "Hop 5 of 8". */
export default function LineageCounters({ inForce }: { inForce: GuardsInForce }) {
  const { t, locale } = useLocale();
  const counters = lineageCounters(t, inForce, (value) => value.toLocaleString(locale));
  if (counters.length === 0) return null;
  return (
    <ul className="guard-counters" aria-label={t('How close this work is to its limits')}>
      {counters.map((counter) => (
        <li key={counter.setting} className={`guard-counter is-${guardShare(counter.limit)?.level ?? 'ok'}`}>
          <strong>{counter.text}</strong>
          <GuardMeter limit={counter.limit} label={counter.text} />
          <div className="text-dim">{t(GUARD_HELP_TEXT[counter.guard])}</div>
        </li>
      ))}
    </ul>
  );
}
