import { useLocale } from '../../context/LocaleContext';
import type { RuntimeLoginOptions } from '../../lib/useRuntimeLoginOptions';

interface Props {
  options: RuntimeLoginOptions;
  host: string;
  automatic: boolean;
  onChange: (host: string) => void;
}

export default function CodexHostField({ options, host, automatic, onChange }: Props) {
  const { locale, t } = useLocale();
  const zh = locale?.startsWith('zh');
  const { harbors, reload, loading, failed, harborsFailed } = options;
  const label = zh ? '执行机器' : 'Execution host';
  return <div className="form-group">
    <label>
      {label}
      <select aria-label={label} value={host} onChange={event => onChange(event.target.value)}>
        <option value="">{zh ? '本机（Admiral）' : 'Local (Admiral)'}</option>
        {host && !harbors.some(h => h.id === host) && <option value={host}>{host}</option>}
        {harbors.map(h => <option key={h.id} value={h.id} disabled={h.enabled === false}>
          {h.name} ({h.enabled === false ? t('Disabled') : t(h.connectionStatus)})
        </option>)}
      </select>
    </label>
    {automatic && <small className="text-dim">{zh
      ? '登录、模型和思考强度均为默认时，Armada 会自动分配执行机器。选择具体模型或绑定本机登录即可固定在本机。'
      : 'All defaults allow automatic routing. Select a model or bind a local login to run on this machine.'}</small>}
    {harborsFailed && <small role="alert">{zh ? '执行机器列表加载失败。' : 'Could not load execution hosts.'}</small>}
    <button type="button" className="btn btn-sm" disabled={loading} onClick={() => void reload()}>
      {harborsFailed || failed ? (zh ? '重试' : 'Retry') : (zh ? '刷新机器和登录' : 'Refresh hosts and logins')}
    </button>
  </div>;
}
