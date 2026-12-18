import type { AgentTaskState } from 'armada-ai-client/types/models';
import { useLocale } from '../../context/LocaleContext';
import { AGENT_TASK_STATE_HELP_TEXT, AGENT_TASK_STATE_TEXT } from '../../lib/agentTasks';

/** The state of an agent task, in the colour of what it means. */
export default function AgentTaskStateBadge({ state }: { state: AgentTaskState }) {
  const { t } = useLocale();
  return <span className={`tag task-${state.toLowerCase()}`} title={t(AGENT_TASK_STATE_HELP_TEXT[state] ?? '')}>{t(AGENT_TASK_STATE_TEXT[state] ?? state)}</span>;
}
