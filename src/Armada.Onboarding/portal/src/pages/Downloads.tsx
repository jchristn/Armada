import { HarborDownloads } from '../components/HarborDownloads';
import { PageHeader } from '../components/PageHeader';

export function Downloads() {
  return (
    <div>
      <PageHeader title="Download Harbor" subtitle="Harbor runs Armada's agents on your computer and connects to the Admiral." />
      <HarborDownloads />
      <p>
        Registry keys, key files and other secrets your agents use stay on the computer that runs Harbor. You enter them in the Harbor app, and Armada in the cloud stores their names, never their values.
      </p>
    </div>
  );
}
