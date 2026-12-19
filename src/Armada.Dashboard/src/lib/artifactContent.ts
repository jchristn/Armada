import type { Artifact } from 'armada-ai-client/types/models';

// What an artifact is and how to show it, shared by the clients. An artifact's content may come from an agent or from
// outside, so it is only ever shown as text, as Markdown without HTML, as rows or as a picture, and never run. Pure.

/** How a client shows an artifact; `none` is a file that only another program opens. */
export type ArtifactView = 'markdown' | 'json' | 'csv' | 'text' | 'image' | 'none';

/** The largest text, and the largest picture, a client reads into a viewer. */
export const MAX_TEXT_BYTES = 2 * 1024 * 1024;
export const MAX_IMAGE_BYTES = 20 * 1024 * 1024;

const IMAGES = new Set(['image/png', 'image/jpeg', 'image/gif', 'image/webp', 'image/bmp']);
const TEXT_TYPES = new Set(['application/xml', 'application/yaml', 'application/x-yaml', 'application/toml', 'application/javascript', 'application/x-sh', 'application/sql', 'image/svg+xml']);
const BY_EXTENSION: Record<string, ArtifactView> = {
  md: 'markdown', markdown: 'markdown', json: 'json', csv: 'csv', tsv: 'csv', png: 'image', jpg: 'image', jpeg: 'image', gif: 'image', webp: 'image', bmp: 'image',
  txt: 'text', log: 'text', xml: 'text', yaml: 'text', yml: 'text', toml: 'text', diff: 'text', patch: 'text', svg: 'text', html: 'text', htm: 'text', sql: 'text', sh: 'text',
};

/** How to show an artifact: by its media type, and by the ending of its name when the type says little. */
export function artifactView(artifact: Pick<Artifact, 'name' | 'mediaType'>): ArtifactView {
  const type = (artifact.mediaType ?? '').split(';')[0].trim().toLowerCase();
  const byName = BY_EXTENSION[/\.([a-z0-9]+)$/i.exec(artifact.name ?? '')?.[1]?.toLowerCase() ?? ''];
  if (IMAGES.has(type)) return 'image';
  if (type === 'text/markdown') return 'markdown';
  if (type === 'application/json' || type.endsWith('+json')) return 'json';
  if (type === 'text/csv' || type === 'text/tab-separated-values') return 'csv';
  if (type === 'text/plain' || type === 'application/octet-stream' || !type) return byName ?? (type === 'text/plain' ? 'text' : 'none');
  return type.startsWith('text/') || TEXT_TYPES.has(type) ? 'text' : 'none';
}

/** Whether an artifact is too large for a viewer; it can still be saved. */
export function tooLargeToShow(artifact: Pick<Artifact, 'name' | 'mediaType' | 'sizeBytes'>): boolean {
  return artifact.sizeBytes > (artifactView(artifact) === 'image' ? MAX_IMAGE_BYTES : MAX_TEXT_BYTES);
}

/** JSON indented to read; text that is not JSON stays as it is. */
export function readableJson(text: string): string {
  try { return JSON.stringify(JSON.parse(text), null, 2); } catch { return text; }
}

/** Rows of a CSV or tab-separated file: quoted fields, doubled quotes and line breaks inside quotes. */
export function csvRows(text: string, maxRows = Number.MAX_SAFE_INTEGER): string[][] {
  const source = text.replace(/^\uFEFF/, '');
  const firstLine = source.slice(0, source.search(/[\r\n]|$/));
  const separator = firstLine.includes('\t') && !firstLine.includes(',') ? '\t' : firstLine.includes(';') && !firstLine.includes(',') ? ';' : ',';
  const rows: string[][] = [];
  let row: string[] = [];
  let field = '';
  let quoted = false;
  const endRow = () => { row.push(field); field = ''; if (row.length > 1 || row[0] !== '') rows.push(row); row = []; };
  for (let i = 0; i < source.length && rows.length < maxRows; i++) {
    const c = source[i];
    if (quoted) {
      if (c !== '"') field += c;
      else if (source[i + 1] === '"') { field += '"'; i++; } else quoted = false;
    } else if (c === '"' && field === '') quoted = true;
    else if (c === separator) { row.push(field); field = ''; } else if (c === '\n') endRow();
    else if (c !== '\r') field += c;
  }
  if (rows.length < maxRows && (field !== '' || row.length > 0)) endRow();
  return rows;
}
