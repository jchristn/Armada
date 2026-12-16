import { HarborDownloads } from '../components/HarborDownloads';
import { PageHeader } from '../components/PageHeader';

export function Downloads() {
  return (
    <div>
      <PageHeader title="Download Harbor" subtitle="Harbor runs Armada's agents on your computer and connects to the Admiral." />
      <HarborDownloads />
    </div>
  );
}
