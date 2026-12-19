import { useLocale } from '../../context/LocaleContext';
import type { TierMix } from '../../lib/tierMix';
import CaptainTierBadge from '../shared/CaptainTierBadge';

/** Which capability tiers did the work of a voyage, for as long as anything ran. */
export default function VoyageTierMix({ mix }: { mix: TierMix }) {
  const { t } = useLocale();
  if (mix.tiers.length === 0) return null;
  return (
    <div className="card" data-testid="voyage-tier-mix">
      <h3 title={t('The capability tier of the captain behind each attempt, as it was when the attempt ran.')}>{t('Tier mix')}</h3>
      <ul className="voyage-tiers">
        {mix.tiers.map((item) => (
          <li key={item.tier}>
            <CaptainTierBadge tier={item.tier} />
            <span>{t('{count, plural, one {# mission} other {# missions}}', { count: item.missions })}, {t('{count, plural, one {# attempt} other {# attempts}}', { count: item.attempts })}</span>
          </li>
        ))}
      </ul>
      {mix.movedUp > 0 && <p className="text-dim">{t('{count, plural, one {One attempt moved up to a higher tier.} other {# attempts moved up to a higher tier.}}', { count: mix.movedUp })}</p>}
      {mix.unknown > 0 && <p className="text-dim">{t('{count, plural, one {One attempt did not record its tier.} other {# attempts did not record their tier.}}', { count: mix.unknown })}</p>}
    </div>
  );
}

/** The tiers one mission ran on, in order. */
export function MissionTiers({ tiers }: { tiers: readonly string[] | undefined }) {
  const { t } = useLocale();
  if (!tiers?.length) return <>-</>;
  return <span className="voyage-tier-path">{tiers.map((tier, index) => <span key={index}>{index > 0 && <span className="text-dim">{t('then')} </span>}<CaptainTierBadge tier={tier} /></span>)}</span>;
}
