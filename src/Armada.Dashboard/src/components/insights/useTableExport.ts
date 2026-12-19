import { apiErrorMessage, exportInsights, exportInsightsJson } from 'armada-ai-client';
import type { InsightsQuery, InsightView } from 'armada-ai-client/types/models';
import { useLocale } from '../../context/LocaleContext';
import { useNotifications } from '../../context/NotificationContext';
import type { ActionMenuItem } from '../shared/ActionMenu';
import { saveBlob } from '../shared/saveBlob';

/** The menu items that save every row of a table as a file: the API's own export, so no row is left out. */
export function useTableExport(view: InsightView, table: string, query: InsightsQuery): ActionMenuItem[] {
  const { t } = useLocale();
  const { pushToast } = useNotifications();
  const asked = { ...query, table };
  const name = `armada-insights-${view.toLowerCase()}-${table}`;
  const save = (made: Promise<string>, type: string, extension: string) => {
    made.then((text) => saveBlob(new Blob([text], { type }), `${name}.${extension}`))
      .catch((error: unknown) => pushToast('error', apiErrorMessage(error, t('The file could not be made.'))));
  };
  return [
    { label: 'Save as CSV', onClick: () => save(exportInsights(view, asked), 'text/csv', 'csv') },
    { label: 'Save as JSON', onClick: () => save(exportInsightsJson(view, asked).then((report) => JSON.stringify(report, null, 2)), 'application/json', 'json') },
  ];
}
