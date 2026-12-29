import { useId, useRef } from 'react';
import type { ConversationFolder } from 'armada-ai-client/types/models';
import { useLocale } from '../../context/LocaleContext';
import { useDialog } from '../../lib/dialogA11y';
import { folderDeleteText, isFolderEmpty } from '../../lib/folderText';
import ModalHeader from '../shared/ModalHeader';

interface AskFolderDeleteDialogProps {
  /** The folder to delete; null keeps the dialog closed. */
  folder: ConversationFolder | null;
  onDelete: (keepConversations: boolean) => void;
  onClose: () => void;
}

/** Delete a folder with everything in it, or only the folder. The counts cover everything below it. */
export default function AskFolderDeleteDialog({ folder, onDelete, onClose }: AskFolderDeleteDialogProps) {
  const { t } = useLocale();
  const panelRef = useRef<HTMLDivElement>(null);
  const titleId = useId();
  const textId = useId();
  useDialog(panelRef, !!folder, onClose);
  if (!folder) return null;
  const empty = isFolderEmpty(folder);
  const closeTitle = t('Close this dialog without making any change. Escape does the same.');
  return (
    <div className="modal-overlay" onClick={onClose}>
      <div ref={panelRef} role="alertdialog" aria-modal="true" aria-labelledby={titleId} aria-describedby={textId} tabIndex={-1} className="modal-box" onClick={(e) => e.stopPropagation()}>
        <ModalHeader onClose={onClose} closeTitle={closeTitle}><h3 id={titleId}>{t('Delete folder')}</h3></ModalHeader>
        <p id={textId} className="ask-folder-delete-text">{folderDeleteText(t, folder)}</p>
        <div className="modal-actions">
          <button type="button" className="btn" onClick={onClose} title={closeTitle}>{t('Cancel')}</button>
          {!empty && <button type="button" className="btn" onClick={() => onDelete(true)} title={t('Delete only this folder. What is in it moves up one level.')}>{t('Keep the conversations')}</button>}
          <button type="button" className="btn btn-danger" onClick={() => onDelete(false)} title={t('Go ahead with the action described above. Read the message first: it may not be reversible.')}>{empty ? t('Delete') : t('Delete everything')}</button>
        </div>
      </div>
    </div>
  );
}
