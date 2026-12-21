import { describe, expect, it } from 'vitest';
import type { HostToolchain, PackageRegistry, ReleaseApprovalLine, ReleasePreview, Secret } from 'armada-ai-client/types/models';
import { channelScope } from './publishing';
import { keyBadge, permanenceLines, probeText, registryBody, registryDraft, registryDraftError, withKind, withPackageName } from './registries';
import { alternativeText, approvalParts, approvalRegistryIds, canWithdraw, commandLabel, missingTools, packagePageUrl, readyChecklist, releaseActions, stageStandings, versionError } from './releases';
import { grantScopeText, grantWarnings, secretGrantDraft, secretGrantDraftError, secretGrantRequest, suggestedVariable, templateValues } from './secretGrants';
import { cannotShowReason, dateField, secretChange, secretDraft, secretDraftError, secretHref, secretRequest, takesValue } from './secrets';

const t = (text: string, params?: Record<string, string | number | null | undefined>) => text.replace(/\{\{(\w+)\}\}/g, (_, name: string) => String(params?.[name] ?? ''));
const registry = { id: 'reg_1', name: 'nuget', kind: 'NuGet', url: 'https://api.nuget.org/v3/index.json', secretId: 'sec_1', enabled: true, brokered: false, keyState: 'Good', packages: [{ vesselId: 'vsl_1', package: 'Acme.Widgets', artifactPattern: '*.nupkg' }] } as unknown as PackageRegistry;
const line = (kind: ReleaseApprovalLine['kind'], label: string, extra: Partial<ReleaseApprovalLine> = {}): ReleaseApprovalLine => ({ approvalId: 'rap_1', ordinal: 0, kind, label, ...extra });

describe('secrets', () => {
  it('asks for a value only when Armada keeps it, and never puts the value into the request it builds', () => {
    const draft = secretDraft(null, { name: 'npm', expires: '2031-02-03' });
    expect(takesValue(draft)).toBe(true);
    expect(secretDraftError(draft, 7)).toMatch(/at least 8/);
    expect(secretDraftError(draft, 8)).toBeNull();
    expect(secretRequest(draft)).not.toHaveProperty('value');
    expect(dateField(secretRequest(draft).expiresUtc)).toBe('2031-02-03');
    const held = { ...draft, harborId: 'hbr_1' };
    expect(takesValue(held)).toBe(false);
    expect(secretDraftError(held, 0)).toBeNull();
    const reference = { ...draft, provider: 'OnePassword' as const };
    expect(secretDraftError(reference, 0)).toMatch(/which secret/);
    expect(secretRequest({ ...reference, referenceKey: ' op://a/b/c ' })).toMatchObject({ provider: 'OnePassword', referenceKey: 'op://a/b/c' });
  });

  it('changes an expiry only when the person did', () => {
    const stored = { name: 'npm', description: null, expiresUtc: '2031-02-03T10:00:00.000Z' } as Secret;
    const draft = secretDraft(stored);
    expect(secretChange(draft, stored)).toEqual({ name: 'npm', description: '' });
    expect(secretChange({ ...draft, expires: '' }, stored)).toMatchObject({ removeExpiry: true });
    expect(cannotShowReason({ location: 'Harbor', hasValue: true })).toMatch(/that Harbor/);
    expect(cannotShowReason({ location: 'Admiral', hasValue: true })).toBeNull();
    expect(secretHref('sec_1')).toBe('/server?tab=security&part=vault&secret=sec_1');
  });
});

