import { useCallback, useEffect, useRef, useState } from 'react';
import { Link, useLocation } from 'react-router-dom';
import { apiErrorMessage, getVesselReleaseSettings, updateVessel, updateVesselReleaseSettings } from 'armada-ai-client';
import type { ReleasePublisher, Vessel, VesselReleaseSettings } from 'armada-ai-client/types/models';
import { useLocale } from '../../context/LocaleContext';
import { useNotifications } from '../../context/NotificationContext';
import { RELEASE_PUBLISHER_TEXT } from '../../lib/releases';
import ApprovalFacts from '../approvals/ApprovalFacts';
import DialogShell from '../shared/DialogShell';
import { ErrorState, LoadingState } from '../shared/StateBlocks';
import '../releases/Releases.css';

interface Draft { publisher: ReleasePublisher; workflow: string; tagPattern: string; smokeCommand: string; changelogPath: string; guardVersions: boolean; locations: { path: string; pattern: string }[] }

/** How a vessel is released: who publishes, the tag, where the version is written and the command that tries the package. */
export default function ReleaseSettingsCard({ vessel, canManage, onSaved }: { vessel: Vessel; canManage: boolean; onSaved: () => void }) {
  const { t } = useLocale();
  const { pushToast } = useNotifications();
  const { hash } = useLocation();
  const card = useRef<HTMLElement>(null);
  const [settings, setSettings] = useState<VesselReleaseSettings | null>(null);
  const [readError, setReadError] = useState('');
  const [draft, setDraft] = useState<Draft | null>(null);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');
  const load = useCallback(async () => {
    try {
      setSettings(await getVesselReleaseSettings(vessel.id));
      setReadError('');
    } catch (err: unknown) {
      setReadError(apiErrorMessage(err, t('The release settings could not be read.')));
    }
  }, [vessel.id, t]);
  useEffect(() => { void load(); }, [load]);
  useEffect(() => { if (hash === '#release-settings' && settings) card.current?.scrollIntoView?.({ block: 'start' }); }, [hash, settings]);

  const publisher = vessel.releasePublisher ?? 'Agent';
  const edit = () => {
    if (!settings) return;
    setError('');
    setDraft({ publisher, workflow: vessel.releaseWorkflow ?? '', tagPattern: settings.tagPattern, smokeCommand: settings.smokeCommand ?? '', changelogPath: settings.changelogPath ?? '', guardVersions: settings.guardVersions, locations: settings.locations.map(({ path, pattern }) => ({ path, pattern })) });
  };
  const change = (part: Partial<Draft>) => setDraft((current) => (current ? { ...current, ...part } : current));
  const setLocation = (index: number, part: Partial<Draft['locations'][number]>) => change({ locations: draft!.locations.map((entry, at) => (at === index ? { ...entry, ...part } : entry)) });
  const incomplete = !draft || !draft.tagPattern.includes('{version}') || draft.locations.some((entry) => !entry.path.trim() || !entry.pattern.trim()) || (draft.publisher === 'WorkflowDispatch' && !draft.workflow.trim());

  async function save() {
    if (!draft || !settings) return;
    setBusy(true);
    setError('');
    try {
      await updateVesselReleaseSettings(vessel.id, {
        ...settings, tagPattern: draft.tagPattern.trim(), smokeCommand: draft.smokeCommand.trim() || null, changelogPath: draft.changelogPath.trim() || null, guardVersions: draft.guardVersions,
        locations: draft.locations.map((entry, ordinal) => ({ vesselId: vessel.id, ordinal, path: entry.path.trim(), pattern: entry.pattern.trim(), description: settings.locations.find((known) => known.path === entry.path.trim())?.description ?? null })),
      });
      if (draft.publisher !== publisher || draft.workflow.trim() !== (vessel.releaseWorkflow ?? '')) {
        // The token is never sent back: leaving it out keeps the stored one.
        const { gitHubTokenOverride: _token, hasGitHubTokenOverride: _has, ...kept } = vessel;
        await updateVessel(vessel.id, { ...kept, releasePublisher: draft.publisher, releaseWorkflow: draft.workflow.trim() || null });
      }
      setDraft(null);
      pushToast('success', t('Release settings saved.'));
      await load();
      onSaved();
    } catch (err: unknown) {
      setError(apiErrorMessage(err, t('The release settings were not saved.')));
    } finally {
      setBusy(false);
    }
  }

  return (
    <section ref={card} id="release-settings" className="card" style={{ marginTop: '1rem' }} aria-labelledby="release-settings-title">
      <div className="authority-sections-head">
        <h3 id="release-settings-title">{t('Release settings')}</h3>
        {canManage && settings && <button type="button" className="btn btn-sm" onClick={edit}>{t('Change')}</button>}
      </div>
      {readError ? <ErrorState message={readError} onRetry={() => void load()} /> : !settings ? <LoadingState /> : (
        <ApprovalFacts facts={[
          { key: 'publisher', label: t('Who publishes'), value: <>{t(RELEASE_PUBLISHER_TEXT[publisher].name)}{vessel.releaseWorkflow && <> <code>{vessel.releaseWorkflow}</code></>}<div className="text-dim">{t(RELEASE_PUBLISHER_TEXT[publisher].detail)}</div></> },
          { key: 'tag', label: t('Tag'), value: <code>{settings.tagPattern}</code> },
          { key: 'versions', label: t('Where the version is written'), value: settings.locations.length > 0 ? <code>{settings.locations.map((entry) => entry.path).join(', ')}</code> : t('No file is known. Only the tag names the version.') },
          { key: 'commands', label: t('Commands that build the packages'), value: <Link to="/configuration?tab=workflow-profiles">{t('In the workflow profile')}</Link> },
          { key: 'smoke', label: t('Command that tries the published package'), value: settings.smokeCommand ? <code className="release-command">{settings.smokeCommand}</code> : t('None. Armada installs it and stops there.') },
          { key: 'changelog', label: t('Changelog'), value: settings.changelogPath ? <code>{settings.changelogPath}</code> : '-' },
          { key: 'guard', label: t('Other work that changes the version'), value: settings.guardVersions ? t('It is stopped. Only a release changes it.') : t('It is allowed.') },
        ]} />
      )}
      {draft && (
        <DialogShell open size="lg" title={t('Release settings')} subtitle={vessel.name} onClose={() => setDraft(null)} dismissible={!busy}
          footer={<><button type="button" className="btn" onClick={() => setDraft(null)} disabled={busy}>{t('Cancel')}</button><button type="button" className="btn btn-primary" onClick={() => void save()} disabled={busy || incomplete}>{busy ? t('Saving...') : t('Save')}</button></>}>
          {error && <div className="alert alert-error" role="alert">{error}</div>}
          <div className="form-stack">
            <fieldset className="form-fieldset release-versions" disabled={busy}>
              <legend>{t('Who publishes')}</legend>
              {(Object.keys(RELEASE_PUBLISHER_TEXT) as ReleasePublisher[]).map((key) => (
                <label key={key} className="checkbox-row"><input type="radio" name="release-publisher" checked={draft.publisher === key} onChange={() => change({ publisher: key })} /> <span>{t(RELEASE_PUBLISHER_TEXT[key].name)} <span className="text-dim">{t(RELEASE_PUBLISHER_TEXT[key].detail)}</span></span></label>
              ))}
            </fieldset>
            {draft.publisher !== 'Agent' && <label className="form-field"><span>{t('Workflow file')}</span><input type="text" className="mono" value={draft.workflow} placeholder="release.yml" onChange={(event) => change({ workflow: event.target.value })} disabled={busy} /></label>}
            <label className="form-field"><span>{t('Tag')}</span><input type="text" className="mono" value={draft.tagPattern} placeholder="v{version}" onChange={(event) => change({ tagPattern: event.target.value })} disabled={busy} aria-invalid={!draft.tagPattern.includes('{version}')} /><small className="text-dim">{t('It must contain {{placeholder}}.', { placeholder: '{version}' })}</small></label>
            <fieldset className="form-fieldset" disabled={busy}>
              <legend>{t('Where the version is written')}</legend>
              <p className="text-dim">{t('One file each, with a regular expression. Its first group is the version.')}</p>
              {draft.locations.map((entry, index) => (
                <div key={index} className="release-location">
                  <label className="form-field"><span>{t('File')}</span><input type="text" className="mono" value={entry.path} placeholder="src/Directory.Build.props" onChange={(event) => setLocation(index, { path: event.target.value })} /></label>
                  <label className="form-field"><span>{t('Expression')}</span><input type="text" className="mono" value={entry.pattern} placeholder="<Version>([^<]+)</Version>" onChange={(event) => setLocation(index, { pattern: event.target.value })} /></label>
                  <button type="button" className="btn btn-sm" onClick={() => change({ locations: draft.locations.filter((_, at) => at !== index) })} aria-label={t('Remove {{name}}', { name: entry.path || String(index + 1) })}>{t('Remove')}</button>
                </div>
              ))}
              <button type="button" className="btn btn-sm" onClick={() => change({ locations: [...draft.locations, { path: '', pattern: '' }] })}>{t('Add a file')}</button>
            </fieldset>
            <label className="form-field"><span>{t('Command that tries the published package')}</span><input type="text" className="mono" value={draft.smokeCommand} onChange={(event) => change({ smokeCommand: event.target.value })} disabled={busy} /><small className="text-dim">{t('Optional. It runs in an empty folder where the new version was installed. {{placeholder}} stands for the number.', { placeholder: '{version}' })}</small></label>
            <label className="form-field"><span>{t('Changelog')}</span><input type="text" className="mono" value={draft.changelogPath} placeholder="CHANGELOG.md" onChange={(event) => change({ changelogPath: event.target.value })} disabled={busy} /></label>
            <label className="checkbox-row"><input type="checkbox" checked={draft.guardVersions} onChange={(event) => change({ guardVersions: event.target.checked })} disabled={busy} /> <span>{t('Stop other work that changes the version')}</span></label>
          </div>
        </DialogShell>
      )}
    </section>
  );
}
