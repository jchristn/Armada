import { useRouter, type Href } from 'expo-router';
import { useState } from 'react';
import { StyleSheet, View } from 'react-native';
import { createFreeze, previewFreeze, releaseFreeze } from 'armada-ai-client';
import type { Freeze, FreezeScope, FreezeWork } from 'armada-ai-client/types/models';
import { FREEZE_SCOPE_TEXT, heldWorkHref } from '@dashboard/lib/freezes';
import { useLocale } from '../../i18n/LocaleContext';
import { appPathFromLink } from '../../navigation/deepLinks';
import { errorText, useLoad } from '../../resource/useLoad';
import { spacing } from '../../theme/typography';
import { statusTone } from '../ask/statusTone';
import { AppText } from '../ui/AppText';
import { BottomSheet } from '../ui/BottomSheet';
import { Button } from '../ui/Button';
import { ListRow } from '../ui/ListRow';
import { SelectField } from '../ui/SelectSheet';
import { StatusBadge } from '../ui/StatusBadge';
import { SwitchRow } from '../ui/SwitchRow';
import { TextField } from '../ui/TextField';

/** The work a freeze holds: the counts, and the first pieces by name. */
export function FreezeWorkList({ work, onOpen }: { work: FreezeWork; onOpen?: () => void }) {
  const { t } = useLocale();
  const router = useRouter();
  const items = [...work.running, ...work.held];
  const rest = work.heldCount + work.runningCount - items.length;
  return (
    <View testID="freeze-work">
      <AppText>{t('{{held}} waiting, {{running}} running', { held: work.heldCount, running: work.runningCount })}</AppText>
      {items.map((item) => {
        const path = appPathFromLink(heldWorkHref(item));
        return (
          <ListRow
            key={`${item.kind}:${item.id}`}
            title={item.title || item.id}
            accessory={<StatusBadge label={t(item.status)} tone={statusTone(item.status)} />}
            accessibilityValue={t(item.status)}
            onPress={path ? () => { onOpen?.(); router.push(path as Href); } : undefined}
          />
        );
      })}
      {rest > 0 ? <AppText variant="caption" muted>{t('and {{count}} more', { count: rest })}</AppText> : null}
    </View>
  );
}

/** Stop work until a person releases it. It shows what would stop before anything does. Mounted only while open. */
export function PlaceFreezeSheet({ scopes, scopeId, name, onClose, onPlaced }: {
  /** What can be frozen from here, the suggested one first. */
  scopes: FreezeScope[];
  /** The employee or the lineage, for the scopes that name one. */
  scopeId?: string | null;
  name?: string | null;
  onClose: () => void;
  onPlaced: () => void;
}) {
  const { t } = useLocale();
  const [scope, setScope] = useState<FreezeScope>(scopes[0]);
  const [cancel, setCancel] = useState(false);
  const [reason, setReason] = useState('');
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');
  const target = scope === 'Tenant' || scope === 'Server' ? null : scopeId ?? null;
  const preview = useLoad(() => previewFreeze({ scope, scopeId: target, cancel }), [scope, target, cancel], { fallbackError: t('What would stop could not be read.') });

  async function place() {
    setBusy(true);
    setError('');
    try {
      await createFreeze({ scope, scopeId: target, cancel, reason: reason.trim() });
      onPlaced();
    } catch (err: unknown) {
      setError(errorText(err, t('Nothing was frozen.')));
      setBusy(false);
    }
  }

  return (
    <BottomSheet
      open
      title={name ? t('Freeze {{name}}?', { name }) : t('Freeze work')}
      onClose={() => { if (!busy) onClose(); }}
      closeLabel={t('Cancel')}
      testID="freeze-sheet"
      footer={(
        <>
          <Button label={t('Freeze')} variant="danger" onPress={() => void place()} disabled={!reason.trim()} busy={busy} testID="freeze-confirm" />
          <Button label={t('Cancel')} variant="ghost" onPress={onClose} disabled={busy} />
        </>
      )}
    >
      {error ? <AppText color="danger" accessibilityRole="alert">{error}</AppText> : null}
      {scopes.length > 1 ? (
        <SelectField<FreezeScope> label={t('What to freeze')} value={scope} onChange={setScope} closeLabel={t('Close')} options={scopes.map((value) => ({ value, label: t(FREEZE_SCOPE_TEXT[value]) }))} testID="freeze-scope" />
      ) : null}
      <SwitchRow label={t('Also stop what runs now. What it did so far is kept.')} value={cancel} onChange={setCancel} testID="freeze-cancel" />
      <TextField label={t('Reason')} value={reason} onChangeText={setReason} maxLength={500} placeholder={t('For example: the release must wait.')} hint={t('Everybody who finds their work waiting reads this.')} testID="freeze-reason" />
      <AppText variant="label" accessibilityRole="header" style={styles.head}>{t('What this stops')}</AppText>
      {preview.data ? <FreezeWorkList work={preview.data.work} onOpen={onClose} /> : <AppText muted color={preview.error ? 'danger' : undefined}>{preview.error || t('Loading...')}</AppText>}
    </BottomSheet>
  );
}

/** End a freeze, so that the work it holds starts again. Mounted only while open. */
export function ReleaseFreezeSheet({ freeze, onClose, onReleased }: { freeze: Freeze; onClose: () => void; onReleased: () => void }) {
  const { t } = useLocale();
  const [note, setNote] = useState('');
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');

  async function release() {
    setBusy(true);
    setError('');
    try {
      await releaseFreeze(freeze.id, note.trim() || null);
      onReleased();
    } catch (err: unknown) {
      setError(errorText(err, t('The freeze was not released.')));
      setBusy(false);
    }
  }

  return (
    <BottomSheet open title={t('Release this freeze?')} onClose={() => { if (!busy) onClose(); }} closeLabel={t('Cancel')} testID="freeze-release-sheet">
      {error ? <AppText color="danger" accessibilityRole="alert">{error}</AppText> : null}
      <AppText>{`${t(FREEZE_SCOPE_TEXT[freeze.scope])}: ${freeze.reason}`}</AppText>
      <AppText muted style={styles.head}>{t('The work that waits starts again.')}</AppText>
      <TextField label={t('Note (optional)')} value={note} onChangeText={setNote} maxLength={500} hint={t('Why it may go on. It is kept with the freeze.')} testID="freeze-release-note" />
      <Button label={t('Release Freeze')} onPress={() => void release()} busy={busy} testID="freeze-release-confirm" />
      <Button label={t('Cancel')} variant="ghost" onPress={onClose} disabled={busy} />
    </BottomSheet>
  );
}

const styles = StyleSheet.create({ head: { marginTop: spacing.sm, marginBottom: spacing.xs } });
