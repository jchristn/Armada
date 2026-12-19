import { describe, expect, it } from 'vitest';
import { agentCardForm, agentCardOverrides } from './agentCard';

const card = { skills: [{ id: 'duty-build', name: 'Build', description: 'Builds', tags: [] }, { id: 'skill-x', name: 'X', description: 'X', tags: [] }] };

describe('agentCard', () => {
  it('turns stored overrides into a form and back, keeping only what was written', () => {
    const form = agentCardForm({ description: 'Mine', defaultInputModes: ['text/plain'], skills: [{ id: 'skill-x', hidden: true }] }, card);
    expect(form.skills['duty-build']).toEqual({ name: '', description: '', examples: '', hidden: false });
    expect(form.inputModes).toBe('text/plain');
    form.skills['duty-build'].examples = 'One\n \nTwo';
    form.outputModes = 'text/markdown, application/json';
    expect(agentCardOverrides(form)).toEqual({
      description: 'Mine', defaultInputModes: ['text/plain'], defaultOutputModes: ['text/markdown', 'application/json'],
      skills: [{ id: 'duty-build', examples: ['One', 'Two'] }, { id: 'skill-x', hidden: true }],
    });
    expect(agentCardOverrides(agentCardForm({}, card))).toEqual({});
  });
});
