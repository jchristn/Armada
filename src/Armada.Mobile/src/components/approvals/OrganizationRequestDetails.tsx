import { useEffect, useState } from 'react';
import { Linking, StyleSheet, View } from 'react-native';
import { getEmployeeTemplate, getHireRequest, previewRetune } from 'armada-ai-client';
import type { HireRequest, Proposal, RetunePreview } from 'armada-ai-client/types/models';
import { permissionName } from '@dashboard/lib/approvals';
import { DESKTOP_EDIT_PATH, hireOf, orderedChanges, organizationRequestKind, retuneOf } from '../../approvals/organizationRequests';
import { useNames } from '../../approvals/names';
import { useAuth } from '../../auth/AuthContext';
import { useLocale } from '../../i18n/LocaleContext';
import { dutyNames } from '../../lib/duties';
import { useLoad } from '../../resource/useLoad';
import { fieldText } from '../../screens/organization/definitionDiff';
import { ChangedText } from '../resource/ChangedText';
import { dashboardUrlFor } from '../../navigation/dashboardUrl';
import { spacing } from '../../theme/typography';
import { AppText } from '../ui/AppText';
import { Button } from '../ui/Button';
import { Disclosure } from '../ui/Disclosure';

function Line({ label, text, testID }: { label: string; text: string | null | undefined; testID?: string }) {
  if (!text) return null;
  return (
    <View testID={testID}>
      <AppText variant="caption" muted>{label}</AppText>
      <AppText>{text}</AppText>
    </View>
  );
}

/** The hire a hire request asks for: who would be hired, under whom, doing what, and the authority asked for it. */
function HireDetails({ proposal }: { proposal: Proposal }) {
  const { t } = useLocale();
  const [hire, setHire] = useState<HireRequest | null>(() => hireOf(proposal.argumentsText));
  useEffect(() => {
    let active = true;
    getHireRequest(proposal.id).then((record) => { if (active && record?.hire) setHire(record.hire); }).catch(() => { /* the arguments say the same */ });
    return () => { active = false; };
  }, [proposal.id]);
  const names = useNames([hire?.parentEmployeeId]);
  const templateId = hire?.templateId ?? '';
  const template = useLoad(() => getEmployeeTemplate(templateId), [templateId], { enabled: !!templateId });
  if (!hire) return null;
  const manager = hire.parentEmployeeId ? names[hire.parentEmployeeId] ?? hire.parentEmployeeId : t('The employee that asks');
  return (
    <View style={styles.block} testID={`hire-request-${proposal.id}`}>
      <Line label={t('Who would be hired')} text={[hire.name, hire.title].filter(Boolean).join(', ')} />
      <Line label={t('Reports to')} text={manager} />
      <Line label={t('Duties')} text={hire.duties?.length ? dutyNames(hire.duties, t) : null} />
      <Line label={t('From template')} text={template.data?.title ?? hire.templateId} />
      <Line label={t('Authority asked for')} text={(hire.authority ?? []).map((item) => permissionName(t, item.kind)).join(', ') || null} />
      {hire.instructions ? (
        <Disclosure title={t('Instructions')} testID={`hire-request-instructions-${proposal.id}`}>
          <AppText selectable>{hire.instructions}</AppText>
        </Disclosure>
      ) : null}
    </View>
  );
}

/** The change a retune request asks for: whom it changes, the diff, and the findings it cites with whether each recurred. */
function RetuneDetails({ proposal }: { proposal: Proposal }) {
  const { t } = useLocale();
  const asked = retuneOf(proposal.argumentsText);
  const [preview, setPreview] = useState<RetunePreview | null>(null);
  const [failed, setFailed] = useState(false);
  const names = useNames([asked?.employeeId]);
  const employeeId = asked?.employeeId ?? '';
  const args = proposal.argumentsText;
  useEffect(() => {
    const request = retuneOf(args);
    if (!request) return undefined;
    let active = true;
    previewRetune(request.employeeId, request.request)
      .then((found) => { if (active) setPreview(found ?? null); })
      .catch(() => { if (active) setFailed(true); });
    return () => { active = false; };
  }, [args]);
  if (!asked) return null;
  const who = preview?.employeeName ?? names[employeeId] ?? employeeId;
  return (
    <View style={styles.block} testID={`retune-request-${proposal.id}`}>
      <Line label={t('Employee to change')} text={who} />
      <Line label={t('Why')} text={asked.request.reason} />
      {preview ? (
        <>
          {preview.changes.length > 0 ? (
            <View style={styles.block} testID={`retune-request-diff-${proposal.id}`}>
              <AppText variant="caption" muted>{t('What would change')}</AppText>
              {orderedChanges(preview.changes).map((change) => (
                <ChangedText key={change.field} label={t(fieldText(change))} before={change.before} after={change.after} />
              ))}
            </View>
          ) : null}
          {preview.evidence.length > 0 ? (
            <View style={styles.block} testID={`retune-request-evidence-${proposal.id}`}>
              <AppText variant="caption" muted>{t('Findings it cites')}</AppText>
              {preview.evidence.map((check) => (
                <AppText key={check.id}>
                  {`${check.kind} ${check.id}: ${!check.found ? t('not found') : check.recurred ? t('has happened again since') : t('has not happened again since')}`}
                </AppText>
              ))}
            </View>
          ) : null}
        </>
      ) : failed ? (
        <AppText variant="caption" muted>{t('The change could not be shown here. The exact arguments are below.')}</AppText>
      ) : (
        <AppText variant="caption" muted>{t('Loading...')}</AppText>
      )}
    </View>
  );
}

/**
 * What a hire request or a retune request asks for, inside its card in Needs You, and the way to change it before it is
 * approved: editing a request is a dashboard act, so the phone opens Needs You there. Nothing for other proposals.
 */
export function OrganizationRequestDetails({ proposal }: { proposal: Proposal }) {
  const { t } = useLocale();
  const { activeProfile } = useAuth();
  const kind = organizationRequestKind(proposal.toolName);
  if (!kind) return null;
  return (
    <View style={styles.block}>
      {kind === 'hire' ? <HireDetails proposal={proposal} /> : <RetuneDetails proposal={proposal} />}
      {activeProfile ? (
        <Button
          label={t('Open on desktop to edit')}
          variant="ghost"
          icon="desktop-outline"
          onPress={() => void Linking.openURL(dashboardUrlFor(activeProfile.url, DESKTOP_EDIT_PATH))}
          accessibilityHint={t('Opens Needs You on the dashboard, where the request can be changed before you approve it.')}
          testID={`organization-request-desktop-${proposal.id}`}
        />
      ) : null}
    </View>
  );
}

const styles = StyleSheet.create({
  block: { gap: spacing.xs },
});
