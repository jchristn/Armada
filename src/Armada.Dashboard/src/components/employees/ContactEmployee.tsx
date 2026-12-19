import { useState } from 'react';
import { Link, useNavigate } from 'react-router-dom';
import type { Employee } from 'armada-ai-client/types/models';
import { useLocale } from '../../context/LocaleContext';
import { useNotifications } from '../../context/NotificationContext';
import { executivePath } from '../../lib/askNavigation';
import { feedbackHref, messageThreadHref, REACH_TEXT } from '../../lib/feedback';
import LeaveMessageDialog from './LeaveMessageDialog';
import '../feedback/Feedback.css';

interface ContactEmployeeProps {
  employee: Employee;
  /** Opens a conversation with an employee that has no office of its own. */
  onTalk: () => void;
  starting: boolean;
  /** A frozen employee takes no message. */
  frozen: boolean;
}

/** The two ways to reach an employee, each with when it is read: a conversation now, or a message at its next run. */
export default function ContactEmployee({ employee, onTalk, starting, frozen }: ContactEmployeeProps) {
  const { t } = useLocale();
  const navigate = useNavigate();
  const { pushToast } = useNotifications();
  const [writing, setWriting] = useState(false);
  return (
    <>
    <section className="contact-employee" aria-label={t('Reach {{name}}', { name: employee.name })}>
      <div>
        {employee.hasOffice
          ? <Link className="btn btn-sm btn-primary" to={executivePath(employee.id)} title={t('Open the conversations with this executive.')}>{t('Talk')}</Link>
          : <button type="button" className="btn btn-sm btn-primary" onClick={onTalk} disabled={starting} title={t('Start a conversation with this employee. It answers with its own tools, and its manager sees it.')}>{t('Talk')}</button>}
        <p>{frozen ? t('It is frozen, so it answers when the freeze is released.') : t(REACH_TEXT.talk)}</p>
      </div>
      <div>
        <button type="button" className="btn btn-sm" onClick={() => setWriting(true)} disabled={frozen} aria-describedby="contact-message-note">{t('Leave a message')}</button>
        <p id="contact-message-note">{frozen ? t('It is frozen, so it takes no message now.') : t(REACH_TEXT.message)} <Link to={feedbackHref('messages', employee.id)}>{t('See its messages')}</Link></p>
      </div>
    </section>
    {writing && <LeaveMessageDialog employee={employee} onClose={() => setWriting(false)} onSent={(message) => { setWriting(false); pushToast('success', t('The message waits for {{name}}.', { name: employee.name })); navigate(messageThreadHref(message.messageThreadId)); }} />}
    </>
  );
}
