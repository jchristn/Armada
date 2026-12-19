import { useRouter, type Href } from 'expo-router';
import { useEffect, useState } from 'react';
import { StyleSheet } from 'react-native';
import type { Employee } from 'armada-ai-client/types/models';
import { enumerateEmployees, getUpgradeReport, markUpgradeReportSeen } from 'armada-ai-client';
import { approvalAnswer, CONNECT_COMMAND, findingGroups, findingMessage, findingSubject, HARBORS_PATH, reportLists, SIGN_IN_COMMAND, WHAT_MOVED } from '@dashboard/lib/whatChanged';
import { GrantAuthoritySheet } from '../../components/executives/GrantAuthoritySheet';
import { DetailBody, Field, FieldCard } from '../../components/resource/DetailParts';
import { AppText } from '../../components/ui/AppText';
import { Banner } from '../../components/ui/Banner';
import { Button } from '../../components/ui/Button';
import { Disclosure } from '../../components/ui/Disclosure';
import { LoadingState } from '../../components/ui/States';
import { useLocale } from '../../i18n/LocaleContext';
import { useNotifications } from '../../notifications/NotificationContext';
import { useLoad } from '../../resource/useLoad';
import { spacing } from '../../theme/typography';

/** Settings > What Changed (the dashboard's page): what the last upgrade changed for this person. Marks itself seen. */
export function WhatChangedTab() {
  const { t, formatDateTime } = useLocale();
  const router = useRouter();
  const { pushToast } = useNotifications();
  const [executive, setExecutive] = useState<Employee | null>(null);
  const [granting, setGranting] = useState(false);
  const [granted, setGranted] = useState(false);
  const load = useLoad(async () => {
    const page = await getUpgradeReport('Mobile');
    if (page.show) await markUpgradeReportSeen('Mobile').catch(() => undefined);
    return page;
  }, [], { fallbackError: t('Failed to load what changed.') });
  useEffect(() => {
    enumerateEmployees({ isBuiltIn: true, hasOffice: true, maxResults: 1 }).then((found) => setExecutive(found.objects?.[0] ?? null)).catch(() => undefined);
  }, []);

  const open = (path: string) => router.push(path as Href);
  const page = load.data;
  const report = page?.report;
  return (
    <DetailBody embedded refreshing={load.refreshing} onRefresh={() => void load.refresh()} testID="what-changed">
      {load.loading ? <LoadingState label={t('Loading...')} /> : null}
      {load.error ? <Banner tone="danger" title={load.error} /> : null}
      {page && !report ? <AppText muted>{t('This server has not been updated from an older version.')}</AppText> : null}
      {page && report ? (
        <>
          <AppText muted>{t('Armada was updated to version {{version}} on {{date}}. This page opens by itself once. You can always find it under Settings.', { version: report.toProductVersion ?? '-', date: formatDateTime(report.completedUtc) })}</AppText>
          <FieldCard title={t('What moved')}>
            {WHAT_MOVED.map((item) => <Field key={item.title} label={t(item.title)} value={t(item.text)} />)}
            <Button style={styles.button} label={t('Open Conversations')} variant="secondary" onPress={() => open('/executives')} />
            <Button style={styles.button} label={t('Open Employees')} variant="secondary" onPress={() => open('/organization?tab=employees')} testID="what-changed-employees" />
          </FieldCard>
          <FieldCard title={t('Sign in again in the terminal')}>
            <AppText style={styles.text}>{t('The command line and the terminal app now sign in as you. Run this once on each computer where you use them:')}</AppText>
            <AppText style={styles.text} variant="mono" selectable>{SIGN_IN_COMMAND}</AppText>
            <AppText style={styles.text}>{t('If other tools, such as Claude Code, use Armada on that computer, connect them again:')}</AppText>
            <AppText style={styles.text} variant="mono" selectable>{CONNECT_COMMAND}</AppText>
          </FieldCard>
          {page.harbors.length > 0 ? (
            <FieldCard title={t('Harbors to update')}>
              <AppText style={styles.text}>{t('These computers get no work until you install the new version of Harbor on them.')}</AppText>
              {page.harbors.map((harbor) => <AppText style={styles.text} key={harbor.id}>{harbor.osPlatform ? `${harbor.name} (${harbor.osPlatform})` : harbor.name}</AppText>)}
              <Button style={styles.button} label={t('Open Harbors')} variant="secondary" onPress={() => open(HARBORS_PATH)} />
            </FieldCard>
          ) : null}
          {findingGroups(report).map((group) => (
            <FieldCard key={group.key} title={t(group.title)}>
              <AppText style={styles.text} muted>{t(group.text)}</AppText>
              {group.findings.map((finding, index) => <Field key={`${finding.kind}-${finding.subject}-${index}`} label={findingSubject(t, finding)} value={findingMessage(t, finding)} />)}
              {group.findings.some((finding) => approvalAnswer(finding) === 'rules') ? <Button style={styles.button} label={t('Open the rules for commands')} variant="secondary" onPress={() => open('/server?tab=cli-permissions')} /> : null}
              {group.key === 'approvals' && executive ? (
                <>
                  {!group.findings.some((finding) => approvalAnswer(finding) === 'grant') ? null : granted
                    ? <AppText style={styles.text} accessibilityLiveRegion="polite">{t('{{name}} may now send out work without asking.', { name: executive.name })}</AppText>
                    : <Button style={styles.button} label={t('Let {{name}} send out work without asking', { name: executive.name })} onPress={() => setGranting(true)} accessibilityHint={t('Opens a filled-in form. Nothing changes until you confirm it.')} testID="what-changed-grant" />}
                  <Button style={styles.button} label={t('See what your executive may do')} variant="secondary" onPress={() => open(`/employees/${executive.id}?tab=authority`)} />
                </>
              ) : null}
            </FieldCard>
          ))}
          {reportLists(report).map((list) => (
            <Disclosure key={list.title} title={`${t(list.title)} (${list.items.length})`}>
              <AppText muted>{t(list.text)}</AppText>
              {list.items.map((item) => <AppText key={item} selectable>{item}</AppText>)}
            </Disclosure>
          ))}
          {page.restricted ? <AppText muted>{t('You see the part about your own organization. A server administrator sees the whole report.')}</AppText> : null}
        </>
      ) : null}
      {granting && executive ? <GrantAuthoritySheet employee={executive} reason={t('In place of auto-approve, which the update removed.')} onClose={() => setGranting(false)} onGranted={() => { setGranting(false); setGranted(true); pushToast('success', t('The permission is given.')); }} /> : null}
    </DetailBody>
  );
}

const styles = StyleSheet.create({
  text: { marginHorizontal: spacing.lg, marginVertical: spacing.sm },
  button: { marginHorizontal: spacing.lg, marginVertical: spacing.sm },
});
