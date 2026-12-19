import type { AgentCard, AgentCardLintCode, AgentCardOverrides, AgentCardSkillOverride } from 'armada-ai-client/types/models';

/**
 * An employee's Agent Card as the clients edit it: the overrides as a form and back, and the card as JSON. An empty
 * field keeps what Armada generates from the active revision. No React and no DOM, so the mobile app shares it.
 */

/** The override of one skill of the card. */
export interface AgentCardSkillForm {
  name: string;
  description: string;
  /** One example per line. */
  examples: string;
  hidden: boolean;
}

export interface AgentCardForm {
  description: string;
  documentationUrl: string;
  iconUrl: string;
  providerOrganization: string;
  providerUrl: string;
  /** Comma-separated media types. */
  inputModes: string;
  outputModes: string;
  /** By the skill's id on the card. */
  skills: Record<string, AgentCardSkillForm>;
}

const lines = (text: string) => text.split('\n').map((line) => line.trim()).filter(Boolean);
const list = (text: string) => text.split(',').map((item) => item.trim()).filter(Boolean);

/** The form for the overrides that are stored, with a row for every skill on the card. */
export function agentCardForm(overrides: AgentCardOverrides, card: Pick<AgentCard, 'skills'>): AgentCardForm {
  const skills: Record<string, AgentCardSkillForm> = {};
  for (const skill of card.skills) {
    const over = overrides.skills?.find((candidate) => candidate.id === skill.id);
    skills[skill.id] = { name: over?.name ?? '', description: over?.description ?? '', examples: (over?.examples ?? []).join('\n'), hidden: !!over?.hidden };
  }
  return {
    description: overrides.description ?? '',
    documentationUrl: overrides.documentationUrl ?? '',
    iconUrl: overrides.iconUrl ?? '',
    providerOrganization: overrides.providerOrganization ?? '',
    providerUrl: overrides.providerUrl ?? '',
    inputModes: (overrides.defaultInputModes ?? []).join(', '),
    outputModes: (overrides.defaultOutputModes ?? []).join(', '),
    skills,
  };
}

/** The overrides the form holds: only what was written over the generated card. */
export function agentCardOverrides(form: AgentCardForm): AgentCardOverrides {
  const text = (value: string) => value.trim() || null;
  const overrides: AgentCardOverrides = {};
  if (text(form.description)) overrides.description = text(form.description);
  if (text(form.documentationUrl)) overrides.documentationUrl = text(form.documentationUrl);
  if (text(form.iconUrl)) overrides.iconUrl = text(form.iconUrl);
  if (text(form.providerOrganization)) overrides.providerOrganization = text(form.providerOrganization);
  if (text(form.providerUrl)) overrides.providerUrl = text(form.providerUrl);
  if (list(form.inputModes).length > 0) overrides.defaultInputModes = list(form.inputModes);
  if (list(form.outputModes).length > 0) overrides.defaultOutputModes = list(form.outputModes);
  const skills: AgentCardSkillOverride[] = [];
  for (const [id, skill] of Object.entries(form.skills)) {
    const over: AgentCardSkillOverride = { id };
    if (text(skill.name)) over.name = text(skill.name);
    if (text(skill.description)) over.description = text(skill.description);
    if (lines(skill.examples).length > 0) over.examples = lines(skill.examples);
    if (skill.hidden) over.hidden = true;
    if (Object.keys(over).length > 1) skills.push(over);
  }
  if (skills.length > 0) overrides.skills = skills;
  return overrides;
}

/** The card as it is published, indented. */
export function agentCardJson(card: AgentCard): string {
  return JSON.stringify(card, null, 2);
}

/** What each lint finding means (English, translate with t()). */
export const AGENT_CARD_LINT_TEXT: Record<AgentCardLintCode, string> = {
  MissingDescription: 'The card has no description.',
  SkillWithoutExample: 'A skill has no example.',
  OverSizeLimit: 'The card is over the size limit.',
  NoSkills: 'The card lists no skills.',
};

/** Who may read a card from outside Armada (English, translate with t()). */
export const AGENT_CARD_EXPOSURE_TEXT: Record<string, string> = {
  None: 'Nobody',
  Tenant: 'Callers of this tenant',
  Public: 'Anybody',
};
