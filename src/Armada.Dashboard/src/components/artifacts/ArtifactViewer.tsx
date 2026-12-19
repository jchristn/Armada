import { useEffect, useMemo, useState } from 'react';
import { apiErrorMessage, downloadArtifact } from 'armada-ai-client';
import type { Artifact } from 'armada-ai-client/types/models';
import { useLocale } from '../../context/LocaleContext';
import { artifactView, csvRows, readableJson, tooLargeToShow } from '../../lib/artifactContent';
import { formatBytes } from '../../lib/format';
import Markdown from '../shared/Markdown';
import { ErrorState, LoadingState } from '../shared/StateBlocks';
import './Artifacts.css';

const MAX_ROWS = 500;

/** A CSV file as a table; the first row names the columns. */
function CsvTable({ text }: { text: string }) {
  const { t } = useLocale();
  // One more than is shown, so that the note below is true.
  const rows = useMemo(() => csvRows(text, MAX_ROWS + 2), [text]);
  if (rows.length === 0) return <p className="text-dim">{t('The file is empty.')}</p>;
  const [head, ...body] = rows;
  const width = Math.max(...rows.map((row) => row.length));
  const cells = (row: string[]) => Array.from({ length: width }, (_, index) => row[index] ?? '');
  return (
    <>
      <div className="table-wrap" tabIndex={0} role="region" aria-label={t('Table')} data-i18n-skip="true">
        <table className="table">
          <thead><tr>{cells(head).map((cell, index) => <th key={index} scope="col">{cell}</th>)}</tr></thead>
          <tbody>{body.slice(0, MAX_ROWS).map((row, line) => <tr key={line}>{cells(row).map((cell, index) => <td key={index}>{cell}</td>)}</tr>)}</tbody>
        </table>
      </div>
      {body.length > MAX_ROWS && <p className="text-dim">{t('The first {{count}} rows are shown. Save the file to see them all.', { count: MAX_ROWS.toLocaleString() })}</p>}
    </>
  );
}

/** The content of an artifact, shown as what it is. Nothing in it is run, and nothing in it is fetched. */
export default function ArtifactViewer({ artifact }: { artifact: Artifact }) {
  const { t } = useLocale();
  const view = artifactView(artifact);
  const large = tooLargeToShow(artifact);
  const readable = view !== 'none' && !large;
  const [content, setContent] = useState<{ text?: string; image?: string } | null>(null);
  const [error, setError] = useState('');
  const [attempt, setAttempt] = useState(0);

  useEffect(() => {
    setContent(null);
    setError('');
    if (!readable) return undefined;
    let active = true;
    let url: string | null = null;
    void (async () => {
      try {
        const blob = await downloadArtifact(artifact.id);
        if (view === 'image') {
          if (!active) return;
          url = URL.createObjectURL(blob);
          setContent({ image: url });
        } else {
          const text = await blob.text();
          if (active) setContent({ text });
        }
      } catch (err: unknown) {
        if (active) setError(apiErrorMessage(err, t('The file could not be read.')));
      }
    })();
    return () => { active = false; if (url) URL.revokeObjectURL(url); };
  }, [artifact.id, readable, view, attempt, t]);

  if (large) return <p className="text-dim">{t('This file is {{size}}, too large to show here. Save it to open it.', { size: formatBytes(artifact.sizeBytes) })}</p>;
  if (!readable) return <p className="text-dim">{t('This kind of file cannot be shown here. Save it to open it.')}</p>;
  if (error) return <ErrorState message={error} onRetry={() => setAttempt((current) => current + 1)} />;
  if (!content) return <LoadingState />;
  if (content.image) return <div className="artifact-viewer"><img src={content.image} alt={artifact.name} onError={() => setError(t('The picture is damaged or is not a picture.'))} /></div>;
  const text = content.text ?? '';
  if (!text.trim()) return <p className="text-dim">{t('The file is empty.')}</p>;
  return (
    <div className="artifact-viewer">
      {view === 'markdown' ? <Markdown untrusted>{text}</Markdown> : view === 'csv' ? <CsvTable text={text} />
        : <pre tabIndex={0} data-i18n-skip="true" aria-label={artifact.name}>{view === 'json' ? readableJson(text) : text}</pre>}
    </div>
  );
}
