import { useEffect, useId, useRef, useState } from 'react';
import { useLocale } from '../../context/LocaleContext';
import { useDialog } from '../../lib/dialogA11y';
import { folderChoices, MAX_FOLDER_DEPTH, MAX_FOLDER_NAME, type DragItem, type FolderList } from '../../lib/conversationFolders';
import { folderRefusal } from '../../lib/folderText';
import ModalHeader from '../shared/ModalHeader';

interface AskFolderPickerProps {
  /** What is to be moved; null keeps the dialog closed. */
  item: DragItem | null;
  list: FolderList;
  onMove: (folderId: string | null) => void;
  /** Create a folder in `parentId` and move into it. */
  onCreate: (name: string, parentId: string | null) => void;
  onClose: () => void;
}

/** "Move to folder": every folder with its path, no folder, or a new one. */
export default function AskFolderPicker({ item, list, onMove, onCreate, onClose }: AskFolderPickerProps) {
  const { t } = useLocale();
  const [chosen, setChosen] = useState<string>('');
  const [name, setName] = useState('');
  const panelRef = useRef<HTMLDivElement>(null);
  const titleId = useId();
  const groupId = useId();
  useDialog(panelRef, !!item, onClose);
  useEffect(() => { setChosen(''); setName(''); }, [item]);
  if (!item) return null;

  const choices = folderChoices(list, item);
  const parent = choices.find((c) => c.folder.id === chosen);
  const tooDeep = !!parent && parent.folder.depth >= MAX_FOLDER_DEPTH;
  const newName = name.trim();
  const canCreate = item.kind === 'conversations' && !tooDeep;
  return (
    <div className="modal-overlay" onClick={onClose}>
      <div ref={panelRef} role="dialog" aria-modal="true" aria-labelledby={titleId} tabIndex={-1} className="modal-box ask-folder-picker" onClick={(e) => e.stopPropagation()}>
        <ModalHeader onClose={onClose} closeTitle={t('Close this dialog without making any change. Escape does the same.')}><h3 id={titleId}>{t('Move to folder')}</h3></ModalHeader>
        <form onSubmit={(e) => {
          e.preventDefault();
          if (newName && canCreate) onCreate(newName, chosen || null);
          else onMove(chosen || null);
        }}
        >
          <div className="ask-folder-choices" role="radiogroup" aria-labelledby={titleId}>
            <label className="ask-folder-choice">
              <input type="radio" name={groupId} checked={chosen === ''} onChange={() => setChosen('')} />
              {item.kind === 'folder' ? t('Top level') : t('No folder')}
            </label>
            {choices.map(({ folder, path, refused }) => {
              const why = refused && refused !== 'nothing' ? folderRefusal(t, refused) : undefined;
              return (
                <label key={folder.id} data-i18n-skip="true" className={`ask-folder-choice${why ? ' is-disabled' : ''}`} style={{ paddingInlineStart: `${folder.depth * 1.1}rem` }} title={why ?? path}>
                  <input type="radio" name={groupId} checked={chosen === folder.id} disabled={!!why} aria-label={path} onChange={() => setChosen(folder.id)} />
                  <span className="folder-icon" aria-hidden="true" />
                  <span className="ask-thread-name">{folder.name}</span>
                </label>
              );
            })}
          </div>
          {item.kind === 'conversations' && (
            <label className="ask-folder-new">
              {t('New folder here')}
              <input value={name} maxLength={MAX_FOLDER_NAME} disabled={tooDeep} placeholder={t('Folder name')} title={tooDeep ? folderRefusal(t, 'too-deep') : t('Type a name to create a folder in the chosen place and move there.')} onChange={(e) => setName(e.target.value)} />
            </label>
          )}
          <div className="modal-actions">
            <button type="button" className="btn" onClick={onClose} title={t('Close this dialog without making any change. Escape does the same.')}>{t('Cancel')}</button>
            <button type="submit" className="btn btn-primary" title={t('Go ahead with the action described above.')}>{newName && canCreate ? t('Create and move') : t('Move')}</button>
          </div>
        </form>
      </div>
    </div>
  );
}
