import { useState } from 'react';
import type { FindingQuery } from 'armada-ai-client/types/models';
import { useLocale } from '../../context/LocaleContext';
import FindingsTable from './FindingsTable';
import KindMark from './KindMark';

/** The findings of a mission, a voyage or a lineage, on its page. Without any it takes no room unless `always` is set. */
export default function FindingsCard({ of, always }: { of: Pick<FindingQuery, 'lineageId' | 'missionId' | 'voyageId'>; always?: boolean }) {
  const { t } = useLocale();
  const [total, setTotal] = useState<number | null>(null);
  return (
    <section className="card" style={{ marginBottom: '1rem' }} hidden={!always && !total} aria-label={t('Findings')} data-testid="findings-card">
      <div className="authority-sections-head">
        <h3>{t('Findings')}{total !== null && ` (${total})`}</h3>
        <KindMark kind="finding" />
      </div>
      <FindingsTable tableKey="page-findings" of={of} onTotal={setTotal} emptyMessage={t('The reviewers raised nothing here.')} />
    </section>
  );
}
