import { useMemo, useState } from 'react';
import { createCredential } from '../api/client';
import type { CredentialCreateResult } from '../api/types';
import { Alert } from '../components/Alert';
import { CopyField } from '../components/CopyButton';
import { HarborDownloads } from '../components/HarborDownloads';
import { OneTimeSecret } from '../components/OneTimeSecret';
import { PageHeader } from '../components/PageHeader';
import { useSession } from '../context/SessionContext';
import { dashboardUrl, harborLinkUrl } from '../lib/admiral';
import { errorMessage } from '../lib/format';
import { detectPlatform, type VisitorPlatform } from '../lib/os';

export function GettingStarted({ platform }: { platform?: VisitorPlatform }) {
  const { session, config } = useSession();
  const visitor = useMemo(() => platform ?? detectPlatform(), [platform]);
  const [credential, setCredential] = useState<CredentialCreateResult | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [busy, setBusy] = useState(false);

  const admiralUrl = session?.AdmiralUrl || config?.DefaultAdmiralUrl || '';
  const linkUrl = harborLinkUrl(admiralUrl);
  const dashUrl = dashboardUrl(admiralUrl);
  const restricted = Boolean(session?.Restricted);
  const credentialName = `Harbor on ${visitor.os ?? 'my computer'}`;

  async function onCreate() {
    setBusy(true);
    setError(null);
    try {
      setCredential(await createCredential(credentialName));
    } catch (err) {
      setError(errorMessage(err));
    } finally {
      setBusy(false);
    }
  }

  return (
    <div className="getting-started">
      <PageHeader title="Getting started" subtitle={session?.FirstName ? `Welcome, ${session.FirstName}.` : undefined} />

      <section className="card" aria-labelledby="gs-app">
        <h2 id="gs-app">1. Sign in to the app</h2>
        <p>Install Armada on your phone and enter this server address, then sign in with your email and password.</p>
        {admiralUrl
          ? <CopyField id="admiral-url" label="Admiral URL" value={admiralUrl} />
          : <Alert tone="warning">Your Admiral address is not set yet. Contact support.</Alert>}
        {(config?.AppStoreUrl || config?.PlayStoreUrl) && (
          <div className="store-links">
            {config?.AppStoreUrl && <a className="btn" href={config.AppStoreUrl} target="_blank" rel="noreferrer">App Store</a>}
            {config?.PlayStoreUrl && <a className="btn" href={config.PlayStoreUrl} target="_blank" rel="noreferrer">Google Play</a>}
          </div>
        )}
        {dashUrl && <p className="dim small">The web dashboard is at <a href={dashUrl} target="_blank" rel="noreferrer">{dashUrl}</a>.</p>}
      </section>

      <section className="card" aria-labelledby="gs-harbor">
        <h2 id="gs-harbor">2. Install Harbor on your computer</h2>
        <p>Harbor runs the coding agents on your computer, next to your repositories, and connects to the Admiral.</p>
        <HarborDownloads platform={visitor} />
      </section>

      <section className="card" aria-labelledby="gs-setup">
        <h2 id="gs-setup">3. Connect Harbor to your account</h2>
        <ol className="steps">
          <li>
            <p>Create a credential for this Harbor. It is a token that lets Harbor act as you.</p>
            {restricted ? (
              <Alert tone="warning">Credentials cannot be created while the account is suspended or scheduled for deletion.</Alert>
            ) : credential ? (
              <OneTimeSecret id="harbor-token" label={`Access key for ${credential.Name}`} value={credential.BearerToken} />
            ) : (
              <button type="button" className="btn btn-primary" onClick={onCreate} disabled={busy}>
                {busy ? 'Creating...' : `Create credential "${credentialName}"`}
              </button>
            )}
            {error && <Alert tone="error">{error}</Alert>}
          </li>
          <li>
            <p>Open Harbor, then <strong>Settings &gt; General</strong>.</p>
          </li>
          <li>
            <p>Set the Admiral link URL (<code>ServerLinkUrl</code>) to:</p>
            {linkUrl ? <CopyField id="link-url" label="Harbor link URL" value={linkUrl} /> : <p className="dim">Not available.</p>}
          </li>
          <li>
            <p>Paste the credential into <strong>Access key</strong> (<code>AccessKey</code>).</p>
          </li>
          {dashUrl && (
            <li>
              <p>Optional: set the dashboard address (<code>DashboardUrl</code>) to <code className="break">{dashUrl}</code>.</p>
            </li>
          )}
          <li>
            <p>Save. Harbor reconnects and shows the link as connected. Missions you start in the app now run on this computer.</p>
          </li>
        </ol>
        <p className="dim small">
          Harbor keeps these settings in <code>~/.armada-harbor/settings.json</code> (on Windows,
          <code> %USERPROFILE%\.armada-harbor\settings.json</code>). Repeat these steps on each computer, with its own credential.
        </p>
      </section>
    </div>
  );
}
