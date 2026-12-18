import { useState } from 'react';
import { apiErrorMessage, revokeAuthority } from 'armada-ai-client';
import type { AuthorityItem } from 'armada-ai-client/types/models';
import { useLocale } from '../../context/LocaleContext';
import { permissionName, scopeText } from '../../lib/approvals';
import ApprovalFacts from '../approvals/ApprovalFacts';
import DialogShell from '../shared/DialogShell';

/** Take a permission back. The employee asks first from then on, and so does everybody it passed the permission to. */
export default function RevokeAuthorityDialog({ item, employeeName, onClose, onRevoked }: { item: AuthorityItem; employeeName: string; onClose: () => void; onRevoked: () => void }) {
  const { t } = useLocale();
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');

  async function revoke() {
    setBusy(true);
    setError('');
    try {
      await revokeAuthority(item.employeeId, item.id);
      onRevoked();
    } catch (err: unknown) {
      setError(apiErrorMessage(err, t('The permission was not taken back.')));
      setBusy(false);
    }
  }

  return (
    <DialogShell open title={t('Take this permission back?')} subtitle={t('It stops at once, also for employees it was passed on to. They ask you first from now on.')} onClose={onClose} dismissible={!busy}
      footer={(
        <>
          <button type="button" className="btn" onClick={onClose} disabled={busy}>{t('Cancel')}</button>
          <button type="button" className="btn btn-danger" onClick={() => void revoke()} disabled={busy}>{busy ? t('Working...') : t('Take back')}</button>
        </>
      )}>
      {error && <div className="alert alert-error" role="alert">{error}</div>}
      <ApprovalFacts facts={[
        { key: 'who', label: t('Who'), value: employeeName || item.employeeId },
        { key: 'what', label: t('May do without asking'), value: permissionName(t, item.kind) },
        { key: 'where', label: t('Where'), value: scopeText(t, item.scopes) },
      ]} />
    </DialogShell>
  );
}
