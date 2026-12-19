import { useMemo, useState } from 'react';
import type { Vessel, WorkspaceStatusResult } from 'armada-ai-client/types/models';
import { useLocale } from '../../context/LocaleContext';
import ScratchList from './ScratchList';

interface WorkspaceVesselPickerProps {
  vessels: Vessel[];
  recentVesselIds: string[];
  statusByVesselId: Record<string, WorkspaceStatusResult | undefined>;
  onOpen: (vesselId: string) => void;
}

export default function WorkspaceVesselPicker(props: WorkspaceVesselPickerProps) {
  const { vessels, recentVesselIds, statusByVesselId, onOpen } = props;
  const { t } = useLocale();
  const [query, setQuery] = useState('');

  const recentVessels = useMemo(
    () => recentVesselIds
      .map((id) => vessels.find((vessel) => vessel.id === id))
      .filter((vessel): vessel is Vessel => !!vessel),
    [recentVesselIds, vessels],
  );

  const filtered = useMemo(() => {
    const normalizedQuery = query.trim().toLowerCase();
    const source = vessels.filter((vessel) => !recentVesselIds.includes(vessel.id));
    if (!normalizedQuery) return source;
    return source.filter((vessel) =>
      vessel.name.toLowerCase().includes(normalizedQuery)
      || vessel.id.toLowerCase().includes(normalizedQuery)
      || (vessel.workingDirectory || '').toLowerCase().includes(normalizedQuery),
    );
  }, [query, recentVesselIds, vessels]);

  function renderCard(vessel: Vessel) {
    const status = statusByVesselId[vessel.id];
    return (
      <button
        key={vessel.id}
        type="button"
        className="workspace-picker-card"
        onClick={() => onOpen(vessel.id)}
        title={t('Open {{name}} in Workspace to browse, edit and run commands in its working directory.', { name: vessel.name })}
      >
        <div className="workspace-picker-card-title">
          <strong>{vessel.name}</strong>
          <span className={`workspace-picker-badge${status?.hasWorkingDirectory === false ? ' warning' : ''}`} title={status?.hasWorkingDirectory === false ? t('No usable checkout: set the vessel Working Directory, or connect a Harbor that has this repository, before using Workspace.') : t('A checkout is available, so Workspace can open this vessel.')}>
            {status?.hasWorkingDirectory === false ? t('No working directory') : t('Workspace ready')}
          </span>
        </div>
        <div className="workspace-picker-card-meta">{vessel.id}</div>
        <div className="workspace-picker-card-meta">{vessel.workingDirectory || t('No working directory configured')}</div>
        {status && (
          <div className="workspace-picker-card-status">
            <span title={t('Branch currently checked out in the working directory.')}>{status.branchName || t('No branch info')}</span>
            <span title={t('Missions currently running on this vessel. Editing files they touch can conflict with their work.')}>{t('{count, plural, one {# active mission} other {# active missions}}', { count: status.activeMissionCount })}</span>
            <span title={t('Commits the checked-out branch has that its remote tracking branch lacks (ahead), and commits it is missing (behind).')}>
              {typeof status.commitsAhead === 'number' ? t('{{count}} ahead', { count: status.commitsAhead }) : t('No git sync data')}
              {typeof status.commitsBehind === 'number' ? ` / ${t('{{count}} behind', { count: status.commitsBehind })}` : ''}
            </span>
          </div>
        )}
      </button>
    );
  }

  return (
    <div className="workspace-picker">
      <div className="page-header">
        <div>
          <h2>{t('Workspace')}</h2>
          <p className="text-muted">
            {t('Browse and edit the files of a vessel, or look into the directory of work that has no repository.')}
          </p>
        </div>
      </div>

      <div className="card workspace-picker-shell">
        <div className="workspace-picker-toolbar">
          <input
            value={query}
            onChange={(event) => setQuery(event.target.value)}
            placeholder={t('Find a vessel by name, id, or working directory')}
            aria-label={t('Find a vessel by name, id, or working directory')}
            title={t('Filter the vessel cards below by name, vessel ID or working directory path, e.g. api. Not case sensitive.')}
          />
        </div>

        {recentVessels.length > 0 && (
          <section className="workspace-picker-section">
            <h3>{t('Recent Vessels')}</h3>
            <div className="workspace-picker-grid">
              {recentVessels.map(renderCard)}
            </div>
          </section>
        )}

        <section className="workspace-picker-section">
          <h3>{t('All Vessels')}</h3>
          <div className="workspace-picker-grid">
            {filtered.map(renderCard)}
            {filtered.length === 0 && (
              <div className="workspace-picker-empty">{vessels.length === 0 ? t('There are no vessels yet.') : t('No vessels match the current filter.')}</div>
            )}
          </div>
        </section>
      </div>
      <ScratchList />
    </div>
  );
}
