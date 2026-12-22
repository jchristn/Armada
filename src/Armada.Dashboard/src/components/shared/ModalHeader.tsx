import type { CSSProperties, ReactNode } from 'react';
import CloseButton from './CloseButton';
import { useLocale } from '../../context/LocaleContext';

interface ModalHeaderProps {
  /** The heading row's content, usually the dialog's h3. */
  children: ReactNode;
  onClose: () => void;
  /** Already-localized hover text of the X; defaults to the dialog close text. */
  closeTitle?: string;
  /** Disables the X, for example while a request is in flight. */
  closeDisabled?: boolean;
  className?: string;
  style?: CSSProperties;
}

/** Header row of a legacy `.modal` dialog: the heading on the left and the shared X in the upper right. */
export default function ModalHeader({ children, onClose, closeTitle, closeDisabled, className, style }: ModalHeaderProps) {
  const { t } = useLocale();
  return (
    <div className={`modal-header${className ? ` ${className}` : ''}`} style={style}>
      <div className="modal-header-main">{children}</div>
      <CloseButton className="modal-header-close" onClick={onClose} disabled={closeDisabled} title={closeTitle ?? t('Close this dialog. Anything not saved yet is discarded.')} />
    </div>
  );
}