describe('secret grants', () => {
  it('starts with no vessel, and a registry key needs its registries', () => {
    const draft = secretGrantDraft({ secretId: 'sec_1', employeeId: 'emp_1', variableName: 'NPM_TOKEN' });
    expect(secretGrantDraftError(draft, { kind: 'RegistryKey' })).toMatch(/vessels/);
    expect(secretGrantDraftError({ ...draft, vesselIds: ['vsl_1'] }, { kind: 'RegistryKey' })).toMatch(/registries/);
    expect(secretGrantDraftError({ ...draft, vesselIds: ['vsl_1'], registryIds: ['reg_1'] }, { kind: 'RegistryKey' })).toBeNull();
  });

  it('sends only what fits who receives it', () => {
    const draft = secretGrantDraft({ secretId: 'sec_1', employeeId: 'emp_1', anyVessel: true, registryIds: ['reg_1'], duties: ['Release'], variableName: 'X', harborId: 'hbr_1', delegable: true, workflowProfileId: 'wfp_1' });
    expect(secretGrantRequest(draft)).toEqual({ secret: 'sec_1', employee: 'emp_1', delegable: true, deliveryMode: 'EnvironmentVariable', variableName: 'X', harborId: 'hbr_1', scopes: [{ kind: 'Vessel', value: '*' }, { kind: 'Registry', value: 'reg_1' }, { kind: 'Duty', value: 'Release' }] });
    expect(secretGrantRequest({ ...draft, deliveryMode: 'Brokered' })).not.toHaveProperty('variableName');
    expect(secretGrantRequest({ ...draft, grantee: 'WorkflowProfile' })).toEqual({ secret: 'sec_1', workflowProfileId: 'wfp_1', deliveryMode: 'EnvironmentVariable', variableName: 'X', harborId: 'hbr_1', scopes: [{ kind: 'Vessel', value: '*' }] });
  });

  it('says where a grant reaches and words the warnings of the server', () => {
    expect(grantScopeText(t, [{ kind: 'Vessel', value: 'vsl_1' }, { kind: 'Registry', value: 'reg_1' }], (scope) => (scope.value === 'reg_1' ? 'nuget' : 'api'), (duty) => duty)).toBe('api; publishing to nuget');
    const key = 'On {{host}} these captains: {{captains}}.';
    expect(templateValues(key, 'On Harbor x these captains: a, b.')).toEqual({ host: 'Harbor x', captains: 'a, b' });
    expect(templateValues(key, 'Something else.')).toBeNull();
    expect(grantWarnings((text) => (text === key ? 'Auf {{host}}: {{captains}}.' : text), { warnings: ['On Harbor x these captains: a, b.', 'Other'], warningKeys: [key] })).toEqual(['Auf Harbor x: a, b.', 'Other']);
    expect(suggestedVariable('npm-token.main')).toBe('NPM_TOKEN_MAIN');
  });
});

describe('registries', () => {
  it('follows the kind with an address nobody changed, and keeps what the form does not show', () => {
    const draft = registryDraft();
    expect(withKind(draft, 'PyPi')).toMatchObject({ url: 'https://pypi.org/simple/', publishUrl: 'https://upload.pypi.org/legacy/' });
    expect(withKind({ ...draft, url: 'https://feed.example.com' }, 'Npm').url).toBe('https://feed.example.com');
    expect(registryDraftError({ ...draft, name: 'x', packages: [{ ...registry.packages[0], package: '' }] })).toMatch(/Each package/);
    const body = registryBody(registryDraft({ ...registry, keyPageUrl: 'https://keys.example.com' }), { ...registry, keyPageUrl: 'https://keys.example.com' });
    expect(body).toMatchObject({ keyPageUrl: 'https://keys.example.com', secretId: 'sec_1' });
    expect(body.key).toBeUndefined();
  });

  it('says what cannot be undone once for each kind, and about the tag without a registry', () => {
    expect(permanenceLines([registry, registry, { kind: 'Oci' }]).map((entry) => entry.name)).toEqual(['NuGet', 'Container registry']);
    expect(permanenceLines([])[0].text).toMatch(/pushed tag/);
    expect(keyBadge({ ...registry, key: { state: 'Suspect', window: 'Fine' } as PackageRegistry['key'] }).text).toBe('Refused by the registry');
    expect(probeText(t, { state: 'Absent', package: 'a', version: '1', packageExists: false, removedForever: false })).toMatch(/take the name for good/);
  });
});

