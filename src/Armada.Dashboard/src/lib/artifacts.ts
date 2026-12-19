import type { Artifact, ArtifactAttachment } from 'armada-ai-client/types/models';
import type { ArtifactView } from './artifactContent';

// The words for artifacts: files that are not commits. Pure; every string is an English catalog key.

/** The page of one artifact. */
export function artifactHref(id: string): string {
  return `/artifacts/${encodeURIComponent(id)}`;
}

export const ARTIFACT_ORIGIN_TEXT: Record<Artifact['origin'], string> = { Mission: 'A mission', Turn: 'An answer in a conversation', A2A: 'An outside agent', Person: 'A person' };

export const ARTIFACT_VIEW_TEXT: Record<ArtifactView, string> = { markdown: 'Document', json: 'JSON', csv: 'Table', text: 'Text', image: 'Picture', none: 'File' };

export const ARTIFACT_ATTACHMENT_TEXT: Record<ArtifactAttachment['kind'], string> = { Mission: 'Mission', Turn: 'Conversation turn', Report: 'Report', Finding: 'Finding', A2AFilePart: 'Task of an outside agent' };

/** The page of what an artifact is attached to, when it has one. */
export function attachmentHref(attachment: Pick<ArtifactAttachment, 'kind' | 'targetId'>): string | null {
  if (attachment.kind === 'Mission') return `/missions/${encodeURIComponent(attachment.targetId)}`;
  if (attachment.kind === 'A2AFilePart') return `/agent-tasks/${encodeURIComponent(attachment.targetId)}`;
  return null;
}
