import type { ReactNode } from 'react';
import { Link } from 'react-router-dom';
import type { Report, ReportMetric } from 'armada-ai-client/types/models';
import { useLocale } from '../../context/LocaleContext';
import { metricValue } from '../../lib/executiveRecords';
import { metricLabel, REPORT_KIND_TEXT, sourceLink } from '../../lib/reports';
import { useEmployeeName } from '../../lib/useEmployeeNames';
import { wakeHref } from '../../lib/standingOrders';
import EmployeeRef from '../employees/EmployeeRef';
import Markdown from '../shared/Markdown';
import ReportHealth from './ReportHealth';

/** One number, as the link to what it was read from. */
function Metric({ metric, author }: { metric: ReportMetric; author: string }) {
  const { t, locale } = useLocale();
  const link = sourceLink(metric.source);
  const value = <span className="report-number-value">{metricValue(metric, (number) => number.toLocaleString(locale))}</span>;
  const label = metricLabel(t, metric);
  const from = metric.counted ? t('Counted by Armada') : t('Stated by {{name}}', { name: author });
  const inner = <>{value}<span className="report-number-label">{label}</span><span className="text-dim">{link ? from : `${from}. ${metric.source ? t('Source: {{source}}', { source: metric.source }) : t('It names no source.')}`}</span></>;
  if (!link) return <li className="report-number">{inner}</li>;
  const title = t('Open what this number was read from.');
  return <li>{link.external ? <a className="report-number is-link" href={link.to} target="_blank" rel="noopener noreferrer" title={title}>{inner}</a> : <Link className="report-number is-link" to={link.to} title={title}>{inner}</Link>}</li>;
}

/** A brief or a report as its reader gets it: what it says, then the numbers, each with the way to its source. */
export default function ReportView({ report, heading, actions }: { report: Report; heading?: ReactNode; actions?: ReactNode }) {
  const { t, formatDateTime } = useLocale();
  const readName = useEmployeeName(report.employeeName ? null : report.employeeId);
  const author = report.employeeName ?? readName ?? report.employeeId;
  return (
    <article className="card report" aria-labelledby={`report-${report.id}`}>
      <div className="authority-sections-head">
        <div>
          {heading && <div className="text-dim">{heading}</div>}
          <h3 id={`report-${report.id}`}>{report.title}</h3>
        </div>
        {actions}
      </div>
      <p className="text-dim act-permission"><ReportHealth health={report.health} /> {t(REPORT_KIND_TEXT[report.kind] ?? report.kind)} {'\u00b7'} <EmployeeRef name={author} id={report.employeeId} /> {'\u00b7'} {report.periodStartUtc ? t('{{from}} to {{to}}', { from: formatDateTime(report.periodStartUtc), to: formatDateTime(report.createdUtc) }) : formatDateTime(report.createdUtc)}</p>
      {report.body && <Markdown className="report-body">{report.body}</Markdown>}
      {report.metrics.length > 0 && <ul className="report-numbers" aria-label={t('Numbers')}>{report.metrics.map((metric) => <Metric key={metric.name} metric={metric} author={author} />)}</ul>}
      {report.issues.length > 0 && <section><h4>{t('Problems it names')}</h4><ul>{report.issues.map((issue, index) => <li key={index}>{issue}</li>)}</ul></section>}
      {report.decisions.length > 0 && <section><h4>{report.kind === 'Brief' ? t('What it needs from you') : t('Decisions')}</h4><ul>{report.decisions.map((decision, index) => <li key={index}>{decision}</li>)}</ul></section>}
      {report.wakeId && <p><Link to={wakeHref(report.wakeId)}>{t('See the wake that wrote it')}</Link></p>}
    </article>
  );
}
