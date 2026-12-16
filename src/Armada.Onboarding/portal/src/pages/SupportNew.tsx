import { useState, type FormEvent } from 'react';
import { Link, useNavigate } from 'react-router-dom';
import { createSupportCase } from '../api/client';
import type { SupportCategory } from '../api/types';
import { Alert } from '../components/Alert';
import { AttachmentInput } from '../components/AttachmentInput';
import { PageHeader } from '../components/PageHeader';
import { errorMessage } from '../lib/format';
import { CATEGORIES, uploadAll } from '../lib/support';

export function SupportNew() {
  const navigate = useNavigate();
  const [category, setCategory] = useState<SupportCategory>('Other');
  const [subject, setSubject] = useState('');
  const [description, setDescription] = useState('');
  const [diagnostics, setDiagnostics] = useState(false);
  const [files, setFiles] = useState<File[]>([]);
  const [error, setError] = useState<string | null>(null);
  const [busy, setBusy] = useState(false);

  async function onSubmit(e: FormEvent) {
    e.preventDefault();
    setBusy(true);
    setError(null);
    try {
      const created = await createSupportCase({ Category: category, Subject: subject.trim(), Description: description.trim(), IncludeDiagnostics: diagnostics });
      const failed = files.length > 0 ? await uploadAll(created.Id, files) : [];
      navigate(`/support/${encodeURIComponent(created.Id)}`, { state: failed.length > 0 ? { failedUploads: failed } : undefined });
    } catch (err) {
      setError(errorMessage(err));
      setBusy(false);
    }
  }

  return (
    <div className="narrow-wide">
      <PageHeader title="Open a support case" />
      <form onSubmit={onSubmit} className="card form">
        <div className="form-group">
          <label htmlFor="category">What is it about?</label>
          <select id="category" value={category} onChange={(e) => setCategory(e.target.value as SupportCategory)}>
            {CATEGORIES.map((c) => <option key={c.value} value={c.value}>{c.label}</option>)}
          </select>
        </div>
        <div className="form-group">
          <label htmlFor="subject">Subject</label>
          <input id="subject" required maxLength={200} value={subject} onChange={(e) => setSubject(e.target.value)} />
        </div>
        <div className="form-group">
          <label htmlFor="description">Description</label>
          <textarea id="description" required rows={8} value={description} onChange={(e) => setDescription(e.target.value)}
            aria-describedby="description-hint" />
          <p id="description-hint" className="field-hint">What you did, what you expected, and what happened instead.</p>
        </div>
        <AttachmentInput id="new-files" files={files} onChange={setFiles} />
        <div className="form-group">
          <label className="checkbox">
            <input type="checkbox" checked={diagnostics} onChange={(e) => setDiagnostics(e.target.checked)} aria-describedby="diagnostics-hint" />
            Include diagnostics
          </label>
          <p id="diagnostics-hint" className="field-hint">
            Adds your Admiral's version, your account's usage counts (users, captains, Harbors, vessels, missions and
            tokens) and the IDs of recent failed missions. It does not send code, prompts, mission output or credentials.
          </p>
        </div>
        {error && <Alert tone="error">{error}</Alert>}
        <div className="form-actions">
          <button type="submit" className="btn btn-primary" disabled={busy}>{busy ? 'Sending...' : 'Open case'}</button>
          <Link to="/support" className="btn">Cancel</Link>
        </div>
      </form>
    </div>
  );
}
