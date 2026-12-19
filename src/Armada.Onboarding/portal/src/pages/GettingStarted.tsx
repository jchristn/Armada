import { useEffect, useMemo, useState } from 'react';
import { getExecutives } from '../api/client';
import type { PortalExecutives } from '../api/types';
import { Alert } from '../components/Alert';
import { CopyField } from '../components/CopyButton';
import { HarborDownloads } from '../components/HarborDownloads';
import { PageHeader } from '../components/PageHeader';
import { useSession } from '../context/SessionContext';
import { dashboardUrl, harborLinkUrl } from '../lib/admiral';
import { detectPlatform, type VisitorPlatform } from '../lib/os';

export function GettingStarted({ platform }: { platform?: VisitorPlatform }) {
  const { session, config } = useSession();
  const visitor = useMemo(() => platform ?? detectPlatform(), [platform]);
  const [executives, setExecutives] = useState<PortalExecutives | null>(null);

  const admiralUrl = session?.AdmiralUrl || config?.DefaultAdmiralUrl || '';
  const linkUrl = harborLinkUrl(admiralUrl);
  const dashUrl = dashboardUrl(admiralUrl);
  const restricted = Boolean(session?.Restricted);

  useEffect(() => {
    if (restricted) return undefined;
    let current = true;
    // The step reads well without the name, so a failure is not shown.
    getExecutives().then((found) => { if (current) setExecutives(found); }).catch(() => undefined);
    return () => { current = false; };
  }, [restricted]);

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
            <p>Open Harbor, then <strong>Settings &gt; General</strong>.</p>
          </li>
          <li>
            <p>Set <strong>Admiral address</strong> to:</p>
            {linkUrl ? <CopyField id="link-url" label="Harbor link URL" value={linkUrl} /> : <p className="dim">Not available.</p>}
          </li>
          {dashUrl && (
            <li>
              <p>Optional: set <strong>Dashboard address</strong> to <code className="break">{dashUrl}</code>.</p>
            </li>
          )}
          <li>
            <p>Choose <strong>Pair This Harbor</strong> and sign in with the email and password of this account.</p>
            {restricted && <Alert tone="warning">A Harbor cannot be paired while the account is suspended or scheduled for deletion.</Alert>}
          </li>
          <li>
            <p>Harbor gets a credential of its own, reconnects and shows the link as connected. Work you start now runs on this computer.</p>
          </li>
        </ol>
        <p className="dim small">
          Pair each computer once. The credential opens the link of that one Harbor and nothing else, and Harbor keeps it in
          <code> ~/.armada-harbor/settings.json</code> (on Windows, <code>%USERPROFILE%\.armada-harbor\settings.json</code>).
        </p>
        <h3>Your secrets stay on your Harbor</h3>
        <p>
          A key or token that agents use, such as a package registry key, stays on your computer. Enter it in Harbor
          under <strong>Status &gt; Secrets</strong>. Harbor encrypts it there, and our servers get its name and never its value.
          Keep a copy where you got it: we cannot recover it for you.
        </p>
      </section>

      <section className="card" aria-labelledby="gs-executive">
        <h2 id="gs-executive">4. Talk to an executive</h2>
        <p>
          An executive is an agent you talk to. It answers questions about your work and starts work when you ask.{' '}
          {executives?.BuiltInName
            ? <>Your account starts with one, <strong>{executives.BuiltInName}</strong>, and everyone in the account can talk to it.</>
            : 'Your account starts with one that everyone in the account can talk to.'}
        </p>
        {executives && executives.Others === 0 && (
          <p>You can also create your own first executive, and choose what it may do without asking you.</p>
        )}
        {dashUrl && !restricted && (
          <p>
            <a className="btn btn-primary" href={`${dashUrl}/ask`} target="_blank" rel="noreferrer">
              {executives?.BuiltInName ? `Talk to ${executives.BuiltInName}` : 'Open the conversation'}
            </a>{' '}
            <a className="btn" href={`${dashUrl}/executives/new`} target="_blank" rel="noreferrer">
              {executives && executives.Others > 0 ? 'Create another executive' : 'Create your first executive'}
            </a>
          </p>
        )}
      </section>
    </div>
  );
}
