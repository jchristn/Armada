import type { ContainmentStatement } from 'armada-ai-client/types/models';
import type { Translate } from './deploymentApprovalLabel';

/** What the server sends beside an English sentence so a client can word it: a catalog key and its values. */
export interface ServerWords {
  key?: string | null;
  params?: Record<string, string> | null;
}

/**
 * A server sentence in the client's language. Without a key (an older server, or stored text) the English text is
 * shown as it came. An unknown key shows the filled English template, which reads the same as the English text.
 */
export function serverWords(t: Translate, words: ServerWords, english: string): string {
  if (!words.key) return english;
  // One pass over the translated template, so a value that looks like a placeholder stays as written.
  const params = words.params ?? {};
  return t(words.key).replace(/\{\{(\w+)\}\}/g, (whole, name: string) => (Object.prototype.hasOwnProperty.call(params, name) ? params[name] : whole));
}

/** What the containment level in use protects, and what it leaves open. */
export function containmentText(t: Translate, containment: ContainmentStatement): string {
  return [
    serverWords(t, { key: containment.protectsKey }, containment.protects),
    serverWords(t, { key: containment.reasonKey, params: containment.reasonParams }, containment.reason),
  ].join(' ');
}
