import { useEffect, useState } from 'react';
import { listCodexModels, type CodexModel } from '../../api/client';
import { useLocale } from '../../context/LocaleContext';
import type { CaptainFormState } from '../../lib/captainForm';

export function effortValue(level: string) {
  if (level === 'xhigh') return 'XHigh';
  return level.charAt(0).toUpperCase() + level.slice(1);
}

type Selection = Pick<CaptainFormState, 'runtime' | 'codexHost' | 'loginId' | 'model' | 'reasoningEffort'>;
type Catalog = { host: string; login: string; models: CodexModel[] };

export function useCodexPicker(open: boolean, form: Selection) {
  const { t, locale } = useLocale();
  const zh = locale?.startsWith('zh');
  const active = open && form.runtime === 'Codex';
  const host = form.codexHost || '';
  const login = form.loginId || '';
  const [catalog, setCatalog] = useState<Catalog>();
  const [attempt, setAttempt] = useState(0);

  useEffect(() => {
    setCatalog(undefined);
    if (!active) return;
    const controller = new AbortController();
    const receive = (models: CodexModel[]) => {
      if (!controller.signal.aborted) setCatalog({ host, login, models });
    };
    listCodexModels(login, host, controller.signal)
      .then(result => receive(result.models ?? []))
      .catch(() => receive([]));
    return () => controller.abort();
  }, [active, host, login, attempt]);

  const models = catalog?.host === host && catalog.login === login ? catalog.models : undefined;
  const selected = models?.find(m => m.id === form.model);
  const missingModel = !!form.model && !!models?.length && !selected;
  const missingEffort = !!form.reasoningEffort && !selected?.efforts.includes(form.reasoningEffort.toLowerCase());
  const unavailable = zh ? '不可用，请重新选择' : 'Unavailable, choose again';
  const loading = zh ? '正在获取 Codex 模型…' : 'Loading Codex models…';
  const failed = zh ? '未能获取模型，请检查执行机器和 Codex 登录' : 'No models available. Check the host and Codex login.';
  const blocked = active && (!models?.length || missingModel || missingEffort);

  function chooseModel(model: string) {
    const next = models?.find(m => m.id === model);
    const keepEffort = next?.efforts.includes(form.reasoningEffort.toLowerCase());
    return { model, reasoningEffort: keepEffort ? form.reasoningEffort : '' };
  }

  function modelField(onChange: (patch: ReturnType<typeof chooseModel>) => void) {
    return <>
      <select aria-label={t('Model')} value={models?.length ? form.model : ''} disabled={!models?.length}
        onChange={e => onChange(chooseModel(e.target.value))}>
        <option value="">{!models ? loading : !models.length ? failed : t('Runtime default')}</option>
        {missingModel && <option disabled value={form.model}>{form.model} ({unavailable})</option>}
        {models?.map(m => <option key={m.id} value={m.id}>{m.displayName || m.id}</option>)}
      </select>
      {models?.length === 0 && <button type="button" className="btn btn-sm" onClick={() => setAttempt(n => n + 1)}>
        {zh ? '重试' : 'Retry'}
      </button>}
    </>;
  }

  function effortField(onChange: (value: string) => void) {
    return <select aria-label={t('Reasoning effort')} value={form.reasoningEffort}
      disabled={!selected && !missingEffort} onChange={e => onChange(e.target.value)}>
      <option value="">{t('Runtime default')}</option>
      {missingEffort && <option disabled value={form.reasoningEffort}>{form.reasoningEffort} ({unavailable})</option>}
      {selected?.efforts.map(level => <option key={level} value={effortValue(level)}>{level}</option>)}
    </select>;
  }

  return { active, host, blocked, modelField, effortField };
}
