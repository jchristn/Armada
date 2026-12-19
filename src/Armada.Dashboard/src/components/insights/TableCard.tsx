import type { InsightsQuery } from 'armada-ai-client/types/models';
import { useLocale } from '../../context/LocaleContext';
import { insightSentence, insightTable } from '../../lib/insights';
import type { InsightsRead, InsightWords } from '../../lib/useInsights';
import ActionMenu from '../shared/ActionMenu';
import InsightsTable from './InsightsTable';
import { useTableExport } from './useTableExport';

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
  const view = read.report?.view ?? 'People';
  const saves = useTableExport(view, id, query);
  const table = insightTable(read.report, id);
  if (!read.report || !table || table.rows.length === 0) return null;
  return (
    <section className={`card insight-card${narrow ? '' : ' insight-card-wide'}`} aria-label={title}>
      <div className="insight-card-head"><h3>{title}</h3><ActionMenu id={`insight-table-${view}-${id}`} items={saves} triggerLabel={t('Actions for {{name}}', { name: title })} /></div>
      <InsightsTable table={table} words={words} label={title} rowLabel={rowLabel} hidden={hidden} nameOf={nameOf} />
      {table.note && <p className="text-dim insight-note">{insightSentence(t, table.note)}</p>}
    </section>
  );
}
