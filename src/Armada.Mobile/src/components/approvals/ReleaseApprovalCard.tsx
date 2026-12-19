import { useState } from 'react';
import { Pressable, StyleSheet, View } from 'react-native';
import { approveRelease, clearElevation, getReleaseApproval, rejectRelease } from 'armada-ai-client';
import type { ReleaseApproval, ReleaseApprovalLine } from 'armada-ai-client/types/models';
import { INBOX_KINDS } from '@dashboard/lib/inboxKinds';
import { alternativeText, permanenceText, releaseAsk } from '@dashboard/lib/releaseSteps';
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
const VERSION = /^\d+\.\d+\.\d+([-+][0-9A-Za-z.+-]+)?$/;

interface ReleaseApprovalBodyProps {
  approvalId: string;
  /** What is asked, for the answer's status line. */
  title: string;
  path: string | null;
  onChanged: () => void;
}

/** A titled list of lines, shortened until the person asks for the rest. */
function Lines({ title, lines, testID }: { title: string; lines: ReleaseApprovalLine[]; testID?: string }) {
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
          {line.detail ? <AppText variant="caption" muted>{t(line.detail)}</AppText> : null}
        </View>
      ))}
      {lines.length > shown.length ? <Button label={t('Show all {{count}}', { count: lines.length })} variant="ghost" onPress={() => setAll(true)} style={styles.noMargin} testID={testID ? `${testID}-all` : undefined} /> : null}
    </View>
  );
}

/** One version to pick. */
function VersionOption({ label, detail, mark, selected, onPress, testID }: { label: string; detail?: string; mark?: string | null; selected: boolean; onPress: () => void; testID: string }) {
  const { colors } = useTheme();
  return (
    <Pressable
      testID={testID}
      accessibilityRole="radio"
      accessibilityLabel={[label, mark, detail].filter(Boolean).join('. ')}
      accessibilityState={{ checked: selected }}
      onPress={onPress}
      style={[styles.option, { borderColor: selected ? colors.primary : colors.border, backgroundColor: colors.surface }]}
    >
      <View style={styles.optionText}>
        <AppText variant="label">{mark ? `${label} (${mark})` : label}</AppText>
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
  const { data, loading, error, reload } = useLoad<ReleaseApproval>(() => getReleaseApproval(approvalId), [approvalId], { live: ['release.approval'], fallbackError: t('This request could not be read.') });
  const [choice, setChoice] = useState<string | null>(null);
  const [typed, setTyped] = useState('');
  const [confirming, setConfirming] = useState(false);
  const [denying, setDenying] = useState(false);

  if (!data) {
    if (loading) return <AppText variant="caption" muted>{t('Loading...')}</AppText>;
    return (
      <>
        <AppText variant="caption" color="danger" accessibilityRole="alert">{error || t('This request could not be read.')}</AppText>
        <Button label={t('Try again')} variant="secondary" onPress={() => void reload()} style={styles.noMargin} />
      </>
    );
  }

  const withdrawal = data.kind === 'Withdrawal';
  const ask = releaseAsk(data);
  const picked = choice ?? data.proposedVersion ?? '';
  const version = withdrawal ? data.currentVersion ?? '' : picked === ANOTHER ? typed.trim() : picked;
  const valid = withdrawal || VERSION.test(version);

  async function answer(done: string, send: () => Promise<unknown>) {
    await decide({ kind: INBOX_KINDS.releaseApproval, itemId: approvalId, title, path, done, send: async () => { await send(); return true; } });
    // Also after a refusal: when more work landed, this question is closed and a new one was asked.
    await reload();
    onChanged();
  }

  function approve() {
    setConfirming(false);
    const done = withdrawal ? t('Approved. Armada takes {{version}} back.', { version }) : t('Approved. Armada publishes {{version}}.', { version });
    void answer(done, () => {
      clearElevation();
      return approveRelease(approvalId, withdrawal ? {} : { version });
    });
  }

  return (
    <View style={styles.body} testID={`release-approval-${approvalId}`}>
      <View>
        <AppText variant="heading" accessibilityRole="header">{withdrawal ? t('Withdraw {{version}}', { version }) : data.proposedVersion}</AppText>
        {withdrawal ? null : <AppText variant="caption" muted>{data.currentVersion ? t('The last release is {{version}}.', { version: data.currentVersion }) : t('This is the first release.')}</AppText>}
      </View>
      {data.reason ? <AppText>{t(data.reason)}</AppText> : null}
      {data.state !== 'Open' ? (
        <AppText muted testID="release-approval-closed">{data.state === 'Stale' ? t('More work landed, so Armada asks again with the new changes.') : t('This no longer waits for an answer.')}</AppText>
      ) : null}
      {!withdrawal && data.state === 'Open' ? (
        <View accessibilityRole="radiogroup" accessibilityLabel={t('Version')} style={styles.group}>
          {ask.alternatives.map((line) => (
            <VersionOption
              key={line.label}
              label={line.label}
              detail={t(alternativeText(line))}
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
              error={typed.trim() && !valid ? t('Write it as three numbers, for example 1.5.0.') : null}
              testID="release-version-typed"
            />
          ) : null}
        </View>
      ) : null}
      <Lines title={withdrawal ? t('Taken back from') : t('Published to')} lines={ask.packages} testID="release-packages" />
      {ask.changes.map((group) => <Lines key={group.kind} title={t(group.text)} lines={group.lines} testID={`release-changes-${group.kind}`} />)}
      <Lines title={t('Files that change')} lines={ask.files} testID="release-files" />
      {ask.notes.map((line) => <AppText key={line.ordinal} variant="caption">{line.detail ?? line.label}</AppText>)}
      {data.permanenceNote ? <Banner tone="warning" title={t('This cannot be undone')} message={permanenceText(t, data.permanenceNote)} testID="release-permanence" /> : null}
      <DecisionStatus decision={decision} />
      {data.state === 'Open' ? (
        <View style={styles.actions}>
          <Button label={t('Deny')} variant="secondary" onPress={() => setDenying(true)} disabled={busy} testID={`release-deny-${approvalId}`} style={styles.noMargin} />
          <Button
            label={withdrawal ? t('Withdraw {{version}}', { version }) : valid ? t('Approve {{version}}', { version }) : t('Approve')}
            variant={withdrawal ? 'danger' : 'primary'}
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
        title={withdrawal ? t('Withdraw {{version}}?', { version }) : t('Publish {{version}}?', { version })}
        message={`${withdrawal ? t('New installs no longer find it. Whoever has it keeps it.') : t('Nobody can take a published version back.')} ${t('Your phone checks that it is you before anything is sent.')}`}
        confirmLabel={withdrawal ? t('Withdraw') : t('Approve')}
        cancelLabel={t('Cancel')}
        danger={withdrawal}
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
