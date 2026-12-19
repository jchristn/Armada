import type { InsightsQuery } from 'armada-ai-client/types/models';
import { apiErrorMessage, exportInsights } from 'armada-ai-client';
import { useLocale } from '../../context/LocaleContext';
import { useNotifications } from '../../context/NotificationContext';
import { insightSentence, insightTable } from '../../lib/insights';
import type { InsightsRead, InsightWords } from '../../lib/useInsights';
import { saveBlob } from '../shared/saveBlob';
import InsightsTable from './InsightsTable';

interface TableCardProps {
  read: InsightsRead;
  query: InsightsQuery;
  table: string;
  words: InsightWords;
  /** Already translated. */
  title: string;
  /** Already translated. */
  rowLabel: string;
  hidden?: readonly string[];
  nameOf?: (id: string) => string | null;
  /** Half the width, beside another card. */
  narrow?: boolean;
}

/** A table of a view without a chart. It is left out while it has no row. */
export default function TableCard({ read, query, table: id, words, title, rowLabel, hidden, nameOf, narrow }: TableCardProps) {
  const { t } = useLocale();
  const { pushToast } = useNotifications();
  const table = insightTable(read.report, id);
  if (!read.report || !table || table.rows.length === 0) return null;
  const view = read.report.view;
  const save = () => {
    exportInsights(view, { ...query, table: id })
      .then((csv) => saveBlob(new Blob([csv], { type: 'text/csv' }), `armada-insights-${view.toLowerCase()}-${id}.csv`))
      .catch((error: unknown) => pushToast('error', apiErrorMessage(error, t('The file could not be made.'))));
  };
  return (
    <section className={`card insight-card${narrow ? '' : ' insight-card-wide'}`} aria-label={title}>
      <div className="insight-card-head"><h3>{title}</h3><button type="button" className="btn btn-sm" onClick={save}>{t('Save as CSV')}</button></div>
      <InsightsTable table={table} words={words} label={title} rowLabel={rowLabel} hidden={hidden} nameOf={nameOf} />
      {table.note && <p className="text-dim insight-note">{insightSentence(t, table.note)}</p>}
    </section>
  );
}
