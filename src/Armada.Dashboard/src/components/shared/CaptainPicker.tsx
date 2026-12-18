import type { Captain } from 'armada-ai-client/types/models';
import { useLocale } from '../../context/LocaleContext';
import { loginBlocksCaptains, loginIdentity, LOGIN_STATUS_TEXT } from '../../lib/runtimeLogins';

interface CaptainPickerProps {
  captains: Captain[];
  value: string | null | undefined;
  onChange: (captainId: string | null) => void;
  /** Label for the empty option that leaves the choice on normal routing. */
  autoLabel?: string;
  disabled?: boolean;
  id?: string;
  ariaLabel?: string;
  className?: string;
  /** When true, append each captain's state (Idle, Working, ...) to its option. */
  showState?: boolean;
  /** Options for which this returns true are rendered disabled (for example captains that are not idle). */
  isOptionDisabled?: (captain: Captain) => boolean;
  /** Extra attributes for validation wiring. */
  invalid?: boolean;
  describedBy?: string;
  /** Hover text (already localized); defaults to a generic explanation of the choice. */
  title?: string;
}

/**
 * The login part of a captain option (1.6.0): " \u00b7 personal@example.com", with the status in brackets when the
 * login keeps the captain from running. Host default captains add nothing, as before 1.6.0.
 */
export function captainLoginSuffix(captain: Pick<Captain, 'login' | 'loginId'>, t: (text: string) => string): string {
  if (!captain.login) return '';
  const blocked = loginBlocksCaptains(captain.login);
  const status = captain.login.active === false ? t('Inactive') : t(LOGIN_STATUS_TEXT[captain.login.status] ?? captain.login.status);
  return ` \u00b7 ${loginIdentity(captain.login)}${blocked ? ` [${status}]` : ''}`;
}

/**
 * Dropdown for choosing a preferred captain. Shows each captain's name, tier, and runtime so the operator can
 * pick by capability (and, with 1.6.0 logins, the account each runs as), and offers an explicit "auto" option that leaves the step on normal employee/tier
 * routing. All labels are localized; the picker is a plain select so it stays keyboard-accessible.
 */
export default function CaptainPicker({ captains, value, onChange, autoLabel, disabled, id, ariaLabel, className, showState, isOptionDisabled, invalid, describedBy, title }: CaptainPickerProps) {
  const { t } = useLocale();

  return (
    <select
      id={id}
      className={`captain-picker${className ? ` ${className}` : ''}`}
      value={value ?? ''}
      disabled={disabled}
      aria-label={ariaLabel ?? t('Preferred captain')}
      aria-invalid={invalid || undefined}
      aria-describedby={describedBy}
      title={title ?? t('Pick a specific captain (name, tier and runtime shown) for this work, or keep the first option to let Armada choose one by employee and tier.')}
      onChange={(event) => onChange(event.target.value ? event.target.value : null)}
    >
      <option value="">{autoLabel ?? t('Auto (default routing)')}</option>
      {captains.map((captain) => (
        <option key={captain.id} value={captain.id} disabled={captain.active === false || (isOptionDisabled ? isOptionDisabled(captain) : false)}>
          {captain.name}
          {captain.tier ? ` - ${t(captain.tier)}` : ''}
          {captain.runtime ? ` (${captain.runtime})` : ''}
          {showState && captain.state ? ` - ${t(captain.state)}` : ''}
          {captainLoginSuffix(captain, t)}
        </option>
      ))}
    </select>
  );
}
