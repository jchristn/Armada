import type { ReportHealth as Health } from 'armada-ai-client/types/models';
import { useLocale } from '../../context/LocaleContext';
import { REPORT_HEALTH_TEXT } from '../../lib/reports';

/** How the writer of a report, or the desk of an employee, judges the state of things. */
export default function ReportHealth({ health }: { health: Health }) {
  const { t } = useLocale();
  return <span className={`tag health-${health.toLowerCase()}`}>{t(REPORT_HEALTH_TEXT[health] ?? health)}</span>;
}
