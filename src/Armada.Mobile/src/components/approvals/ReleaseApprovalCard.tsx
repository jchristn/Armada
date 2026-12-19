import { useState } from 'react';
import { Pressable, StyleSheet, View } from 'react-native';
import { approveRelease, clearElevation, getReleaseApproval, listRegistries, rejectRelease } from 'armada-ai-client';
import { listAll } from 'armada-ai-client/paging';
import type { PackageRegistry, ReleaseApproval, ReleaseApprovalLine } from 'armada-ai-client/types/models';
import { INBOX_KINDS } from '@dashboard/lib/inboxKinds';
import { changeGroups, permanenceTexts, versionChoices } from '@dashboard/lib/releaseAnswer';
import { alternativeText, approvalParts, versionError } from '@dashboard/lib/releases';
import { isOpen } from '../../approvals/decisions';
import { useLocale } from '../../i18n/LocaleContext';
import { useApprovals } from '../../notifications/ApprovalsContext';
import { useLoad } from '../../resource/useLoad';
import { useTheme } from '../../theme/ThemeContext';
import { MIN_TOUCH, radius, spacing } from '../../theme/typography';
import { AppText } from '../ui/AppText';
import { Banner } from '../ui/Banner';
import { Button } from '../ui/Button';
import { ConfirmDialog } from '../ui/ConfirmDialog';
import { Icon } from '../ui/Icon';
import { TextField } from '../ui/TextField';
import { DecisionStatus } from './DecisionStatus';
import { DenySheet } from './DenySheet';

/** Changes of a group that are shown before the person asks for all. */
const SHORT_LIST = 5;
const ANOTHER = 'another';

interface ReleaseApprovalBodyProps {
  approvalId: string;
  /** What is asked, for the answer's status line. */
  title: string;
  path: string | null;
  onChanged: () => void;
}

/** A titled list of lines, shortened until the person asks for the rest. */
function Lines({ title, lines, more = 0, testID }: { title: string; lines: ReleaseApprovalLine[]; more?: number; testID?: string }) {
  const { t } = useLocale();
  const [all, setAll] = useState(false);
  if (lines.length === 0) return null;
  const shown = all ? lines : lines.slice(0, SHORT_LIST);
  return (
    <View style={styles.group} testID={testID}>
      <AppText variant="label" accessibilityRole="header">{`${title} (${lines.length})`}</AppText>
      {shown.map((line) => (
        <View key={line.ordinal}>
          <AppText>{line.label}</AppText>
          {line.detail ? <AppText variant="caption" muted>{line.detail}</AppText> : null}
        </View>
      ))}
      {more > 0 ? <AppText variant="caption" muted>{t('{{count}} more changes are not listed here.', { count: more })}</AppText> : null}
      {lines.length > shown.length ? <Button label={t('Show all {{count}}', { count: lines.length })} variant="ghost" onPress={() => setAll(true)} style={styles.noMargin} testID={testID ? `${testID}-all` : undefined} /> : null}
    </View>
  );
}

/** One version to pick. */
function VersionOption({ label, detail, mark, selected, onPress, testID }: { label: string; detail?: string; mark?: string | null; selected: boolean; onPress: () => void; testID: string }) {
  const { colors } = useTheme();
  const shown = mark ? `${label} (${mark})` : label;
  return (
    <Pressable
      testID={testID}
      accessibilityRole="radio"
      accessibilityLabel={[shown, detail].filter(Boolean).join('. ')}
      accessibilityState={{ checked: selected }}
      onPress={onPress}
      style={[styles.option, { borderColor: selected ? colors.primary : colors.border, backgroundColor: colors.surface }]}
    >
      <View style={styles.optionText}>
        <AppText variant="label">{shown}</AppText>
        {detail ? <AppText variant="caption" muted>{detail}</AppText> : null}
      </View>
      {selected ? <Icon name="checkmark" color="primary" /> : null}
    </Pressable>
  );
}

/**
 * What a person approves about a release: the number and its alternatives, what changed, where the packages go and what
 * cannot be undone. An approval drops the proof the session holds, so the device checks the person again for each one.
 */
