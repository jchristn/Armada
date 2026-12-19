import { useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import { explainAssignment } from 'armada-ai-client';
import type { MissionAssignmentExplanation } from 'armada-ai-client/types/models';
import { useLocale } from '../../context/LocaleContext';
import { assignedCaptain, CHOOSER_TEXT } from '../../lib/sliceFitWords';
import EmployeeRef from '../employees/EmployeeRef';
import '../plans/Plans.css';

/** Who does a mission and why: the employee, the captain, who chose it, its record and the captains that were passed over. */
export default function MissionAssignmentCard({ missionId, revision }: { missionId: string; revision?: string }) {
  const { t } = useLocale();
  const [answer, setAnswer] = useState<MissionAssignmentExplanation | null>(null);
  useEffect(() => {
    let active = true;
    explainAssignment(missionId).then((read) => { if (active) setAnswer(read); }).catch(() => { if (active) setAnswer(null); });
    return () => { active = false; };
  }, [missionId, revision]);

  // Nothing is decided yet, so there is nothing to explain; the card about captain selection says what it waits for.
  if (!answer || (!answer.employeeId && !answer.captainId)) return null;
  const record = answer.trackRecord.filter((entry) => entry.verified > 0);
  return (
    <section className="card plan-card" aria-labelledby="mission-assignment">
      <h3 id="mission-assignment">{t('Who does it, and why')}</h3>
      <div className="assignment-why">
        <p><EmployeeRef name={answer.employeeName} id={answer.employeeId} duty={answer.duty} empty={t('No employee')} /> <span>{answer.employeeReason}</span></p>
        <p>{answer.captainId ? <Link to={`/captains/${encodeURIComponent(answer.captainId)}`}>{assignedCaptain(answer, t)}</Link> : assignedCaptain(answer, t)}{answer.captainId && <>. {t(CHOOSER_TEXT[answer.chooser] ?? CHOOSER_TEXT.Default)}.</>}</p>
        {answer.tierUpCount > 0 && <p>{t('{count, plural, one {It moved to a stronger captain once.} other {It moved to a stronger captain # times.}}', { count: answer.tierUpCount })}</p>}
        {record.length > 0 && <p>{t('Right the first time: {{first}} of {{verified}} finished pieces of such work.', { first: record[0].firstPass, verified: record[0].verified })}</p>}
      </div>
      {answer.passedOver.length > 0 && (
        <details>
          <summary>{t('{count, plural, one {# captain was passed over} other {# captains were passed over}}', { count: answer.passedOver.length })}</summary>
          <ul className="plan-findings">{answer.passedOver.map((candidate) => <li key={candidate.captainId}><strong>{candidate.captainName ?? candidate.captainId}</strong>: {candidate.reason}</li>)}</ul>
        </details>
      )}
    </section>
  );
}
