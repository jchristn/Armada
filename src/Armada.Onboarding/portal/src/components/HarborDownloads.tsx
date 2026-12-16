import { useEffect, useMemo, useState } from 'react';
import { getHarborDownloads } from '../api/client';
import type { HarborDownloads as HarborDownloadsData } from '../api/types';
import { formatBytes, formatDate } from '../lib/format';
import { assetLabel, detectPlatform, orderAssets, type VisitorPlatform } from '../lib/os';
import { useSession } from '../context/SessionContext';
import { Loading } from './Alert';

interface HarborDownloadsProps {
  /** Overrides detection (tests). */
  platform?: VisitorPlatform;
}

/** Harbor installers from the latest release, the visitor's OS first; the releases page link always. */
export function HarborDownloads({ platform }: HarborDownloadsProps) {
  const { config } = useSession();
  const [data, setData] = useState<HarborDownloadsData | null>(null);
  const [failed, setFailed] = useState(false);
  const [loading, setLoading] = useState(true);
  const visitor = useMemo(() => platform ?? detectPlatform(), [platform]);

  useEffect(() => {
    let cancelled = false;
    getHarborDownloads()
      .then((d) => { if (!cancelled) setData(d); })
      .catch(() => { if (!cancelled) setFailed(true); })
      .finally(() => { if (!cancelled) setLoading(false); });
    return () => { cancelled = true; };
  }, []);

  const releasesUrl = data?.ReleaseUrl || config?.ReleasesUrl || 'https://github.com/jchristn/Armada/releases/latest';
  const groups = data ? orderAssets(data.Assets ?? [], visitor) : [];

  if (loading) return <Loading label="Loading downloads" />;

  return (
    <div className="downloads">
      {(failed || groups.length === 0) && (
        <p>The download list is not available right now. Get Harbor from the releases page.</p>
      )}
      {data?.Version && groups.length > 0 && (
        <p className="dim">
          Harbor {data.Version}{data.PublishedUtc ? `, released ${formatDate(data.PublishedUtc)}` : ''}.
        </p>
      )}
      {visitor.os === null && groups.length > 0 && (
        <p className="dim">Harbor runs on a Mac, Windows or Linux computer. Download it there.</p>
      )}
      {groups.map((group) => (
        <section key={group.os} className={`download-group${group.current ? ' download-group-current' : ''}`} aria-labelledby={`dl-${group.os}`}>
          <h3 id={`dl-${group.os}`}>
            {group.os}
            {group.current && <span className="tag tag-info">Your computer</span>}
          </h3>
          {group.os === 'macOS' && (
            <p className="dim small">
              Choose Apple Silicon for a Mac with an M-series chip, Intel for an older Mac. The Apple menu, About This
              Mac, shows which one you have.
            </p>
          )}
          <ul className="download-list">
            {group.assets.map((asset) => (
              <li key={asset.Name}>
                <a className="btn btn-primary download-link" href={asset.Url} data-testid="harbor-asset">
                  {assetLabel(asset)}
                </a>
                <span className="dim small mono">{asset.Name}{asset.SizeBytes ? `, ${formatBytes(asset.SizeBytes)}` : ''}</span>
              </li>
            ))}
          </ul>
        </section>
      ))}
      <p className="download-links">
        <a href={releasesUrl} target="_blank" rel="noreferrer">All releases</a>
        {data?.ChecksumsUrl && (
          <>
            {' '}<span aria-hidden="true">|</span>{' '}
            <a href={data.ChecksumsUrl} target="_blank" rel="noreferrer">SHA256 checksums</a>
          </>
        )}
      </p>
    </div>
  );
}
