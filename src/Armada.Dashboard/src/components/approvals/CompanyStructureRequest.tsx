import { useEffect, useState } from 'react';
import { previewCompanyStructure } from 'armada-ai-client';
import type { CompanyReorganizationStep } from 'armada-ai-client/types/models';
import { useLocale } from '../../context/LocaleContext';
import { describeCompanyStep } from '../organization/CompanyStructureNotice';

/** The tool of the request to reorganize the built-in employees. */
export const ADOPT_COMPANY_STRUCTURE = 'adopt_company_structure';

/** What approving the reorganization changes, as it stands now and in the reader's language. The stored text until it is read. */
export default function CompanyStructureRequest({ text }: { text: string }) {
  const { t } = useLocale();
  const [steps, setSteps] = useState<CompanyReorganizationStep[]>([]);

  useEffect(() => {
    const controller = new AbortController();
    previewCompanyStructure({ signal: controller.signal })
      .then((plan) => { if (!controller.signal.aborted && !plan.applied) setSteps(plan.steps); })
      .catch(() => undefined);
    return () => controller.abort();
  }, []);

  if (steps.length === 0) return <span className="approval-words">{text}</span>;
  return (
    <>
      {t('Armada organizes its built-in employees as a company: a CEO, VP Engineering with an Engineering Manager, and VP Product. Yours can move there in place: they keep their instructions, captains, limits and history, and their old names keep working.')}
      <ul className="company-steps">{steps.map((step) => <li key={step.roleKey}>{describeCompanyStep(step, t)}</li>)}</ul>
      {t('Approve to make these changes. Deny to keep the organization as it is; Armada will not ask again.')}
    </>
  );
}
