import { useCallback, useEffect, useState } from 'react';
import { Link, useNavigate, useParams } from 'react-router-dom';
import { ApiError, apiErrorMessage, deleteArtifact, downloadArtifact, getArtifact } from 'armada-ai-client';
import type { Artifact } from 'armada-ai-client/types/models';
import ArtifactViewer from '../components/artifacts/ArtifactViewer';
import ConfirmDialog from '../components/shared/ConfirmDialog';
import ErrorModal from '../components/shared/ErrorModal';
import PageHeader from '../components/shared/PageHeader';
import { EmptyState, ErrorState, LoadingState } from '../components/shared/StateBlocks';
import EmployeeRef from '../components/employees/EmployeeRef';
import { useAuth } from '../context/AuthContext';
import { useLocale } from '../context/LocaleContext';
import { useNotifications } from '../context/NotificationContext';
import { ARTIFACT_ATTACHMENT_TEXT, ARTIFACT_ORIGIN_TEXT, attachmentHref } from '../lib/artifacts';
import { formatBytes } from '../lib/format';
import { saveBlob } from '../components/shared/saveBlob';
import { useEmployeeNames } from '../lib/useEmployeeNames';

/** One artifact: what is in it, where it came from and what it belongs to. */
export default function ArtifactDetail() {
  const { t, formatDateTime } = useLocale();
  const { id = '' } = useParams();
  const navigate = useNavigate();
  const { isAdmin, isTenantAdmin, user } = useAuth();
  const { pushToast } = useNotifications();
  const [artifact, setArtifact] = useState<Artifact | null>(null);
  const [problem, setProblem] = useState<'missing' | string | null>(null);
  const [saving, setSaving] = useState(false);
  const [deleting, setDeleting] = useState(false);
  const [error, setError] = useState('');

  const load = useCallback(async () => {
    try {
      setArtifact(await getArtifact(id));
      setProblem(null);
    } catch (err: unknown) {
      setProblem(err instanceof ApiError && err.status === 404 ? 'missing' : apiErrorMessage(err, t('The artifact could not be read.')));
    }
  }, [id, t]);
  useEffect(() => { setArtifact(null); void load(); }, [load]);
  const employeeName = useEmployeeNames(artifact ? [artifact.employeeId] : []);

  // An artifact has no list of its own: it is found on the work that made it.
  const from = artifact?.missionId ? { label: t('Mission'), to: `/missions/${encodeURIComponent(artifact.missionId)}` } : { label: t('Missions'), to: '/missions' };
  const breadcrumb = [from, { label: artifact?.name ?? id }];
  if (!artifact) {
    return (
      <div>
        <PageHeader breadcrumb={breadcrumb} title={t('Artifact')} />
        {problem === 'missing' ? <EmptyState title={t('Artifact not found.')} actions={<Link className="btn btn-primary" to="/missions">{t('Open Missions')}</Link>}>{t('It was deleted, its time ran out, or you may not see it.')}</EmptyState>
          : problem ? <ErrorState message={problem} onRetry={() => void load()} /> : <LoadingState />}
      </div>
    );
  }

  const canDelete = isAdmin || isTenantAdmin || (!!artifact.userId && artifact.userId === user?.user?.id);
  async function save() {
    if (!artifact) return;
    try {
      setSaving(true);
      saveBlob(await downloadArtifact(artifact.id), artifact.name);
    } catch (err: unknown) {
      setError(apiErrorMessage(err, t('The file could not be saved.')));
    } finally {
      setSaving(false);
    }
  }
  async function remove() {
    if (!artifact) return;
    setDeleting(false);
    try {
      await deleteArtifact(artifact.id);
      pushToast('warning', t('{{name}} is deleted.', { name: artifact.name }));
      navigate(from.to);
    } catch (err: unknown) {
      setError(apiErrorMessage(err, t('The artifact could not be deleted.')));
    }
  }

  const attachments = artifact.attachments ?? [];
  return (
    <div>
      <PageHeader breadcrumb={breadcrumb} title={<span data-i18n-skip="true">{artifact.name}</span>}
        actions={(
          <>
            <button type="button" className="btn btn-primary btn-sm" onClick={() => void save()} disabled={saving}>{saving ? t('Saving...') : t('Save to your computer')}</button>
            {canDelete && <button type="button" className="btn btn-sm btn-danger" onClick={() => setDeleting(true)}>{t('Delete')}</button>}
          </>
        )} />
      {artifact.writtenByAgent && <p className="alert alert-info" role="note">{t('An agent wrote this file. Check what it says before you act on it.')}</p>}
      <div className="card artifact-card"><ArtifactViewer artifact={artifact} /></div>
      <div className="card artifact-card">
        <dl className="approval-facts">
          <div><dt>{t('From')}</dt><dd>{t(ARTIFACT_ORIGIN_TEXT[artifact.origin] ?? artifact.origin)}{artifact.missionId && <> (<Link to={`/missions/${encodeURIComponent(artifact.missionId)}`}>{t('Open|verb')}</Link>)</>}</dd></div>
          {artifact.employeeId && <div><dt>{t('Employee')}</dt><dd><EmployeeRef name={employeeName(artifact.employeeId) ?? artifact.employeeId} id={artifact.employeeId} /></dd></div>}
          <div><dt>{t('Size')}</dt><dd>{formatBytes(artifact.sizeBytes)}, {artifact.mediaType}</dd></div>
          <div><dt>{t('Created')}</dt><dd>{formatDateTime(artifact.createdUtc)}</dd></div>
          <div><dt>{t('Kept until')}</dt><dd>{artifact.expiresUtc ? formatDateTime(artifact.expiresUtc) : t('Somebody deletes it')}</dd></div>
          {attachments.length > 0 && <div><dt>{t('Belongs to')}</dt><dd>{attachments.map((attachment, index) => {
            const href = attachmentHref(attachment);
            const label = t(ARTIFACT_ATTACHMENT_TEXT[attachment.kind] ?? attachment.kind);
            return <span key={`${attachment.kind}-${attachment.targetId}`}>{index > 0 && ', '}{href ? <Link to={href} title={attachment.targetId}>{label}</Link> : <span title={attachment.targetId}>{label}</span>}</span>;
          })}</dd></div>}
        </dl>
      </div>
      <ConfirmDialog open={deleting} title={t('Delete {{name}}?', { name: artifact.name })} message={t('The file is gone for everybody, and work that refers to it can no longer read it.')} confirmLabel={t('Delete')} danger onConfirm={() => void remove()} onCancel={() => setDeleting(false)} />
      <ErrorModal error={error} onClose={() => setError('')} />
    </div>
  );
}
