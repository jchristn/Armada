import type { ToolServer, ToolServerEffectClass } from 'armada-ai-client/types/models';
import { useLocale } from '../../context/LocaleContext';
import { TOOL_SERVER_EFFECT_HELP_TEXT, TOOL_SERVER_EFFECT_TEXT, TOOL_SERVER_EFFECT_TONE, TOOL_SERVER_HEALTH_BADGE, TOOL_SERVER_HEALTH_TEXT } from '../../lib/toolServers';
import CodeStatusBadge from '../shared/CodeStatusBadge';

/** What the tools of a server do, as a person said. */
export function EffectBadge({ effectClass }: { effectClass: ToolServerEffectClass }) {
  const { t } = useLocale();
  return <CodeStatusBadge label={t(TOOL_SERVER_EFFECT_TEXT[effectClass] ?? effectClass)} tone={TOOL_SERVER_EFFECT_TONE[effectClass] ?? 'warning'} icon={effectClass === 'ReadOnly' ? 'info' : 'alert'} title={t(TOOL_SERVER_EFFECT_HELP_TEXT[effectClass] ?? '')} />;
}

/** What the last test of a server found. */
export function HealthBadge({ server }: { server: Pick<ToolServer, 'health' | 'healthMessage'> }) {
  const { t } = useLocale();
  const badge = TOOL_SERVER_HEALTH_BADGE[server.health] ?? TOOL_SERVER_HEALTH_BADGE.Unknown;
  return <CodeStatusBadge label={t(TOOL_SERVER_HEALTH_TEXT[server.health] ?? server.health)} tone={badge.tone} icon={badge.icon} title={server.healthMessage ?? undefined} />;
}
