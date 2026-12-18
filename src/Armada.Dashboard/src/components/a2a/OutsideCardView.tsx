import type { RemoteAgent } from 'armada-ai-client/types/models';
import { useLocale } from '../../context/LocaleContext';
import { outsideCard, signatureState, SIGNATURE_TEXT } from '../../lib/remoteAgents';

/** The Agent Card of an agent outside Armada, and whether its signature proves who wrote it. */
export default function OutsideCardView({ agent }: { agent: RemoteAgent }) {
  const { t, formatDateTime } = useLocale();
  const card = outsideCard(agent.cardJson);
  const signature = signatureState(agent);
  if (agent.protocol === 'Mcp') return <p>{t('This agent is an MCP server. It has no Agent Card, so check its address: {{address}}.', { address: agent.endpoint })}</p>;
  if (!card) return <p className="text-dim">{t('No card was fetched yet.')}</p>;
  return (
    <>
      <p className={`alert ${signature === 'verified' ? 'alert-success' : 'alert-warning'}`} role="note">{t(SIGNATURE_TEXT[signature])}</p>
      <dl className="approval-facts">
        <div><dt>{t('Name')}</dt><dd>{card.name || '-'}</dd></div>
        <div><dt>{t('Description')}</dt><dd>{card.description || '-'}</dd></div>
        <div><dt>{t('Provider')}</dt><dd>{card.provider?.organization || '-'}</dd></div>
        <div><dt>{t('Version')}</dt><dd>{card.version || '-'}</dd></div>
        <div><dt>{t('Address')}</dt><dd><code>{agent.endpoint}</code></dd></div>
        {agent.cardFetchedUtc && <div><dt>{t('Card read')}</dt><dd>{formatDateTime(agent.cardFetchedUtc)}</dd></div>}
      </dl>
      <h4>{t('Skills on the card')}</h4>
      {(card.skills ?? []).length === 0 ? <p className="text-dim">{t('The card lists no skills.')}</p> : (
        <ul className="outside-skills">{(card.skills ?? []).map((skill, index) => <li key={skill.id ?? index}><strong>{skill.name || skill.id}</strong>{skill.description && <span className="text-dim"> {skill.description}</span>}</li>)}</ul>
      )}
    </>
  );
}
