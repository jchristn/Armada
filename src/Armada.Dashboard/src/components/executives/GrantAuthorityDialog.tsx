import { useEffect, useId, useMemo, useState } from 'react';
import { apiErrorMessage, grantAuthority, listFleets, listVessels, previewAuthority } from 'armada-ai-client';
import { listAll } from 'armada-ai-client/paging';
import type { AuthorityGrantRequest, AuthorityKind, AuthorityPreview, AuthorityScope, Fleet, Vessel } from 'armada-ai-client/types/models';
import { useLocale } from '../../context/LocaleContext';
import { DEFAULT_HEADCOUNT, grantOf, PERMISSION_TEXT, PERMISSIONS, PLACE_KINDS } from '../../lib/executives';
import { containmentText } from '../../lib/serverWords';
import DialogShell from '../shared/DialogShell';
import ChoiceList from './ChoiceList';

interface GrantAuthorityDialogProps {
  employee: { id: string; name: string };
  /** The kind to start with. */
  kind?: AuthorityKind;
  /** Why the form is open, in the reader's language; it is kept with the permission. */
  reason?: string;
  onClose: () => void;
  onGranted: () => void;
}

/** Let an employee do one kind of act without asking: what, where, until when, and what stays unprotected. */
export default function GrantAuthorityDialog({ employee, kind: initialKind = 'Dispatch', reason = '', onClose, onGranted }: GrantAuthorityDialogProps) {
  const { t } = useLocale();
  const id = useId();
  const [kind, setKind] = useState<AuthorityKind>(initialKind);
  const [anywhere, setAnywhere] = useState(true);
  const [fleetIds, setFleetIds] = useState<string[]>([]);
  const [vesselIds, setVesselIds] = useState<string[]>([]);
  const [headcount, setHeadcount] = useState(String(DEFAULT_HEADCOUNT));
  const [expires, setExpires] = useState('');
  const [delegable, setDelegable] = useState(false);
  const [note, setNote] = useState(reason);
  const [fleets, setFleets] = useState<Fleet[]>([]);
  const [vessels, setVessels] = useState<Vessel[]>([]);
  const [preview, setPreview] = useState<AuthorityPreview | null>(null);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');
  const placed = PLACE_KINDS.includes(kind);

  useEffect(() => {
    listAll(listFleets).then((page) => setFleets(page.objects)).catch(() => undefined);
    listAll(listVessels).then((page) => setVessels(page.objects)).catch(() => undefined);
  }, []);

  const problem = placed && !anywhere && fleetIds.length + vesselIds.length === 0 ? t('Choose where it may work: a fleet, a vessel, or all of them.')
    : kind === 'Hire' && !(/^\d+$/.test(headcount.trim()) && Number(headcount) >= 1) ? t('Enter how many employees it may have, as a number of 1 or more.') : '';
  const draft = useMemo<AuthorityGrantRequest>(() => {
    const places: AuthorityScope[] = anywhere ? [{ kind: 'Vessel', value: '*' }]
      : [...fleetIds.map((value) => ({ kind: 'Fleet', value })), ...vesselIds.map((value) => ({ kind: 'Vessel', value }))];
    return { ...grantOf(kind, Number(headcount)), ...(placed ? { scopes: places } : {}), delegable, expiresUtc: expires ? new Date(expires).toISOString() : null };
  }, [kind, placed, anywhere, fleetIds, vesselIds, headcount, delegable, expires]);

  useEffect(() => {
    if (problem) { setPreview(null); return undefined; }
    let active = true;
    const timer = window.setTimeout(() => {
      previewAuthority(employee.id, { drafts: [draft] }).then((next) => { if (active) setPreview(next); }).catch(() => { if (active) setPreview(null); });
    }, 250);
    return () => { active = false; window.clearTimeout(timer); };
  }, [employee.id, draft, problem]);

  async function grant() {
    setBusy(true);
    setError('');
    try {
      await grantAuthority(employee.id, { ...draft, reason: note.trim() || null });
      onGranted();
    } catch (err: unknown) {
      setError(apiErrorMessage(err, t('The permission was not given.')));
      setBusy(false);
    }
  }

  const containment = preview?.containment;
  return (
    <DialogShell open title={t('Give {{name}} a permission', { name: employee.name })} subtitle={t('It does this without asking you from now on. You may be asked for your password, and you can take it back at any time.')} onClose={onClose} dismissible={!busy}
      footer={(
        <>
          <button type="button" className="btn" onClick={onClose} disabled={busy}>{t('Cancel')}</button>
          <button type="button" className="btn btn-primary" onClick={() => void grant()} disabled={busy || !!problem}>{busy ? t('Working...') : t('Give permission')}</button>
        </>
      )}>
      {error && <div className="alert alert-error" role="alert">{error}</div>}
      <div className="form-group">
        <label htmlFor={`${id}-kind`}>{t('What it may do')}</label>
        <select id={`${id}-kind`} value={kind} onChange={(e) => setKind(e.target.value as AuthorityKind)} aria-describedby={`${id}-kind-help`}>
          {PERMISSIONS.map((option) => <option key={option} value={option}>{t(PERMISSION_TEXT[option].name)}</option>)}
        </select>
        <span id={`${id}-kind-help`} className="text-dim form-help">{t(PERMISSION_TEXT[kind].detail)}</span>
      </div>
      {placed && (
        <fieldset className="form-fieldset">
          <legend>{t('Where')}</legend>
          <label className="checkbox-row"><input type="radio" name={`${id}-place`} checked={anywhere} onChange={() => setAnywhere(true)} /> <span>{t('Every vessel')}</span></label>
          <label className="checkbox-row"><input type="radio" name={`${id}-place`} checked={!anywhere} onChange={() => setAnywhere(false)} /> <span>{t('Only the ones I choose')}</span></label>
          {!anywhere && (
            <>
              <ChoiceList legend={t('Fleets')} choices={fleets} selected={fleetIds} onChange={setFleetIds} empty={t('There are no fleets.')} />
              <ChoiceList legend={t('Vessels')} choices={vessels} selected={vesselIds} onChange={setVesselIds} empty={t('There are no vessels.')} />
            </>
          )}
        </fieldset>
      )}
      {kind === 'Hire' && (
        <div className="form-group">
          <label htmlFor={`${id}-headcount`}>{t('Most employees below it')}</label>
          <input id={`${id}-headcount`} inputMode="numeric" value={headcount} onChange={(e) => setHeadcount(e.target.value)} />
        </div>
      )}
      <details>
        <summary>{t('More choices')}</summary>
        <div className="form-group">
          <label htmlFor={`${id}-expires`}>{t('Ends (optional)')}</label>
          <input id={`${id}-expires`} type="datetime-local" value={expires} onChange={(e) => setExpires(e.target.value)} title={t('When the permission ends by itself. Empty: until you take it back.')} />
        </div>
        <label className="checkbox-row"><input type="checkbox" checked={delegable} onChange={(e) => setDelegable(e.target.checked)} /> <span>{t('It may pass this on to employees of its team')}</span></label>
        <div className="form-group">
          <label htmlFor={`${id}-reason`}>{t('Reason (optional)')}</label>
          <input id={`${id}-reason`} value={note} maxLength={500} onChange={(e) => setNote(e.target.value)} />
        </div>
      </details>
      {problem && <p className="text-dim" role="status">{problem}</p>}
      {containment && (
        <div className="alert alert-warning" role="note">
          <strong>{t('What protects your computer')}</strong> {containmentText(t, containment)}
        </div>
      )}
    </DialogShell>
  );
}
