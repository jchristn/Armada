import { useCallback, useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import { apiErrorMessage, enumerateEmployees, getUpgradeReport, markUpgradeReportSeen } from 'armada-ai-client';
import type { CredentialClient, Employee, UpgradeReportPage } from 'armada-ai-client/types/models';
import GrantAuthorityDialog from '../components/executives/GrantAuthorityDialog';
import CopyButton from '../components/shared/CopyButton';
import PageHeader from '../components/shared/PageHeader';
import { EmptyState, ErrorState, LoadingState } from '../components/shared/StateBlocks';
import { useLocale } from '../context/LocaleContext';
import { useNotifications } from '../context/NotificationContext';
import { cliPermissionsHref } from '../lib/navTargets';
import { approvalAnswer, CONNECT_COMMAND, findingGroups, findingMessage, findingSubject, HARBORS_PATH, reportLists, SIGN_IN_COMMAND, WHAT_MOVED } from '../lib/whatChanged';

/** What the last upgrade changed for this person: what moved, how to sign in, which Harbors to update, and the stored report. */
/**
 * The client the page is shown in, which the Admiral records so that it opens by itself once in each: VS Code shows the
 * dashboard's page in a tab (`data-embed="vscode"`), and is a client of its own there.
 */
function pageClient(): CredentialClient {
  return document.documentElement.getAttribute('data-embed') === 'vscode' ? 'VSCode' : 'Dashboard';
}

export default function WhatChanged() {
  const { t, formatDateTime } = useLocale();
  const [page, setPage] = useState<UpgradeReportPage | null>(null);
  const { pushToast } = useNotifications();
  const [executive, setExecutive] = useState<Employee | null>(null);
  const [granting, setGranting] = useState(false);
  const [granted, setGranted] = useState(false);
  const [error, setError] = useState('');

  const load = useCallback(async () => {
    setError('');
    try {
      const client = pageClient();
      const next = await getUpgradeReport(client);
      setPage(next);
      if (next.show) await markUpgradeReportSeen(client).catch(() => undefined);
    } catch (err: unknown) {
      setError(apiErrorMessage(err, t('Failed to load what changed.')));
    }
  }, [t]);

  useEffect(() => { void load(); }, [load]);
  useEffect(() => {
    enumerateEmployees({ isBuiltIn: true, hasOffice: true, maxResults: 1 }).then((found) => setExecutive(found.objects?.[0] ?? null)).catch(() => undefined);
  }, []);

  if (error) return <ErrorState message={error} onRetry={() => void load()} />;
  if (!page) return <LoadingState />;
  const report = page.report;
  if (!report) return <EmptyState title={t('Nothing changed')}>{t('This server has not been updated from an older version.')}</EmptyState>;

  return (
    <div className="what-changed">
      <PageHeader
        title={t('What Changed')}
        subtitle={t('Armada was updated to version {{version}} on {{date}}. This page opens by itself once. You can always find it under Settings.', { version: report.toProductVersion ?? '-', date: formatDateTime(report.completedUtc) })}
      />

      <section className="card">
        <h3>{t('What moved')}</h3>
        <ul className="what-changed-list">
          {WHAT_MOVED.map((item) => (
            <li key={item.title}>
              <strong>{t(item.title)}</strong>
              <span>{t(item.text)}</span>
              <Link to={item.path}>{t(item.action)}</Link>
            </li>
          ))}
        </ul>
      </section>

      <section className="card">
        <h3>{t('Sign in again in the terminal')}</h3>
        <p>{t('The command line and the terminal app now sign in as you. Run this once on each computer where you use them:')}</p>
        <p><code>{SIGN_IN_COMMAND}</code> <CopyButton text={SIGN_IN_COMMAND} /></p>
        <p>{t('If other tools, such as Claude Code, use Armada on that computer, connect them again:')}</p>
        <p><code>{CONNECT_COMMAND}</code> <CopyButton text={CONNECT_COMMAND} /></p>
      </section>

      {page.harbors.length > 0 && (
        <section className="card">
          <h3>{t('Harbors to update')}</h3>
          <p>{t('These computers get no work until you install the new version of Harbor on them.')}</p>
          <ul>{page.harbors.map((harbor) => <li key={harbor.id}>{harbor.name}{harbor.osPlatform ? ` (${harbor.osPlatform})` : ''}</li>)}</ul>
          <p><Link to={HARBORS_PATH}>{t('Open Harbors')}</Link></p>
        </section>
      )}

      {findingGroups(report).map((group) => (
        <section className="card" key={group.key}>
          <h3>{t(group.title)}</h3>
          <p>{t(group.text)}</p>
          <ul className="what-changed-list">
            {group.findings.map((finding, index) => (
              <li key={`${finding.kind}-${finding.subject}-${index}`}>
                <strong data-i18n-skip={finding.subjectKey ? undefined : 'true'}>{findingSubject(t, finding)}</strong>
                <span>{findingMessage(t, finding)}</span>
                {approvalAnswer(finding) === 'rules' && <Link to={cliPermissionsHref({ section: 'rules' })}>{t('Open the rules for commands')}</Link>}
              </li>
            ))}
          </ul>
          {group.key === 'approvals' && executive && (
            <p className="what-changed-grant">
              {group.findings.some((finding) => approvalAnswer(finding) === 'grant') && (granted
                ? <span role="status">{t('{{name}} may now send out work without asking.', { name: executive.name })}</span>
                : <button type="button" className="btn btn-sm btn-primary" onClick={() => setGranting(true)} title={t('Opens a filled-in form. Nothing changes until you confirm it.')}>{t('Let {{name}} send out work without asking', { name: executive.name })}</button>)}
              <Link to={`/employees/${executive.id}?tab=authority`}>{t('See what your executive may do')}</Link>
            </p>
          )}
        </section>
      ))}

      {reportLists(report).map((list) => (
        <details className="card" key={list.title}>
          <summary>{t(list.title)} ({list.items.length})</summary>
          <p>{t(list.text)}</p>
          <ul>{list.items.map((item) => <li key={item}>{item}</li>)}</ul>
        </details>
      ))}

      {granting && executive && <GrantAuthorityDialog employee={executive} kind="Dispatch" reason={t('In place of auto-approve, which the update removed.')} onClose={() => setGranting(false)} onGranted={() => { setGranting(false); setGranted(true); pushToast('success', t('The permission is given.')); }} />}

      {page.restricted && <p className="text-dim">{t('You see the part about your own organization. A server administrator sees the whole report.')}</p>}
    </div>
  );
}
