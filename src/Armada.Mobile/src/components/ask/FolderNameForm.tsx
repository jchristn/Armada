import { useState } from 'react';
import { MAX_FOLDER_NAME } from '@dashboard/lib/conversationFolders';
import { useLocale } from '../../i18n/LocaleContext';
import { Button } from '../ui/Button';
import { TextField } from '../ui/TextField';

/** The name of a new folder, or a new name for one. Mount it anew for another folder. */
export function FolderNameForm({ initial = '', submitLabel, onSubmit, onCancel }: { initial?: string; submitLabel: string; onSubmit: (name: string) => void; onCancel: () => void }) {
  const { t } = useLocale();
  const [name, setName] = useState(initial);
  const submit = () => { if (name.trim()) onSubmit(name.trim()); };
  return (
    <>
      <TextField label={t('Folder name')} value={name} maxLength={MAX_FOLDER_NAME} onChangeText={setName} autoFocus returnKeyType="done" onSubmitEditing={submit} testID="ask-folder-name" />
      <Button label={submitLabel} onPress={submit} disabled={!name.trim()} testID="ask-folder-name-save" />
      <Button label={t('Cancel')} variant="ghost" onPress={onCancel} />
    </>
  );
}
