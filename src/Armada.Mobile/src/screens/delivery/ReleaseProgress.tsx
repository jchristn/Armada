import { useRouter, type Href } from 'expo-router';
import { useState } from 'react';
import { View } from 'react-native';
import { cancelRelease, getReleaseRun, getReleaseWorkflow, isApiStatus, listPropagations, listPublishIntents, listRegistries, retryRelease, settlePropagation, withdrawRelease } from 'armada-ai-client';
import { listAll } from 'armada-ai-client/paging';
import type { PackageRegistry, Propagation, PublishIntent, ReleaseRun, ReleaseWorkflow } from 'armada-ai-client/types/models';
import { dependentText, openApprovalId, stageBadge } from '@dashboard/lib/releaseAnswer';
import {
  canWithdraw, PROPAGATION_TARGET_BADGE, PUBLISH_INTENT_BADGE, RELEASE_RUN_BADGE, RELEASE_STAGE_TEXT, releaseActions, releaseVersionOf, stageStandings, WORKFLOW_STATE_BADGE,
} from '@dashboard/lib/releases';
import { ReleaseApprovalBody } from '../../components/approvals/ReleaseApprovalCard';
import { ActionBar, FieldCard } from '../../components/resource/DetailParts';
import { ResourceRow, useConfirm } from '../../components/resource/ResourceRow';
import { resourceStyles } from '../../components/resource/styles';
import { AppText } from '../../components/ui/AppText';
import { Banner } from '../../components/ui/Banner';
import { BottomSheet } from '../../components/ui/BottomSheet';
import { Button } from '../../components/ui/Button';
import { TextField } from '../../components/ui/TextField';
import { useLocale } from '../../i18n/LocaleContext';
import { confirmOpenExternalUrl } from '../../lib/externalLinks';
import { useNotifications } from '../../notifications/NotificationContext';
import { useAuth } from '../../auth/AuthContext';
import { errorText, useLoad, useReloadOnFocus } from '../../resource/useLoad';

interface Progress {
  /** Null for a release that Armada does not publish. */
  run: ReleaseRun | null;
  intents: PublishIntent[];
  registries: PackageRegistry[];
  propagations: Propagation[];
  /** The GitHub workflow that publishes it, for a vessel set up that way. */
  workflow: ReleaseWorkflow | null;
}

/**
 * How a release that Armada publishes is doing: the question it waits with, each step in words, each package at its
 * registry, and the repositories that are updated after it. Nothing is shown for a release that is only a record.
 */
