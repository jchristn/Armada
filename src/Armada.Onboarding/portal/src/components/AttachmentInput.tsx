import { useRef, useState } from 'react';
import { attachmentTooLarge } from '../lib/files';
import { formatBytes } from '../lib/format';

interface AttachmentInputProps {
  id: string;
  files: File[];
  onChange: (files: File[]) => void;
}

/** File picker for support attachments; files over 5 MB are refused here, before any upload. */
export function AttachmentInput({ id, files, onChange }: AttachmentInputProps) {
  const [error, setError] = useState<string | null>(null);
  const inputRef = useRef<HTMLInputElement>(null);

  function onPick(list: FileList | null) {
    if (!list) return;
    const accepted: File[] = [];
    const refused: string[] = [];
    for (const file of Array.from(list)) {
      if (attachmentTooLarge(file)) refused.push(file.name);
      else accepted.push(file);
    }
    setError(refused.length > 0 ? `${refused.join(', ')} ${refused.length === 1 ? 'is' : 'are'} larger than 5 MB. Attach a smaller file.` : null);
    onChange([...files, ...accepted]);
    if (inputRef.current) inputRef.current.value = '';
  }

  return (
    <div className="form-group">
      <label htmlFor={id}>Attachments</label>
      <input id={id} ref={inputRef} type="file" multiple onChange={(e) => onPick(e.target.files)} aria-describedby={`${id}-hint`} />
      <p id={`${id}-hint`} className="field-hint">Up to 5 MB each. Screenshots and logs help.</p>
      {error && <p className="field-error" role="alert">{error}</p>}
      {files.length > 0 && (
        <ul className="file-list">
          {files.map((f, i) => (
            <li key={`${f.name}-${i}`}>
              {f.name} <span className="dim small">{formatBytes(f.size)}</span>{' '}
              <button type="button" className="btn btn-sm" onClick={() => onChange(files.filter((_, j) => j !== i))} aria-label={`Remove ${f.name}`}>Remove</button>
            </li>
          ))}
        </ul>
      )}
    </div>
  );
}
