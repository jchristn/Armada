import { useRef, useState, type ReactNode } from 'react';
import { apiErrorMessage, exportInsights } from 'armada-ai-client';
import type { InsightsQuery, InsightTable } from 'armada-ai-client/types/models';
import { useAuth } from '../../context/AuthContext';
import { useLocale } from '../../context/LocaleContext';
import { useNotifications } from '../../context/NotificationContext';
import { copyOrDownloadSvgImage } from '../../lib/chartImage';
import { INSIGHT_CHARTS, insightSentence, insightTable, type InsightChart, type InsightChartKey } from '../../lib/insights';
import { grafanaUrl } from '../../lib/observability';
import type { InsightsRead, InsightWords } from '../../lib/useInsights';
import ActionMenu from '../shared/ActionMenu';
import { saveBlob } from '../shared/saveBlob';
import { ErrorState, LoadingState } from '../shared/StateBlocks';
import InsightsTable from './InsightsTable';

interface ChartCardProps {
  chart: InsightChartKey;
  read: InsightsRead;
  query: InsightsQuery;
  words: InsightWords;
  /** What the rows of the table view are, already translated. */
  rowLabel: string;
  /** Measures to explain besides the columns of the table. */
  also?: readonly string[];
  hidden?: readonly string[];
  nameOf?: (id: string) => string | null;
  wide?: boolean;
  /** Whether there is something to draw. By default, whether the table has rows. */
  drawable?: (table: InsightTable) => boolean;
  children: (table: InsightTable, label: string) => ReactNode;
}

/** A chart with its number in the reporting matrix, the same numbers as a table, what they mean, and ways to take them along. */
export default function ChartCard({ chart: key, read, query, words, rowLabel, also = [], hidden, nameOf, wide, drawable, children }: ChartCardProps) {
  const { t } = useLocale();
  const { isAdmin } = useAuth();
  const { pushToast } = useNotifications();
  const [asTable, setAsTable] = useState(false);
  const body = useRef<HTMLDivElement>(null);
  const chart: InsightChart = INSIGHT_CHARTS[key];
  const title = t(chart.title);
  const table = insightTable(read.report, chart.table);
  const empty = !table || table.rows.length === 0 || (drawable ? !drawable(table) : false);

  const save = () => {
    exportInsights(chart.view, { ...query, table: chart.table })
      .then((csv) => saveBlob(new Blob([csv], { type: 'text/csv' }), `armada-insights-${chart.view.toLowerCase()}-${chart.table}.csv`))
      .catch((error: unknown) => pushToast('error', apiErrorMessage(error, t('The file could not be made.'))));
  };
  const copy = () => {
    void copyOrDownloadSvgImage(body.current?.querySelector<SVGSVGElement>('svg[role="img"]') ?? null, { background: 'var(--bg-card)', fileName: `armada-${chart.matrix ?? chart.table}.png`, altText: title })
      .then((result) => pushToast(result === 'failed' ? 'error' : 'success', result === 'copied' ? t('The chart was copied.') : result === 'downloaded' ? t('The chart was saved as a file.') : t('The chart could not be copied.')));
  };

  return (
    <section className={`card insight-card${wide ? ' insight-card-wide' : ''}`} aria-label={title} aria-busy={read.busy} data-chart={chart.matrix}>
      <div className="insight-card-head">
        <h3>{title}{chart.matrix && <span className="insight-chart-id" title={t('The number of this chart in the reporting matrix.')}>{chart.matrix}</span>}</h3>
        <div className="insight-card-tools">
          {!empty && (
            <div className="segmented insight-switch" role="group" aria-label={t('Show as')}>
              <button type="button" className={`segmented-option${asTable ? '' : ' active'}`} aria-pressed={!asTable} onClick={() => setAsTable(false)}>{t('Chart')}</button>
              <button type="button" className={`segmented-option${asTable ? ' active' : ''}`} aria-pressed={asTable} onClick={() => setAsTable(true)}>{t('Table')}</button>
            </div>
          )}
          <ActionMenu id={`insight-${key}`} items={[
            { label: 'Save as CSV', onClick: save },
            ...(asTable || empty ? [] : [{ label: 'Copy as an image', onClick: copy }]),
            ...(isAdmin && chart.grafana ? [{ label: 'Open in Grafana', onClick: () => { window.open(`${grafanaUrl()}/d/${chart.grafana}`, '_blank', 'noopener'); } }] : []),
          ]} />
        </div>
      </div>
      <p className="text-dim insight-help">{t(chart.help)}</p>
      <div ref={body}>
        {read.error ? <ErrorState message={read.error} onRetry={read.retry} />
          : !read.report ? <LoadingState />
            : empty ? <p className="insight-empty">{table?.note ? insightSentence(t, table.note) : t('Nothing in this time.')}</p>
              : asTable ? <InsightsTable table={table} words={words} label={title} rowLabel={rowLabel} hidden={hidden} nameOf={nameOf} />
                : children(table, title)}
      </div>
      {!empty && !asTable && table.note && <p className="text-dim insight-note">{insightSentence(t, table.note)}</p>}
      {table && <Definitions words={words} ids={[...new Set([...table.columns, ...also])]} />}
    </section>
  );
}

/** What the numbers of a card mean, in the words of the API. */
export function Definitions({ words, ids }: { words: InsightWords; ids: readonly string[] }) {
  const { t } = useLocale();
  const known = ids.filter((id) => words.of(id));
  if (known.length === 0) return null;
  return (
    <details className="insight-definitions">
      <summary>{t('What these numbers mean')}</summary>
      <dl>{known.map((id) => <div key={id}><dt>{words.name(id)}</dt><dd>{words.text(id)}</dd></div>)}</dl>
    </details>
  );
}