describe('releases', () => {
  it('shows where a release stands, and leaves out what a dry run never reaches', () => {
    expect(stageStandings({ stage: 'Verify', state: 'Failed', dryRun: false }).map((entry) => entry.standing)).toEqual(['done', 'done', 'done', 'stopped', 'later', 'later', 'later', 'later']);
    expect(stageStandings({ stage: 'Prepare', state: 'Completed', dryRun: false }).map((entry) => entry.standing).slice(0, 3)).toEqual(['done', 'skipped', 'skipped']);
    expect(stageStandings({ stage: 'Verify', state: 'Running', dryRun: true }).map((entry) => entry.standing).slice(3)).toEqual(['now', 'later', 'skipped', 'skipped', 'skipped']);
    expect(releaseActions({ stage: 'ApproveVersion', state: 'WaitingForPerson', dryRun: false })).toEqual({ retry: false, accept: false, cancel: true });
    expect(releaseActions({ stage: 'Publish', state: 'WaitingForPerson', dryRun: false })).toEqual({ retry: true, accept: true, cancel: true });
    expect(canWithdraw({ state: 'Cancelled', dryRun: false }, [{ state: 'Confirmed' }])).toBe(true);
    expect(canWithdraw({ state: 'Running', dryRun: false }, [{ state: 'Confirmed' }])).toBe(false);
  });

  it('reads a card', () => {
    const approval = { lines: [line('Alternative', '1.4.0', { reference: 'Minor' }), line('Breaking', 'x'), line('Package', 'Acme.Widgets', { reference: 'reg_1' }), line('Note', 'More changes', { detail: '12 more changes are not listed here.' })] };
    expect(approvalParts(approval)).toMatchObject({ unlisted: 12, breaking: [{ label: 'x' }] });
    expect(approvalRegistryIds(approval)).toEqual(['reg_1']);
    expect(alternativeText(t, { reference: 'Minor' }, '0.3.0')).toMatch(/Before 1\.0\.0/);
    expect(versionError('1.4.0')).toBeNull();
    expect(versionError('2.0.0-rc.1')).toBeNull();
    expect(versionError('next')).not.toBeNull();
    expect(commandLabel(t, 'Publish Acme.Widgets (Armada pushes it)')).toBe('Publish Acme.Widgets (Armada pushes it)');
    expect(packagePageUrl(registry, 'Acme.Widgets', '1.4.0')).toBe('https://www.nuget.org/packages/Acme.Widgets/1.4.0');
    expect(packagePageUrl({ kind: 'Npm', url: 'http://127.0.0.1:4873' }, 'a', '1')).toBeNull();
  });

  it('links each unmet line of the checklist to the screen that fixes it', () => {
    const preview = {
      vesselId: 'vsl_1', employeeId: 'emp_1', commands: [], conditions: [
        { condition: 'SeparateEmployees', registryId: 'reg_1', holds: true, message: '' }, { condition: 'PublishAuthority', registryId: 'reg_1', holds: false, message: 'no' },
        { condition: 'RegistryUsable', registryId: 'reg_1', holds: true, message: '' }, { condition: 'RegistryGrant', registryId: 'reg_1', holds: false, message: 'no' },
      ],
    } as unknown as ReleasePreview;
    const toolchains = [{ hostId: 'admiral', tool: 'dotnet', available: false }] as HostToolchain[];
    const lines = readyChecklist({ preview, registries: [registry], settings: { locations: [] }, toolchains, publisher: 'Agent' });
    expect(lines.filter((entry) => entry.met !== true).every((entry) => entry.fix)).toBe(true);
    expect(lines.find((entry) => entry.key === 'authority')?.fix?.href).toBe('/employees/emp_1?tab=authority&give=Publish&registry=reg_1');
    expect(lines.find((entry) => entry.key === 'secret')?.fix?.href).toBe('/server?tab=security&part=vault&give=1&secret=sec_1&employee=emp_1&registry=reg_1&vessel=vsl_1');
    expect(lines.find((entry) => entry.key === 'host')).toMatchObject({ met: false, params: { tools: 'dotnet' } });
    expect(missingTools([registry], [])).toEqual([]);
    const workflow = readyChecklist({ preview: { ...preview, conditions: [] }, registries: [registry], settings: null, toolchains, publisher: 'WorkflowOnTag' });
    expect(workflow.every((entry) => entry.met)).toBe(true);
  });

  it('names a place on GitHub, from an address too', () => {
    expect(channelScope('https://github.com/acme/widgets.git', 'issues')).toBe('github:acme/widgets/issues');
    expect(channelScope('acme', '')).toBeNull();
  });

  it('names the built files of a package after it until somebody writes them', () => {
    expect(withPackageName('NuGet', { package: 'A', artifactPattern: 'A.*.nupkg' }, 'Acme.Core')).toEqual({ package: 'Acme.Core', artifactPattern: 'Acme.Core.*.nupkg' });
    expect(withPackageName('Npm', { package: '', artifactPattern: '' }, '@acme/core').artifactPattern).toBe('acme-core-*.tgz');
    expect(withPackageName('NuGet', { package: 'A', artifactPattern: 'out/*.nupkg' }, 'B').artifactPattern).toBe('out/*.nupkg');
  });
});
