import { useCallback, useEffect, useRef, useState } from 'react';
import { Link } from 'react-router-dom';
import { apiErrorMessage, enumerateArtifacts, type ArtifactListParams } from 'armada-ai-client';
import type { Artifact } from 'armada-ai-client/types/models';
import { useLocale } from '../../context/LocaleContext';
import { artifactView } from '../../lib/artifactContent';
import { ARTIFACT_VIEW_TEXT, artifactHref } from '../../lib/artifacts';
import { formatBytes } from '../../lib/format';
import { useLiveRefresh } from '../../lib/useLiveRefresh';
import { ErrorState } from '../shared/StateBlocks';
import './Artifacts.css';

const PAGE = 10;

interface ArtifactsCardProps {
  /** Whose artifacts: one of a mission, a lineage or a conversation. */
  of: Pick<ArtifactListParams, 'missionId' | 'lineageId' | 'conversationId'>;
  /** A strip that opens, above the messages of a conversation. */
  strip?: boolean;
}

/** The files that some work left behind, newest first, each a link to its page. */
export default function ArtifactsCard({ of, strip }: ArtifactsCardProps) {
  const { t, formatDateTime, formatRelativeTime } = useLocale();
  const { missionId, lineageId, conversationId } = of;
  const [rows, setRows] = useState<Artifact[] | null>(null);
  const [total, setTotal] = useState(0);
  const [size, setSize] = useState(PAGE);
  const [error, setError] = useState('');
  const latest = useRef(0);

  const load = useCallback(async () => {
    const request = ++latest.current;
    try {
      const page = await enumerateArtifacts({ missionId, lineageId, conversationId, maxResults: size });
      if (request !== latest.current) return;
      setRows(page.objects);
      setTotal(page.totalRecords ?? page.objects.length);
      setError('');
    } catch (err: unknown) {
      if (request === latest.current) setError(apiErrorMessage(err, t('The artifacts could not be read.')));
    }
  }, [missionId, lineageId, conversationId, size, t]);
  useEffect(() => { setRows(null); setSize(PAGE); }, [missionId, lineageId, conversationId]);
  useEffect(() => { void load(); }, [load]);
  useLiveRefresh(['artifact.'], () => void load());

  if (!error && (!rows || rows.length === 0)) return null;
  const body = (
    <>
      {error && <ErrorState message={error} onRetry={() => void load()} />}
      {rows && rows.length > 0 && (
        <ul className="artifact-list">
          {rows.map((artifact) => (
            <li key={artifact.id}>
              <Link to={artifactHref(artifact.id)} data-i18n-skip="true">{artifact.name}</Link>
              <span className="text-dim">{t(ARTIFACT_VIEW_TEXT[artifactView(artifact)])}, {formatBytes(artifact.sizeBytes)}, <time dateTime={artifact.createdUtc} title={formatDateTime(artifact.createdUtc)}>{formatRelativeTime(artifact.createdUtc)}</time></span>
            </li>
          ))}
        </ul>
      )}
      {rows && rows.length < total && rows.length > 0 && <button type="button" className="btn btn-sm" onClick={() => setSize((current) => Math.min(1000, current * 5))}>{t('Show more ({{shown}} of {{total}})', { shown: rows.length, total })}</button>}
    </>
  );
  if (strip) {
    return (
      <details className="ask-work-strip artifact-strip">
        <summary>{t('{count, plural, one {# artifact} other {# artifacts}}', { count: total })}</summary>
        {body}
      </details>
    );
  }
  return <section className="card artifact-card" aria-label={t('Artifacts')}><h3 title={t('Files this work stored: reports, tables, pictures. They are not commits.')}>{t('Artifacts')}</h3>{body}</section>;
}
