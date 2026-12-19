import { useCallback, useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import { enumerateExecutives, enumerateReports } from 'armada-ai-client';
import { listAll } from 'armada-ai-client/paging';
import type { Report } from 'armada-ai-client/types/models';
import { useLocale } from '../../context/LocaleContext';
import { executivePath } from '../../lib/askNavigation';
import { reportHref } from '../../lib/reports';
import { useLiveRefresh } from '../../lib/useLiveRefresh';
import ReportHealth from './ReportHealth';

const SHOWN = 4;

/** The first paragraph of a brief without its Markdown marks, for a preview. */
export function briefPreview(body: string | null): string {
  const first = (body ?? '').split(/\n\s*\n/).map((part) => part.trim()).find((part) => part && !/^#{1,6}\s[^\n]*$/.test(part)) ?? '';
  return first.replace(/^\s*(?:#{1,6}|[-*>]|\d+\.)\s+/gm, '').replace(/\[([^\]]+)\]\([^)]*\)/g, '$1').replace(/[*`]/g, '').replace(/\s+/g, ' ').trim();
}

/** Home: the latest brief of each executive, newest first. Nothing is shown until an executive has written one. */
export default function LatestBriefs() {
  const { t, formatDateTime, formatRelativeTime } = useLocale();
  const [briefs, setBriefs] = useState<Report[]>([]);
  const load = useCallback(async () => {
    const executives = await listAll(enumerateExecutives);
    const latest = await Promise.all(executives.objects.map((executive): Promise<Report | null> => enumerateReports({ employeeId: executive.id, kind: 'Brief', maxResults: 1 }).then((page) => (page.objects[0] ? { ...page.objects[0], employeeName: executive.name } : null)).catch(() => null)));
    setBriefs(latest.filter((brief): brief is Report => !!brief).sort((a, b) => Date.parse(b.createdUtc) - Date.parse(a.createdUtc)));
  }, []);
  // The card is extra: Home works without it, so a failed read only leaves it out.
  useEffect(() => { load().catch(() => undefined); }, [load]);
  useLiveRefresh(['report.'], () => { load().catch(() => undefined); });
  if (briefs.length === 0) return null;
  return (
    <section className="home-briefs" aria-labelledby="home-briefs">
      <h3 id="home-briefs">{t('Latest briefs')}</h3>
      <ul>
        {briefs.slice(0, SHOWN).map((brief) => (
          <li key={brief.id} className="card">
            <div className="act-permission text-dim"><strong data-i18n-skip="true">{brief.employeeName ?? brief.employeeId}</strong> <span title={formatDateTime(brief.createdUtc)}>{formatRelativeTime(brief.createdUtc)}</span> <ReportHealth health={brief.health} /></div>
            <h4><Link to={reportHref(brief)}>{brief.title}</Link></h4>
            <p className="home-brief-text">{briefPreview(brief.body)}</p>
            {brief.decisions.length > 0 && <p><strong>{t('{count, plural, one {It needs one decision from you.} other {It needs # decisions from you.}}', { count: brief.decisions.length })}</strong></p>}
          </li>
        ))}
      </ul>
      {briefs.length > SHOWN && <p className="text-dim">{t('More:')} {briefs.slice(SHOWN).map((brief, index) => <span key={brief.id}>{index > 0 && ', '}<Link to={executivePath(brief.employeeId, 'reports')}>{brief.employeeName ?? brief.employeeId}</Link></span>)}</p>}
    </section>
  );
}