export function ReleaseApprovalBody({ approvalId, title, path, onChanged }: ReleaseApprovalBodyProps) {
  const { t } = useLocale();
  const { decide, decisionFor } = useApprovals();
  const decision = decisionFor(INBOX_KINDS.releaseApproval, approvalId);
  const busy = isOpen(decision);
  const { data: loaded, loading, error, reload } = useLoad<{ approval: ReleaseApproval; registries: PackageRegistry[] }>(async () => {
    const [approval, registries] = await Promise.all([getReleaseApproval(approvalId), listAll(listRegistries).then((r) => r.objects ?? []).catch(() => [])]);
    return { approval, registries };
  }, [approvalId], { live: ['release.approval'], fallbackError: t('This request could not be read.') });
  const [choice, setChoice] = useState<string | null>(null);
  const [typed, setTyped] = useState('');
  const [confirming, setConfirming] = useState(false);
  const [why, setWhy] = useState('');
  const [denying, setDenying] = useState(false);

  if (!loaded) {
    if (loading) return <AppText variant="caption" muted>{t('Loading...')}</AppText>;
    return (
      <>
        <AppText variant="caption" color="danger" accessibilityRole="alert">{error || t('This request could not be read.')}</AppText>
        <Button label={t('Try again')} variant="secondary" onPress={() => void reload()} style={styles.noMargin} />
      </>
    );
  }

  const data = loaded.approval;
  const withdrawal = data.kind === 'Withdrawal';
  const lost = data.kind === 'LostPush';
  const asksVersion = !withdrawal && !lost;
  const parts = approvalParts(data);
  const groups = changeGroups(data);
  const places = parts.packages.map((line) => ({ ...line, detail: loaded.registries.find((registry) => registry.id === line.reference)?.name ?? line.detail }));
  const permanent = permanenceTexts(t, data, loaded.registries);
  const picked = choice ?? data.proposedVersion ?? '';
  const version = !asksVersion ? data.currentVersion ?? '' : picked === ANOTHER ? typed.trim() : picked;
  const valid = lost ? why.trim() !== '' : withdrawal || versionError(version) === null;

  async function answer(done: string, send: () => Promise<unknown>) {
    await decide({ kind: INBOX_KINDS.releaseApproval, itemId: approvalId, title, path, done, send: async () => { await send(); return true; } });
    // Also after a refusal: when more work landed, this question is closed and a new one was asked.
    await reload();
    onChanged();
  }

  function approve() {
    setConfirming(false);
    const done = lost ? t('The push was declared lost. The release ended.') : withdrawal ? t('Approved. Armada takes {{version}} back.', { version }) : t('Approved. Armada publishes {{version}}.', { version });
    void answer(done, () => {
      clearElevation();
      return approveRelease(approvalId, lost ? { comment: why.trim() } : withdrawal ? {} : { version });
    });
  }

  return (
    <View style={styles.body} testID={`release-approval-${approvalId}`}>
      <View>
        <AppText variant="heading" accessibilityRole="header">{lost ? `${t('Lost push to decide')}: ${version}` : withdrawal ? t('Withdraw {{version}}', { version }) : data.proposedVersion}</AppText>
        {!asksVersion ? null : <AppText variant="caption" muted>{data.currentVersion ? t('The last release is {{version}}.', { version: data.currentVersion }) : t('This is the first release.')}</AppText>}
      </View>
      {data.reason ? <AppText>{t(data.reason)}</AppText> : null}
      {data.state !== 'Open' ? (
        <AppText muted testID="release-approval-closed">{data.state === 'Stale' ? t('More work landed, so Armada asks again with the new changes.') : t('This no longer waits for an answer.')}</AppText>
      ) : null}
      {lost && data.state === 'Open' ? <TextField label={t('Why the push is lost')} value={why} onChangeText={setWhy} testID="release-lost-why" /> : null}
      {asksVersion && data.state === 'Open' ? (
        <View accessibilityRole="radiogroup" accessibilityLabel={t('Version')} style={styles.group}>
          {versionChoices(data).map((line) => (
            <VersionOption
              key={line.label}
              label={line.label}
              detail={line.reference ? alternativeText(t, line, data.currentVersion) : undefined}
              mark={line.label === data.proposedVersion ? t('Proposed') : null}
              selected={picked === line.label}
              onPress={() => setChoice(line.label)}
              testID={`release-version-${line.label}`}
            />
          ))}
          <VersionOption label={t('Another number')} selected={picked === ANOTHER} onPress={() => setChoice(ANOTHER)} testID="release-version-another" />
          {picked === ANOTHER ? (
            <TextField
              label={t('Version')}
              value={typed}
              onChangeText={setTyped}
              autoCapitalize="none"
              autoCorrect={false}
              error={typed.trim() && !valid ? t(versionError(typed)!) : null}
              testID="release-version-typed"
            />
          ) : null}
        </View>
      ) : null}
      <Lines title={lost ? t('Where it may be published') : withdrawal ? t('Taken back from') : t('Published to')} lines={places} testID="release-packages" />
      {groups.map((group, index) => <Lines key={group.key} title={t(group.text)} lines={group.lines} more={index === groups.length - 1 ? parts.unlisted : 0} testID={`release-changes-${group.key}`} />)}
      <Lines title={t('Files that change')} lines={parts.files.map((line) => ({ ...line, detail: null }))} testID="release-files" />
      {data.firstRelease && parts.packages.length > 0 ? <AppText>{t('The first release takes the names of the packages for good.')}</AppText> : null}
      {permanent.length > 0 ? <Banner tone="warning" title={lost ? t('What happens') : t('This cannot be undone')} message={permanent.join('\n')} testID="release-permanence" /> : null}
      <DecisionStatus decision={decision} />
      {data.state === 'Open' ? (
        <View style={styles.actions}>
          {lost ? null : <Button label={t('Deny')} variant="secondary" onPress={() => setDenying(true)} disabled={busy} testID={`release-deny-${approvalId}`} style={styles.noMargin} />}
          <Button
            label={lost ? t('Declare the push lost') : withdrawal ? t('Withdraw {{version}}', { version }) : valid ? t('Approve {{version}}', { version }) : t('Approve')}
            variant={asksVersion ? 'primary' : 'danger'}
            onPress={() => setConfirming(true)}
            disabled={busy || !valid}
            busy={busy}
            testID={`release-approve-${approvalId}`}
            style={styles.noMargin}
          />
        </View>
      ) : null}
      <ConfirmDialog
        open={confirming}
        title={lost ? t('Declare the push lost') : withdrawal ? t('Withdraw {{version}}?', { version }) : t('Publish {{version}}?', { version })}
        message={`${lost ? permanent.join(' ') : withdrawal ? t('New installs no longer find it. Whoever has it keeps it.') : t('Nobody can take a published version back.')} ${t('Your phone checks that it is you before anything is sent.')}`}
        confirmLabel={lost ? t('Declare the push lost') : withdrawal ? t('Withdraw') : t('Approve')}
        cancelLabel={t('Cancel')}
        danger={!asksVersion}
        onConfirm={approve}
        onCancel={() => setConfirming(false)}
        testID="release-confirm-approval"
      />
      <DenySheet open={denying} onClose={() => setDenying(false)} onDeny={(comment) => void answer(t('Denied "{{title}}".', { title }), () => rejectRelease(approvalId, comment ? { comment } : {}))} />
    </View>
  );
}

const styles = StyleSheet.create({
  body: { gap: spacing.md },
  group: { gap: spacing.xs },
  option: { flexDirection: 'row', alignItems: 'center', gap: spacing.sm, minHeight: MIN_TOUCH, borderWidth: 1, borderRadius: radius.md, paddingHorizontal: spacing.md, paddingVertical: spacing.sm },
  optionText: { flex: 1, gap: 2 },
  actions: { flexDirection: 'row', flexWrap: 'wrap', justifyContent: 'flex-end', gap: spacing.sm },
  noMargin: { marginBottom: 0 },
});
