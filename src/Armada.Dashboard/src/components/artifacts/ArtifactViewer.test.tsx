import { render, screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { translateTemplate } from '../../i18n/runtime';

const api = vi.hoisted(() => ({ downloadArtifact: vi.fn() }));
vi.mock('armada-ai-client', async (original) => ({ ...(await original<object>()), ...api }));
vi.mock('../../context/LocaleContext', () => {
  const t = (text: string, params?: Record<string, string | number | null | undefined>) => translateTemplate('en', text, null, params);
  return { useLocale: () => ({ t, locale: 'en' }) };
});

import ArtifactViewer from './ArtifactViewer';

const show = (name: string, mediaType: string, text: string, sizeBytes = text.length) => {
  api.downloadArtifact.mockResolvedValue({ text: async () => text });
  return render(<ArtifactViewer artifact={{ id: 'art_1', name, mediaType, sizeBytes } as never} />);
};

describe('ArtifactViewer', () => {
  beforeEach(() => vi.clearAllMocks());

  it('shows a CSV file as a table with a heading row', async () => {
    show('sales.csv', 'text/csv', 'month,total\nMay,"1,200"\n');
    expect(await screen.findByRole('columnheader', { name: 'total' })).toBeInTheDocument();
    expect(screen.getByRole('cell', { name: '1,200' })).toBeInTheDocument();
  });

  it('shows JSON readably and markdown as a document that fetches nothing', async () => {
    const { container, unmount } = show('a.json', 'application/json', '{"a":1}');
    await screen.findByLabelText('a.json');
    expect(container.querySelector('pre')?.textContent).toBe('{\n  "a": 1\n}');
    unmount();
    const doc = show('a.md', 'text/markdown', '# Findings\n\n![x](https://evil.example/pixel.png)\n\n<script>alert(1)</script>');
    expect(await screen.findByRole('heading', { name: 'Findings' })).toBeInTheDocument();
    expect(doc.container.querySelector('img, script')).toBeNull();
  });

  it('does not read what it cannot show', () => {
    show('tool.bin', 'application/octet-stream', 'x');
    expect(screen.getByText(/This kind of file cannot be shown here/)).toBeInTheDocument();
    show('big.txt', 'text/plain', 'x', 50 * 1024 * 1024);
    expect(screen.getByText(/too large to show here/)).toBeInTheDocument();
    expect(api.downloadArtifact).not.toHaveBeenCalled();
  });

  it('offers a retry when the file cannot be read', async () => {
    api.downloadArtifact.mockRejectedValueOnce(new Error('down'));
    render(<ArtifactViewer artifact={{ id: 'art_1', name: 'a.txt', mediaType: 'text/plain', sizeBytes: 2 } as never} />);
    const retry = await screen.findByRole('button', { name: /retry|try again/i });
    api.downloadArtifact.mockResolvedValue({ text: async () => 'hi' });
    await userEvent.click(retry);
    expect(await screen.findByText('hi')).toBeInTheDocument();
  });
});
