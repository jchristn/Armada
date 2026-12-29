import { useEffect, useRef, useState } from 'react';
import { StyleSheet, View, type Text } from 'react-native';
import { getConversationFolder } from 'armada-ai-client';
import type { ConversationFolder } from 'armada-ai-client/types/models';
import { folderDeleteText, isFolderEmpty } from '@dashboard/lib/folderText';
import type { ConversationFolders } from '../../ask/useConversationList';
import { useLocale } from '../../i18n/LocaleContext';
import { useTheme } from '../../theme/ThemeContext';
import { radius, spacing } from '../../theme/typography';
import { AppText } from '../ui/AppText';
import { Button } from '../ui/Button';
import { ModalOverlay } from '../ui/ModalOverlay';
import { useModalFocus } from '../ui/useModalFocus';

export interface DeleteFolderDialogProps {
  folder: ConversationFolder;
  folders: ConversationFolders;
  onClose: () => void;
  /** The folder is gone, or part of what it held (`complete` false). */
  onDeleted: (kept: boolean, complete: boolean) => void;
}

/**
 * Deleting a folder: what goes with it, counted for the whole branch, and the choice to keep the conversations. A large
 * folder takes several requests; the dialog stays and says how far it is.
 */
export function DeleteFolderDialog({ folder, folders, onClose, onDeleted }: DeleteFolderDialogProps) {
  const { t } = useLocale();
  const { colors } = useTheme();
  const titleRef = useRef<Text | null>(null);
  const onShow = useModalFocus(true, titleRef);
  const [busy, setBusy] = useState<'keep' | 'delete' | null>(null);
  const [progress, setProgress] = useState<{ deleted: number; remaining: number } | null>(null);
  // The counts in the list may be a moment old, and the person decides by them.
  const [counted, setCounted] = useState<ConversationFolder | null>(null);
  useEffect(() => {
    let cancelled = false;
    getConversationFolder(folder.id)
      .catch(() => null)
      .then((found) => { if (!cancelled) setCounted((current) => current ?? found ?? folder); });
    return () => { cancelled = true; };
  }, [folder]);
  const shown = counted ?? folder;
  const empty = isFolderEmpty(shown);
  const waiting = !counted || !!busy;

  async function run(keep: boolean) {
    setBusy(keep ? 'keep' : 'delete');
    const result = await folders.remove(folder, keep, (deleted, remaining) => setProgress({ deleted, remaining }));
    onClose();
    if (result) onDeleted(keep, result.complete);
  }

  const cancel = () => { if (!busy) onClose(); };
  return (
    <ModalOverlay visible kind="dialog" onRequestClose={cancel} onShow={onShow} contentStyle={styles.host}>
      <View testID="ask-folder-delete" accessibilityViewIsModal style={[styles.card, { backgroundColor: colors.surfaceRaised, borderColor: colors.border }]}>
        <AppText ref={titleRef} variant="heading" accessibilityRole="header">{t('Delete folder')}</AppText>
        <AppText muted>{folderDeleteText(t, shown)}</AppText>
        {progress ? <AppText accessibilityLiveRegion="polite" testID="ask-folder-delete-progress">{t('Deleted {{deleted}} conversations, {{remaining}} left.', { deleted: progress.deleted, remaining: progress.remaining })}</AppText> : null}
        <View style={styles.actions}>
          <Button label={empty ? t('Delete') : t('Delete everything')} variant="danger" busy={busy === 'delete'} disabled={waiting} onPress={() => void run(false)} testID="ask-folder-delete-all" />
          {empty ? null : <Button label={t('Keep the conversations')} variant="secondary" busy={busy === 'keep'} disabled={waiting} onPress={() => void run(true)} testID="ask-folder-delete-keep" />}
          <Button label={t('Cancel')} variant="ghost" disabled={!!busy} onPress={cancel} testID="ask-folder-delete-cancel" />
        </View>
      </View>
    </ModalOverlay>
  );
}

const styles = StyleSheet.create({
  host: { alignItems: 'center', justifyContent: 'center', padding: spacing.xl },
  card: { width: '100%', maxWidth: 480, borderRadius: radius.lg, borderWidth: StyleSheet.hairlineWidth, padding: spacing.xl, gap: spacing.md },
  actions: { marginTop: spacing.sm },
});
