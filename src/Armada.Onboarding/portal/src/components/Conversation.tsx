import type { SupportAttachment, SupportMessage } from '../api/types';
import { formatBytes, formatDateTime } from '../lib/format';

interface ConversationProps {
  messages: SupportMessage[];
  attachments: SupportAttachment[];
  attachmentUrl: (attachmentId: string) => string;
}

/** A support case's messages, oldest first, and its files. Internal notes are marked. */
export function Conversation({ messages, attachments, attachmentUrl }: ConversationProps) {
  const sorted = [...messages].sort((a, b) => a.CreatedUtc.localeCompare(b.CreatedUtc));
  return (
    <>
      <ol className="conversation" aria-label="Messages">
        {sorted.map((m) => (
          <li key={m.Id} className={`message${m.FromStaff ? ' message-staff' : ''}${m.Internal ? ' message-internal' : ''}`}>
            <div className="message-head">
              <strong>{m.Author}</strong>
              {m.FromStaff && !m.Internal && <span className="tag tag-info">Armada support</span>}
              {m.Internal && <span className="tag tag-warn">Internal note, not shown to the customer</span>}
              <span className="dim small">{formatDateTime(m.CreatedUtc)}</span>
            </div>
            <div className="message-body">{m.Body}</div>
          </li>
        ))}
        {sorted.length === 0 && <li className="dim">No messages yet.</li>}
      </ol>
      {attachments.length > 0 && (
        <div>
          <h3>Files</h3>
          <ul className="file-list">
            {attachments.map((a) => (
              <li key={a.Id}><a href={attachmentUrl(a.Id)} download={a.FileName}>{a.FileName}</a> <span className="dim small">{formatBytes(a.SizeBytes)}</span></li>
            ))}
          </ul>
        </div>
      )}
    </>
  );
}