export function ReleaseProgress({ releaseId, title, approvalId, canManage }: { releaseId: string; title: string; approvalId: string | null; canManage: boolean }) {
  const { t, formatRelativeTime } = useLocale();
  const { pushToast } = useNotifications();
  const { user } = useAuth();
  const router = useRouter();
  const { confirm, dialog } = useConfirm('release-progress-confirm');
  const [withdrawing, setWithdrawing] = useState(false);
  const [reason, setReason] = useState('');
  const [asked, setAsked] = useState<string | null>(null);
  const { data, error, reload } = useLoad<Progress>(async () => {
    const run = await getReleaseRun(releaseId).catch((err: unknown) => {
      if (isApiStatus(err, 404)) return null;
      throw err;
    });
    if (!run) return { run: null, intents: [], registries: [], propagations: [], workflow: null };
    const [intents, registries, propagations, workflow] = await Promise.all([
      listAll((page) => listPublishIntents(page, releaseId)).then((r) => r.objects ?? []),
      listAll(listRegistries).then((r) => r.objects ?? []).catch(() => [] as PackageRegistry[]),
      listAll((page) => listPropagations(page, releaseId)).then((r) => r.objects ?? []).catch(() => [] as Propagation[]),
      getReleaseWorkflow(releaseId).catch(() => null),
    ]);
    return { run, intents, registries, propagations, workflow };
  }, [releaseId], { live: ['release.', 'propagation.'], fallbackError: t('The progress of this release could not be read.') });
  useReloadOnFocus(reload);

  const run = data?.run;
  if (error) return <FieldCard title={t('Progress')}><AppText color="danger" accessibilityRole="alert" style={resourceStyles.pad}>{error}</AppText><Button label={t('Try again')} variant="secondary" onPress={() => void reload()} /></FieldCard>;
  if (!data || !run) return null;

  const mayAct = canManage || (!!run.userId && run.userId === user?.user?.id);
  const word = RELEASE_RUN_BADGE[run.state];
  const can = releaseActions(run);
  const withdrawable = canWithdraw(run, data.intents);
  const version = releaseVersionOf(run);
  // The question the release waits with comes before the one a link names, which may have gone stale since.
  const open = openApprovalId(run) ?? asked ?? approvalId;
  const registryName = (id: string) => data.registries.find((registry) => registry.id === id)?.name ?? id;

  async function act(send: () => Promise<unknown>, done: string) {
    try {
      await send();
      pushToast('success', done);
    } catch (err: unknown) {
      pushToast('error', errorText(err, t('Action failed.')));
    }
    await reload();
  }

  const retry = () => confirm({
    title: t('Try again'),
    message: t('The step runs again. Armada first asks each registry what it already has, so nothing is published twice.'),
    confirmLabel: t('Try again'),
    onConfirm: () => act(() => retryRelease(run.releaseId), t('The release goes on.')),
  });
  const accept = () => confirm({
    title: t('Go on anyway'),
    message: t('You accept what stopped the release: {{reason}}', { reason: run.message ?? t('No reason was given.') }),
    confirmLabel: t('Go on anyway'),
    danger: true,
    onConfirm: () => act(() => retryRelease(run.releaseId, { accept: true }), t('The release goes on.')),
  });
  const cancel = () => confirm({
    title: t('Stop this release'),
    message: t('What a registry already has stays there. The release cannot be started again.'),
    confirmLabel: t('Stop this release'),
    danger: true,
    onConfirm: () => act(() => cancelRelease(run.releaseId), t('The release was stopped.')),
  });

  async function withdraw() {
    setWithdrawing(false);
    await act(async () => { setAsked((await withdrawRelease(releaseId, { reason: reason.trim() })).id); }, t('Asked. Approve the withdrawal above.'));
    setReason('');
  }

  return (
    <View testID="release-progress">
      {open ? (
        <FieldCard title={t('Release approval')} testID="release-approval">
          <View style={resourceStyles.pad}>
            <ReleaseApprovalBody key={open} approvalId={open} title={title} path={`/releases/${releaseId}?approval=${open}`} onChanged={() => void reload()} />
          </View>
        </FieldCard>
      ) : null}
      {run.message && (run.state === 'Failed' || (run.state === 'WaitingForPerson' && run.stage !== 'ApproveVersion'))
        ? <Banner tone={run.state === 'Failed' ? 'danger' : 'warning'} title={t(word.text)} message={run.message} testID="release-stopped" /> : null}
      {mayAct && (can.retry || can.cancel || withdrawable) ? (
        <ActionBar>
          {can.retry ? <Button label={t('Try again')} style={resourceStyles.action} onPress={retry} testID="release-retry" /> : null}
          {can.accept ? <Button label={t('Go on anyway')} variant="secondary" style={resourceStyles.action} onPress={accept} testID="release-accept" /> : null}
          {can.cancel ? <Button label={t('Stop this release')} variant="ghost" style={resourceStyles.action} onPress={cancel} testID="release-cancel" /> : null}
          {withdrawable ? <Button label={t('Withdraw')} variant="ghost" style={resourceStyles.action} onPress={() => setWithdrawing(true)} testID="release-withdraw" /> : null}
        </ActionBar>
      ) : null}
      <FieldCard title={[version, t(word.text)].filter(Boolean).join(' \u2022 ')} testID="release-steps">
        {run.dryRun ? <AppText muted style={resourceStyles.pad}>{t('This is a dry run: nothing is pushed and no tag is made.')}</AppText> : null}
        {stageStandings(run).map(({ stage, standing }) => {
          const badge = stageBadge(run, standing);
          const since = standing === 'now' || standing === 'stopped' ? t('Since {{time}}', { time: formatRelativeTime(run.stageEnteredUtc ?? run.createdUtc) }) : null;
          return (
            <ResourceRow
              key={stage}
              title={t(RELEASE_STAGE_TEXT[stage].name)}
              subtitle={since ? `${since} \u2022 ${t(RELEASE_STAGE_TEXT[stage].detail)}` : t(RELEASE_STAGE_TEXT[stage].detail)}
              badge={{ label: t(badge.text), tone: badge.tone }}
              testID={`release-step-${stage}`}
            />
          );
        })}
      </FieldCard>
      {run.packages.length > 0 ? (
        <FieldCard title={`${t('Packages')} (${run.packages.length})`} testID="release-run-packages">
          {run.packages.map((item) => {
            const intent = data.intents.find((row) => row.registryId === item.registryId && row.package === item.package);
            const state = intent ? PUBLISH_INTENT_BADGE[intent.state] : null;
            return <ResourceRow key={item.ordinal} title={item.package} subtitle={[registryName(item.registryId), intent?.reason].filter(Boolean).join(' \u2022 ')} badge={state ? { label: t(state.text), tone: state.tone } : null} />;
          })}
        </FieldCard>
      ) : null}
      {data.workflow ? (
        <FieldCard title={t('GitHub workflow')} testID="release-workflow">
          <ResourceRow
            title={data.workflow.workflow ?? data.workflow.tagName}
            subtitle={data.workflow.message ?? undefined}
            badge={{ label: t(WORKFLOW_STATE_BADGE[data.workflow.state].text), tone: WORKFLOW_STATE_BADGE[data.workflow.state].tone }}
            onPress={data.workflow.runUrl ? () => confirmOpenExternalUrl(data.workflow!.runUrl!, t) : undefined}
          />
        </FieldCard>
      ) : null}
      {data.propagations.map((propagation) => (
        <FieldCard key={propagation.id} title={t('Repositories that use it')} testID={`release-propagation-${propagation.id}`}>
          {propagation.targets.map((target) => (
            <ResourceRow
              key={target.vesselId}
              title={target.vesselName}
              subtitle={dependentText(t, target)}
              badge={{ label: t(PROPAGATION_TARGET_BADGE[target.state].text), tone: PROPAGATION_TARGET_BADGE[target.state].tone }}
              onPress={target.voyageId ? () => router.push(`/voyages/${target.voyageId}` as Href) : undefined}
            />
          ))}
          {mayAct && propagation.leftForPersonCount > 0 ? (
            <Button label={t('These are taken care of')} variant="secondary" onPress={() => void act(() => settlePropagation(propagation.id), t('Closed. Needs You no longer lists them.'))} testID="release-settle" />
          ) : null}
        </FieldCard>
      ))}
      <BottomSheet open={withdrawing} title={t('Withdraw {{version}}', { version })} onClose={() => setWithdrawing(false)} closeLabel={t('Cancel')} testID="release-withdraw-sheet">
        <TextField label={t('Reason')} hint={t('Armada asks for an approval first. New installs no longer find the version; whoever has it keeps it.')} value={reason} onChangeText={setReason} multiline testID="release-withdraw-reason" />
        <Button label={t('Ask to withdraw')} variant="danger" disabled={!reason.trim()} onPress={() => void withdraw()} testID="release-withdraw-send" />
      </BottomSheet>
      {dialog}
    </View>
  );
}
