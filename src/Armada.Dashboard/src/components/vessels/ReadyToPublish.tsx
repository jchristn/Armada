import { useCallback, useEffect, useState } from 'react';
import { Link, useNavigate } from 'react-router-dom';
import { apiErrorMessage, getVesselReleaseSettings, getVesselRemoteProtection, listRegistries, listToolchains, previewRelease } from 'armada-ai-client';
import { listAll } from 'armada-ai-client/paging';
import type { HostToolchain, PackageRegistry, ReleasePreview, RemoteProtection, Vessel, VesselReleaseSettings } from 'armada-ai-client/types/models';
import { useLocale } from '../../context/LocaleContext';
import { REGISTRIES_PATH } from '../../lib/registries';
import { PUBLISHING_HOST_ID, readyChecklist, registriesOf } from '../../lib/releases';
import { useEmployeeNames } from '../../lib/useEmployeeNames';
import EmployeeRef from '../employees/EmployeeRef';
import ReleasePlan from '../releases/ReleasePlan';
import StartReleaseDialog from '../releases/StartReleaseDialog';
import CodeStatusBadge from '../shared/CodeStatusBadge';
import { ErrorState, LoadingState } from '../shared/StateBlocks';
import '../artifacts/Artifacts.css';
import '../releases/Releases.css';

interface Found { registries: PackageRegistry[]; settings: VesselReleaseSettings | null; toolchains: HostToolchain[] }

/** What this vessel still needs before its first release. Every missing line opens the screen that fixes it. */
export default function ReadyToPublish({ vessel }: { vessel: Vessel }) {
  const { t } = useLocale();
  const navigate = useNavigate();
  const [found, setFound] = useState<Found | null>(null);
  const [preview, setPreview] = useState<ReleasePreview | null>(null);
  const [checking, setChecking] = useState(false);
  const [error, setError] = useState('');
  const [protection, setProtection] = useState<RemoteProtection | null>(null);
  const [starting, setStarting] = useState(false);
  const employeeName = useEmployeeNames([preview?.employeeId ?? null, preview?.verifierEmployeeId ?? null]);
  const publisher = vessel.releasePublisher ?? 'Agent';

  const check = useCallback(async () => {
    setChecking(true);
    setError('');
    try {
      setPreview(await previewRelease({ vesselId: vessel.id, employeeId: null, dryRun: false }));
      // The first check reads the repository and finds where the version is written.
      getVesselReleaseSettings(vessel.id).then((settings) => setFound((current) => (current ? { ...current, settings } : current))).catch(() => undefined);
      getVesselRemoteProtection(vessel.id).then(setProtection).catch(() => setProtection(null));
    } catch (err: unknown) {
      setError(apiErrorMessage(err, t('Armada could not check this vessel.')));
    } finally {
      setChecking(false);
    }
  }, [vessel.id, t]);
  const load = useCallback(async () => {
    const [registries, settings, toolchains] = await Promise.all([
      listAll(listRegistries).then((page) => page.objects).catch(() => [] as PackageRegistry[]),
      getVesselReleaseSettings(vessel.id).catch(() => null),
      listAll((page) => listToolchains(page, PUBLISHING_HOST_ID)).then((page) => page.objects).catch(() => [] as HostToolchain[]),
    ]);
    setFound({ registries, settings, toolchains });
    // A vessel that publishes nothing is not told what it lacks until somebody asks.
    if (registriesOf(registries, vessel.id).length > 0 || publisher !== 'Agent') void check();
  }, [vessel.id, publisher, check]);
  useEffect(() => { void load(); }, [load]);

  const lines = found && preview ? readyChecklist({ preview, registries: found.registries, settings: found.settings, toolchains: found.toolchains, publisher }) : [];
  const missing = lines.filter((line) => line.met === false).length;
  return (
    <section className="card" style={{ marginTop: '1rem' }} aria-labelledby="ready-to-publish">
      <div className="authority-sections-head">
        <h3 id="ready-to-publish">{t('Ready to publish')}</h3>
        <span className="row-actions">
          {preview && <button type="button" className="btn btn-sm" onClick={() => void load()} disabled={checking}>{checking ? t('Checking...') : t('Check again')}</button>}
          {preview && <button type="button" className={`btn btn-sm ${preview.ready ? 'btn-primary' : ''}`} onClick={() => setStarting(true)}>{t('Start a release')}</button>}
        </span>
      </div>
      {error && <ErrorState message={error} onRetry={() => void check()} />}
      {!found || (checking && !preview) ? <LoadingState /> : !preview && !error ? (
        <p>{t('This vessel publishes to no registry yet.')} <Link to={REGISTRIES_PATH}>{t('Open Registries')}</Link> <button type="button" className="btn btn-sm" onClick={() => void check()}>{t('Check what is missing')}</button></p>
      ) : null}
      {preview && (
        <>
          <p>{preview.employeeId && <>{t('Who publishes')}: <EmployeeRef name={employeeName(preview.employeeId) ?? preview.employeeId} id={preview.employeeId} />{preview.verifierEmployeeId && <>. {t('Checks it')}: <EmployeeRef name={employeeName(preview.verifierEmployeeId) ?? preview.verifierEmployeeId} id={preview.verifierEmployeeId} /></>}. </>}{missing > 0 ? t('{count, plural, one {# thing is missing.} other {# things are missing.}}', { count: missing }) : (preview.proposal?.totalChanges ?? 0) === 0 ? t('Everything is in place. Nothing changed since the last release.') : t('Everything is in place.')}</p>
          <ul className="release-checklist">
            {lines.map((line) => (
              <li key={`${line.key}:${line.params?.registry ?? ''}:${String(line.met)}`}>
                <CodeStatusBadge label={line.met === null ? t('Note') : line.met ? t('Done') : t('Missing')} tone={line.met === null ? 'skipped' : line.met ? 'success' : 'failed'} icon={line.met === null ? 'dot' : line.met ? 'check' : 'x'} />
                <div>{t(line.text, line.params)}{line.detail && <div className="text-dim">{line.detail}</div>}</div>
                {line.fix && <Link to={line.fix.href}>{t(line.fix.label)}</Link>}
              </li>
            ))}
            {protection && (
              <li>
                <CodeStatusBadge label={protection.readyToPublish ? t('Done') : t('Note')} tone={protection.readyToPublish ? 'success' : 'warning'} icon={protection.readyToPublish ? 'check' : 'alert'} />
                <div>{protection.readyToPublish ? t('GitHub protects the branch and the tags of releases.') : protection.repository ? t('GitHub does not protect everything that releases rely on.') : t('Armada cannot see whether the remote protects its branch and tags.')}{protection.repository && protection.findings.map((finding) => <div key={finding} className="text-dim">{finding}</div>)}</div>
                {!protection.readyToPublish && protection.repository && <a href={`https://github.com/${protection.repository}/settings/rules`} target="_blank" rel="noreferrer">{t('Open the rules at GitHub')}</a>}
              </li>
            )}
          </ul>
          <details className="ask-confirm-details"><summary>{t('What the next release would do')}</summary><ReleasePlan preview={preview} registries={found?.registries ?? null} checklist={false} /></details>
        </>
      )}
      {starting && <StartReleaseDialog vesselId={vessel.id} onClose={() => setStarting(false)} onStarted={(run) => navigate(`/releases/${encodeURIComponent(run.releaseId)}`)} />}
    </section>
  );
}
