import { useState } from 'react';
import { Pressable, StyleSheet, View } from 'react-native';
import type { ConversationFolder } from 'armada-ai-client/types/models';
import { MAX_FOLDER_DEPTH, findFolder, folderChoices, isWithinFolder, planDrop, type DragItem } from '@dashboard/lib/conversationFolders';
import { folderRefusal } from '@dashboard/lib/folderText';
import type { ConversationFolders } from '../../ask/useConversationList';
import { useLocale } from '../../i18n/LocaleContext';
import { useTheme } from '../../theme/ThemeContext';
import { MIN_TOUCH, spacing } from '../../theme/typography';
import { AppText } from '../ui/AppText';
import { BottomSheet } from '../ui/BottomSheet';
import { Icon, type IconName } from '../ui/Icon';
import { FolderNameForm } from './FolderNameForm';
import { levelIndent } from './folderRowActions';

export interface FolderPickerSheetProps {
  item: DragItem;
  /** The folder it is in now, or null. */
  currentId: string | null;
  folders: ConversationFolders;
  onClose: () => void;
}

/** Where to move conversations or a folder: every folder in its place in the tree, out of folders, or into a new one. */
export function FolderPickerSheet({ item, currentId, folders, onClose }: FolderPickerSheetProps) {
  const { t } = useLocale();
  const [naming, setNaming] = useState(false);
  const { list } = folders;
  // A folder that already holds the deepest level cannot go below another one.
  const branch = item.kind === 'folder' ? list.folders.filter((f) => isWithinFolder(list.folders, f.id, item.id)) : [];
  const levels = Math.max(...branch.map((f) => f.depth), 0) - (branch.length ? Math.min(...branch.map((f) => f.depth)) - 1 : 0);
  const outside = planDrop(list, item, { kind: 'unfiled' });

  async function intoNew(name: string) {
    onClose();
    const created: ConversationFolder | null = await folders.create(name, null);
    if (created) await folders.place(item, { kind: 'into', folderId: created.id });
  }

  return (
    <BottomSheet open title={t('Move to folder...')} onClose={onClose} closeLabel={t('Close')} testID="ask-folder-picker">
      {naming ? (
        <FolderNameForm submitLabel={t('New folder')} onSubmit={(name) => void intoNew(name)} onCancel={() => setNaming(false)} />
      ) : (
        <>
          {levels < MAX_FOLDER_DEPTH ? <PickerRow name={t('New folder')} icon="add" onPress={() => setNaming(true)} testID="ask-folder-pick-new" /> : null}
          <PickerRow
            name={t('No folder')}
            icon="remove-circle-outline"
            selected={!currentId}
            disabled={!currentId || !outside.move}
            onPress={() => { onClose(); void folders.place(item, { kind: 'unfiled' }); }}
            testID="ask-folder-pick-none"
          />
          {folderChoices(list, item).map(({ folder, path, refused }) => (
            <PickerRow
              key={folder.id}
              name={folder.name}
              path={path}
              depth={folder.depth}
              icon="folder"
              selected={folder.id === findFolder(list.folders, currentId)?.id}
              disabled={!!refused}
              reason={refused && folderRefusal(t, refused)}
              onPress={() => { onClose(); void folders.place(item, { kind: 'into', folderId: folder.id }); }}
              testID={`ask-folder-pick-${folder.id}`}
            />
          ))}
        </>
      )}
    </BottomSheet>
  );
}

interface PickerRowProps {
  name: string;
  icon: IconName;
  onPress: () => void;
  testID: string;
  path?: string;
  depth?: number;
  selected?: boolean;
  disabled?: boolean;
  /** Why it cannot be chosen. */
  reason?: string | null;
}

function PickerRow({ name, icon, onPress, testID, path = name, depth = 1, selected = false, disabled = false, reason }: PickerRowProps) {
  const { colors } = useTheme();
  // The path tells folders with the same name apart; for a folder at the top it is only the name again.
  const below = [path !== name ? path : '', reason].filter(Boolean);
  return (
    <Pressable
      accessibilityRole="button"
      accessibilityLabel={[name, ...below].join(', ')}
      accessibilityState={{ disabled, selected }}
      disabled={disabled}
      onPress={onPress}
      testID={testID}
      style={({ pressed }) => [styles.row, { paddingStart: levelIndent(depth), borderBottomColor: colors.border, opacity: pressed ? 0.6 : 1 }]}
    >
      <Icon name={icon} size={20} color={disabled ? 'textMuted' : icon === 'folder' ? 'folder' : 'primary'} />
      <View style={styles.text}>
        <AppText variant="label" muted={disabled}>{name}</AppText>
        {below.map((line) => <AppText key={line} variant="caption" muted>{line}</AppText>)}
      </View>
      {selected ? <Icon name="checkmark" size={20} color="textMuted" /> : null}
    </Pressable>
  );
}

const styles = StyleSheet.create({
  row: { flexDirection: 'row', alignItems: 'center', gap: spacing.md, minHeight: MIN_TOUCH, paddingVertical: spacing.sm, borderBottomWidth: StyleSheet.hairlineWidth },
  text: { flex: 1, gap: 2 },
});
