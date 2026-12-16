import { afterEach, describe, expect, it, vi } from 'vitest';
import { fireEvent, screen, waitFor } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { SupportCase } from './SupportCase';
import { attachmentTooLarge, MAX_ATTACHMENT_BYTES } from '../lib/files';
import { mockFetch, renderPage, userSession } from '../test/utils';

const supportCase = {
  Id: 'sup_1', AccountId: 'acc_1', TenantId: 'ten_1', UserId: 'usr_1', UserEmail: 'ada@acme.example', Category: 'Harbor',
  Subject: 'Harbor will not connect', Status: 'Open', AssignedTo: null, CreatedUtc: '2026-12-15T00:00:00Z', LastUpdateUtc: '2026-12-15T00:00:00Z',
  Messages: [{ Id: 'm1', Author: 'Ada', FromStaff: false, Body: 'It says 401.', CreatedUtc: '2026-12-15T00:00:00Z' }],
  Attachments: [],
};

function fileOfSize(name: string, size: number): File {
  const file = new File(['x'], name, { type: 'text/plain' });
  Object.defineProperty(file, 'size', { value: size });
  return file;
}

describe('support attachments', () => {
  afterEach(() => vi.unstubAllGlobals());

  it('checks the 5 MB limit', () => {
    expect(attachmentTooLarge({ size: MAX_ATTACHMENT_BYTES })).toBeNull();
    expect(attachmentTooLarge({ size: MAX_ATTACHMENT_BYTES + 1 })).toMatch(/larger than 5 MB/);
  });

  it('refuses a file over 5 MB before upload and uploads a small one as base64 JSON', async () => {
    const user = userEvent.setup();
    const calls = mockFetch({
      'GET /support/cases/sup_1': { body: supportCase },
      'POST /support/cases/sup_1/attachments': { body: { Id: 'att_1', FileName: 'log.txt', ContentType: 'text/plain', SizeBytes: 1 } },
    });
    renderPage(<SupportCase />, { route: '/support/sup_1', path: '/support/:id', session: { session: userSession } });

    const input = await screen.findByLabelText('Attachments');
    fireEvent.change(input, { target: { files: [fileOfSize('huge.zip', MAX_ATTACHMENT_BYTES + 1)] } });
    expect(await screen.findByRole('alert')).toHaveTextContent('huge.zip is larger than 5 MB');
    expect(screen.queryByText('huge.zip', { selector: 'li' })).not.toBeInTheDocument();
    expect(screen.getByRole('button', { name: 'Send' })).toBeDisabled();

    fireEvent.change(input, { target: { files: [fileOfSize('log.txt', 1)] } });
    await user.click(screen.getByRole('button', { name: 'Send' }));

    await waitFor(() => expect(calls.some((c) => c.path === '/support/cases/sup_1/attachments')).toBe(true));
    const upload = calls.find((c) => c.path === '/support/cases/sup_1/attachments')!;
    expect(upload.body).toEqual({ FileName: 'log.txt', ContentType: 'text/plain', DataBase64: 'eA==' });
    expect(calls.filter((c) => c.method === 'POST')).toHaveLength(1);
  });
});
