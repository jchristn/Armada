import { useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import { apiErrorMessage, enumerateEmployees, listVessels, previewRelease, startRelease } from 'armada-ai-client';
import { listAll } from 'armada-ai-client/paging';
import type { Employee, ReleasePreview, ReleaseRun, Vessel } from 'armada-ai-client/types/models';
import { useLocale } from '../../context/LocaleContext';
import { useRegistries } from '../../lib/useRegistries';
import DialogShell from '../shared/DialogShell';
import { LoadingState } from '../shared/StateBlocks';
import ReleasePlan from './ReleasePlan';

interface StartReleaseDialogProps {
  /** The vessel, when the form is opened on its page. */
  vesselId?: string;
  onClose: () => void;
  onStarted: (run: ReleaseRun) => void;
}

/** Read what a release would do, then start it or rehearse it. Nothing starts before the plan is on the screen. */
export default function StartReleaseDialog({ vesselId: fixedVesselId, onClose, onStarted }: StartReleaseDialogProps) {
  const { t } = useLocale();
  const registries = useRegistries();
  const [vessels, setVessels] = useState<Vessel[] | null>(null);
  const [employees, setEmployees] = useState<Employee[]>([]);
  const [vesselId, setVesselId] = useState(fixedVesselId ?? '');
  const [employeeId, setEmployeeId] = useState('');
  const [title, setTitle] = useState('');
  const [preview, setPreview] = useState<ReleasePreview | null>(null);
  const [previewError, setPreviewError] = useState('');
  const [understood, setUnderstood] = useState(false);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');
  useEffect(() => {
    listAll(listVessels).then((page) => setVessels(page.objects)).catch(() => setVessels([]));
    listAll(enumerateEmployees).then((page) => setEmployees(page.objects.filter((row) => row.status === 'Active' && row.duties.includes('Release')))).catch(() => undefined);
  }, []);
  useEffect(() => {
    setPreview(null);
    setPreviewError('');
    setUnderstood(false);
    if (!vesselId) return undefined;
    let active = true;
    previewRelease({ vesselId, employeeId: employeeId || null, dryRun: false }).then((found) => { if (active) setPreview(found); })
      .catch((err: unknown) => { if (active) setPreviewError(apiErrorMessage(err, t('Armada could not say what this release would do.'))); });
    return () => { active = false; };
  }, [vesselId, employeeId, t]);

  async function start(dryRun: boolean) {
    try {
      setBusy(true);
      setError('');
      onStarted(await startRelease({ vesselId, employeeId: employeeId || null, title: title.trim() || null, dryRun }));
    } catch (err: unknown) {
      setError(apiErrorMessage(err, t('The release did not start.')));
      setBusy(false);
    }
  }

  const changes = (preview?.proposal?.totalChanges ?? 0) > 0;
  const vesselName = vessels?.find((vessel) => vessel.id === vesselId)?.name;
  return (
    <DialogShell open size="lg" title={vesselName ? t('Release {{vessel}}', { vessel: vesselName }) : t('Start a release')} onClose={onClose} dismissible={!busy}
      subtitle={t('Read what it would do. An employee prepares it, and you approve the version before anything is published.')}
      footer={(
        <>
          <button type="button" className="btn" onClick={onClose} disabled={busy}>{t('Cancel')}</button>
          <button type="button" className="btn" onClick={() => void start(true)} disabled={busy || !preview || !changes} title={t('Builds and checks everything, publishes nothing and makes no tag.')}>{t('Start a dry run')}</button>
          <button type="button" className="btn btn-primary" onClick={() => void start(false)} disabled={busy || !preview?.ready || (preview.firstRelease && !understood)}>{busy ? t('Working...') : t('Start the release')}</button>
        </>
      )}>
      {error && <div className="alert alert-error" role="alert">{error}</div>}
      <div className="form-stack">
        {!fixedVesselId && (
          <label className="form-field"><span>{t('Vessel')}</span>
            <select value={vesselId} onChange={(event) => setVesselId(event.target.value)} disabled={busy || !vessels}><option value="">{vessels ? t('Choose a vessel') : t('Loading...')}</option>{vessels?.map((vessel) => <option key={vessel.id} value={vessel.id}>{vessel.name}</option>)}</select>
          </label>
        )}
        {employees.length > 1 && (
          <label className="form-field"><span>{t('Who prepares and publishes it')}</span>
            <select value={employeeId} onChange={(event) => setEmployeeId(event.target.value)} disabled={busy}><option value="">{t('Let Armada choose')}</option>{employees.map((employee) => <option key={employee.id} value={employee.id}>{employee.name}</option>)}</select>
          </label>
        )}
      </div>
      {vesselId && !preview && !previewError && <LoadingState />}
      {previewError && <div className="alert alert-error" role="alert">{previewError}{vesselId && <> <Link to={`/vessels/${encodeURIComponent(vesselId)}`}>{t('Open the vessel')}</Link></>}</div>}
      {preview && (
        <>
          <ReleasePlan preview={preview} registries={registries} />
          <label className="form-field release-title"><span>{t('Title (optional)')}</span><input type="text" value={title} onChange={(event) => setTitle(event.target.value)} disabled={busy} /></label>
          {preview.firstRelease && preview.ready && <label className="checkbox-row"><input type="checkbox" checked={understood} onChange={(event) => setUnderstood(event.target.checked)} disabled={busy} /> <span>{t('I have read what this release does and what cannot be undone.')}</span></label>}
        </>
      )}
    </DialogShell>
  );
}
