import { Redirect, useLocalSearchParams, useRouter, type Href } from 'expo-router';
import { EXECUTIVE_TABS, ExecutiveDetailScreen, type ExecutiveTab } from '../../../../screens/executives/ExecutiveDetailScreen';
import { ReportScreen } from '../../../../screens/reports/ReportScreen';

/**
 * /executives/:executiveId: its conversations in the Executives tab, or with `?tab=` (desk, reports, orders, members) its own
 * page. `?report=` opens one brief or report of it to read, which is where the push of a brief leads.
 */
export default function ExecutiveRoute() {
  const { executiveId, tab, prompt, report } = useLocalSearchParams<{ executiveId?: string; tab?: string; prompt?: string; report?: string }>();
  const router = useRouter();
  const key = String(executiveId ?? '');
  if (tab === 'reports' && report) return <ReportScreen key={report} id={report} />;
  if (tab && (EXECUTIVE_TABS as readonly string[]).includes(tab)) return <ExecutiveDetailScreen id={key} tab={tab as ExecutiveTab} onTabChange={(next) => router.setParams({ tab: next })} />;
  return <Redirect href={`/executives?executive=${encodeURIComponent(key)}${prompt ? `&prompt=${encodeURIComponent(prompt)}` : ''}` as Href} />;
}
