import type { A2APeer } from 'armada-ai-client/types/models';
import { useLocale } from '../../context/LocaleContext';
import { whatTheyCanAsk, whoCanReach, type Exposure, type ReachEmployee } from '../../lib/exposure';

/** In sentences: who can reach an employee with an exposure, and what they can have it do. */
export default function ReachText({ employee, exposure, peers, alone }: { employee: ReachEmployee; exposure: Exposure; peers: readonly A2APeer[] | null; alone: readonly string[] | null }) {
  const { t } = useLocale();
  return (
    <div className="reach-text">
      <div>
        <h4>{t('Who can reach it')}</h4>
        <ul>{whoCanReach(t, exposure, employee, peers).map((line) => <li key={line}>{line}</li>)}</ul>
      </div>
      {exposure !== 'None' && (
        <div>
          <h4>{t('What they can have it do')}</h4>
          <ul>{whatTheyCanAsk(t, employee, alone).map((line) => <li key={line}>{line}</li>)}</ul>
        </div>
      )}
    </div>
  );
}
