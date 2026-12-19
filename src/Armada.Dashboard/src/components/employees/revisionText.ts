import type { EmployeeRevision, EmployeeRevisionOrigin } from 'armada-ai-client/types/models';

/** Who or what wrote a revision (English, translate with t()). */
export const REVISION_ORIGIN_TEXT: Record<EmployeeRevisionOrigin, string> = {
  Person: 'A person',
  PersonDirected: 'An agent, directed by a person',
  SelfInitiated: 'An employee, on its own',
  Manifest: 'A manifest',
  Upgrade: 'Armada (installation or upgrade)',
};

/** What each revision state means (English, translate with t()). */
export const REVISION_STATE_TEXT: Record<EmployeeRevision['state'], string> = {
  Draft: 'Written but never in use.',
  Trial: 'In use for part of the work, to compare it with the active one.',
  Active: 'The definition in use now.',
  Superseded: 'In use until a later revision replaced it.',
  RolledBack: 'In use until somebody went back to an earlier definition.',
};

type Translate = (text: string, params?: Record<string, string | number | null | undefined>) => string;

/** Who changed the definition, by name when the names are known: "VP of Product, directed by Joel". */
export function revisionAuthorText(t: Translate, revision: Pick<EmployeeRevision, 'origin'>, names: { employee?: string | null; author?: string | null; director?: string | null }): string {
  if (names.employee && names.director) return t('{{name}}, directed by {{person}}', { name: names.employee, person: names.director });
  if (names.employee && revision.origin === 'SelfInitiated') return t('{{name}}, on its own', { name: names.employee });
  return names.employee ?? names.author ?? t(REVISION_ORIGIN_TEXT[revision.origin] ?? revision.origin);
}
