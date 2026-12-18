import { useEffect, useState } from 'react';
import { apiErrorMessage, enumerateExecutives, getCredentialApprovals, listVessels, previewAuthority, updateCredentialApprovals } from 'armada-ai-client';
import { listAll } from 'armada-ai-client/paging';
import type { ContainmentStatement, Credential, LendableApproval, LentApproval, LentApprovalRequest, Vessel } from 'armada-ai-client/types/models';
import DialogShell from '../shared/DialogShell';
import ConfirmDialog from '../shared/ConfirmDialog';
import { useLocale } from '../../context/LocaleContext';
import { containmentText } from '../../lib/serverWords';

/** What each kind lets the agent approve. The English text is the translation key. */
export const APPROVAL_LABELS: Record<LendableApproval, string> = {
  Proposal: 'Approve proposals',
  Deployment: 'Approve deployments',
  MissionReview: 'Approve mission reviews',
  CommandRequest: 'Allow single commands',
};

/** The approvals an owner lends to the agent that uses a token of theirs, with what it did with them. */
export default function LentApprovalsDialog({ credential, onClose }: { credential: Credential; onClose: () => void }) {
  const { t, formatDateTime, formatRelativeTime } = useLocale();
  const [lent, setLent] = useState<LentApproval[] | null>(null);
  const [vessels, setVessels] = useState<Vessel[]>([]);
  const [kind, setKind] = useState<LendableApproval>('Proposal');
  const [vesselId, setVesselId] = useState('');
  const [expires, setExpires] = useState('');
  const [confirming, setConfirming] = useState(false);
  const [containment, setContainment] = useState<ContainmentStatement | null>(null);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');
  const name = credential.name || credential.id;

  useEffect(() => {
    getCredentialApprovals(credential.id).then((result) => setLent(result.approvals)).catch((err) => setError(apiErrorMessage(err, t('The list could not be loaded.'))));
    listAll(listVessels).then((result) => setVessels(result.objects)).catch(() => undefined);
    // Containment is a fact about the server, and the preview of any executive states it.
    enumerateExecutives({ isBuiltIn: true, maxResults: 1 })
      .then((found) => (found.objects[0] ? previewAuthority(found.objects[0].id) : null))
      .then((preview) => setContainment(preview?.containment ?? null)).catch(() => undefined);
  }, [credential.id, t]);

  const place = (id: string | null | undefined) => (id ? vessels.find((vessel) => vessel.id === id)?.name ?? id : t('Every vessel'));

  async function save(approvals: LentApprovalRequest[]) {
    setBusy(true);
    setError('');
    try {
      const result = await updateCredentialApprovals(credential.id, approvals.map((item) => ({ kind: item.kind, vesselId: item.vesselId ?? null, expiresUtc: item.expiresUtc ?? null })));
      setLent(result.approvals);
    } catch (err) {
      setError(apiErrorMessage(err, t('The change could not be saved.')));
    } finally {
      setBusy(false);
    }
  }

  const expiresUtc = expires ? new Date(expires).toISOString() : null;

  return (
    <DialogShell open size="lg" title={t('Approvals lent to {{name}}', { name })} subtitle={t('The agent that uses this token can give these approvals in your name.')} onClose={onClose} dismissible={!busy}>
      {error && <div className="alert alert-warning" role="alert">{error}</div>}
      {lent?.length === 0 && <p className="text-dim">{t('Nothing is lent. The agent must ask you for every approval.')}</p>}
      {lent && lent.length > 0 && (
        <table className="token-list">
          <thead><tr><th>{t('Approval')}</th><th>{t('Vessel')}</th><th>{t('Expires')}</th><th>{t('Last used')}</th><th>{t('Actions')}</th></tr></thead>
          <tbody>
            {lent.map((item, index) => (
              <tr key={`${item.kind}:${item.vesselId ?? ''}`}>
                <td>{t(APPROVAL_LABELS[item.kind] ?? item.kind)}</td>
                <td>{place(item.vesselId)}</td>
                <td>{item.expiresUtc ? formatDateTime(item.expiresUtc) : t('Until you take it back')}</td>
                <td>{item.lastUsedUtc ? formatRelativeTime(item.lastUsedUtc) : t('Never')}</td>
                <td><button type="button" className="btn btn-sm" disabled={busy} onClick={() => { void save(lent.filter((_, i) => i !== index)); }}>{t('Take back')}</button></td>
              </tr>
            ))}
          </tbody>
        </table>
      )}
      <form onSubmit={(e) => { e.preventDefault(); setConfirming(true); }}>
        <label>{t('Approval')}
          <select value={kind} onChange={(e) => setKind(e.target.value as LendableApproval)}>
            {(Object.keys(APPROVAL_LABELS) as LendableApproval[]).map((key) => <option key={key} value={key}>{t(APPROVAL_LABELS[key])}</option>)}
          </select>
        </label>
        <label>{t('Vessel')}
          <select value={vesselId} onChange={(e) => setVesselId(e.target.value)}>
            <option value="">{t('Every vessel')}</option>
            {vessels.map((vessel) => <option key={vessel.id} value={vessel.id}>{vessel.name}</option>)}
          </select>
        </label>
        <label>{t('Expires (optional)')}
          <input type="datetime-local" value={expires} onChange={(e) => setExpires(e.target.value)} title={t('When the approval ends by itself. Empty: until you take it back.')} />
        </label>
        <div className="modal-actions">
          <button type="submit" className="btn btn-primary" disabled={busy || !lent}>{t('Lend')}</button>
        </div>
      </form>
      <ConfirmDialog
        open={confirming}
        title={t('Lend this approval?')}
        message={[t('The agent that uses {{name}} will do this without asking you. {{approval}}. Where: {{vessel}}. Until: {{until}}.', {
          name, approval: t(APPROVAL_LABELS[kind]), vessel: place(vesselId), until: expiresUtc ? formatDateTime(expiresUtc) : t('Until you take it back'),
        }), containment && containmentText(t, containment)].filter(Boolean).join(' ')}
        confirmLabel={t('Lend')}
        onConfirm={() => {
          setConfirming(false);
          const kept = (lent ?? []).filter((item) => item.kind !== kind || (item.vesselId ?? '') !== vesselId);
          void save([...kept, { kind, vesselId: vesselId || null, expiresUtc }]);
        }}
        onCancel={() => setConfirming(false)}
      />
    </DialogShell>
  );
}
