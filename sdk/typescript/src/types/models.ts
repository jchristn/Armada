import type { BlackBoxConflictingMission, BlackBoxFinding, BlackBoxProposedChange, BlackBoxRecoveryPath, BriefLintFinding, MissionOverlapWarning, RoutingAdvice } from './blackbox.ts';
export interface RunApprovalOptions {
  approveAll: boolean;
  timeoutSeconds: number;
  timeoutDecision: 'Deny' | 'Approve';
}

export interface TenantMetadata {
  id: string;
  name: string;
  active: boolean;
  isProtected: boolean;
  createdUtc: string;
  lastUpdateUtc: string;
}

/** Body of POST /api/v1/tenants: the tenant plus an optional password for its seeded admin. */
export interface TenantCreateRequest {
  name: string;
  active?: boolean;
  /** Password for the seeded admin@armada account; omit to have the server generate one. */
  adminPassword?: string;
}

/**
 * Response of POST /api/v1/tenants. `adminPassword` is the generated password of the seeded tenant admin, returned
 * only in this response (null when the creator supplied one). Show it once; never store it.
 */
export interface TenantCreateResult extends TenantMetadata {
  adminEmail: string | null;
  adminPassword: string | null;
}

/**
 * Ownership scope for Category B configuration entities. Tenant-wide objects are visible to everyone
 * in the tenant but editable only by tenant/global admins; user-specific objects are owned by a user.
 * Workflow profiles and project profiles carry this as `ownershipScope` (their `scope` field is the
 * application scope: Global/Fleet/Vessel).
 */
export type ScopeEnum = 'TenantWide' | 'UserSpecific';

export interface UserMaster {
  id: string;
  tenantId: string;
  email: string;
  firstName: string | null;
  lastName: string | null;
  isAdmin: boolean;
  isTenantAdmin: boolean;
  isProtected: boolean;
  active: boolean;
  /** The person's language (a catalog locale code); null until their first sign-in, which employees read as English. */
  locale?: string | null;
  createdUtc: string;
  lastUpdateUtc: string;
}

export interface UserUpsertRequest {
  tenantId?: string;
  email: string;
  password?: string;
  /** The caller's current password; required by the server only when changing your own password. */
  currentPassword?: string;
  passwordSha256?: string;
  firstName?: string | null;
  lastName?: string | null;
  isAdmin?: boolean;
  isTenantAdmin?: boolean;
  active?: boolean;
  /** Language; omitted keeps the stored one, an empty string clears it. */
  locale?: string | null;
}

export interface Credential {
  id: string;
  tenantId: string;
  userId: string;
  name: string | null;
  /** What the credential may do. The route that creates it decides. */
  kind: CredentialKind;
  /** The Harbor of a Harbor credential (hbr_), else null. */
  scope: string | null;
  /** When it stops working; null for never. */
  expiresUtc: string | null;
  /** For a session, the client that signed in. */
  client: CredentialClient | null;
  /** The value, only in the answer that creates or replaces the credential. */
  bearerToken: string | null;
  /** A 1.x release issued the value, so copies of a 1.x database hold it in the clear. */
  issuedBeforeUpgrade: boolean;
  isProtected: boolean;
  active: boolean;
  lastUsedUtc: string | null;
  createdUtc: string;
  lastUpdateUtc: string;
}

export type CredentialKind = 'Session' | 'Personal' | 'Harness' | 'Harbor' | 'Provisioning';

/** The client a session was opened by. */
export type CredentialClient = 'Unknown' | 'Dashboard' | 'Cli' | 'Tui' | 'Harbor' | 'Mobile' | 'VSCode';

/** Body of the routes that create a token or an enrollment code. */
export interface CredentialIssueRequest {
  /** Administrators may name the owner; everybody else creates for themselves. */
  tenantId?: string;
  userId?: string;
  name?: string | null;
  /** The Harbor a Harbor credential, or the code that yields one, is for. */
  harborId?: string | null;
  expiresUtc?: string | null;
}

/** A code that is traded once for a credential. `code` is only in the answer that creates it. */
export interface OneTimeCode {
  id: string;
  tenantId: string;
  userId: string;
  kind: 'SignIn' | 'Enrollment';
  credentialKind: CredentialKind;
  scope: string | null;
  name: string | null;
  code: string | null;
  createdByUserId: string | null;
  expiresUtc: string | null;
  usedUtc: string | null;
  createdUtc: string;
}

/** What replacing the tokens of a 1.x release did. */
export interface CredentialRotation {
  rotated: Credential[];
  remaining: number;
}

/** The value of a token, shown again. Show it, never store it. */
export interface RevealedCredential {
  revealId: string;
  credentialId: string;
  bearerToken: string;
}

/** The record of one reveal. */
export interface Reveal {
  id: string;
  tenantId: string;
  revealedByUserId: string;
  subjectKind: string;
  subjectId: string;
  ownerUserId: string | null;
  reason: string;
  client: string | null;
  address: string | null;
  createdUtc: string;
  /** The personal token that asked through its reveal scope, or null when a person did. */
  tokenId?: string | null;
  /** The admin who scoped that token to the secret. */
  scopedByUserId?: string | null;
}

/** What a secret in the vault is. */
export type SecretKind = 'Token' | 'Password' | 'SigningKey' | 'WebhookSecret' | 'PeerCredential' | 'RegistryKey' | 'File' | 'KeyPair' | 'Other';

/** Where a mission runs: a git worktree, a plain directory, or nowhere (it answers with text). */
export type WorkspaceKind = 'Dock' | 'Scratch' | 'None';

/** What a Scratch mission's directory starts with and whether it is kept. */
export interface ScratchWorkspaceRequest {
  /** A template directory of the Admiral's `Scratch.TemplatesDirectory`, by name. */
  template?: string | null;
  /** Artifacts copied into it before launch. */
  seedArtifactIds?: string[];
  /** Whether the employee keeps it between missions. */
  persistent?: boolean;
}

/** The directory of work that needs files and no repository. */
export interface ScratchWorkspace {
  id: string;
  tenantId: string;
  userId: string | null;
  kind: 'Mission' | 'Persistent' | 'Ephemeral';
  status: 'Pending' | 'Ready' | 'Cleaned' | 'Failed';
  employeeId: string | null;
  missionId: string | null;
  voyageId: string | null;
  lineageId: string | null;
  /** The Harbor that holds it, or null for the Admiral. */
  harborId: string | null;
  path: string | null;
  template: string | null;
  seedArtifactIds: string[];
  maxBytes: number;
  bytesUsed: number;
  measuredUtc: string | null;
  retentionDays: number;
  expiresUtc: string | null;
  cleanedUtc: string | null;
  note: string | null;
  createdUtc: string;
  lastUpdateUtc: string;
}

export type ArtifactAttachmentKind = 'Mission' | 'Turn' | 'Report' | 'Finding' | 'A2AFilePart';

/** One thing an artifact is attached to. */
export interface ArtifactAttachment {
  artifactId: string;
  kind: ArtifactAttachmentKind;
  targetId: string;
  createdUtc: string;
}

/** A stored file that is not a commit. */
export interface Artifact {
  id: string;
  tenantId: string;
  userId: string | null;
  employeeId: string | null;
  name: string;
  mediaType: string;
  sizeBytes: number;
  sha256: string;
  origin: 'Mission' | 'Turn' | 'A2A' | 'Person';
  runId: string | null;
  missionId: string | null;
  retentionDays: number | null;
  expiresUtc: string | null;
  /** Whether an agent wrote it; its content is then untrusted input. */
  writtenByAgent: boolean;
  /** Present when one artifact is read. */
  attachments?: ArtifactAttachment[] | null;
  createdUtc: string;
}

/** Fields an upload may carry beside the file. */
export interface ArtifactUploadOptions {
  /** Name; the file's own name when omitted. */
  name?: string;
  mediaType?: string;
  missionId?: string;
  attachTo?: ArtifactAttachmentKind;
  attachToId?: string;
  retentionDays?: number;
}

export type TriggerKind = 'Webhook' | 'Event' | 'GitHub' | 'Chat';
export type TriggerTargetKind = 'StandingOrder' | 'Employee' | 'Pipeline' | 'IntakeRule';
export type TriggerIntakeAction = 'CreateObjective' | 'FileMessage' | 'WakeEmployee';
export type TriggerFireOutcome = 'Accepted' | 'BadSignature' | 'Replayed' | 'TooLarge' | 'RateLimited' | 'Disabled' | 'Ignored';
export type TriggerFireResult = 'Waiting' | 'Started' | 'Skipped' | 'Failed' | 'Previewed';
export type TriggerStartKind = 'Wake' | 'Message' | 'Objective' | 'Voyage';

/** A label of a GitHub issue that sets the kind or priority of the objective it becomes. */
export interface TriggerLabelMapping {
  label: string;
  kind?: ObjectiveKind | null;
  priority?: ObjectivePriority | null;
}

// Slack and Microsoft Teams
export type ChatProvider = 'Slack' | 'Teams';
export type ChatDelivery = 'Socket' | 'Https';
export type ChatConnectionState = 'Off' | 'Connecting' | 'Connected' | 'Failed';
export type ChatLinkKind = 'Office' | 'TeamFeed' | 'Lineage' | 'NeedsYou';
export type ChatPosters = 'LinkedPeople' | 'NamedPeople';
export type ChatListen = 'Mentions' | 'Everything';
export type ChatShow = 'Summaries' | 'Full';
export type ChatPostState = 'Waiting' | 'Sending' | 'Sent' | 'Undelivered';

/** A Slack workspace or a Teams bot. Its credentials are never returned. */
export interface ChatConnection {
  id: string;
  tenantId: string;
  name: string;
  provider: ChatProvider;
  /** Teams only: Https, or Socket, a public preview of Microsoft. Slack is always Socket. */
  delivery: ChatDelivery;
  enabled: boolean;
  state: ChatConnectionState;
  /** Why it does not work, and what to do. */
  lastError: string | null;
  lastErrorCode: string | null;
  workspaceId: string | null;
  workspaceName: string | null;
  appId: string | null;
  botUserId: string | null;
  hasCredentials: boolean;
  /** Teams over Https: the path Microsoft calls, after the Admiral's public address. */
  inboundPath: string | null;
  /** Teams: when the client secret runs out, as a person entered it. */
  secretExpiresUtc: string | null;
  /** What the app was not allowed, with what does not work without it. */
  missingPermissions: ChatMissingPermission[];
  connectedUtc: string | null;
  lastEventUtc: string | null;
  createdByUserId: string | null;
  createdUtc: string;
  lastUpdateUtc: string;
}

/** A permission that the app was not given, by the service's name, and what does not work without it. */
export interface ChatMissingPermission {
  permission: string;
  effect: string;
}

/** What the service says about a channel before it is linked. Null: it did not say. */
export interface ChatChannelCheck {
  /** The id, read from the link when one was given. */
  channelId: string;
  /** Whether it can be linked now. */
  ready: boolean;
  exists: boolean | null;
  appIsIn: boolean | null;
  /** Teams tells a bot no name. */
  name: string | null;
  hasOutsidePeople: boolean | null;
  /** The link it has already. */
  linkId: string | null;
  /** linked, not_found, not_in_channel, archived, or a code of the service. */
  code: string | null;
  message: string;
}

/** What creates Armada's app at Slack or Teams. */
export interface ChatAppManifest {
  provider: ChatProvider;
  /** JSON to copy. */
  content: string;
  /** Where it goes; for Slack it opens with the manifest filled in. */
  createUrl: string;
  /** Teams: the address to enter for the bot. */
  messagingEndpoint: string | null;
  /** Teams: the app package (zip) in base64. */
  package: string | null;
  packageFileName: string | null;
  /** What is missing before the service can reach Armada. */
  note: string | null;
}

/** Body of adding or changing a connection. On a change, a field left out is kept. */
export interface ChatConnectionRequest {
  name?: string;
  provider?: ChatProvider;
  delivery?: ChatDelivery;
  enabled?: boolean;
  /** Teams: the Microsoft tenant id. */
  workspaceId?: string;
  /** Teams: the app id. */
  appId?: string;
  /** Slack: the bot token (xoxb-). */
  botToken?: string;
  /** Slack: the app-level token (xapp-). */
  appToken?: string;
  /** Teams: the client secret. */
  clientSecret?: string;
  /** Teams: the day the client secret runs out, so that Armada warns before it. */
  secretExpiresUtc?: string;
}

/** A channel and what it is tied to. */
export interface ChatLink {
  id: string;
  tenantId: string;
  connectionId: string;
  /** The provider's id of the channel, or direct for direct messages to the app. */
  channelId: string;
  channelName: string | null;
  kind: ChatLinkKind;
  employeeId: string | null;
  lineageId: string | null;
  posters: ChatPosters;
  userIds: string[];
  listen: ChatListen;
  show: ChatShow;
  /** People from outside the organization read the channel. */
  hasOutsidePeople: boolean;
  /** What people who are not linked write wakes the employee of an office: as information, never as an order. */
  outsidersMayWake: boolean;
  enabled: boolean;
  createdByUserId: string | null;
  /** NeedsYou link: the kinds of items that linked people may answer with a button. Empty at first. */
  answerKinds: string[];
  createdUtc: string;
  lastUpdateUtc: string;
}

/** The inbox kinds that an admin may open to answers from chat (docs/CHAT.md, Deciding in chat). */
export const CHAT_ANSWER_KINDS = ['cli_permission', 'deployment_approval', 'failed', 'landing_failed', 'proposal', 'review', 'wake_attention'] as const;

/** Body of adding or changing a link. On a change, a field left out is kept; connection, channel and kind do not change. */
export interface ChatLinkRequest {
  connectionId?: string;
  channelId?: string;
  kind?: ChatLinkKind;
  /** Id or name. */
  employee?: string;
  lineageId?: string;
  posters?: ChatPosters;
  userIds?: string[];
  listen?: ChatListen;
  show?: ChatShow;
  hasOutsidePeople?: boolean;
  outsidersMayWake?: boolean;
  enabled?: boolean;
  /** NeedsYou link: some of CHAT_ANSWER_KINDS. An empty list lets nobody answer from chat. */
  answerKinds?: string[];
}

/** A chat account that acts as an Armada user. */
export interface ChatPerson {
  id: string;
  tenantId: string;
  connectionId: string;
  accountId: string;
  accountName: string | null;
  userId: string;
  lastSeenUtc: string | null;
  createdUtc: string;
}

/** A code that links the caller's chat account once, within ten minutes. */
export interface ChatLinkCodeResult {
  code: string;
  expiresUtc: string;
  /** What to write, and where. */
  instruction: string;
}

/** A linked person that a post calls by name. */
export interface ChatMention {
  accountId: string;
  name: string;
}

/** A Needs You item as it stands in a channel. */
export interface ChatCard {
  itemId: string;
  kind: string;
  title: string;
  detail: string | null;
  facts: string[];
  options: ChatCardOption[];
  url: string | null;
  /** What became of the item, once nothing is left to answer. */
  outcome: string | null;
  seenUtc: string | null;
  answeringUtc: string | null;
  viewerUserId: string | null;
  /** A short hash of what the item asks that the card does not show, such as a proposal's arguments. */
  basis?: string | null;
}

/** A button of a card. */
export interface ChatCardOption {
  name: string;
  label: string;
}

/** What Armada posted, or could not. */
export interface ChatPost {
  id: string;
  tenantId: string;
  connectionId: string;
  linkId: string | null;
  channelId: string;
  threadId: string | null;
  sourceKey: string | null;
  text: string;
  /** The people it calls by name, before its text. */
  mentions: ChatMention[];
  /** The post (`cho_`) that opens its thread, when that was not sent yet. */
  threadPostId: string | null;
  /** The message thread (`mth_`) between employees that began here. */
  messageThreadId: string | null;
  /** The Needs You item it shows as a card. */
  itemId: string | null;
  card: ChatCard | null;
  cardVersion: number;
  /** Whether the item of the card still waits. */
  cardOpen: boolean;
  updateDueUtc: string | null;
  employeeId: string | null;
  authorName: string | null;
  lineageId: string | null;
  conversationId: string | null;
  state: ChatPostState;
  attempts: number;
  nextAttemptUtc: string;
  providerMessageId: string | null;
  errorCode: string | null;
  error: string | null;
  createdUtc: string;
  sentUtc: string | null;
}

/** What starts work when a webhook, an Armada event, GitHub or a chat channel delivers something. Never carries its secret. */
export interface Trigger {
  id: string;
  tenantId: string;
  name: string;
  kind: TriggerKind;
  enabled: boolean;
  targetKind: TriggerTargetKind;
  employeeId: string;
  standingOrderId: string | null;
  /** The pipeline of a Pipeline target; null when it names an employee or a duty instead. */
  pipelineId: string | null;
  /** Who does the dispatched work of a Pipeline target. employeeId is the employee the trigger acts as. */
  workEmployeeId?: string | null;
  /** The duty of the dispatched work; with no workEmployeeId, whoever holds it does the work. */
  workDuty?: Duty | null;
  vesselId: string | null;
  intakeAction: TriggerIntakeAction | null;
  /** The part of the employee's authority the work it starts may use. */
  authorityKinds: AuthorityKind[];
  eventTypes: string[];
  /** A vessel (Event), a repository (GitHub), or words with commas between them (Chat). */
  filter: string | null;
  /** The linked channel of a Chat trigger. */
  chatLinkId: string | null;
  /** The one sender of a Chat trigger: a person of Armada, or an account at the chat service. */
  chatSender: string | null;
  labelMappings: TriggerLabelMapping[];
  secretId: string | null;
  hasSigningSecret: boolean;
  ratePerMinute: number;
  /** Where a sender posts, for a Webhook or GitHub trigger. */
  webhookPath: string | null;
  createdByUserId: string | null;
  updatedByUserId: string | null;
  lastFiredUtc: string | null;
  lastOutcome: TriggerFireOutcome | null;
  createdUtc: string;
  lastUpdateUtc: string;
}

/** Body of creating or changing a trigger. On a change, a field left out is kept. */
export interface TriggerWriteRequest {
  name?: string;
  kind?: TriggerKind;
  enabled?: boolean;
  targetKind?: TriggerTargetKind;
  /** Employee id or name. */
  employee?: string;
  standingOrderId?: string;
  pipeline?: string;
  /** Who does the dispatched work, by id or name, instead of a pipeline. Empty clears it and the duty. */
  workEmployee?: string;
  /** The duty of the dispatched work, instead of a pipeline. */
  workDuty?: Duty;
  vesselId?: string;
  intakeAction?: TriggerIntakeAction;
  authorityKinds?: AuthorityKind[];
  eventTypes?: string[];
  filter?: string;
  /** Id or name of the linked channel. */
  chatLinkId?: string;
  chatSender?: string;
  labelMappings?: TriggerLabelMapping[];
  ratePerMinute?: number;
  rotateSecret?: boolean;
}

/** A trigger as written, with its signing secret the one time it is shown (create and rotate). */
export interface TriggerWriteResult {
  trigger: Trigger;
  signingSecret: string | null;
}

/** One delivery a trigger received, and what it started. A list carries no payload. */
export interface TriggerFire {
  id: string;
  tenantId: string;
  triggerId: string;
  kind: TriggerKind;
  outcome: TriggerFireOutcome;
  result: TriggerFireResult | null;
  resultMessage: string | null;
  startedKind: TriggerStartKind | null;
  startedId: string | null;
  batchFireId: string | null;
  isTest: boolean;
  deliveryId: string | null;
  eventName: string | null;
  action: string | null;
  sourceId: string | null;
  /** Outside text, wrapped as untrusted. */
  summary: string | null;
  payloadBytes: number;
  payload?: string | null;
  lineageId: string | null;
  createdUtc: string;
  deliveredUtc: string | null;
}

/** What a sample payload would start; with fire, the fire it made. */
export interface TriggerTestResult {
  triggerId: string;
  outcome: TriggerFireOutcome;
  wouldStart: TriggerStartKind | null;
  employeeId: string | null;
  employeeName: string | null;
  /** The employee that would do the dispatched work, when the trigger names one or a duty. */
  workEmployeeName?: string | null;
  authorityKinds: AuthorityKind[];
  objectiveSourceId: string | null;
  objectiveTitle: string | null;
  objectiveKind: ObjectiveKind | null;
  objectivePriority: ObjectivePriority | null;
  delivered: string | null;
  explanation: string;
  fire: TriggerFire | null;
}

/** Filters of a trigger list or of a trigger's fires. */
export interface TriggerQuery {
  kind?: TriggerKind;
  employeeId?: string;
  enabled?: boolean;
  outcome?: TriggerFireOutcome;
}

/** A secret in the vault. No list or read carries its value. */
export interface Secret {
  id: string;
  tenantId: string;
  name: string;
  kind: SecretKind;
  description: string | null;
  hasValue: boolean;
  /** The last four characters of a value of twelve or more, or null. */
  valuePreview: string | null;
  /** Where the value lives: `Admiral`, `Harbor`, `Host`, `Provider` or `Lease`. Only the first can be revealed through the Admiral. */
  location: string;
  provider: SecretProvider;
  /** The Harbor on whose host the value is, or null for the Admiral and its host. */
  harborId: string | null;
  /** What the provider looks up. Null for a stored secret. */
  referenceKey: string | null;
  referenceField: string | null;
  lease: SecretLeaseOptions | null;
  expiresUtc: string | null;
  expiryStage: SecretExpiryStage;
  /** Who wrote the value and when, newest first, when one secret is read. Never a value. */
  valueChanges?: SecretValueChange[] | null;
  createdByUserId: string | null;
  valueSetByUserId: string | null;
  valueSetUtc: string | null;
  lastRevealedUtc: string | null;
  /** The personal tokens that may reveal it, when an admin reads one secret. */
  revealScopes?: SecretRevealScope[] | null;
  createdUtc: string;
  lastUpdateUtc: string;
}

/** Body of creating or changing a secret. On a change, a field left out is kept. */
export interface SecretWriteRequest {
  name?: string;
  kind?: SecretKind;
  description?: string;
  /** Only for a secret the Admiral stores, at least 8 characters. */
  value?: string;
  provider?: SecretProvider;
  harborId?: string;
  referenceKey?: string;
  referenceField?: string;
  lease?: SecretLeaseOptions;
  expiresUtc?: string;
  removeExpiry?: boolean;
}

/** Where a secret's value comes from. */
export type SecretProvider =
  | 'Stored'
  | 'EnvironmentVariable'
  | 'FilePath'
  | 'AwsSecretsManager'
  | 'AzureKeyVaultSecret'
  | 'HashiCorpVault'
  | 'OnePassword'
  | 'LeaseCommand'
  | 'LeaseTokenExchange';

/** How close a secret is to its expiry. */
export type SecretExpiryStage = 'None' | 'Notice' | 'Urgent' | 'Expired';

/** How a leased credential is minted and revoked. */
export interface SecretLeaseOptions {
  lifetimeSeconds?: number;
  arguments?: string[];
  revokeCommand?: string | null;
  revokeArguments?: string[];
  subjectProvider?: SecretProvider;
  subjectKey?: string | null;
  audience?: string | null;
  scope?: string | null;
  revocationUrl?: string | null;
}

/** One write of a secret's value: when and by whom, never what. */
export interface SecretValueChange {
  changeNumber: number;
  setByUserId: string | null;
  harborId: string | null;
  setUtc: string;
}

/** What a change of the master key did. */
export interface MasterKeyChange {
  secrets: number;
  tokens: number;
  unreadable: number;
  location: string;
}

export type SecretDeliveryMode = 'EnvironmentVariable' | 'File' | 'Brokered';
export type SecretGrantScopeKind = 'Vessel' | 'Registry' | 'Duty';
export type SecretGrantState = 'Active' | 'Expired' | 'Revoked' | 'Ended';
export type SecretGranteeKind = 'Employee' | 'ToolServer' | 'WorkflowProfile';
export type SecretRunKind = 'Mission' | 'CheckRun' | 'Turn';

/** Why a run does not receive a granted secret. */
export type SecretWithheld =
  | 'Turn'
  | 'ShadowRun'
  | 'NoEmployee'
  | 'EmployeeInactive'
  | 'RemoteEmployee'
  | 'GrantEnded'
  | 'SecretExpired'
  | 'WrongVessel'
  | 'WrongRegistry'
  | 'WrongDuty'
  | 'WrongHost'
  | 'HostCannot'
  | 'CommandOverride'
  | 'NotDeclared'
  | 'NotStartedByPerson'
  | 'Brokered'
  | 'ReleaseBlocked'
  | 'VariableTaken'
  | 'Unavailable';

/** A vessel (or `*`), a registry or a duty that a secret grant is for. */
export interface SecretGrantScope {
  kind: SecretGrantScopeKind;
  value: string;
}

/** One secret given to one employee, tool server or workflow profile. It names the secret and never holds its value. */
export interface SecretGrant {
  id: string;
  tenantId: string;
  secretId: string;
  secretName: string | null;
  granteeKind: SecretGranteeKind;
  employeeId: string | null;
  toolServerId: string | null;
  workflowProfileId: string | null;
  granteeName: string | null;
  scopes: SecretGrantScope[];
  deliveryMode: SecretDeliveryMode;
  variableName: string | null;
  fileName: string | null;
  /** The Harbor that may receive a value the Admiral keeps. */
  harborId: string | null;
  /** What the key itself can do, as the person who granted it wrote it. */
  keyReach: string | null;
  expiresUtc: string | null;
  delegable: boolean;
  grantedByUserId: string | null;
  grantedByEmployeeId: string | null;
  sourceGrantId: string | null;
  state: SecretGrantState;
  containment: ContainmentStatement | null;
  revokedUtc: string | null;
  revokedByUserId: string | null;
  revokedByEmployeeId: string | null;
  lastUsedUtc: string | null;
  createdUtc: string;
}

/** A secret grant to make or to preview. Names or ids. */
export interface SecretGrantRequest {
  secret: string;
  employee?: string;
  toolServer?: string;
  workflowProfileId?: string;
  scopes: SecretGrantScope[];
  deliveryMode?: SecretDeliveryMode;
  variableName?: string;
  fileName?: string;
  harborId?: string;
  keyReach?: string;
  expiresUtc?: string;
  delegable?: boolean;
  sourceGrantId?: string;
}

/** An open mission, and why it would not receive the secret. `withheld` is null when it would. */
export interface SecretGrantRun {
  missionId: string;
  title: string;
  status: string | null;
  vesselId: string | null;
  vesselName: string | null;
  duty: string | null;
  withheld: SecretWithheld | null;
  message: string | null;
}

/** What a secret grant would do. Nothing is stored. */
export interface SecretGrantPreview {
  grant: SecretGrant | null;
  summary: string;
  refusal: string | null;
  runs: SecretGrantRun[];
  receivingRuns: number;
  later: string;
  containment: ContainmentStatement | null;
  warnings: string[];
  warningKeys: string[];
}

/** One time a run received a secret. */
export interface SecretUse {
  id: string;
  tenantId: string;
  grantId: string;
  secretId: string;
  secretName: string;
  runKind: SecretRunKind;
  runId: string;
  missionId: string | null;
  vesselId: string | null;
  registryId: string | null;
  harborId: string | null;
  deliveryMode: SecretDeliveryMode;
  variableName: string | null;
  toolServerId: string | null;
  endedUtc: string | null;
  createdUtc: string;
}

export interface SecretGrantQuery extends PageParams {
  secretId?: string;
  employeeId?: string;
  workflowProfileId?: string;
  grantedByEmployeeId?: string;
  includeRevoked?: boolean;
}

export interface SecretUseQuery extends PageParams {
  secretId?: string;
  grantId?: string;
  employeeId?: string;
  runId?: string;
}

/** The value of a secret, read back once. */
export interface RevealedSecret {
  revealId: string;
  secretId: string;
  name: string;
  value: string;
}

/** One secret a personal token may reveal. */
export interface SecretRevealScope {
  credentialId: string;
  secretId: string;
  tenantId: string;
  scopedByUserId: string;
  scopedUtc: string;
  lastRevealedUtc: string | null;
  /** True while the admin who set it is no longer an admin of the tenant. */
  suspended: boolean;
}

/** The secrets a personal token may reveal. */
export interface RevealScope {
  credentialId: string;
  secrets: SecretRevealScope[];
}

/** A private address or range the Admiral may reach for a tenant. */
export interface OutboundAllowedNetwork {
  tenantId: string;
  network: string;
  reason: string | null;
  addedByUserId: string;
  createdUtc: string;
}

/** The private networks a tenant's outbound requests may reach. */
export interface OutboundAllowedNetworks {
  tenantId: string;
  ignoredInHostedMode: boolean;
  networks: OutboundAllowedNetwork[];
}

/** A kind of approval an owner can lend to a token. */
export type LendableApproval = 'Proposal' | 'Deployment' | 'MissionReview' | 'CommandRequest';

export interface LentApprovalRequest {
  kind: LendableApproval;
  /** One vessel, or null for every vessel. */
  vesselId?: string | null;
  expiresUtc?: string | null;
}

export interface LentApproval extends LentApprovalRequest {
  lentByUserId: string | null;
  lentUtc: string | null;
  lastUsedUtc: string | null;
}

export interface LentApprovals {
  credentialId: string;
  approvals: LentApproval[];
}

/** An email and password with a tenant, or a one-time sign-in code. */
export interface AuthenticateRequest {
  email?: string;
  password?: string;
  tenantId?: string;
  /** One-time sign-in code, in place of the three above. */
  code?: string;
  /** The client that signs in. The Admiral treats a session that names none as one that is kept on disk. */
  client?: CredentialClient;
  /** The language this client shows; stored as the person's language at their first sign-in only. */
  locale?: string | null;
  /** A random secret of at least 32 characters that this client keeps to prove later that the person is present, in place of the password. */
  elevationSecret?: string;
}

/** The state that blocks sign-in to an account's tenant (2.0.0 hosted platform). */
export type AccountState = 'Suspended' | 'PendingDeletion';

export interface AuthenticateResult {
  success: boolean;
  token: string | null;
  expiresUtc: string | null;
  passwordChangeRequired?: boolean;
  /** The first sign-in with the password the Admiral made for itself: it is written nowhere any more. Offer to choose another. */
  generatedPassword?: boolean;
  /**
   * On a 403 sign-in (2.0.0): the password was right but the account's tenant is suspended or pending deletion.
   * Absent or null otherwise.
   */
  accountState?: AccountState | null;
  /** With accountState: the reason the operator gave, if any. */
  stateReason?: string | null;
  /** With accountState: the hosted account portal where the owner can resolve it (no trailing slash), or null. */
  portalUrl?: string | null;
}

export interface WhoAmIResult {
  tenant: TenantMetadata | null;
  user: UserMaster | null;
  /** The account has no password yet, after a sign-in with a one-time code. The session can do nothing else until it has. */
  passwordChangeRequired?: boolean;
}

export interface PasswordChangeRequest {
  /** Leave it out for an account that has no password yet. */
  CurrentPassword?: string;
  NewPassword: string;
}

/** POST /api/v1/tenants/lookup: one page of the tenants where the email exists, ordered by name then id. */
export interface TenantLookupResult extends PageReply {
  tenants: TenantListEntry[];
}

export interface TenantListEntry {
  id: string;
  name: string;
}

export interface OnboardingResult {
  success: boolean;
  tenant: TenantMetadata | null;
  user: UserMaster | null;
  credential: Credential | null;
  errorMessage: string | null;
}

/** What every paged list call takes. */
export interface PageParams {
  /** Most records to return. A list lowers a larger number to its own maximum, normally 1000. */
  maxResults?: number;
  /** Records to pass over. Not together with a continuation token. */
  skip?: number;
  /** `continuationToken` of the last reply, with the same filter and order, to read the records after it. */
  continuationToken?: string | null;
}

/** What every paged reply says beside its records. */
export interface PageReply {
  /** Records that match, over the whole list. */
  totalRecords: number;
  /** Most records this page could hold. */
  maxResults?: number | null;
  /** Records passed over before this page. Null when a continuation token placed it. */
  skip?: number | null;
  /** Send it back to read the next records. Missing or null when none follow. Opaque: never read or build one. */
  continuationToken?: string | null;
}

export interface EnumerationResult<T> extends PageReply {
  success: boolean;
  objects: T[];
  totalMs: number;
}

export interface Fleet {
  id: string;
  name: string;
  tenantId: string | null;
  description: string | null;
  defaultPipelineId: string | null;
  active: boolean;
  createdUtc: string;
  lastUpdateUtc: string;
}

/** GET /api/v1/fleets/{id}: the fleet and its vessel count (vessels are paged with listVessels and fleetId). */
export interface FleetDetailResponse {
  fleet: Fleet;
  vesselCount: number;
}

/**
 * Worker eligibility envelope (docs/MODEL_HETEROGENEITY.md 3.3): the size a Worker mission is sliced for and the model
 * profile a captain needs to run it. Every field is optional.
 */
export interface WorkerEnvelope {
  /** Most files one Worker mission should change (1 to 1000), or null for no limit. */
  maxFiles?: number | null;
  /** Most steps one Worker mission should take (1 to 1000), or null for no limit. */
  maxSteps?: number | null;
  /** Smallest served context in tokens a captain's model profile must record, or null for no minimum. */
  minServedContextTokens?: number | null;
  /** Capabilities the profile must record as available: 'tools' (tool calls) and 'mcp' (MCP tools). */
  requiredTools?: string[];
}

export interface Vessel {
  id: string;
  tenantId: string | null;
  fleetId: string | null;
  name: string;
  repoUrl: string | null;
  localPath: string | null;
  workingDirectory: string | null;
  defaultBranch: string;
  projectContext: string | null;
  styleGuide: string | null;
  enableModelContext: boolean;
  modelContext: string | null;
  gitHubTokenOverride?: string | null;
  hasGitHubTokenOverride: boolean;
  landingMode: string | null;
  branchCleanupPolicy: string | null;
  requirePassingChecksToLand: boolean;
  protectedBranchPatterns: string[];
  releaseBranchPrefix: string;
  /** Who publishes its releases: the agent, or a workflow of the repository. */
  releasePublisher?: ReleasePublisher;
  /** File name of the workflow that publishes, such as release.yml. */
  releaseWorkflow?: string | null;
  hotfixBranchPrefix: string;
  requirePullRequestForProtectedBranches: boolean;
  requireMergeQueueForReleaseBranches: boolean;
  secretScanEnabled?: boolean;
  protectedPathPatterns?: string[];
  privateIdentifierDenylist?: string[];
  autoLandEnabled?: boolean;
  autoLandMaxFiles?: number;
  autoLandMaxLines?: number;
  autoLandPathAllowGlobs?: string[];
  autoLandPathDenyGlobs?: string[];
  definitionOfDoneEnabled?: boolean;
  definitionOfDoneBuildCommand?: string | null;
  definitionOfDoneTestCommand?: string | null;
  definitionOfDoneTimeoutSeconds?: number;
  /** Per-vessel override for the Test intent; null uses the repo script or ecosystem default. */
  testCommand?: string | null;
  /** Per-vessel override for the Lint intent. */
  lintCommand?: string | null;
  /** Per-vessel override for the Audit intent. */
  auditCommand?: string | null;
  /** Default Worker eligibility envelope for missions on this vessel; null or absent means none (routing unchanged). */
  workerEnvelope?: WorkerEnvelope | null;
  maxParallelVoyages?: number;
  maxParallelMissionsPerVoyage?: number;
  /** Chain a mission that overlaps an active one after it (DependsOnMissionId) at dispatch. */
  serializeOverlappingMissions?: boolean;
  defaultPipelineId: string | null;
  /** The Harbor this vessel's work prefers (routing tries it first), or null. */
  preferredHarborId?: string | null;
  active: boolean;
  createdUtc: string;
  lastUpdateUtc: string;
}

/** Wire values of MissionStatusEnum. */
export type MissionStatus =
  | 'Pending'
  | 'Assigned'
  | 'InProgress'
  | 'WorkProduced'
  | 'PullRequestOpen'
  | 'Testing'
  | 'Verifying'
  | 'Review'
  | 'Complete'
  | 'Failed'
  | 'LandingFailed'
  | 'Cancelled'
  | 'Blocked'
  | 'WaitingForApproval'
  | 'AwaitingAnswer'
  | 'AwaitingAmendment';

/** Wire values of VoyageStatusEnum. */
/** Building: the voyage's missions are still being written; none starts until it is Open. */
export type VoyageStatus = 'Building' | 'Open' | 'InProgress' | 'Complete' | 'Failed' | 'Cancelled';

/** Wire values of CaptainStateEnum. */
export type CaptainState = 'Idle' | 'Working' | 'Stalled' | 'Stopping' | 'Quarantined' | 'Analyzing';

export interface Captain {
  /** True when a Harbor running this captain's work is missing an expected capability flag; absent on older servers. */
  harborUpdateRecommended?: boolean;
  maxConcurrency?: number;
  activeMissionCount?: number;
  activeMissionIds?: string[];
  currentSessionId?: string | null;
  /** New-work eligibility; absent on older servers means active. */
  active?: boolean;
  id: string;
  tenantId: string | null;
  name: string;
  runtime: string;
  systemInstructions: string | null;
  model: string | null;
  modelEndpointId?: string | null;
  reasoningEffort?: string | null;
  tier?: string | null;
  quarantineUntilUtc?: string | null;
  quarantineReason?: string | null;
  /** The only duties this captain may take; empty means any. */
  allowedDuties: Duty[];
  runtimeOptionsJson?: string | null;
  /** CLI tool permission policy for this captain's CLI sessions; null or absent inherits (see CliPermissionPolicy). */
  cliPermissionPolicy?: CliPermissionPolicy | null;
  /** Account usage capture switch; absent on older servers means off. */
  usageCaptureEnabled?: boolean | null;
  /** First-response timeout for stages this captain runs in milliseconds (1.7.0); null inherits from the endpoint or server. */
  firstResponseTimeoutMs?: number | null;
  /** Run-time budget for stages this captain runs in minutes (1.7.0), counted across relaunches and not while waiting; null inherits. */
  stageBudgetMinutes?: number | null;
  /** What happens when a stage on this captain overruns (1.7.0); null inherits (server default RerouteThenTierUp). */
  overrunAction?: StageOverrunAction | null;
  /** Requested capture interval in seconds (60..86400, default 300). */
  usageCaptureIntervalSeconds?: number;
  /** Auto, Disabled or Custom. */
  usageCaptureMode?: UsageCaptureMode;
  /** Custom executable/argument-list JSON; null outside Custom mode. */
  usageCaptureCommand?: string | null;
  /** Credential Harbor retained while idle; null follows the dock or standalone Admiral. */
  usageCaptureHarborId?: string | null;
  /** True when capture is enabled and the mode is not Disabled. */
  usageCaptureActive?: boolean;
  /** Runtime login (rlg_) the captain runs as; null or absent uses the host default login (1.5.0 behavior). */
  loginId?: string | null;
  /** Read-only summary of the bound login on captain reads; null without a login. Ignored on input. */
  login?: RuntimeLoginSummary | null;
  /** Read-only (1.6.0): the Harbor this captain launches on, or null when it launches on the Admiral host. */
  launchHarborId?: string | null;
  /** Read-only (1.6.0): true when the captain launches on the Admiral host. */
  launchesOnAdmiral?: boolean;
  state: string;
  processId: number | null;
  recoveryAttempts: number;
  lastHeartbeatUtc: string | null;
  createdUtc: string;
  lastUpdateUtc: string;
}

/** Wire values of CaptainToolSourceKindEnum. */
export type CaptainToolSourceKind = 'Internal' | 'McpServer' | 'RuntimeBuiltIn';

export interface CaptainToolSummary {
  name: string;
  description: string;
  inputSchemaJson: string | null;
  registrationSource: string | null;
  sourceKind: CaptainToolSourceKind;
}

export interface CaptainToolServerSummary {
  name: string;
  sourceKind: CaptainToolSourceKind;
  transport: string;
  target: string;
  url: string | null;
  command: string | null;
  workingDirectory: string | null;
  enabled: boolean;
  reachable: boolean;
  toolCount: number;
  headerCount: number;
  environmentVariableCount: number;
  enabledToolFilterCount: number;
  disabledToolFilterCount: number;
  startupTimeoutSeconds: number;
  toolTimeoutSeconds: number;
  status: string;
  errorMessage: string | null;
}

export interface CaptainToolAccessResult {
  captainId: string;
  captainName: string;
  runtime: string;
  toolsAccessible: boolean;
  availabilityVerified: boolean;
  availabilitySource: string;
  summary: string;
  endpointName: string | null;
  toolsEnabled: boolean | null;
  effectiveToolCount: number | null;
  armadaToolCount: number;
  configuredServerCount: number;
  reachableServerCount: number;
  /** True when Ask thread turns of this captain hold mutating Armada tool calls as approval cards. */
  askApprovalGated?: boolean;
  /** Tool sources (at most 256). */
  servers: CaptainToolServerSummary[];
  /** Named tools of every kind in the snapshot. */
  toolCount: number;
  mcpToolCount: number;
  runtimeBuiltInToolCount: number;
  /** When the runtime was probed; paging within 60 seconds reuses this snapshot unless refresh is requested. */
  snapshotUtc: string;
  /** One page of the named tools (filtered by sourceKind when the request named one). */
  tools: EnumerationResult<CaptainToolSummary>;
}

/** Paging and filter for GET /api/v1/captains/{id}/tools. */
export interface CaptainToolsQuery extends PageParams {
  sourceKind?: 'McpServer' | 'RuntimeBuiltIn' | 'Internal';
  refresh?: boolean;
}

/** Execution mode of a mission. Audit and Research are read-only modes that produce a report, not a commit. */
export type MissionMode = 'Implementation' | 'Audit' | 'Research';

export interface Mission {
  /** The lineage this work belongs to. Null for work from before 2.0.0. */
  lineageId?: string | null;
  /** Captain target (1.6.0); wins over the requested captain. Absent on older servers. */
  captainTarget?: CaptainTarget | null;
  /** Overlap warnings dispatch returned for this mission (transient; only on the create response). */
  overlapWarnings?: MissionOverlapWarning[] | null;
  /** Brief lint findings dispatch returned for this mission (transient; only on the create response). */
  briefLintWarnings?: BriefLintFinding[] | null;
  /** Set when the mission was rerouted or another employee suits it better (transient; only on the create response). */
  routingAdvice?: RoutingAdvice | null;
  id: string;
  tenantId: string | null;
  userId?: string | null;
  voyageId: string | null;
  vesselId: string | null;
  captainId: string | null;
  requestedCaptainId?: string | null;
  /** Harbor (host runner) the mission was routed to, or null when it runs on the Admiral host or is not routed yet. */
  assignedHarborId?: string | null;
  title: string;
  description: string | null;
  status: string;
  mode: MissionMode;
  /** Where the mission runs. Scratch and None never land. Absent on older servers. */
  workspaceKind?: WorkspaceKind;
  workspace?: ScratchWorkspaceRequest | null;
  /** What the agent wrote at the end. Of a mission that is read by its id, not of a row in a list. */
  agentOutput?: string | null;
  priority: number;
  parentMissionId: string | null;
  rescueOfMissionId?: string | null;
  branchStrategy?: 'New' | 'ContinueParent' | 'ForkFromParent';
  baseBranchName?: string | null;
  depth?: number;
  readyUtc?: string | null;
  assignedUtc?: string | null;
  /** Other missions a restart returned to Pending (only on a restart response). */
  restoredMissionIds?: string[] | null;
  ownedPathsJson?: string | null;
  readsPathsJson?: string | null;
  employeeName: string | null;
  employeeId?: string | null;
  duty?: Duty | null;
  revisionId?: string | null;
  /** Employee whose run dispatched the mission, or null for a person's work. */
  requestedByEmployeeId?: string | null;
  /** The only captains that may ever run it, or null for no limit. */
  allowedCaptainSetId?: string | null;
  /** The employee that asked for it may not land it, so the landing waits for someone who may. */
  landingHeld?: boolean;
  landingReleasedUtc?: string | null;
  landingReleasedBy?: string | null;
  landingProposedUtc?: string | null;
  tierUpCount?: number;
  tieredUpFromCaptainId?: string | null;
  tieredUpFromModel?: string | null;
  tieredUpFromLoginId?: string | null;
  reworkTieredUp?: boolean;
  dependsOnMissionId: string | null;
  requiresReview: boolean;
  reviewDenyAction: 'RetryStage' | 'FailPipeline';
  reviewComment: string | null;
  reviewedByUserId: string | null;
  reviewRequestedUtc: string | null;
  reviewDeadlineUtc?: string | null;
  reviewedUtc: string | null;
  branchName: string | null;
  dockId: string | null;
  processId: number | null;
  prUrl: string | null;
  commitHash: string | null;
  /** Current black box entry (bbx_...) when the mission failed; null otherwise. Absent on older servers. */
  lastBlackBoxEntryId?: string | null;
  failureReason: string | null;
  /** Category of the failure (MissionFailureKindEnum), for example 'Infra' when the host blocked landing. */
  failureKind?: string | null;
  diffSnapshot: string | null;
  createdUtc: string;
  startedUtc: string | null;
  completedUtc: string | null;
  totalRuntimeMs: number | null;
  lastUpdateUtc: string;
  selectedPlaybooks?: SelectedPlaybook[];
  playbookSnapshots?: MissionPlaybookSnapshot[];
  /** Server-computed: why a Pending mission is still waiting for a captain (single mission and voyage reads only). */
  assignmentBlocker?: MissionAssignmentBlocker | null;
  /** Server-computed: why an unfinished mission stands still and what comes next (single mission reads only). */
  standing?: MissionStanding | null;
  /** True for evaluation work (fixture battery, model evaluation); its stage outcomes never count as production data. */
  isEvaluation?: boolean;
}

/** Why an unfinished mission stands still, what comes next and the armada command for it. */
export interface MissionStanding {
  /** Absent when Armada recorded no reason. */
  reason?: string | null;
  /** Catalog key and values of reason; absent when it is English only. */
  reasonKey?: string | null;
  reasonParams?: Record<string, string> | null;
  nextStep: string;
  /** Catalog key and values of nextStep; absent when it is English only. */
  nextStepKey?: string | null;
  nextStepParams?: Record<string, string> | null;
  /** Absent when the next step needs no command or the caller may not run it. */
  command?: string | null;
}

export type MissionAssignmentBlockerReason =
  | 'AwaitingDispatch'
  | 'VesselMissing'
  | 'VesselMisconfigured'
  | 'DependencyNotFinished'
  | 'DependencyHandoffPending'
  | 'WaitingForVoyageWorkers'
  | 'VesselBroadScopeMissionActive'
  | 'BroadScopeWaitingForVessel'
  | 'VesselVoyageLimit'
  | 'VoyageMissionLimit'
  | 'GlobalMissionLimit'
  | 'CaptainConcurrencyLimit'
  | 'RuntimeMissionLimit'
  | 'EndpointMissionLimit'
  | 'LoginConcurrencyLimit'
  | 'EndpointUnavailable'
  | 'NoCaptains'
  | 'NoIdleCaptain'
  | 'NoEligibleCaptain'
  | 'LaunchFailing'
  | 'PlacementWaiting'
  | 'BranchInUse'
  | 'ParentNotFinished'
  | 'SliceParallelLimit'
  | 'SliceOverlap'
  | 'AwaitingAmendment'
  | 'NoCaptainInAllowedSet'
  | 'LoginSignedOut'
  | 'AllowanceExhausted'
  | 'RemoteUnavailable'
  | 'DispatchParallelLimit'
  | 'BranchHeld';

export interface MissionAssignmentCaptainStatus {
  captainId: string;
  captainName: string | null;
  state: string;
  detail: string;
  missionId: string | null;
  quarantineUntilUtc: string | null;
  quarantineReason: string | null;
  eligibleForMission?: boolean | null;
}

export interface AssignmentBlockerAdvice {
  text: string;
  action?: 'EditVessel' | 'EditCaptain' | 'AddCaptain' | 'EditSettings' | 'EditEndpoint' | 'OpenMission' | 'OpenVoyage' | null;
  targetType?: string | null;
  targetId?: string | null;
  setting?: string | null;
  currentValue?: number | null;
  suggestedValue?: number | null;
}

export interface MissionAssignmentBlocker {
  selectionReasonCode?: string | null;
  selectionNextReconsiderUtc?: string | null;
  advice?: AssignmentBlockerAdvice[];
  reason: MissionAssignmentBlockerReason;
  summary: string;
  /** Catalog key and values of summary; absent when it is English only. */
  summaryKey?: string | null;
  summaryParams?: Record<string, string> | null;
  untilUtc: string | null;
  dependsOnMissionId: string | null;
  /** The first 25 holding missions; blockingMissionCount is the full count. */
  blockingMissionIds: string[];
  blockingMissionCount?: number;
  /** Missions tried before this one while it waits for a free captain or place; null for other reasons. */
  waitingAheadCount?: number | null;
  /** The first 25 captains by name; captainCount is the full count. */
  captains: MissionAssignmentCaptainStatus[];
  captainCount?: number;
  computedUtc: string;
}

export interface MissionSummary {
  id: string;
  tenantId: string | null;
  userId: string | null;
  voyageId: string | null;
  vesselId: string | null;
  captainId: string | null;
  title: string;
  status: string;
  priority: number;
  parentMissionId: string | null;
  /** Branch relationship to the parent, as recorded at assignment. */
  branchStrategy?: 'New' | 'ContinueParent' | 'ForkFromParent';
  /** Depth in the mission hierarchy (0 for a top-level logical mission). */
  depth?: number;
  /** First held back only by capacity (or assignment time when admitted on first sight). */
  readyUtc?: string | null;
  assignedUtc?: string | null;
  /** True for an integration mission that waits for every other pipeline. */
  waitForVoyageWorkers?: boolean;
  employeeName: string | null;
  employeeId?: string | null;
  duty?: Duty | null;
  dependsOnMissionId: string | null;
  branchName: string | null;
  dockId: string | null;
  processId: number | null;
  prUrl: string | null;
  commitHash: string | null;
  failureReason: string | null;
  requiresReview: boolean;
  reviewDenyAction: 'RetryStage' | 'FailPipeline';
  reviewComment: string | null;
  reviewedByUserId: string | null;
  reviewRequestedUtc: string | null;
  reviewDeadlineUtc?: string | null;
  reviewedUtc: string | null;
  descriptionLength: number;
  diffSnapshotLength: number;
  agentOutputLength: number;
  createdUtc: string;
  startedUtc: string | null;
  completedUtc: string | null;
  totalRuntimeMs: number | null;
  lastUpdateUtc: string;
  /** True for evaluation work (fixture battery, model evaluation); its stage outcomes never count as production data. */
  isEvaluation?: boolean;
}

/** Scheduling gate a Pending mission waits on (MissionWaitGateEnum). */
export type MissionWaitGate =
  | 'Dependency' | 'Parent' | 'IntegrationBarrier' | 'BroadScope' | 'BranchLock' | 'VesselVoyageSlot'
  | 'VoyageMissionSlot' | 'CaptainSlot' | 'EndpointSlot' | 'RuntimeSlot' | 'GlobalSlot' | 'Placement'
  | 'LaunchBackoff' | 'Other';

/** One recorded scheduling wait (GET /api/v1/missions/{id}/waits). endedUtc is null while the mission still waits. */
export interface MissionWaitInterval {
  id: string;
  tenantId: string | null;
  missionId: string;
  vesselId: string | null;
  voyageId: string | null;
  captainId: string | null;
  gate: MissionWaitGate;
  startedUtc: string;
  endedUtc: string | null;
  detail: string | null;
}

/** A logical mission in a voyage tree: its root, later pipeline stages, and child logical missions. */
export interface MissionTreeNode {
  mission: MissionSummary;
  stages: MissionSummary[];
  children: MissionTreeNode[];
}

/** GET /api/v1/voyages/{id}/tree */
export interface VoyageTree {
  voyageId: string;
  title: string;
  totalMissions: number;
  /** True when the voyage has more missions than the tree holds (1000, oldest first). */
  truncated: boolean;
  maxDepth: number;
  roots: MissionTreeNode[];
}

/** Slot wait over a window, per mission; null percentiles mean no samples. */
export interface SlotWaitStatistics {
  windowHours: number;
  missions: number;
  p50Seconds: number | null;
  p95Seconds: number | null;
  maxSeconds: number | null;
}

export interface VesselVoyageSlotUsage {
  voyageId: string | null;
  missionId: string | null;
  title: string;
  runningMissions: number;
  pendingMissions: number;
}

export interface WaitingMissionInfo {
  missionId: string;
  title: string;
  voyageId: string | null;
  gate: MissionWaitGate;
  detail: string | null;
  waitingSinceUtc: string;
  waitedSeconds: number;
}

/** GET /api/v1/vessels/{id}/concurrency */
export interface VesselConcurrency {
  vesselId: string;
  name: string;
  maxParallelVoyages: number;
  maxParallelMissionsPerVoyage: number;
  voyageSlotsInUse: number;
  runningMissions: number;
  holdingVoyages: VesselVoyageSlotUsage[];
  waiting: WaitingMissionInfo[];
  waitingCount: number;
  slotWait24h: SlotWaitStatistics;
  slotWait7d: SlotWaitStatistics;
  computedUtc: string;
}

export interface GateWaitTotal {
  gate: MissionWaitGate;
  seconds: number;
  missions: number;
}

export interface ConcurrencyMetricsBucket {
  startUtc: string;
  missionsWaiting: number;
  byGate: GateWaitTotal[];
}

/** GET /api/v1/metrics/concurrency */
export interface ConcurrencyMetrics {
  fromUtc: string;
  toUtc: string;
  vesselId: string | null;
  captainId: string | null;
  bucketSeconds: number;
  slotWait: SlotWaitStatistics;
  byGate: GateWaitTotal[];
  buckets: ConcurrencyMetricsBucket[];
  truncated: boolean;
}

/** WebSocket mission.waiting_gate_changed payload. */
export interface MissionWaitGateChange {
  tenantId: string | null;
  missionId: string;
  voyageId: string | null;
  vesselId: string | null;
  gate: MissionWaitGate;
  previousGate: MissionWaitGate | null;
  detail: string | null;
  sinceUtc: string;
}

export interface MissionHistoryBucket {
  startUtc: string;
  completeCount: number;
  failedCount: number;
  otherCount: number;
  totalCount: number;
}

export interface MissionHistorySummaryResult {
  totalCount: number;
  completeCount: number;
  failedCount: number;
  otherCount: number;
  fromUtc: string;
  toUtc: string;
  bucketMinutes: number;
  buckets: MissionHistoryBucket[];
}

/**
 * Cost of an aggregate of token-usage records in USD, present only while Weathertop pricing is enabled. amount is the
 * displayed cost: per record the harness-reported USD cost when there is one, otherwise the API-equivalent estimate.
 * Unpriced records are never counted as zero; partial says some were unpriced.
 */
export interface UsageCost {
  amount: number | null;
  reportedAmount: number | null;
  currency: string;
  /** Reported, Estimated, Mixed, or null when amount is null. */
  basis: 'Reported' | 'Estimated' | 'Mixed' | null;
  recordCount: number;
  pricedRecordCount: number;
  unpricedRecordCount: number;
  reportedRecordCount: number;
  pricedTokens: number;
  unpricedTokens: number;
  /** Priced tokens over all tokens, 0 to 1. */
  coverage: number;
  partial: boolean;
  /** Window totals only: model ids that could not be priced, most tokens first. */
  unpricedModels?: string[] | null;
}

/** Where the cost fields' prices come from; present only while Weathertop pricing is enabled. */
export interface UsagePricingAttribution {
  source: string;
  sourceUrl: string;
  state: 'Pending' | 'Ready' | 'Stale' | 'Error' | string;
  retrievedUtc: string | null;
  asOf: string | null;
}

/** GET /api/v1/usage/pricing. */
export interface UsagePricingStatus {
  enabled: boolean;
  baseUrl: string;
  state: 'Disabled' | 'Pending' | 'Ready' | 'Stale' | 'Error' | string;
  refreshIntervalMinutes: number;
  lastAttemptUtc: string | null;
  lastSuccessUtc: string | null;
  lastError: string | null;
  asOf: string | null;
  providerCount: number;
  modelCount: number;
  historyModelCount: number;
}

/** Tokens and cost of one provider over a summary window (Weathertop pricing on). */
export interface UsageProviderCost {
  provider: string;
  inputTokens: number;
  outputTokens: number;
  cachedTokens: number;
  totalTokens: number;
  estimatedCost: number | null;
  cost: UsageCost;
}

/** Settings.Weathertop. */
export interface WeathertopSettingsData {
  enabled: boolean;
  baseUrl: string;
  refreshIntervalMinutes: number;
  requestTimeoutSeconds: number;
}

export interface TokenUsageModelBreakdown {
  model: string;
  inputTokens: number;
  outputTokens: number;
  cachedTokens: number;
  totalTokens: number;
  /** API-equivalent cost in USD of the records priced from published Weathertop rates; null when pricing is off or nothing was priced. */
  estimatedCost?: number | null;
  /** Displayed cost (reported USD where present, else the estimate) with coverage; null when Weathertop pricing is off. */
  cost?: UsageCost | null;
}

export interface TokenUsageBucket {
  bucketStartUtc: string;
  bucketEndUtc: string;
  inputTokens: number;
  outputTokens: number;
  cachedTokens: number;
  totalTokens: number;
  /** The summary's top models present in this bucket (at most modelLimit). */
  models: TokenUsageModelBreakdown[];
  /** Distinct models summed into otherModels in this bucket. */
  otherModelCount?: number;
  /** This bucket's usage by models outside the top models (model "(other)"); null when none. */
  otherModels?: TokenUsageModelBreakdown | null;
  /** API-equivalent cost in USD of the records priced from published Weathertop rates; null when pricing is off or nothing was priced. */
  estimatedCost?: number | null;
  /** Displayed cost (reported USD where present, else the estimate) with coverage; null when Weathertop pricing is off. */
  cost?: UsageCost | null;
}

export interface TokenUsageSummaryResult {
  fromUtc: string | null;
  toUtc: string | null;
  bucketMinutes: number;
  recordCount: number;
  estimatedCount: number;
  inputTokens: number;
  outputTokens: number;
  cachedTokens: number;
  totalTokens: number;
  /** At most 1000 buckets; a larger window and bucket size is rejected (400, CollectionLimitExceeded). */
  buckets: TokenUsageBucket[];
  /** The modelLimit most-used models; the rest are summed into otherModels. */
  byModel: TokenUsageModelBreakdown[];
  syntheticCount?: number;
  /** Most models broken out by name (default 10, 1 to 100). */
  modelLimit?: number;
  /** Distinct models in the window. */
  modelCount?: number;
  /** Distinct models summed into otherModels. */
  otherModelCount?: number;
  /** Whole-window usage by the models beyond modelLimit (model "(other)"); null when every model is listed. */
  otherModels?: TokenUsageModelBreakdown | null;
  /** API-equivalent cost in USD of the records priced from published Weathertop rates; null when pricing is off or nothing was priced. */
  estimatedCost?: number | null;
  /** Displayed cost (reported USD where present, else the estimate) with coverage; null when Weathertop pricing is off. */
  cost?: UsageCost | null;
  /** Tokens and cost per provider, most cost first; null when Weathertop pricing is off. */
  costByProvider?: UsageProviderCost[] | null;
  /** Rate source; null when Weathertop pricing is off. */
  pricing?: UsagePricingAttribution | null;
}

export interface Voyage {
  approvalOptions?: RunApprovalOptions | null;
  /** Overlap warnings dispatch returned for the voyage's missions (transient; only on the create response). */
  overlapWarnings?: MissionOverlapWarning[] | null;
  /** Brief lint findings dispatch returned for the voyage's missions (transient; only on the create response). */
  briefLintWarnings?: BriefLintFinding[] | null;
  /** Missions that were rerouted or that another employee suits better (transient; only on the create response). */
  routingAdvice?: RoutingAdvice[] | null;
  id: string;
  tenantId: string | null;
  title: string;
  description: string | null;
  status: string;
  createdUtc: string;
  completedUtc: string | null;
  lastUpdateUtc: string;
  autoMergePullRequests: boolean | null;
  landingMode: string | null;
  sourceConversationId?: string | null;
  sourceMessageId?: string | null;
  selectedPlaybooks?: SelectedPlaybook[];
  /** Per-employee assignment rows (1.6.0, voyage_captain_assignments). */
  captainAssignments?: CaptainAssignmentOverride[] | null;
  /** Default captain target of the voyage (1.6.0). */
  captainTarget?: CaptainTarget | null;
  /** True for evaluation work (fixture battery, model evaluation); its stage outcomes never count as production data. */
  /** Current black box entry when the voyage failed. Absent on older servers. */
  lastBlackBoxEntryId?: string | null;
  isEvaluation?: boolean;
  /** Judge strength rule copied from the pipeline at creation (RS-8.7); null means off. Absent on older servers. */
  judgeStrength?: JudgeStrengthPolicy | null;
  /** Architect slice cap copied from the pipeline at creation (R17-5.2): null uses the size probe, 0 is unlimited. Absent on older servers. */
  maxArchitectSlices?: number | null;
  /** Parallel slice limit copied from the pipeline at creation (R17-5.14): null uses the server setting, 0 is no slice limit. Absent on older servers. */
  maxParallelSlices?: number | null;
  /** Pipeline the voyage ran. Absent before 2.0.0. */
  pipelineId?: string | null;
  requestedByEmployeeId?: string | null;
  allowedCaptainSetId?: string | null;
  landingHeld?: boolean;
}

/**
 * GET /api/v1/voyages/{id} and each row of POST /api/v1/voyages/progress/enumerate: the voyage with counts of its
 * missions. Missions are never embedded; page them with listMissions({ filters: { voyageId } }).
 */
export interface VoyageProgress {
  voyage: Voyage;
  totalMissions: number;
  completedMissions: number;
  failedMissions: number;
  inProgressMissions: number;
  /** Mission counts keyed by status name (only statuses with missions appear). */
  missionCountsByStatus: Record<string, number>;
  /** Vessel of the voyage's earliest mission, or null. */
  vesselId: string | null;
  /** Distinct vessels the voyage's missions target. */
  vesselCount: number;
  /** Why the voyage is not finished; present only when asked for (includeBlockers). */
  blockers?: VoyageBlockerReport;
}

/** Why a stage keeps its voyage from finishing (R17-6.1). */
export type VoyageBlockerReason =
  | 'WaitingForCapacity' | 'Frozen' | 'WaitingOnDependency' | 'HeldForReview' | 'WaitingForApproval' | 'AwaitingAnswer' | 'AwaitingAmendment' | 'AwaitingLanding' | 'LandingInProgress' | 'LandingFailed'
  | 'BackingOff' | 'OverBudget' | 'PausedForPerson' | 'RecoveryPending' | 'NoEligibleCaptain' | 'Unknown';

/** A suggested action for a voyage blocker; each names an existing mission endpoint. */
export type VoyageBlockerActionKind = 'RetryLanding' | 'ReleaseHold' | 'ExtendBudget' | 'ChooseCaptain' | 'RestartStage' | 'EditVessel';

export interface VoyageBlockerAction {
  kind: VoyageBlockerActionKind;
  method: string;
  path: string;
  summary: string;
}

/** One reason a voyage is not finished (GET /api/v1/voyages/{id}/blockers). */
export interface VoyageBlocker {
  reason: VoyageBlockerReason;
  missionId: string | null;
  missionTitle: string | null;
  employeeName: string | null;
  missionStatus: string | null;
  detailCode: string | null;
  captainId: string | null;
  sinceUtc: string;
  estimatedClearUtc: string | null;
  /** One sentence in English. */
  summary: string;
  /** Catalog key of summary, and the values of its placeholders. */
  summaryKey?: string | null;
  summaryParams?: Record<string, string> | null;
  actions: VoyageBlockerAction[];
}

/** Why a voyage is not finished: the stage holding it longest first; a finished voyage has none. */
export interface VoyageBlockerReport {
  voyageId: string;
  voyageStatus: string;
  finished: boolean;
  summary: string;
  /** Catalog key of summary, and the values of its placeholders. */
  summaryKey?: string | null;
  summaryParams?: Record<string, string> | null;
  mainReason: VoyageBlockerReason | null;
  runningMissions: number;
  blockers: VoyageBlocker[];
  blockerCount: number;
  computedUtc: string;
}

/** voyage.blockers_changed payload. */
export interface VoyageBlockersChange {
  voyageId: string;
  finished: boolean;
  mainReason: VoyageBlockerReason | null;
  mainMissionId: string | null;
  blockerCount: number;
  summary: string;
  /** Catalog key of summary, and the values of its placeholders. */
  summaryKey?: string | null;
  summaryParams?: Record<string, string> | null;
  computedUtc: string;
}

/** A mission that goes on after its voyage was cancelled. */
export interface ContinuingMission {
  id: string;
  title: string;
  status: string;
}

/** DELETE /api/v1/voyages/{id}: the cancelled voyage with counts and the first 20 missions that go on. */
export interface VoyageCancelResult {
  voyage: Voyage;
  cancelledMissions: number;
  notCancelledMissions: number;
  firstNotCancelledReason: string | null;
  continuingMissions: number;
  continuing: ContinuingMission[];
}

/** Capability tier used for fallback routing when a preferred captain is busy. */
export type CaptainTier = 'Economy' | 'Standard' | 'Premium';

/** Per-employee captain override selected at dispatch (preferred captain + fallback tier). */
export interface CaptainAssignmentOverride {
  employeeName: string;
  employeeId?: string | null;
  captainId?: string | null;
  /** Any captain on this runtime login (1.6.0). Name at most one of captainId, loginId and runtime. */
  loginId?: string | null;
  /** Any captain of this runtime (1.6.0). */
  runtime?: string | null;
  /** Exact model narrowing runtime (1.6.0). */
  model?: string | null;
  /** Selection strategy for this employee (1.6.0); null uses the server setting. */
  strategy?: CaptainSelectionStrategy | null;
  fallbackTier?: CaptainTier | null;
  strictCaptain?: boolean;
}

export type ObjectiveStatus =
  | 'Draft'
  | 'Scoped'
  | 'Planned'
  | 'InProgress'
  | 'Released'
  | 'Deployed'
  | 'Completed'
  | 'Blocked'
  | 'Cancelled';

export type ObjectiveKind = 'Feature' | 'Bug' | 'Refactor' | 'Research' | 'Chore' | 'Initiative';
export type ObjectivePriority = 'P0' | 'P1' | 'P2' | 'P3';
export type ObjectiveBacklogState = 'Inbox' | 'Triaged' | 'Refining' | 'ReadyForPlanning' | 'ReadyForDispatch' | 'Dispatched';
export type ObjectiveEffort = 'XS' | 'S' | 'M' | 'L' | 'XL';

export interface Objective {
  id: string;
  tenantId: string | null;
  userId: string | null;
  title: string;
  description: string | null;
  status: ObjectiveStatus;
  kind: ObjectiveKind;
  category: string | null;
  priority: ObjectivePriority;
  rank: number;
  backlogState: ObjectiveBacklogState;
  effort: ObjectiveEffort;
  owner: string | null;
  targetVersion: string | null;
  dueUtc: string | null;
  parentObjectiveId: string | null;
  blockedByObjectiveIds: string[];
  refinementSummary: string | null;
  suggestedPipelineId: string | null;
  suggestedPlaybooks: SelectedPlaybook[];
  sourceProvider: string | null;
  sourceType: string | null;
  sourceId: string | null;
  /** GitHub issue or pull request number of the source, when the objective was imported from GitHub. */
  sourceNumber?: number | null;
  sourceUrl: string | null;
  sourceUpdatedUtc: string | null;
  tags: string[];
  acceptanceCriteria: string[];
  nonGoals: string[];
  rolloutConstraints: string[];
  evidenceLinks: string[];
  fleetIds: string[];
  vesselIds: string[];
  /** Conversations about the objective, including the planning and refinement sessions that 2.0.0 carried over. */
  conversationIds: string[];
  voyageIds: string[];
  missionIds: string[];
  checkRunIds: string[];
  releaseIds: string[];
  deploymentIds: string[];
  incidentIds: string[];
  createdUtc: string;
  lastUpdateUtc: string;
  completedUtc: string | null;
}

export interface ObjectiveQuery extends PageParams {
  tenantId?: string | null;
  userId?: string | null;
  owner?: string | null;
  category?: string | null;
  parentObjectiveId?: string | null;
  vesselId?: string | null;
  fleetId?: string | null;
  conversationId?: string | null;
  voyageId?: string | null;
  missionId?: string | null;
  checkRunId?: string | null;
  releaseId?: string | null;
  deploymentId?: string | null;
  incidentId?: string | null;
  tag?: string | null;
  status?: ObjectiveStatus | null;
  backlogState?: ObjectiveBacklogState | null;
  kind?: ObjectiveKind | null;
  priority?: ObjectivePriority | null;
  effort?: ObjectiveEffort | null;
  targetVersion?: string | null;
  search?: string | null;
  fromUtc?: string | null;
  toUtc?: string | null;
}

export interface ObjectiveUpsertRequest {
  title?: string | null;
  description?: string | null;
  status?: ObjectiveStatus | null;
  kind?: ObjectiveKind | null;
  category?: string | null;
  priority?: ObjectivePriority | null;
  rank?: number | null;
  backlogState?: ObjectiveBacklogState | null;
  effort?: ObjectiveEffort | null;
  owner?: string | null;
  targetVersion?: string | null;
  dueUtc?: string | null;
  parentObjectiveId?: string | null;
  blockedByObjectiveIds?: string[] | null;
  refinementSummary?: string | null;
  suggestedPipelineId?: string | null;
  suggestedPlaybooks?: SelectedPlaybook[] | null;
  tags?: string[] | null;
  acceptanceCriteria?: string[] | null;
  nonGoals?: string[] | null;
  rolloutConstraints?: string[] | null;
  evidenceLinks?: string[] | null;
  fleetIds?: string[] | null;
  vesselIds?: string[] | null;
  conversationIds?: string[] | null;
  voyageIds?: string[] | null;
  missionIds?: string[] | null;
  checkRunIds?: string[] | null;
  releaseIds?: string[] | null;
  deploymentIds?: string[] | null;
  incidentIds?: string[] | null;
}

export interface ObjectiveReorderItem {
  objectiveId: string;
  rank: number;
}

export interface ObjectiveReorderRequest {
  items: ObjectiveReorderItem[];
}

/** Result of a reorder: how many objectives changed and each one's new rank (one item per request item). */
export interface ObjectiveReorderResult {
  updated: number;
  items: ObjectiveReorderItem[];
}

export type GitHubObjectiveSourceType = 'Issue' | 'PullRequest';

export interface GitHubObjectiveImportRequest {
  vesselId?: string | null;
  objectiveId?: string | null;
  sourceType: GitHubObjectiveSourceType;
  number: number;
  statusOverride?: ObjectiveStatus | null;
}

export interface GitHubActionsSyncRequest {
  vesselId?: string | null;
  workflowProfileId?: string | null;
  deploymentId?: string | null;
  environmentName?: string | null;
  branchName?: string | null;
  commitHash?: string | null;
  workflowName?: string | null;
  runStatus?: string | null;
  typeOverride?: CheckRunType | null;
  runCount?: number;
  /** GitHub page of runs to read (1-based, newest first). */
  pageNumber?: number;
}

/** Mutation result: counts and ids only; read imported runs through the check-run enumeration. */
export interface GitHubActionsSyncResult {
  providerName: string;
  vesselId: string | null;
  deploymentId: string | null;
  createdCount: number;
  updatedCount: number;
  pageNumber: number;
  pageSize: number;
  sourceTotalCount: number;
  sourceTotalPages: number;
  fetchedCount: number;
  filteredOutCount: number;
  checkRunIds: string[];
}

export interface GitHubPullRequestReview {
  reviewerLogin: string | null;
  state: string;
  body: string | null;
  submittedUtc: string | null;
}

export interface GitHubPullRequestComment {
  authorLogin: string | null;
  body: string | null;
  url: string | null;
  createdUtc: string | null;
}

export interface GitHubPullRequestCheck {
  name: string;
  status: string;
  conclusion: string | null;
  detailsUrl: string | null;
}

export interface GitHubPullRequestDetail {
  repository: string;
  number: number;
  missionId: string | null;
  url: string;
  title: string;
  body: string | null;
  state: string;
  isDraft: boolean;
  isMerged: boolean;
  mergeableState: string | null;
  reviewStatus: string;
  baseRefName: string;
  headRefName: string;
  headSha: string | null;
  authorLogin: string | null;
  mergedByLogin: string | null;
  /** The first 100 requested reviewers; requestedReviewerCount is the full count. */
  requestedReviewers: string[];
  requestedReviewerCount: number;
  /** The first 100 labels; labelCount is the full count. */
  labels: string[];
  labelCount: number;
  changedFiles: number;
  additions: number;
  deletions: number;
  commitCount: number;
  /** Totals; the items are paged with enumerateMissionPullRequestReviews / Comments / Checks. */
  reviewCount: number;
  commentCount: number;
  checkCount: number;
  /** False when the review status was computed from the first 1000 reviews only. */
  reviewStatusComplete: boolean;
  createdUtc: string | null;
  updatedUtc: string | null;
  mergedUtc: string | null;
}





/** Paging for the POST .../enumerate routes: 1 to 1000 records (default 10), newest first unless CreatedAscending. */
export interface PagedQuery extends PageParams {
  order?: 'CreatedAscending' | 'CreatedDescending';
  status?: string;
}














export type PlaybookDeliveryMode =
  | 'InlineFullContent'
  | 'InstructionWithReference'
  | 'AttachIntoWorktree';

export interface SelectedPlaybook {
  playbookId: string;
  deliveryMode: PlaybookDeliveryMode;
}

export interface MissionPlaybookSnapshot {
  playbookId: string | null;
  fileName: string;
  description: string | null;
  content: string;
  deliveryMode: PlaybookDeliveryMode;
  resolvedPath: string | null;
  worktreeRelativePath: string | null;
  sourceLastUpdateUtc: string | null;
}

export interface Playbook {
  id: string;
  tenantId: string | null;
  userId: string | null;
  scope: ScopeEnum;
  fileName: string;
  description: string | null;
  content: string;
  active: boolean;
  createdUtc: string;
  lastUpdateUtc: string;
}

export type WorkflowProfileScope = 'Global' | 'Fleet' | 'Vessel';
export type WorkflowInputReferenceProvider =
  | 'EnvironmentVariable'
  | 'FilePath'
  | 'DirectoryPath'
  | 'AwsSecretsManager'
  | 'AzureKeyVaultSecret'
  | 'HashiCorpVault'
  | 'OnePassword'
  | 'VaultSecret';

export interface WorkflowInputReference {
  provider: WorkflowInputReferenceProvider;
  key: string;
  environmentName?: string | null;
  description?: string | null;
}

export interface WorkflowEnvironmentProfile {
  environmentName: string;
  deployCommand: string | null;
  rollbackCommand: string | null;
  smokeTestCommand: string | null;
  healthCheckCommand: string | null;
  deploymentVerificationCommand: string | null;
  rollbackVerificationCommand: string | null;
}

export interface WorkflowProfile {
  id: string;
  tenantId: string | null;
  userId: string | null;
  ownershipScope: ScopeEnum;
  name: string;
  description: string | null;
  scope: WorkflowProfileScope;
  fleetId: string | null;
  vesselId: string | null;
  isDefault: boolean;
  active: boolean;
  languageHints: string[];
  lintCommand: string | null;
  buildCommand: string | null;
  unitTestCommand: string | null;
  abbreviatedUnitTestCommand: string | null;
  integrationTestCommand: string | null;
  e2eTestCommand: string | null;
  migrationCommand: string | null;
  securityScanCommand: string | null;
  performanceCommand: string | null;
  packageCommand: string | null;
  deploymentVerificationCommand: string | null;
  rollbackVerificationCommand: string | null;
  publishArtifactCommand: string | null;
  releaseVersioningCommand: string | null;
  changelogGenerationCommand: string | null;
  requiredInputs: WorkflowInputReference[];
  expectedArtifacts: string[];
  environments: WorkflowEnvironmentProfile[];
  createdUtc: string;
  lastUpdateUtc: string;
}

export interface WorkflowProfileValidationResult {
  isValid: boolean;
  errors: string[];
  warnings: string[];
  availableCheckTypes: string[];
  commandPreviews: WorkflowProfileCommandPreview[];
}

export type ProjectProfileScope = 'Global' | 'Fleet' | 'Vessel';
export type ProjectProfileResolutionMode = 'Explicit' | 'Vessel' | 'Fleet' | 'Global' | 'None';

export interface EmployeeOverride {
  employeeName: string;
  employeeId?: string | null;
  duty?: Duty | null;
  promptTemplateName: string | null;
  additionalInstructions: string | null;
  enabled: boolean;
}

export interface ProjectProfile {
  id: string;
  tenantId: string | null;
  userId: string | null;
  ownershipScope: ScopeEnum;
  name: string;
  description: string | null;
  scope: ProjectProfileScope;
  fleetId: string | null;
  vesselId: string | null;
  isDefault: boolean;
  active: boolean;
  defaultPipelineId: string | null;
  workflowProfileId: string | null;
  employeeOverrides: EmployeeOverride[];
  skills: string[];
  createdUtc: string;
  lastUpdateUtc: string;
}

export interface ProjectProfileValidationResult {
  isValid: boolean;
  errors: string[];
  warnings: string[];
}

export interface ProjectProfileResolutionResult {
  profile: ProjectProfile | null;
  mode: ProjectProfileResolutionMode;
}

export interface EmployeePromptPreview {
  employeeName: string;
  baseTemplateName: string;
  effectiveTemplateName: string;
  basePrompt: string;
  effectivePrompt: string;
  additionalInstructions: string | null;
  isOverridden: boolean;
}

export interface Skill {
  id: string;
  tenantId: string | null;
  userId: string | null;
  scope: ScopeEnum;
  name: string;
  description: string | null;
  category: string | null;
  content: string;
  isBuiltIn: boolean;
  active: boolean;
  /** Who has it without attaching it: everyone in the tenant, a subtree, or one employee (2.0.0). */
  reach?: SkillReach;
  /** The employee a Subtree or Employee skill reaches. */
  reachEmployeeId?: string | null;
  /** The employee whose run wrote it, if one did. */
  createdByEmployeeId?: string | null;
  createdUtc: string;
  lastUpdateUtc: string;
}

export interface CaptainChatMessage {
  role: 'user' | 'assistant';
  content: string;
}

export interface CaptainChatMetrics {
  /** Time to the first output of any kind (reasoning, a tool call, or reply text). */
  timeToFirstTokenMs: number | null;
  streamingMs: number | null;
  totalMs: number | null;
  /** Input tokens (cached included), when the runtime reports usage. */
  promptTokens: number | null;
  completionTokens: number | null;
  totalTokens: number | null;
  tokensPerSecond: number | null;
  /** Time to the first visible reply text, when it differs from the first output. */
  timeToFirstTextMs?: number | null;
  /** Cache-read input tokens (a subset of promptTokens), when reported. */
  cachedTokens?: number | null;
  /** Cost of the turn in US dollars, when the runtime reports it (Claude Code, OpenCode, pi). */
  costUsd?: number | null;
  /** True when completionTokens is an estimate from the reply length rather than the runtime's own count. */
  tokensEstimated?: boolean | null;
  /** Tool calls completed during the turn (Ask turns). */
  toolCallCount?: number | null;
  /** Total time spent in the turn's tool calls, in milliseconds (Ask turns). */
  toolTimeMs?: number | null;
}

export interface Job {
  id: string;
  tenantId: string | null;
  userId: string | null;
  name: string;
  kind: string;
  status: string;
  progress: number;
  resultJson: string | null;
  errorReason: string | null;
  createdUtc: string;
  startedUtc: string | null;
  completedUtc: string | null;
  lastUpdateUtc: string;
}

// ==================== Vessel Health (begin) ====================

/** Status of one vessel health criterion or of the vessel overall. */
export type VesselHealthStatus = 'Pass' | 'Warn' | 'Fail' | 'NotApplicable' | 'Unknown';

/** Stable criterion codes; `Overall` is valid only for overrides. */
export type VesselHealthCriterion =
  | 'GitDivergence'
  | 'WorkingTree'
  | 'Branches'
  | 'CommitRecency'
  | 'Dependencies'
  | 'Vulnerabilities'
  | 'TestInfrastructure'
  | 'ContinuousIntegration'
  | 'ArmadaReadiness'
  | 'MissionOutcomes'
  | 'Overall';

export type VulnerabilitySeverity = 'None' | 'Low' | 'Moderate' | 'High' | 'Critical';
export type DependencyDrift = 'None' | 'Patch' | 'Minor' | 'Major';
export type VesselDivergenceFilter = 'Ahead' | 'Behind' | 'Diverged' | 'Even';

export type VesselHealthSortField =
  | 'VesselName'
  | 'FleetName'
  | 'OverallStatus'
  | 'Divergence'
  | 'AheadOfDefault'
  | 'BehindDefault'
  | 'IsDirty'
  | 'BranchCount'
  | 'StaleBranchCount'
  | 'OutdatedCount'
  | 'OutdatedMajorCount'
  | 'VulnerableCount'
  | 'DependencyStatus'
  | 'TestInfraStatus'
  | 'CiStatus'
  | 'LastCommitUtc'
  | 'EvaluatedUtc';

/**
 * One health row (effective statuses, overrides applied). A never-evaluated vessel has no `id`,
 * Unknown statuses, and no measurements. Null properties are omitted by the server.
 */
export interface VesselHealth {
  id?: string;
  tenantId?: string | null;
  vesselId: string;
  overallStatus: VesselHealthStatus;
  evaluatedUtc?: string | null;
  evaluationDurationMs?: number | null;
  errorCode?: string | null;
  evaluatedPath?: string | null;
  currentBranch?: string | null;
  isDirty?: boolean | null;
  untrackedCount?: number | null;
  aheadOfDefault?: number | null;
  behindDefault?: number | null;
  aheadOfUpstream?: number | null;
  behindUpstream?: number | null;
  lastCommitUtc?: string | null;
  branchCount?: number | null;
  staleBranchCount?: number | null;
  armadaBranchCount?: number | null;
  primaryLanguage?: string | null;
  projectCount?: number | null;
  outdatedCount?: number | null;
  outdatedMajorCount?: number | null;
  vulnerableCount?: number | null;
  maxVulnerabilitySeverity?: VulnerabilitySeverity;
  dependencyStatus: VesselHealthStatus;
  vulnerabilityStatus: VesselHealthStatus;
  testInfraStatus: VesselHealthStatus;
  ciStatus: VesselHealthStatus;
  divergenceStatus: VesselHealthStatus;
  workingTreeStatus: VesselHealthStatus;
  branchStatus: VesselHealthStatus;
  readinessStatus: VesselHealthStatus;
  missionOutcomeStatus: VesselHealthStatus;
  lastCheckRunStatus?: string | null;
  hasCiConfig?: boolean | null;
  hasLicense?: boolean | null;
  hasReadme?: boolean | null;
  readinessErrorCount?: number | null;
  recentMissionFailureCount?: number | null;
  manifestHash?: string | null;
  dependenciesEvaluatedUtc?: string | null;
  createdUtc?: string;
  lastUpdateUtc?: string;
  vesselName?: string | null;
  fleetId?: string | null;
  fleetName?: string | null;
}

/** Raw evaluated finding for one criterion. */
export interface VesselHealthFinding {
  id?: string;
  tenantId?: string | null;
  vesselId: string;
  criterion: VesselHealthCriterion;
  status: VesselHealthStatus;
  detailCode?: string | null;
  valueA?: number | null;
  valueB?: number | null;
  evaluatedUtc?: string;
  createdUtc?: string;
  lastUpdateUtc?: string;
}

/** One outdated and/or vulnerable package. */
export interface VesselDependency {
  id?: string;
  tenantId?: string | null;
  vesselId: string;
  ecosystem: string;
  projectPath?: string | null;
  packageName: string;
  currentVersion?: string | null;
  latestVersion?: string | null;
  drift?: DependencyDrift;
  isVulnerable?: boolean;
  severity?: VulnerabilitySeverity;
  advisoryUrl?: string | null;
  createdUtc?: string;
  lastUpdateUtc?: string;
}

/** Manual status for one criterion (or Overall). */
export interface VesselHealthOverride {
  id?: string;
  tenantId?: string | null;
  vesselId: string;
  userId?: string | null;
  criterion: VesselHealthCriterion;
  status: VesselHealthStatus;
  note?: string | null;
  createdUtc?: string;
  lastUpdateUtc?: string;
}

/** GET /api/v1/vessels/{id}/health response. */
export interface VesselHealthDetail {
  health: VesselHealth;
  findings: VesselHealthFinding[];
  /** Number of stored dependency rows; page them with listVesselDependencies (they are not embedded). */
  dependencyCount: number;
  overrides: VesselHealthOverride[];
}

/** GET /api/v1/vessel-health/summary response. */
export interface VesselHealthSummary {
  totalVessels: number;
  pass: number;
  warn: number;
  fail: number;
  unknown: number;
  notApplicable: number;
  notEvaluated: number;
  outdatedMajorVessels: number;
  highOrCriticalVulnerabilityVessels: number;
}

/** POST /api/v1/vessel-health/enumerate body (sent with PascalCase keys, every field optional). */
export interface VesselHealthEnumerateRequest {
  MaxResults?: number;
  Skip?: number;
  ContinuationToken?: string | null;
  SortBy?: VesselHealthSortField;
  SortDescending?: boolean;
  NameContains?: string;
  FleetId?: string;
  PrimaryLanguage?: string;
  CurrentBranchContains?: string;
  OverallStatus?: VesselHealthStatus[];
  DependencyStatus?: VesselHealthStatus[];
  TestInfraStatus?: VesselHealthStatus[];
  IsDirty?: boolean;
  HasCiConfig?: boolean;
  Divergence?: VesselDivergenceFilter;
  MinBranchCount?: number;
  MaxBranchCount?: number;
  LastCommitAfterUtc?: string;
  LastCommitBeforeUtc?: string;
  IncludeInactive?: boolean;
}

/** POST /api/v1/vessel-health/evaluate body. */
export interface VesselHealthEvaluateRequest {
  VesselIds?: string[];
  FleetId?: string;
  Force?: boolean;
}

/** 202 (started) or 409 (already running) response of the evaluate route. */
export interface VesselHealthEvaluationStart {
  jobId: string;
  alreadyRunning: boolean;
  vesselCount: number;
}

/** RepositoryHealth.Thresholds in server settings. */
export interface RepositoryHealthThresholds {
  behindWarn: number;
  behindFail: number;
  staleBranchWarn: number;
  staleBranchFail: number;
  missionFailureWarn: number;
  missionFailureFail: number;
}

/** RepositoryHealth section of server settings. */
export interface RepositoryHealthSettings {
  intervalMinutes: number;
  maxConcurrency: number;
  fetchBeforeEvaluate: boolean;
  dependencyMaxAgeHours: number;
  dependencyCommandTimeoutSeconds: number;
  staleBranchDays: number;
  missionWindowDays: number;
  scoredCriteria: VesselHealthCriterion[];
  thresholds: RepositoryHealthThresholds;
}

// ==================== Vessel Health (end) ====================

export interface CaptainChatRequest {
  message: string;
  history: CaptainChatMessage[];
  turnId?: string;
  showThinking?: boolean;
}

export interface CaptainChatResponse {
  success: boolean;
  reply: string;
  model: string | null;
  metrics: CaptainChatMetrics;
  error: string | null;
  thinking?: string | null;
}

export interface WorkspaceExecRequest {
  command: string;
  timeoutSeconds?: number;
}

/** Wire values of WorkspaceTerminalLocationEnum: where Open in Terminal opened (or would open) the terminal. */
export type WorkspaceTerminalLocation = 'Harbor' | 'AdmiralHost' | 'None';

/** Result of POST /api/v1/workspace/vessels/{id}/open-terminal. */
export interface WorkspaceOpenTerminalResult {
  /** True when a terminal window was opened at the checkout. */
  opened: boolean;
  /** The checkout path, also when nothing was opened (so it can be copied instead). */
  path?: string | null;
  location: WorkspaceTerminalLocation | string;
  /** Harbor display name, or the Admiral machine name. */
  hostName?: string | null;
  /** Why no terminal was opened (English), or null. */
  message?: string | null;
}

export interface WorkspaceExecResult {
  command: string;
  workingDirectory: string;
  exitCode: number;
  stdout: string;
  stderr: string;
  timedOut: boolean;
  durationMs: number;
}

export interface WorkspaceDiffResult {
  path: string | null;
  diff: string;
  error: string | null;
}

export type InboxSeverity = 'Info' | 'Warning' | 'Critical';

export interface InboxItem {
  /** Since when it waits for a person; null for a kind that records no such time. */
  waitingSinceUtc?: string | null;
  /** The id to answer or snooze it by; null when it takes neither. */
  id?: string | null;
  /** Decision, Problem or Notice. */
  tier?: string;
  /** Names of the answers it takes. */
  options?: string[];
  timeoutDecision?: 'Deny' | 'Approve' | null;
  kind: string;
  severity: InboxSeverity;
  title: string;
  detail: string;
  /** Catalog key of the title (the English template). */
  titleKey?: string | null;
  /** Catalog key of the detail; null when the detail is stored text shown as written. */
  messageKey?: string | null;
  /** Values for the placeholders of both keys. */
  messageParams?: Record<string, string> | null;
  entityType: string | null;
  entityId: string | null;
  /** Display name of the entity (mission title, captain name, deployment environment, merge target branch). */
  entityName?: string | null;
  /** Deployment items: the environment name (builds the "Deploy to {environment}: {title}" approval label). */
  environmentName?: string | null;
  /** Deployment items: the deployment title. */
  deploymentTitle?: string | null;
  /** proposal and cli_permission items: the executive whose organization asks. */
  executiveId?: string | null;
  /** cli_permission items: the pending CLI permission request (with the caller's canDecide / canRemember). */
  cliPermission?: CliPermissionRequest | null;
  /** question items: the questions, which are answered in their conversation. */
  questionSet?: ConversationQuestionSet | null;
  /** proposal items: the kind of authority the employee lacks, or null when none would let it act without asking. */
  missingKind?: AuthorityKind | null;
  /** cli_permission items: when the pending request expires (UTC). */
  expiresUtc?: string | null;
  /** For a proposal: the argumentsBasis of what it asks for, which an approval sends back. */
  argumentsBasis?: string | null;
  /** model_alert items: the scorecard alert with its suggested actions (Armada.Core.Models.ModelAlert). */
  modelAlert?: ModelAlert | null;
  /** The employee that asks or whose work it is. */
  employeeId?: string | null;
  /** Name of the employee whose work a mission item is. */
  employeeName?: string | null;
  /** The vessel of a mission item, and its name. */
  vesselId?: string | null;
  vesselName?: string | null;
  /** Name of that employee. */
  askedBy?: string | null;
  /** What the one who asks recommends, as written. */
  recommendation?: string | null;
  /** What waits until it is answered, in English; waitsKey is the same text as a catalog key. */
  waits?: string;
  waitsKey?: string;
  lineageId?: string | null;
  /** Items with the same key show as one group. */
  groupKey?: string | null;
  /** Whether the items of its group can be answered together with the same option. */
  groupAnswer?: boolean;
  /** escalation items: the question with its context and options. */
  escalation?: Escalation | null;
  /** dispute items: both positions. */
  dispute?: Dispute | null;
  /** The key a key_expiry item is about. Never its value. */
  registryKey?: RegistryKeyStatus | null;
  href: string;
}

/** Scorecard threshold a model alert crossed (Armada.Core.Enums.ModelAlertRuleEnum). */
export type ModelAlertRule = 'FirstPassSuccess' | 'TierUpsInARow' | 'ProtocolRepairRate' | 'CostPerAcceptedResult' | 'TierSuggestion';

/** Whether a model alert still holds (Armada.Core.Enums.ModelAlertStatusEnum). */
export type ModelAlertStatus = 'Open' | 'Resolved';

/** Suggested action an operator can apply to a model alert (Armada.Core.Enums.ModelAlertActionEnum). */
export type ModelAlertAction = 'MoveDown' | 'RemoveFromEmployee' | 'CompactTemplate' | 'Reevaluate' | 'Ignore' | 'ApplyTier';

/** One suggested action of a model alert; nothing changes until the operator applies it. */
export interface ModelAlertSuggestedAction {
  action: ModelAlertAction;
  label: string;
  description: string;
  available: boolean;
  unavailableReason?: string | null;
  recommended: boolean;
}

/** A suggested action the operator applied, as recorded on the alert. */
export interface ModelAlertActionRecord {
  action: ModelAlertAction;
  appliedUtc: string;
  userId?: string | null;
  changed: boolean;
  result: string;
  targetId?: string | null;
}

/** An advisory alert raised when a (profile, employee) scorecard crosses a threshold. */
export interface ModelAlert {
  id: string;
  tenantId?: string | null;
  profileId: string;
  model?: string | null;
  revisionGroup: string;
  employeeName: string;
  employeeId?: string | null;
  duty?: Duty | null;
  vesselId?: string | null;
  vesselName?: string | null;
  rule: ModelAlertRule;
  status: ModelAlertStatus;
  title: string;
  detail: string;
  count?: number | null;
  of?: number | null;
  value?: number | null;
  threshold?: number | null;
  createdUtc: string;
  lastRaisedUtc: string;
  lastEvaluatedUtc: string;
  resolvedUtc?: string | null;
  ignoredUntilUtc?: string | null;
  actions?: ModelAlertActionRecord[] | null;
  suggestedActions?: ModelAlertSuggestedAction[] | null;
}

/** Result of applying a model alert's suggested action. */
export interface ModelAlertApplyResult {
  record: ModelAlertActionRecord;
  alert: ModelAlert;
}

export type WorkflowProfileResolutionMode = 'Explicit' | 'Vessel' | 'Fleet' | 'Global';

export interface WorkflowProfileCommandPreview {
  checkType: CheckRunType;
  environmentName: string | null;
  command: string;
}

export interface WorkflowProfileResolutionPreviewResult {
  resolvedProfile: WorkflowProfile | null;
  resolutionMode: WorkflowProfileResolutionMode;
  availableCheckTypes: string[];
  commandPreviews: WorkflowProfileCommandPreview[];
}

export type CheckRunType =
  | 'Lint'
  | 'Build'
  | 'UnitTest'
  | 'AbbreviatedUnitTest'
  | 'IntegrationTest'
  | 'E2ETest'
  | 'Migration'
  | 'SecurityScan'
  | 'Performance'
  | 'Package'
  | 'DeploymentVerification'
  | 'RollbackVerification'
  | 'PublishArtifact'
  | 'ReleaseVersioning'
  | 'Changelog'
  | 'Deploy'
  | 'Rollback'
  | 'SmokeTest'
  | 'HealthCheck'
  | 'Custom';

export type CheckRunStatus = 'Pending' | 'Running' | 'Passed' | 'Failed' | 'Canceled';
export type CheckRunSource = 'Armada' | 'External';

export interface CheckRunArtifact {
  path: string;
  sizeBytes: number;
  lastWriteUtc: string;
}

export interface CheckRunTestSummary {
  format: string | null;
  total: number | null;
  passed: number | null;
  failed: number | null;
  skipped: number | null;
  durationMs: number | null;
}

export interface CheckRunCoverageMetric {
  covered: number | null;
  total: number | null;
  percentage: number | null;
}

export interface CheckRunCoverageSummary {
  format: string | null;
  sourcePath: string | null;
  lines: CheckRunCoverageMetric | null;
  branches: CheckRunCoverageMetric | null;
  functions: CheckRunCoverageMetric | null;
  statements: CheckRunCoverageMetric | null;
}

export interface CheckRun {
  id: string;
  tenantId: string | null;
  userId: string | null;
  workflowProfileId: string | null;
  vesselId: string | null;
  missionId: string | null;
  voyageId: string | null;
  deploymentId: string | null;
  label: string | null;
  type: CheckRunType;
  source: CheckRunSource;
  status: CheckRunStatus;
  providerName: string | null;
  externalId: string | null;
  externalUrl: string | null;
  environmentName: string | null;
  command: string;
  workingDirectory: string | null;
  branchName: string | null;
  commitHash: string | null;
  exitCode: number | null;
  output: string | null;
  summary: string | null;
  testSummary: CheckRunTestSummary | null;
  coverageSummary: CheckRunCoverageSummary | null;
  artifacts: CheckRunArtifact[];
  durationMs: number | null;
  startedUtc: string | null;
  completedUtc: string | null;
  createdUtc: string;
  lastUpdateUtc: string;
}

export interface CheckRunRequest {
  vesselId: string;
  workflowProfileId?: string | null;
  missionId?: string | null;
  voyageId?: string | null;
  deploymentId?: string | null;
  type: CheckRunType;
  environmentName?: string | null;
  label?: string | null;
  branchName?: string | null;
  commitHash?: string | null;
  commandOverride?: string | null;
}

export interface CheckRunImportRequest {
  vesselId: string;
  workflowProfileId?: string | null;
  missionId?: string | null;
  voyageId?: string | null;
  deploymentId?: string | null;
  type: CheckRunType;
  status: CheckRunStatus;
  providerName?: string | null;
  externalId?: string | null;
  externalUrl?: string | null;
  environmentName?: string | null;
  label?: string | null;
  branchName?: string | null;
  commitHash?: string | null;
  command?: string | null;
  summary?: string | null;
  output?: string | null;
  exitCode?: number | null;
  testSummary?: CheckRunTestSummary | null;
  coverageSummary?: CheckRunCoverageSummary | null;
  artifacts?: CheckRunArtifact[];
  durationMs?: number | null;
  startedUtc?: string | null;
  completedUtc?: string | null;
}

export type ReleaseStatus = 'Draft' | 'Candidate' | 'Shipped' | 'Failed' | 'RolledBack' | 'NothingToRelease';

export type EnvironmentKind = 'Development' | 'Test' | 'Staging' | 'Production' | 'CustomerHosted' | 'Custom';

export interface DeploymentVerificationDefinition {
  id: string;
  name: string;
  method: string;
  path: string;
  requestBody: string | null;
  headers: Record<string, string>;
  expectedStatusCode: number | null;
  mustContainText: string | null;
  active: boolean;
}

export interface DeploymentEnvironment {
  id: string;
  tenantId: string | null;
  userId: string | null;
  vesselId: string | null;
  name: string;
  description: string | null;
  kind: EnvironmentKind;
  configurationSource: string | null;
  baseUrl: string | null;
  healthEndpoint: string | null;
  accessNotes: string | null;
  deploymentRules: string | null;
  verificationDefinitions: DeploymentVerificationDefinition[];
  rolloutMonitoringWindowMinutes: number;
  rolloutMonitoringIntervalSeconds: number;
  alertOnRegression: boolean;
  requiresApproval: boolean;
  isDefault: boolean;
  active: boolean;
  createdUtc: string;
  lastUpdateUtc: string;
}

export interface DeploymentEnvironmentQuery extends PageParams {
  tenantId?: string | null;
  userId?: string | null;
  vesselId?: string | null;
  kind?: EnvironmentKind | null;
  isDefault?: boolean | null;
  active?: boolean | null;
  search?: string | null;
}

export interface DeploymentEnvironmentUpsertRequest {
  vesselId?: string | null;
  name?: string | null;
  description?: string | null;
  kind?: EnvironmentKind | null;
  configurationSource?: string | null;
  baseUrl?: string | null;
  healthEndpoint?: string | null;
  accessNotes?: string | null;
  deploymentRules?: string | null;
  verificationDefinitions?: DeploymentVerificationDefinition[] | null;
  rolloutMonitoringWindowMinutes?: number | null;
  rolloutMonitoringIntervalSeconds?: number | null;
  alertOnRegression?: boolean | null;
  requiresApproval?: boolean | null;
  isDefault?: boolean | null;
  active?: boolean | null;
}

export type DeploymentStatus =
  | 'PendingApproval'
  | 'Running'
  | 'Succeeded'
  | 'VerificationFailed'
  | 'Failed'
  | 'Denied'
  | 'RollingBack'
  | 'RolledBack';

export type DeploymentVerificationStatus =
  | 'NotRun'
  | 'Running'
  | 'Passed'
  | 'Failed'
  | 'Partial'
  | 'Skipped';

export interface Deployment {
  id: string;
  tenantId: string | null;
  userId: string | null;
  vesselId: string | null;
  workflowProfileId: string | null;
  environmentId: string | null;
  environmentName: string | null;
  releaseId: string | null;
  missionId: string | null;
  voyageId: string | null;
  title: string;
  sourceRef: string | null;
  summary: string | null;
  notes: string | null;
  status: DeploymentStatus;
  verificationStatus: DeploymentVerificationStatus;
  approvalRequired: boolean;
  approvedByUserId: string | null;
  approvedUtc: string | null;
  approvalComment: string | null;
  deployCheckRunId: string | null;
  smokeTestCheckRunId: string | null;
  healthCheckRunId: string | null;
  deploymentVerificationCheckRunId: string | null;
  rollbackCheckRunId: string | null;
  rollbackVerificationCheckRunId: string | null;
  checkRunIds: string[];
  requestHistorySummary: RequestHistorySummaryResult | null;
  createdUtc: string;
  startedUtc: string | null;
  completedUtc: string | null;
  verifiedUtc: string | null;
  rolledBackUtc: string | null;
  monitoringWindowEndsUtc: string | null;
  lastMonitoredUtc: string | null;
  lastRegressionAlertUtc: string | null;
  latestMonitoringSummary: string | null;
  monitoringFailureCount: number;
  lastUpdateUtc: string;
}

export interface DeploymentQuery extends PageParams {
  tenantId?: string | null;
  userId?: string | null;
  vesselId?: string | null;
  workflowProfileId?: string | null;
  environmentId?: string | null;
  environmentName?: string | null;
  releaseId?: string | null;
  missionId?: string | null;
  voyageId?: string | null;
  checkRunId?: string | null;
  status?: DeploymentStatus | null;
  verificationStatus?: DeploymentVerificationStatus | null;
  search?: string | null;
  fromUtc?: string | null;
  toUtc?: string | null;
}

export interface DeploymentUpsertRequest {
  vesselId?: string | null;
  workflowProfileId?: string | null;
  environmentId?: string | null;
  environmentName?: string | null;
  releaseId?: string | null;
  missionId?: string | null;
  voyageId?: string | null;
  objectiveIds?: string[];
  title?: string | null;
  sourceRef?: string | null;
  summary?: string | null;
  notes?: string | null;
  autoExecute?: boolean | null;
}

export interface ReleaseArtifact {
  sourceType: string;
  sourceId: string | null;
  path: string;
  sizeBytes: number;
  lastWriteUtc: string | null;
}

export interface Release {
  id: string;
  tenantId: string | null;
  userId: string | null;
  vesselId: string | null;
  workflowProfileId: string | null;
  title: string;
  version: string | null;
  tagName: string | null;
  summary: string | null;
  notes: string | null;
  status: ReleaseStatus;
  voyageIds: string[];
  missionIds: string[];
  checkRunIds: string[];
  artifacts: ReleaseArtifact[];
  createdUtc: string;
  lastUpdateUtc: string;
  publishedUtc: string | null;
}

export interface ReleaseQuery extends PageParams {
  tenantId?: string | null;
  userId?: string | null;
  vesselId?: string | null;
  workflowProfileId?: string | null;
  voyageId?: string | null;
  missionId?: string | null;
  checkRunId?: string | null;
  status?: ReleaseStatus | null;
  search?: string | null;
  fromUtc?: string | null;
  toUtc?: string | null;
}

export interface ReleaseUpsertRequest {
  vesselId?: string | null;
  workflowProfileId?: string | null;
  title?: string | null;
  version?: string | null;
  tagName?: string | null;
  summary?: string | null;
  notes?: string | null;
  status?: ReleaseStatus | null;
  voyageIds?: string[];
  missionIds?: string[];
  checkRunIds?: string[];
  objectiveIds?: string[];
}

export type IncidentStatus = 'Open' | 'Monitoring' | 'Mitigated' | 'RolledBack' | 'Closed';
export type IncidentSeverity = 'Critical' | 'High' | 'Medium' | 'Low';

export interface Incident {
  id: string;
  tenantId: string | null;
  userId: string | null;
  title: string;
  summary: string | null;
  status: IncidentStatus;
  severity: IncidentSeverity;
  environmentId: string | null;
  environmentName: string | null;
  deploymentId: string | null;
  releaseId: string | null;
  vesselId: string | null;
  missionId: string | null;
  voyageId: string | null;
  rollbackDeploymentId: string | null;
  impact: string | null;
  rootCause: string | null;
  recoveryNotes: string | null;
  postmortem: string | null;
  failureKind: string | null;
  recoveryAttempts: number;
  rescueMissionIds: string[];
  detectedUtc: string;
  mitigatedUtc: string | null;
  closedUtc: string | null;
  lastUpdateUtc: string;
}

export interface IncidentQuery extends PageParams {
  tenantId?: string | null;
  userId?: string | null;
  vesselId?: string | null;
  environmentId?: string | null;
  deploymentId?: string | null;
  releaseId?: string | null;
  missionId?: string | null;
  voyageId?: string | null;
  status?: IncidentStatus | null;
  severity?: IncidentSeverity | null;
  search?: string | null;
}

export interface IncidentUpsertRequest {
  title?: string | null;
  summary?: string | null;
  status?: IncidentStatus | null;
  severity?: IncidentSeverity | null;
  environmentId?: string | null;
  environmentName?: string | null;
  deploymentId?: string | null;
  releaseId?: string | null;
  vesselId?: string | null;
  missionId?: string | null;
  voyageId?: string | null;
  rollbackDeploymentId?: string | null;
  objectiveIds?: string[];
  impact?: string | null;
  rootCause?: string | null;
  recoveryNotes?: string | null;
  postmortem?: string | null;
  detectedUtc?: string | null;
  mitigatedUtc?: string | null;
  closedUtc?: string | null;
}

export type RunbookExecutionStatus = 'Running' | 'Completed' | 'Cancelled';

export interface RunbookParameter {
  name: string;
  label: string | null;
  description: string | null;
  defaultValue: string | null;
  required: boolean;
}

export interface RunbookStep {
  id: string;
  title: string;
  instructions: string;
}

export interface Runbook {
  id: string;
  playbookId: string;
  tenantId: string | null;
  userId: string | null;
  scope: ScopeEnum;
  fileName: string;
  title: string;
  description: string | null;
  workflowProfileId: string | null;
  environmentId: string | null;
  environmentName: string | null;
  defaultCheckType: CheckRunType | null;
  parameters: RunbookParameter[];
  steps: RunbookStep[];
  overviewMarkdown: string;
  active: boolean;
  createdUtc: string;
  lastUpdateUtc: string;
}

export interface RunbookQuery extends PageParams {
  workflowProfileId?: string | null;
  environmentId?: string | null;
  defaultCheckType?: CheckRunType | null;
  active?: boolean | null;
  search?: string | null;
}

export interface RunbookUpsertRequest {
  fileName?: string | null;
  title?: string | null;
  description?: string | null;
  workflowProfileId?: string | null;
  environmentId?: string | null;
  environmentName?: string | null;
  defaultCheckType?: CheckRunType | null;
  parameters?: RunbookParameter[] | null;
  steps?: RunbookStep[] | null;
  overviewMarkdown?: string | null;
  active?: boolean | null;
  scope?: ScopeEnum | null;
}

export interface RunbookExecution {
  id: string;
  runbookId: string;
  playbookId: string;
  tenantId: string | null;
  userId: string | null;
  title: string;
  status: RunbookExecutionStatus;
  workflowProfileId: string | null;
  environmentId: string | null;
  environmentName: string | null;
  checkType: CheckRunType | null;
  deploymentId: string | null;
  incidentId: string | null;
  parameterValues: Record<string, string>;
  completedStepIds: string[];
  stepNotes: Record<string, string>;
  notes: string | null;
  startedUtc: string;
  completedUtc: string | null;
  lastUpdateUtc: string;
}

export interface RunbookExecutionQuery extends PageParams {
  runbookId?: string | null;
  deploymentId?: string | null;
  incidentId?: string | null;
  status?: RunbookExecutionStatus | null;
  search?: string | null;
}

export interface RunbookExecutionStartRequest {
  title?: string | null;
  workflowProfileId?: string | null;
  environmentId?: string | null;
  environmentName?: string | null;
  checkType?: CheckRunType | null;
  parameterValues?: Record<string, string> | null;
  deploymentId?: string | null;
  incidentId?: string | null;
  notes?: string | null;
}

export interface RunbookExecutionUpdateRequest {
  status?: RunbookExecutionStatus | null;
  completedStepIds?: string[] | null;
  stepNotes?: Record<string, string> | null;
  notes?: string | null;
}

export type ReadinessSeverity = 'Info' | 'Warning' | 'Error';

export interface VesselReadinessIssue {
  code: string;
  severity: ReadinessSeverity;
  title: string;
  message: string;
  relatedValue: string | null;
  /** Provider of the workflow input the issue is about; null (or absent from older servers) otherwise. */
  inputProvider?: WorkflowInputReferenceProvider | null;
  /** Label of the action that resolves the issue, or null/absent when there is none. */
  actionLabel?: string | null;
  /** Dashboard route of that action, or null/absent. */
  actionHref?: string | null;
}

export interface VesselToolchainProbe {
  name: string;
  command: string;
  version: string | null;
  available: boolean;
  expected: boolean;
  evidence: string | null;
}

export interface VesselDeploymentMetadata {
  environmentCount: number;
  hasDeployCommand: boolean;
  hasRollbackCommand: boolean;
  hasSmokeTestCommand: boolean;
  hasHealthCheckCommand: boolean;
  hasDeploymentVerificationCommand: boolean;
  hasRollbackVerificationCommand: boolean;
}

/** Why no checkout of a vessel is available (no working directory on the Admiral, and no connected Harbor serves it). */
export type VesselCheckoutErrorCode = 'NoHarborConnected' | 'NoHarborCheckout';

export interface VesselReadinessResult {
  vesselId: string;
  hasWorkingDirectory: boolean;
  /** Where checks, Workspace, and readiness probes run: the Admiral's working directory or the Harbor's checkout. */
  checkoutPath: string | null;
  /** The Harbor that has the checkout, or null for the Admiral host (or when there is none). */
  harborId: string | null;
  /** That Harbor's name, or null. */
  harborName: string | null;
  /** Why there is no checkout, or null when there is one (or Harbors were not considered). */
  checkoutErrorCode: VesselCheckoutErrorCode | null;
  hasRepositoryContext: boolean;
  workflowProfileId: string | null;
  workflowProfileName: string | null;
  workflowProfileScope: WorkflowProfileScope | null;
  requestedCheckType: CheckRunType | null;
  requestedEnvironmentName: string | null;
  availableCheckTypes: string[];
  currentBranch: string | null;
  hasUncommittedChanges: boolean | null;
  isDetachedHead: boolean | null;
  commitsAhead: number | null;
  commitsBehind: number | null;
  detectedToolchains: string[];
  toolchainProbes: VesselToolchainProbe[];
  deploymentEnvironments: string[];
  deploymentMetadata: VesselDeploymentMetadata | null;
  setupChecklist: VesselSetupChecklistItem[];
  /** At most 200 issues (most severe first when capped); issueCount is the full count. */
  issues: VesselReadinessIssue[];
  issueCount?: number;
  setupChecklistSatisfiedCount: number;
  setupChecklistTotalCount: number;
  errorCount: number;
  warningCount: number;
  isReady: boolean;
}

export interface VesselSetupChecklistItem {
  code: string;
  severity: ReadinessSeverity;
  title: string;
  message: string;
  isSatisfied: boolean;
  actionLabel: string | null;
  actionRoute: string | null;
}

export interface LandingPreviewIssue {
  code: string;
  severity: ReadinessSeverity;
  title: string;
  message: string;
}

export interface LandingPreviewResult {
  /** The configured mode's source, before any landing hold. */
  effectiveLandingModeSource?: 'Voyage' | 'Vessel' | 'Server' | 'BuiltInDefault';
  voyageId?: string | null;
  vesselId: string;
  missionId: string | null;
  sourceBranch: string | null;
  targetBranch: string;
  branchCategory: string;
  targetBranchProtected: boolean;
  protectedBranchMatch: string | null;
  landingMode: string | null;
  branchCleanupPolicy: string | null;
  requirePassingChecksToLand: boolean;
  requirePullRequestForProtectedBranches: boolean;
  requireMergeQueueForReleaseBranches: boolean;
  expectedLandingAction: string | null;
  hasPassingChecks: boolean;
  latestCheckRunId: string | null;
  latestCheckStatus: CheckRunStatus | null;
  latestCheckSummary: string | null;
  isReadyToLand: boolean;
  issues: LandingPreviewIssue[];
  /** Mission previews: the landing mode that applies (voyage, then vessel, then Admiral default). */
  effectiveLandingMode?: string | null;
  /** Mission previews: true when the effective landing mode is None (merge by hand; Land cannot succeed). */
  manualLandingOnly?: boolean;
  /** Mission previews: the mission's status when the preview was computed. */
  missionStatus?: string | null;
}

export interface ArmadaEvent {
  id: string;
  tenantId: string | null;
  eventType: string;
  entityType: string | null;
  entityId: string | null;
  captainId: string | null;
  missionId: string | null;
  vesselId: string | null;
  voyageId: string | null;
  message: string;
  payload: string | null;
  createdUtc: string;
}

export interface MergeEntry {
  id: string;
  tenantId: string | null;
  missionId: string | null;
  vesselId: string | null;
  branchName: string;
  targetBranch: string;
  status: string;
  priority: number;
  batchId: string | null;
  testCommand: string | null;
  testOutput: string | null;
  testExitCode: number | null;
  createdUtc: string;
  lastUpdateUtc: string;
  testStartedUtc: string | null;
  completedUtc: string | null;
}

export interface Dock {
  id: string;
  tenantId: string | null;
  vesselId: string;
  captainId: string | null;
  worktreePath: string | null;
  branchName: string | null;
  active: boolean;
  gitAnchorsJson?: string | null;
  createdUtc: string;
  lastUpdateUtc: string;
}

export interface HealthResult {
  status: string;
  checks: HealthCheck[];
}

export interface HealthCheck {
  name: string;
  status: string;
  message: string;
}

export interface DoctorCheck {
  name: string;
  status: string;
  message: string;
}

export type UpgradeReportStatus = 'Running' | 'Completed' | 'Failed';
export type UpgradeFindingSeverity = 'Info' | 'Warning' | 'Blocker';
export type UpgradeFindingKind =
  | 'PersonaTenantAssigned' | 'PersonaRenamed' | 'NameNotResolved' | 'NameAmbiguous' | 'CaptainRestriction' | 'CaptainPreference'
  | 'ProjectProfile' | 'MuxDirectory' | 'Setting' | 'SettingsTemplate' | 'AutoApprove' | 'DefaultCredential' | 'Backup' | 'Schema'
  | 'Client' | 'TokensInBackup' | 'DefaultCredentialRetired' | 'SystemTenantMoved';

/** Something the upgrade could not keep exactly, or that a person should check. The message is English, as it was recorded. */
export interface UpgradeFinding {
  kind: UpgradeFindingKind;
  severity: UpgradeFindingSeverity;
  subject: string;
  message: string;
  /** Catalog keys of the subject and the message; missing in a report of an older build. */
  subjectKey?: string | null;
  messageKey?: string | null;
  messageParams?: Record<string, string> | null;
  count: number;
}

export interface UpgradeCount {
  name: string;
  count: number;
}

export interface UpgradeMovedEmployee {
  personaId: string;
  personaName: string;
  employeeId: string;
  employeeName: string;
  tenantId: string | null;
  duty: Duty;
  status: EmployeeStatus;
}

export interface UpgradeReportDetail {
  employees: UpgradeMovedEmployee[];
  counts: UpgradeCount[];
  findings: UpgradeFinding[];
  mismatches: string[];
  dropped: string[];
  clearTextFiles: string[];
}

export interface UpgradeReport {
  id: string;
  fromSchemaVersion: number | null;
  toSchemaVersion: number | null;
  fromProductVersion: string | null;
  toProductVersion: string | null;
  status: UpgradeReportStatus;
  failureReason: string | null;
  startedUtc: string;
  completedUtc: string | null;
  detail: UpgradeReportDetail;
}

/** A Harbor that takes no work until a newer one is installed. */
export interface UpgradeHarbor {
  id: string;
  name: string;
  osPlatform: string | null;
}

/** The What Changed page. `report` is null when the server was never upgraded. */
export interface UpgradeReportPage {
  report: UpgradeReport | null;
  show: boolean;
  restricted: boolean;
  harbors: UpgradeHarbor[];
}

export interface DiffResult {
  diff: string;
  branch?: string;
  error?: string;
}

export interface FormattedLogEntry {
  text: string;
  isToolCall: boolean;
  toolName: string | null;
  redacted: boolean;
  truncated: boolean;
}

export interface LogResult {
  log: string;
  lines: number;
  totalLines: number;
  entries?: FormattedLogEntry[];
}

export interface InstructionsResult {
  fileName: string;
  content: string;
}

export interface MuxCaptainOptions {
  schemaVersion: number;
  endpoint: string | null;
  baseUrl: string | null;
  adapterType: string | null;
  temperature: number | null;
  maxTokens: number | null;
  systemPromptPath: string | null;
  approvalPolicy: string | null;
}

export interface MuxEndpointInfo {
  name: string;
  adapterType: string;
  baseUrl: string;
  model: string;
  isDefault: boolean;
  maxTokens: number;
  temperature: number;
  contextWindow: number;
  timeoutMs: number;
  toolsEnabled: boolean;
  headerNames: string[];
  headers: Record<string, string>;
}

/** One page of the saved Mux endpoints, ordered by name (GET /api/v1/runtimes/mux/endpoints). */
export interface MuxEndpointPage extends EnumerationResult<MuxEndpointInfo> {
  contractVersion: number;
  configDirectory: string;
  errorCode: string;
  errorMessage: string;
  /** Harbor whose mux answered, or null when the Admiral ran mux itself. */
  harborId?: string | null;
}

export interface MuxEndpointShowResult {
  contractVersion: number;
  success: boolean;
  configDirectory: string;
  errorCode: string;
  errorMessage: string;
  endpoint: MuxEndpointInfo | null;
}

export interface WorkspaceTreeEntry {
  name: string;
  relativePath: string;
  isDirectory: boolean;
  isEditable: boolean;
  sizeBytes: number | null;
  lastWriteUtc: string;
}

export interface WorkspaceTreeResult extends PageReply {
  vesselId: string;
  rootPath: string;
  currentPath: string;
  parentPath: string | null;
  /** One page of the directory's entries; the paging fields describe the whole directory. */
  entries: WorkspaceTreeEntry[];
}

export interface WorkspaceFileResponse {
  vesselId: string;
  path: string;
  name: string;
  content: string;
  contentHash: string;
  isEditable: boolean;
  isBinary: boolean;
  isLarge: boolean;
  previewTruncated: boolean;
  sizeBytes: number;
  lastWriteUtc: string;
  language: string;
}

export interface WorkspaceSaveRequest {
  path: string;
  content: string;
  expectedHash?: string | null;
}

export interface WorkspaceSaveResult {
  path: string;
  contentHash: string;
  sizeBytes: number;
  lastWriteUtc: string;
  created: boolean;
}

export interface WorkspaceCreateDirectoryRequest {
  path: string;
}

export interface WorkspaceRenameRequest {
  path: string;
  newPath: string;
}

export interface WorkspaceOperationResult {
  path: string;
  newPath?: string | null;
  status: string;
}

export interface WorkspaceSearchMatch {
  path: string;
  lineNumber: number;
  preview: string;
}

export interface WorkspaceSearchResult {
  query: string;
  totalMatches: number;
  truncated: boolean;
  matches: WorkspaceSearchMatch[];
}

export interface WorkspaceChangeEntry {
  path: string;
  status: string;
  originalPath?: string | null;
}

export interface WorkspaceChangesResult extends PageReply {
  branchName: string;
  isDirty: boolean;
  commitsAhead: number;
  commitsBehind: number;
  /** One page of changed files; totalRecords counts every changed file. */
  changes: WorkspaceChangeEntry[];
  error?: string | null;
}

export interface WorkspaceActiveMission {
  missionId: string;
  title: string;
  status: string;
  /** At most 256 paths; scopedFileCount is the full count. */
  scopedFiles: string[];
  scopedFileCount: number;
}

export interface WorkspaceStatusResult {
  vesselId: string;
  hasWorkingDirectory: boolean;
  rootPath?: string | null;
  branchName?: string | null;
  isDirty: boolean;
  commitsAhead?: number | null;
  commitsBehind?: number | null;
  /** The missions themselves are paged with listWorkspaceActiveMissions. */
  activeMissionCount: number;
  error?: string | null;
}

export interface RequestHistoryEntry {
  id: string;
  tenantId: string | null;
  userId: string | null;
  credentialId: string | null;
  principalDisplay: string | null;
  authMethod: string | null;
  method: string;
  route: string;
  routeTemplate: string | null;
  queryString: string | null;
  statusCode: number;
  durationMs: number;
  requestSizeBytes: number;
  responseSizeBytes: number;
  requestContentType: string | null;
  responseContentType: string | null;
  isSuccess: boolean;
  clientIp: string | null;
  correlationId: string | null;
  createdUtc: string;
}

export interface RequestHistoryDetail {
  requestHistoryId: string;
  pathParamsJson: string | null;
  queryParamsJson: string | null;
  requestHeadersJson: string | null;
  responseHeadersJson: string | null;
  requestBodyText: string | null;
  responseBodyText: string | null;
  requestBodyTruncated: boolean;
  responseBodyTruncated: boolean;
}

export interface RequestHistoryRecord {
  entry: RequestHistoryEntry;
  detail: RequestHistoryDetail | null;
}

export interface RequestHistorySummaryBucket {
  bucketStartUtc: string;
  bucketEndUtc: string;
  totalCount: number;
  successCount: number;
  failureCount: number;
  averageDurationMs: number;
}

export interface RequestHistorySummaryResult {
  totalCount: number;
  successCount: number;
  failureCount: number;
  successRate: number;
  averageDurationMs: number;
  fromUtc: string | null;
  toUtc: string | null;
  bucketMinutes: number;
  buckets: RequestHistorySummaryBucket[];
}

export interface RequestHistoryQuery extends PageParams {
  tenantId?: string | null;
  userId?: string | null;
  credentialId?: string | null;
  principal?: string | null;
  method?: string | null;
  route?: string | null;
  statusCode?: number | null;
  isSuccess?: boolean | null;
  fromUtc?: string | null;
  toUtc?: string | null;
  bucketMinutes?: number;
}

/** SourceType values written by the server's HistoricalTimelineService. */
export type HistoricalTimelineSourceType =
  | 'Objective'
  | 'Mission'
  | 'Voyage'
  | 'MergeEntry'
  | 'CheckRun'
  | 'Release'
  | 'Deployment'
  | 'Incident'
  | 'RunbookExecution'
  | 'Event'
  | 'Request';

export interface HistoricalTimelineEntry {
  id: string;
  sourceType: HistoricalTimelineSourceType;
  sourceId: string;
  entityType: string | null;
  entityId: string | null;
  objectiveId: string | null;
  vesselId: string | null;
  environmentId: string | null;
  deploymentId: string | null;
  incidentId: string | null;
  missionId: string | null;
  voyageId: string | null;
  actorId: string | null;
  actorDisplay: string | null;
  title: string;
  description: string | null;
  status: string | null;
  severity: string | null;
  route: string | null;
  occurredUtc: string;
  metadataJson: string | null;
}

export interface HistoricalTimelineQuery extends PageParams {
  tenantId?: string | null;
  userId?: string | null;
  objectiveId?: string | null;
  vesselId?: string | null;
  environmentId?: string | null;
  deploymentId?: string | null;
  incidentId?: string | null;
  postmortemOnly?: boolean;
  /** When true, GET/HEAD/OPTIONS request-history entries are left out (dashboard polling). */
  excludeReadRequests?: boolean;
  missionId?: string | null;
  voyageId?: string | null;
  actor?: string | null;
  text?: string | null;
  sourceTypes?: string[];
  fromUtc?: string | null;
  toUtc?: string | null;
  /** Server ordering by occurrence time: CreatedDescending (newest first, default) or CreatedAscending. */
  order?: 'CreatedAscending' | 'CreatedDescending';
}

/**
 * A mission dispatched on its own. The fields that tie the missions of one voyage together are not here: the Admiral
 * refuses them outside a voyage.
 */
export type MissionDispatchRequest = Omit<DispatchRequest, 'key' | 'parentKey' | 'ownedPaths' | 'estimate' | 'verifier'>;

/** One mission of a voyage request. */
export interface DispatchRequest {
  /** The vessel; not needed for a Scratch or None mission dispatched on its own. */
  vesselId?: string;
  /** Where the mission runs: Dock (default), Scratch or None. */
  workspaceKind?: WorkspaceKind;
  /** What a Scratch workspace starts with. */
  workspace?: ScratchWorkspaceRequest | null;
  title: string;
  description?: string;
  priority?: number;
  /** Names this mission so a later one in the same voyage request can build on it. */
  key?: string;
  /** Key of an earlier mission in the request that this one builds on. */
  parentKey?: string;
  branchStrategy?: 'New' | 'ContinueParent' | 'ForkFromParent';
  /** Files or directories this mission may change. */
  ownedPaths?: string[];
  /** Employee for this mission; when every mission names one and no pipeline is chosen, each runs as one step with it. */
  employee?: string;
  /** Duty for this mission; without it the employee's default duty. */
  duty?: Duty | null;
  /** Implementation (default), or the read-only report modes Audit and Research. */
  mode?: 'Implementation' | 'Audit' | 'Research';
  /** Who runs this mission's first stage (1.6.0); wins over a requested captain. */
  captainTarget?: CaptainTarget | null;
  /** Lowest capability tier of the captain that runs it. */
  tier?: CaptainTier | null;
  /** Size of the work. With an estimate or a verifier on any mission, the voyage passes the fit check first (PlanDoesNotFit). */
  estimate?: SliceEstimate | null;
  /** Employee that does the verifying stages of this mission; never its builder. */
  verifier?: string | null;
}




export interface VoyageCreateRequest {
  approvalOptions?: RunApprovalOptions | null;
  title: string;
  description?: string;
  vesselId?: string;
  pipelineId?: string;
  pipeline?: string;
  missions: DispatchRequest[];
  selectedPlaybooks?: SelectedPlaybook[];
  objectiveId?: string;
  captainAssignments?: CaptainAssignmentOverride[];
  /** Landing mode for the voyage's missions; omitted to inherit the vessel's mode, then the global default. */
  landingMode?: string;
  /** Default captain target for every mission that names neither its own target nor a requested captain (1.6.0). */
  captainTarget?: CaptainTarget | null;
  /** Create the voyage empty (missions: []) and add its missions later with their voyageId. Otherwise vesselId and one mission are required. */
  draft?: boolean;
}

export interface TransitionRequest {
  status: string;
}

export type CaptainSelectionStrategy = 'FirstAvailable' | 'MostRemainingAllowance' | 'MostUsedAllowance' | 'Fastest';
export interface UsageSelectionSettings {
  mode: 'Disabled' | 'Observe' | 'Enforce';
  strategy: CaptainSelectionStrategy;
  unknownUsageBehavior: 'AllowDeprioritized' | 'Wait';
  reservePercent: number;
  comfortableHeadroomPercent: number;
  perAttemptReservationPercent: number;
  maximumFreshnessSeconds: number;
  unknownRetrySeconds: number;
  providerCooldownSeconds: number;
  settlementLagSeconds: number;
  maximumUnsettledSeconds: number;
  decisionRetentionDays: number;
  maximumCandidates: number;
  /** Hours of API-key token spend used to rank API-key logins (1 to 168, default 5). */
  apiKeyWindowHours?: number;
}
export interface UsageSelectionCapabilities {
  strategies: CaptainSelectionStrategy[];
  observeAvailable: boolean;
  enforcementAvailable: boolean;
  appliedLive: boolean;
  environmentOverride: boolean;
  source: string;
}
export interface SettingsData {
  usageSelection?: UsageSelectionSettings;
  usageSelectionRevision?: number;
  expectedUsageSelectionRevision?: number;
  usageSelectionCapabilities?: UsageSelectionCapabilities;
  storage?: import('./storage.ts').StorageSettings;
  /** Server-wide account usage capture group (GlobalAdmin edits it; disabled by default). */
  usageCapture?: UsageCaptureSettings;
  /** Runtime login verification, renewal and identity display (1.6.0). */
  runtimeLogins?: RuntimeLoginSettings;
  /** How this server serves its employees over A2A. Read from settings.json at start; saving settings does not change it. */
  a2A?: A2ASettings;
  dataRetentionDays?: number;
  requestHistoryRetentionDays?: number;
  [key: string]: unknown;
}

/** The `a2a` section of settings.json (AG-4.6). */
export interface A2ASettings {
  enabled: boolean;
  /** The address the Agent Cards name; without one a card names the address it was fetched from. */
  publicBaseUrl?: string | null;
  /** `JSONRPC`, `HTTP+JSON` or both. */
  bindings: string[];
  maxMessageBytes: number;
  /** How many days a rotated signing key still verifies a card. */
  previousKeyDays: number;
}

export interface BatchDeleteRequest {
  ids: string[];
}

export interface BatchDeleteResult {
  deleted: number;
  skipped: { id: string; reason: string }[];
}

/** Result of a bulk delete of conversations: deleted IDs plus skipped IDs and the reason each was skipped. */
export interface ConversationDeleteMultipleResult {
  status?: string;
  deleted: number;
  deletedIds: string[];
  skipped: { id: string; reason: string }[];
}

export interface StatusSnapshot {
  health?: string;
  captains?: number;
  activeMissions?: number;
  [key: string]: unknown;
}

export interface WebSocketMessage {
  type: string;
  data?: unknown;
  message?: string;
  timestamp?: string;
}

export interface PromptTemplate {
  id: string;
  tenantId: string | null;
  userId: string | null;
  scope: ScopeEnum;
  name: string;
  description: string | null;
  category: string;
  content: string;
  isBuiltIn: boolean;
  active: boolean;
  createdUtc: string;
  lastUpdateUtc: string;
}

/** Ordered captain matcher. For ApiEndpoint, endpoint is the exact managed inference endpoint ID;
 * for Mux it is a case-insensitive endpoint name. Other runtimes cannot set endpoint. */
export interface EmployeeCaptainPriority {
  runtime?: string | null;
  model?: string | null;
  endpoint?: string | null;
  minimumTier?: string | null;
  /** An exact captain (1.6.0); ANDed with the other fields. */
  captainId?: string | null;
  /** An exact runtime login (1.6.0); ANDed with the other fields. */
  loginId?: string | null;
}

export type EmployeePriorityAvailability = 'FallThrough' | 'WaitForFirstPriority';
export type EmployeePriorityExhaustion = 'Wait' | 'UseEligibleCaptain';

// ---- Employees and the organization (2.0.0) ----

export type Duty = 'General' | 'Plan' | 'Specify' | 'Build' | 'Test' | 'Lint' | 'ReviewUsability' | 'Judge' | 'Record' | 'Manage' | 'Converse' | 'Research' | 'Triage' | 'Release' | 'Operate' | 'SecurityReview' | 'Document';
export type EmployeeStatus = 'Active' | 'Frozen' | 'Retired';
export type EmployeeRevisionOrigin = 'Person' | 'PersonDirected' | 'SelfInitiated' | 'Manifest' | 'Upgrade';

/** The part of an employee that a revision keeps. */
export interface EmployeeDefinition {
  description: string | null;
  promptTemplateName: string;
  duties: Duty[];
  defaultCaptainId: string | null;
  captainPriorities: EmployeeCaptainPriority[];
  /** Captains to move up through when one cannot finish, lowest rung first. */
  ladder: EmployeeCaptainPriority[];
  selectionStrategy: CaptainSelectionStrategy | null;
  priorityAvailability: EmployeePriorityAvailability;
  priorityExhaustion: EmployeePriorityExhaustion;
  firstResponseTimeoutMs: number | null;
  stageBudgetMinutes: number | null;
  overrunAction: StageOverrunAction | null;
  turnSettings?: ExecutiveTurnSettings | null;
  /** A JSON Schema of what the employee takes, as text (2.0.0). An update with an empty string removes it. */
  inputSchema?: string | null;
  /** A JSON Schema of what it submits, as text (2.0.0). An update with an empty string removes it. */
  resultSchema?: string | null;
  /** Checks of its finished stages that need no repository (2.0.0). An update with an empty list removes them. */
  outputChecks?: StageOutputCheck[] | null;
}

/** A check of a finished stage that needs no repository (Armada.Core.Models.StageOutputCheck, 2.0.0). */
export interface StageOutputCheck {
  kind: 'SchemaValid' | 'ArtifactPresent' | 'LinksResolve' | 'LengthWithin';
  /** Most characters, for `LengthWithin`. */
  limit?: number | null;
}

/** How a tool server is reached (2.0.0). */
export type ToolServerTransport = 'Stdio' | 'Http';
/** What the tools of a tool server can do, as a person assigned it (2.0.0). */
export type ToolServerEffectClass = 'ReadOnly' | 'Writes' | 'Outward';
/** What the last probe of a tool server found (2.0.0). */
export type ToolServerHealth = 'Unknown' | 'Healthy' | 'Unhealthy' | 'NotProbed';

/** An environment variable or header of a tool server, taken from a vault secret. Never a value. */
export interface ToolServerSecretReference {
  name: string;
  /** The secret's id, or its name in a request. */
  secret: string;
}

/** An MCP server that employees may be given (Armada.Core.Models.ToolServer, 2.0.0). */
export interface ToolServer {
  id: string;
  tenantId: string;
  name: string;
  description: string | null;
  transport: ToolServerTransport;
  command: string | null;
  arguments: string[];
  url: string | null;
  environment: ToolServerSecretReference[];
  headers: ToolServerSecretReference[];
  /** The tools runs may use; empty allows every tool. */
  allowedTools: string[];
  /** `admiral` or Harbor ids. */
  hosts: string[];
  effectClass: ToolServerEffectClass;
  health: ToolServerHealth;
  healthMessage: string | null;
  probedTools: string[];
  lastProbeUtc: string | null;
  createdByUserId: string | null;
  createdUtc: string;
  lastUpdateUtc: string;
}

/** POST and PUT /api/v1/tool-servers. A new server needs a name, a transport, an effect class and a command or URL. */
export interface ToolServerRequest {
  name?: string;
  description?: string;
  transport?: ToolServerTransport;
  command?: string;
  arguments?: string[];
  url?: string;
  environment?: ToolServerSecretReference[];
  headers?: ToolServerSecretReference[];
  allowedTools?: string[];
  hosts?: string[];
  effectClass?: ToolServerEffectClass;
}

/** What a probe of a tool server found (2.0.0). */
export interface ToolServerProbeResult {
  toolServerId: string;
  health: ToolServerHealth;
  message: string;
  tools: string[];
  probedUtc: string;
  durationMs: number;
}

/** A tool server given to an employee (2.0.0). */
export interface EmployeeToolGrant {
  employeeId: string;
  toolServerId: string;
  toolServerName: string;
  effectClass: ToolServerEffectClass;
  grantedByUserId: string | null;
  createdUtc: string;
}

/** The tool servers of an employee (2.0.0). */
export interface EmployeeToolGrants {
  employeeId: string;
  grants: EmployeeToolGrant[];
}

/** A definition as a revision keeps it. */
export interface EmployeeRevisionDefinition extends EmployeeDefinition {
  /** Text of the prompt template when the revision was written; a rollback never writes it back. */
  promptTemplateContent?: string | null;
}

/** How the turns of an executive differ from the server's `executives` settings; a missing field follows the server. */
export interface ExecutiveTurnSettings {
  historyTurns?: number | null;
  turnTimeoutMinutes?: number | null;
  narrateMilestones?: boolean | null;
  narrationTimeoutSeconds?: number | null;
  reportResultsOnCompletion?: boolean | null;
}

export interface Employee extends EmployeeDefinition {
  id: string;
  tenantId: string | null;
  /** Unique in the tenant and kept through a rename; the last part of its A2A address (2.0.0). */
  handle?: string | null;
  userId: string | null;
  scope: ScopeEnum;
  name: string;
  title: string | null;
  /** Manager, or null for a root. */
  parentEmployeeId: string | null;
  /** Person a root answers to. */
  ownerUserId: string | null;
  createdByEmployeeId: string | null;
  createdByUserId: string | null;
  status: EmployeeStatus;
  /** Every manager may give it work. */
  shared: boolean;
  /** How its runs handle CLI tool calls that need permission; null inherits. Changed only with setEmployeeCliPermissionPolicy. */
  cliPermissionPolicy?: CliPermissionPolicy | null;
  hasOffice: boolean;
  isBuiltIn: boolean;
  runtimeKind: string;
  exposure: string;
  currentRevisionId: string | null;
  changeNumber: number;
  createdUtc: string;
  lastUpdateUtc: string;
}

/** Why a definition changes, kept on the revision. */
export interface EmployeeChangeNote {
  reason?: string | null;
  evidence?: string[] | null;
}

/** POST /api/v1/employees. The server sets everything that is not here. */
export interface EmployeeCreateRequest extends EmployeeChangeNote {
  name: string;
  title?: string | null;
  description?: string | null;
  parentEmployeeId?: string | null;
  ownerUserId?: string | null;
  scope?: ScopeEnum | null;
  shared?: boolean | null;
  promptTemplateName?: string | null;
  duties?: Duty[] | null;
  defaultCaptainId?: string | null;
  captainPriorities?: EmployeeCaptainPriority[] | null;
  ladder?: EmployeeCaptainPriority[] | null;
  selectionStrategy?: CaptainSelectionStrategy | null;
  priorityAvailability?: EmployeePriorityAvailability;
  priorityExhaustion?: EmployeePriorityExhaustion;
  firstResponseTimeoutMs?: number | null;
  stageBudgetMinutes?: number | null;
  overrunAction?: StageOverrunAction | null;
  turnSettings?: ExecutiveTurnSettings | null;
  /** A JSON Schema of what the employee takes, as text (2.0.0). An update with an empty string removes it. */
  inputSchema?: string | null;
  /** A JSON Schema of what it submits, as text (2.0.0). An update with an empty string removes it. */
  resultSchema?: string | null;
  /** Checks of its finished stages that need no repository (2.0.0). An update with an empty list removes them. */
  outputChecks?: StageOutputCheck[] | null;
}

/** PUT /api/v1/employees/{id}. A field left out keeps its value; null clears the manager, the captain, the strategy and the limits. */
export interface EmployeeUpdateRequest extends EmployeeChangeNote {
  name?: string | null;
  title?: string | null;
  description?: string | null;
  parentEmployeeId?: string | null;
  ownerUserId?: string | null;
  scope?: ScopeEnum | null;
  shared?: boolean | null;
  promptTemplateName?: string | null;
  duties?: Duty[] | null;
  defaultCaptainId?: string | null;
  captainPriorities?: EmployeeCaptainPriority[] | null;
  ladder?: EmployeeCaptainPriority[] | null;
  selectionStrategy?: CaptainSelectionStrategy | null;
  priorityAvailability?: EmployeePriorityAvailability | null;
  priorityExhaustion?: EmployeePriorityExhaustion | null;
  firstResponseTimeoutMs?: number | null;
  stageBudgetMinutes?: number | null;
  overrunAction?: StageOverrunAction | null;
  turnSettings?: ExecutiveTurnSettings | null;
  /** A JSON Schema of what the employee takes, as text (2.0.0). An update with an empty string removes it. */
  inputSchema?: string | null;
  /** A JSON Schema of what it submits, as text (2.0.0). An update with an empty string removes it. */
  resultSchema?: string | null;
  /** Checks of its finished stages that need no repository (2.0.0). An update with an empty list removes them. */
  outputChecks?: StageOutputCheck[] | null;
}

export interface EmployeeQuery extends PageParams {
  order?: 'CreatedAscending' | 'CreatedDescending';
  createdAfter?: string | null;
  createdBefore?: string | null;
  status?: EmployeeStatus | null;
  excludeRetired?: boolean;
  duty?: Duty | null;
  /** Only the direct reports of this employee. */
  parentEmployeeId?: string | null;
  shared?: boolean | null;
  hasOffice?: boolean | null;
  isBuiltIn?: boolean | null;
}

export interface EmployeeRevisionQuery extends PageParams {
  order?: 'CreatedAscending' | 'CreatedDescending';
  createdAfter?: string | null;
  createdBefore?: string | null;
}

export interface EmployeeRevision {
  id: string;
  tenantId: string | null;
  employeeId: string;
  number: number;
  state: 'Draft' | 'Trial' | 'Active' | 'Superseded' | 'RolledBack';
  origin: EmployeeRevisionOrigin;
  authorUserId: string | null;
  authorEmployeeId: string | null;
  directedByUserId: string | null;
  reason: string | null;
  evidence: string[];
  definition: EmployeeRevisionDefinition;
  contentHash: string;
  /** The revision a rollback restored. */
  restoredRevisionId: string | null;
  createdUtc: string;
}

/** One duty, with what Armada expects of a stage that carries it. */
export interface EmployeeDuty {
  duty: Duty;
  /** What the stage submits; null is a free-form result. */
  outputContract: 'Plan' | 'Verdict' | 'Result' | null;
  requiredSections: string[];
  tools: string[];
  verifies: boolean;
  runsAs: 'Mission' | 'Turn';
}

export interface EmployeeDuties {
  employeeId: string;
  duties: EmployeeDuty[];
}

/** A measured share with its counts and 95 percent interval. The three are null when nothing was measured. */
export interface TrackRecordRate {
  count: number;
  of: number;
  rate: number | null;
  lower: number | null;
  upper: number | null;
}

/** What an employee did for one duty, captain, model and revision. The weights are the same sums halved every `halfLifeDays`. */
export interface EmployeeTrackRecord {
  employeeId: string;
  duty: string;
  captainId: string | null;
  profileKey: string;
  revisionId: string | null;
  tenantId: string;
  model: string | null;
  sampleCount: number;
  successCount: number;
  noOpCount: number;
  toolValidCount: number;
  repairCount: number;
  judgedCount: number;
  judgePassCount: number;
  sampleWeight: number;
  successWeight: number;
  noOpWeight: number;
  toolValidWeight: number;
  repairWeight: number;
  judgedWeight: number;
  judgePassWeight: number;
  halfLifeDays: number;
  weightedAtUtc: string;
  firstOutcomeUtc: string;
  lastOutcomeUtc: string;
}

/** How well a verifying employee catches seeded defects on one captain, model and revision. */
export interface ReviewerDetection {
  employeeId: string;
  duty: string;
  captainId: string;
  modelIdentity: string;
  revisionId: string | null;
  defectiveChanges: number;
  cleanChanges: number;
  /** Changes for which no review came back. They are in neither rate. */
  unreviewed: number;
  falseFindings: number;
  /** Seeded defects reported over seeded defects present. */
  detectionRate: TrackRecordRate;
  /** Clean changes reported as defective over clean changes reviewed. */
  falsePositiveRate: TrackRecordRate;
  firstReviewUtc: string;
  lastReviewUtc: string;
}

export interface FindingTally {
  raised: number;
  upheld: number;
  notUpheld: number;
  unsettled: number;
}

export interface EmployeeTrackRecordReport {
  employeeId: string;
  employeeName: string;
  records: EmployeeTrackRecord[];
  /** Empty until a battery has measured the employee. */
  detection: ReviewerDetection[];
  findings: FindingTally;
  /** Findings upheld over findings raised. */
  precision: TrackRecordRate;
}

export interface OrganizationTreeNode {
  employee: Employee;
  depth: number;
  /** The worst of its latest report and what Armada measured. */
  health?: ReportHealth;
  healthReasons?: string[];
  /** When it wakes by itself next and why; null where the tree is read without it. */
  nextWake?: NextWake | null;
  reports: OrganizationTreeNode[];
}

/** POST /api/v1/captain-selection/employee-priorities/preview: a stored employee (id or name), or an unsaved list. */
export interface EmployeePriorityPreviewRequest {
  employee?: string | null;
  duty?: Duty | null;
  captainPriorities?: EmployeeCaptainPriority[] | null;
  priorityAvailability?: EmployeePriorityAvailability | null;
  priorityExhaustion?: EmployeePriorityExhaustion | null;
  vesselId?: string | null;
  tier?: CaptainTier | null;
}

export interface EmployeePriorityPreview {
  employeeId: string | null;
  employeeName: string | null;
  duty: Duty;
  unsaved: boolean;
  priorityAvailability: EmployeePriorityAvailability;
  priorityExhaustion: EmployeePriorityExhaustion;
  generalFallback: boolean;
  selectedIndex?: number | null;
  captainCount: number;
  evaluatedUtc: string;
  priorities: EmployeePriorityMatch[];
}

/** employee.changed WebSocket payload. Reports moved by a retirement raise none of their own. */
export interface EmployeeChange {
  employeeId: string;
  name: string;
  kind: 'Created' | 'Updated' | 'RolledBack' | 'Retired';
  status: EmployeeStatus;
  parentEmployeeId: string | null;
  revisionId: string | null;
  changedUtc: string;
}

export interface Pipeline {
  id: string;
  tenantId: string | null;
  userId: string | null;
  scope: ScopeEnum;
  name: string;
  description: string | null;
  stages: PipelineStage[];
  isBuiltIn: boolean;
  active: boolean;
  /** Judge strength rule (RS-8.7); null means off (pipelines stored before 1.5.0). New pipelines default to Wait. */
  judgeStrength?: JudgeStrengthPolicy | null;
  /** Most slices the Architect may plan (R17-5.2): null uses the size probe's recommendation, 0 is unlimited. Absent on older servers. */
  maxArchitectSlices?: number | null;
  /** Most slices of one plan that run at once (R17-5.14): null uses the server's MaxParallelSlices, 0 is no slice limit. Absent on older servers. */
  maxParallelSlices?: number | null;
  /** True for a stage list composed for one voyage; not in the catalog. Absent before 2.0.0. */
  isComposed?: boolean;
  /** Employee whose run composed it, or null for a person. */
  composedByEmployeeId?: string | null;
  /** The voyage a composed pipeline ran. */
  composedForVoyageId?: string | null;
  createdUtc: string;
  lastUpdateUtc: string;
}

/** Judge strength rule of a pipeline (Armada.Core.Enums.JudgeStrengthPolicyEnum). */
export type JudgeStrengthPolicy = 'Off' | 'Wait' | 'ProceedAndFlag';

export interface PipelineStage {
  id: string;
  pipelineId: string | null;
  order: number;
  employeeName: string;
  employeeId?: string | null;
  duty?: Duty | null;
  isOptional: boolean;
  description: string | null;
  requiresReview: boolean;
  reviewDenyAction: 'RetryStage' | 'FailPipeline';
  /** Who runs this stage (1.6.0); a mission target or a voyage assignment for the employee wins over it. */
  captainTarget?: CaptainTarget | null;
  /** First-response timeout for this stage in milliseconds (1.7.0); null inherits from the employee, captain, endpoint or server. */
  firstResponseTimeoutMs?: number | null;
  /** Run-time budget for this stage in minutes (1.7.0), counted across relaunches and not while waiting; null inherits. */
  stageBudgetMinutes?: number | null;
  /** What happens when the stage overruns (1.7.0); null inherits (server default RerouteThenTierUp). */
  overrunAction?: StageOverrunAction | null;
}

/** What Armada does when a stage exceeds its budget or keeps missing its first-response timeout (1.7.0). */
export type StageOverrunAction = 'RerouteThenTierUp' | 'WarnOnly' | 'Fail';

/** Observed time to first response of a captain or endpoint over its recent stage attempts (1.7.0). Display only. */
export interface FirstResponseObservation {
  subjectId: string;
  subjectKind: 'captain' | 'endpoint';
  window: number;
  samples: number;
  p50Ms: number | null;
  p95Ms: number | null;
  maxMs: number | null;
  computedUtc: string;
}

/** Observed stage duration of one captain for one employee (R17-5.17). */
export interface StageDurationObservation {
  captainId: string;
  employeeName: string;
  employeeId?: string | null;
  duty?: Duty | null;
  samples: number;
  p50Ms: number | null;
  p95Ms: number | null;
  ranked: boolean;
  fleetMedianMs: number | null;
  slow: boolean;
}

/** Observed stage durations of one captain, per employee (R17-5.20). */
export interface CaptainStageSpeed {
  captainId: string;
  window: number;
  employees: StageDurationObservation[];
  slow: boolean;
  computedUtc: string;
}

/** Observed stage durations of every captain with completed stages (R17-5.20). */
export interface StageSpeedReport {
  window: number;
  minimumSamples: number;
  slowFactor: number;
  captains: CaptainStageSpeed[];
  computedUtc: string;
}

export type EntityType = 'fleets' | 'vessels' | 'captains' | 'missions' | 'voyages' | 'events' | 'docks' | 'merge-queue' | 'employees' | 'prompt-templates' | 'pipelines' | 'playbooks' | 'releases' | 'environments' | 'deployments' | 'incidents' | 'runbooks';

export type HarborConnectionStatus = 'Unknown' | 'Connected' | 'Degraded' | 'Disconnected';

export interface HarborCapability {
  name: string;
  available: boolean;
  detail: string | null;
}

export interface Harbor {
  id: string;
  tenantId: string | null;
  userId: string | null;
  name: string;
  capabilities: HarborCapability[];
  connectionStatus: HarborConnectionStatus;
  maxConcurrentJobs: number;
  enabled: boolean;
  protocolVersion: string | null;
  osPlatform: string | null;
  architecture: string | null;
  lastSeenUtc: string | null;
  lastConnectedUtc: string | null;
  createdUtc: string;
  lastUpdateUtc: string;
  /** Runs only missions that name this Harbor or that receive a secret there; absent on older servers. */
  publishingHost?: boolean;
  /** Capability flags this Admiral expects that the Harbor did not advertise; absent on older servers. */
  missingCapabilities?: string[];
  /** True when the Harbor is missing an expected capability flag and runs earlier behavior for it. */
  updateRecommended?: boolean;
}

/** One captain launch the Admiral recorded on a Harbor. */
export interface HarborJobRecord {
  id: string;
  jobId: string;
  harborId: string;
  tenantId?: string | null;
  kind: string;
  runtime: string;
  model?: string | null;
  missionId?: string | null;
  captainId?: string | null;
  launchedUtc: string;
  startedUtc?: string | null;
  firstOutputUtc?: string | null;
  endedUtc?: string | null;
  timeToFirstOutputMs?: number | null;
  durationMs?: number | null;
  exitCode?: number | null;
  outcome: string;
  stopRequested: boolean;
  createdUtc: string;
  lastUpdateUtc: string;
}

/** Result of asking a Harbor to stop one job. */
export interface HarborJobStopResult {
  status: 'Requested' | 'AlreadyEnded' | 'HarborNotConnected' | 'NotFound';
  job?: HarborJobRecord | null;
  message: string;
}

export type HarborMetricsRange = '1h' | '24h' | '7d';
export type HarborLinkSegmentState = 'Unknown' | 'Connected' | 'Reconnecting' | 'Down';

export interface HarborJobBucket {
  bucketStartUtc: string;
  missionsFinished: number;
  missionsFailed: number;
  interactiveFinished: number;
  interactiveFailed: number;
}

export interface HarborJobMetrics {
  buckets: HarborJobBucket[];
  missionsFinished: number;
  missionsFailed: number;
  interactiveFinished: number;
  interactiveFailed: number;
  running: number;
}

export interface HarborConcurrencyBucket {
  bucketStartUtc: string;
  peak: number;
  average: number;
}

export interface HarborSlotMetrics {
  maxConcurrentJobs: number;
  buckets: HarborConcurrencyBucket[];
  peak: number;
  average: number;
}

export interface HarborLaunchSpeed {
  runtime: string;
  jobCount: number;
  /** True for the aggregate of the runtimes past the first 15 (runtime is "Other"). */
  isOther?: boolean;
  /** Runtimes this entry combines (1, or more for the Other aggregate). */
  runtimeCount?: number;
  firstOutputCount: number;
  firstOutputMedianMs: number | null;
  firstOutputP95Ms: number | null;
  durationCount: number;
  durationMedianMs: number | null;
  durationP95Ms: number | null;
  firstOutputMedianMsByBucket: (number | null)[];
}

export interface HarborLinkSegment {
  state: HarborLinkSegmentState;
  startUtc: string;
  endUtc: string;
}

export interface HarborRoundTripBucket {
  bucketStartUtc: string;
  heartbeatCount: number;
  sampleCount: number;
  averageMs: number | null;
  maxMs: number | null;
}

export interface HarborLinkMetrics {
  /** At most 1000; above that the timeline is shown at bucket resolution and segmentsCoalesced is true. */
  segments: HarborLinkSegment[];
  segmentsCoalesced?: boolean;
  rawSegmentCount?: number;
  roundTrip: HarborRoundTripBucket[];
  connectedPercent: number | null;
  disconnects: number;
  reconnectCount: number | null;
  lastReconnectUtc: string | null;
  roundTripMedianMs: number | null;
}

export interface HarborTokenSeries {
  runtime: string;
  model: string;
  inputTokens: number;
  outputTokens: number;
  cachedTokens: number;
  totalTokens: number;
  /** True for the aggregate of the series past the top 19 (runtime and model are "other"). */
  isOther?: boolean;
  /** Series this entry combines (1, or more for the other aggregate). */
  seriesCount?: number;
}

export interface HarborTokenBucket {
  bucketStartUtc: string;
  inputTokens: number;
  outputTokens: number;
  cachedTokens: number;
  totalTokens: number;
  series: HarborTokenSeries[];
}

export interface HarborTokenMetrics {
  buckets: HarborTokenBucket[];
  series: HarborTokenSeries[];
  inputTokens: number;
  outputTokens: number;
  cachedTokens: number;
  totalTokens: number;
  recordCount: number;
  estimatedCount: number;
}

/** One employee's use of a Harbor over the window. The entries add up to the Harbor's jobs, seats and tokens. */
export interface HarborEmployeeMetrics {
  /** Null for work of no employee and for the entry of the others. */
  employeeId?: string | null;
  employeeName: string;
  isUnattributed: boolean;
  /** Employees past the limit, and those the caller may not see. */
  isOther: boolean;
  employeeCount: number;
  jobCount: number;
  running: number;
  seatMs: number;
  peakSeats: number;
  averageSeatsByBucket: number[];
  tokenRecordCount: number;
  estimatedCount: number;
  inputTokens: number;
  outputTokens: number;
  cachedTokens: number;
  totalTokens: number;
  totalTokensByBucket: number[];
  firstOutputCount: number;
  firstOutputMedianMs?: number | null;
  /** Null below 5 measured launches. */
  firstOutputP95Ms?: number | null;
  firstOutputMedianMsByBucket: (number | null)[];
}

/** GET /api/v1/harbors/{id}/metrics: every series shares the same buckets (fromUtc, bucketMinutes, bucketCount). */
export interface HarborMetrics {
  harborId: string;
  harborName: string;
  range: HarborMetricsRange;
  fromUtc: string;
  toUtc: string;
  bucketMinutes: number;
  bucketCount: number;
  generatedUtc: string;
  connectionStatus: HarborConnectionStatus;
  jobs: HarborJobMetrics;
  slots: HarborSlotMetrics;
  launchSpeed: HarborLaunchSpeed[];
  link: HarborLinkMetrics;
  tokens: HarborTokenMetrics;
  /** Most seat time first, at most 20. */
  employees?: HarborEmployeeMetrics[];
  /** Why there are no employees, for a caller who may not see them. */
  employeesWithheld?: string | null;
}

export type ModelEndpointKind = 'Embedding' | 'Inference';
export type ModelProvider = 'Ollama' | 'OpenAI' | 'OpenAICompatible' | 'Anthropic' | 'Gemini' | 'VoyageAI' | 'AzureOpenAI' | 'VertexAI' | 'Bedrock' | 'OllamaCloud' | 'XAI';
export type EndpointHealthStatus = 'Unknown' | 'Healthy' | 'Unhealthy';

/**
 * How a model endpoint sends its secret (the write-only apiKey). ProviderDefault sends it the way the provider
 * expects (Bearer, x-api-key, x-goog-api-key, api-key, service-account JSON, or AWS SigV4); VertexAI and Bedrock
 * sign requests and accept only ProviderDefault.
 */
export type ModelEndpointAuthType = 'ProviderDefault' | 'None' | 'Bearer' | 'Basic' | 'Header' | 'QueryParameter';

/** An extra header sent on every request. Reads return value null with hasValue; values are secret. */
export interface ModelEndpointHeader {
  name: string;
  /** Write: the value to store; null or omitted keeps the stored value of the header with the same name. */
  value?: string | null;
  /** Read: whether a value is stored. */
  hasValue?: boolean;
}

export interface ModelEndpointHealthRecord {
  timestampUtc: string;
  success: boolean;
}

/** Whether an API captain endpoint streams model responses. */
export type InferenceStreamingMode = 'Automatic' | 'On' | 'Off';

export interface InferenceOptions {
  toolsEnabled: boolean;
  readOnlyTools: boolean;
  mcpToolsEnabled: boolean;
  /** Null permits all otherwise eligible tools; [] permits none. Names are case sensitive. */
  allowedTools: string[] | null;
  maxIterations: number;
  maxTokens: number | null;
  temperature: number | null;
  topP: number | null;
  requireHarbor: boolean;
  /** Ollama num_ctx; null uses the model default. */
  contextLength?: number | null;
  /** Missions allowed at once against this base URL; null is unlimited. */
  maxConcurrentMissions?: number | null;
  /**
   * Automatic streams on OpenAI-compatible, Ollama and Ollama Cloud endpoints (on a Harbor only when it advertises
   * api-inference-streaming-v1); On and Off always win. Absent on servers before 1.5.0.
   */
  streamingMode?: InferenceStreamingMode;
  /** Compatibility form: true when streamingMode is On. Keep it equal to streamingMode === 'On' when sending. */
  streaming?: boolean;
  /** Deadline for the model to start responding (model load, prompt evaluation); null uses the request timeout. */
  firstResponseTimeoutMs?: number | null;
  /** Percent of a known context window one read_file or run_process result may fill (1-50); null uses 12. */
  toolOutputWindowPercent?: number | null;
  /** Identical tool calls in a row (2-20) before a corrective note; twice as many stops the run. Null uses 3. */
  repeatedToolCallLimit?: number | null;
}

export interface ModelEndpoint {
  inferenceOptions?: InferenceOptions;
  id: string;
  tenantId: string | null;
  userId: string | null;
  scope: ScopeEnum;
  name: string;
  kind: ModelEndpointKind;
  provider: ModelProvider;
  baseUrl: string;
  model: string | null;
  region: string | null;
  project: string | null;
  apiVersion: string | null;
  accessKeyId: string | null;
  authType: ModelEndpointAuthType;
  /** Basic only. */
  authUsername: string | null;
  /** Header only (for example X-API-Key). */
  authHeaderName: string | null;
  /** QueryParameter only (for example key). */
  authQueryParameter: string | null;
  headers: ModelEndpointHeader[];
  dimensionality: number;
  timeoutMs: number;
  enabled: boolean;
  hasApiKey: boolean;
  healthStatus: EndpointHealthStatus;
  lastHealthCheckUtc: string | null;
  lastHealthError: string | null;
  lastLatencyMs: number | null;
  /** Context window the model server reported for this endpoint's model (RS-7.8), or null when not discovered. */
  discoveredContextLength?: number | null;
  /** Where the discovered context was read, for example "ollama /api/ps", or null. */
  discoveredContextSource?: string | null;
  /** When the context was last discovered (UTC), or null. */
  contextDiscoveredUtc?: string | null;
  healthHistory: ModelEndpointHealthRecord[];
  uptimePercentage: number;
  consecutiveSuccesses: number;
  consecutiveFailures: number;
  firstHealthCheckUtc: string | null;
  lastHealthyUtc: string | null;
  lastUnhealthyUtc: string | null;
  createdUtc: string;
  lastUpdateUtc: string;
}

export interface ModelEndpointProbeResult {
  success: boolean;
  baseUrl: string | null;
  latencyMs: number;
  statusCode: number | null;
  error: string | null;
  embeddingDimensions: number | null;
  sampleText: string | null;
  note?: string | null;
  timestampUtc: string;
}

export interface ModelEndpointHealthSweepResponse {
  distinctBaseUrlsProbed: number;
}

export type MemoryType = 'Episodic' | 'Semantic' | 'Procedural';

export type MemorySourceKind = 'Voyage' | 'Mission' | 'Vessel' | 'Conversation' | 'Manual' | 'Other' | 'Lesson';

/** Whose memory a row is (AG-5.1): a 1.x tenant memory, or an employee's own, team or organization note. */
export type MemoryScope = 'Tenant' | 'Employee' | 'Team' | 'Organization';

export interface Memory {
  id: string;
  tenantId?: string | null;
  userId?: string | null;
  scope: ScopeEnum;
  type: MemoryType;
  topic?: string | null;
  key?: string | null;
  summary?: string | null;
  content: string;
  salience: number;
  version: number;
  sourceKind: MemorySourceKind;
  sourceVoyageId?: string | null;
  sourceMissionId?: string | null;
  sourceVesselId?: string | null;
  sourceDetail?: string | null;
  vesselId?: string | null;
  tags: string[];
  /** Tenant for a 1.x memory; Employee, Team or Organization for an employee's note. */
  memoryScope?: MemoryScope;
  /** The employee a note belongs to. */
  employeeId?: string | null;
  /** Whether the note is in its owner's pinned set. */
  pinned?: boolean;
  /** Whether the note came from untrusted content. */
  fromUntrusted?: boolean;
  /** The employee whose run wrote it. */
  writtenByEmployeeId?: string | null;
  /** The person who wrote it. */
  writtenByUserId?: string | null;
  /** The lineage it was written in. */
  lineageId?: string | null;
  /** The member whose message led to it. */
  requestedByUserId?: string | null;
  createdUtc: string;
  lastUpdateUtc: string;
}

/** Body of POST and PUT /api/v1/employees/{id}/memory: a note, or the changes to one. */
export interface MemoryNoteRequest {
  memoryScope?: MemoryScope;
  type?: MemoryType;
  topic?: string;
  key?: string;
  summary?: string;
  content?: string;
  salience?: number;
  tags?: string[];
  pinned?: boolean;
  fromUntrusted?: boolean;
  vesselId?: string;
  sourceDetail?: string;
  /** The version read. Required to change a note; on create, replaces a keyed note only at that version. */
  expectedVersion?: number;
}

/** Query of GET /api/v1/employees/{id}/memory. */
export interface EmployeeMemoryQuery extends PageParams {
  /** Also the notes the employee reads, not only those that belong to it. */
  reads?: boolean;
  memoryScope?: MemoryScope;
  pinned?: boolean;
  key?: string;
  lineageId?: string;
  search?: string;
  type?: MemoryType;
  topic?: string;
}

/** Column a memory enumeration sorts by; `order` gives the direction. */
export type MemorySortField = 'Created' | 'Updated' | 'Salience' | 'Vessel' | 'Type' | 'Topic' | 'Summary' | 'Visibility';

/**
 * Body of POST /api/v1/memories/enumerate: the standard enumeration query plus memory filters. Filtering,
 * sorting and paging all run on the server. Without sortBy or order the server orders by salience, then newest.
 */
export interface MemoryEnumerateQuery extends PageParams {
  order?: 'CreatedAscending' | 'CreatedDescending';
  sortBy?: MemorySortField;
  createdAfter?: string;
  createdBefore?: string;
  vesselId?: string;
  voyageId?: string;
  missionId?: string;
  tenantId?: string;
  userId?: string;
  search?: string;
  type?: MemoryType;
  topic?: string;
  topicContains?: string;
  vesselName?: string;
  summaryContains?: string;
  scope?: ScopeEnum;
  minSalience?: number;
  key?: string;
}

// ---------------------------------------------------------------------------
// Vessel Import (bulk onboarding of existing local repositories)
// ---------------------------------------------------------------------------

export type VesselImportBatchStatus = 'Discovering' | 'Discovered' | 'Importing' | 'Completed' | 'CompletedWithFailures' | 'Failed';
export type VesselImportCategorizationStatus = 'None' | 'Pending' | 'Running' | 'Completed' | 'Failed' | 'Applied';
export type VesselImportCandidateStatus = 'New' | 'AlreadyOnboarded' | 'Worktree' | 'ArmadaManaged' | 'NotFound' | 'NotGit' | 'AccessDenied';
export type VesselImportOutcome = 'Pending' | 'Created' | 'SkippedExisting' | 'SkippedNotSelected' | 'Failed';

export interface VesselBrowseEntry {
  name: string;
  path: string;
  isGitRepository: boolean;
  isWorktree: boolean;
  hasSubdirectories: boolean;
}

export interface VesselBrowseResult extends PageReply {
  path: string | null;
  parent: string | null;
  /** One page of subdirectories by name; the paging fields describe the whole directory. */
  entries: VesselBrowseEntry[];
  /** True when the directory has more entries than the server examines; narrow the path to see the rest. */
  truncated: boolean;
}

export interface VesselImportBatch {
  id: string;
  tenantId: string | null;
  userId: string | null;
  status: VesselImportBatchStatus;
  harborId: string | null;
  fleetId: string | null;
  jobId: string | null;
  requestedPathCount: number;
  candidateCount: number;
  createdCount: number;
  skippedCount: number;
  failedCount: number;
  createdUtc: string;
  lastUpdateUtc: string;
  completedUtc: string | null;
  discoveryJobId?: string | null;
  truncated?: boolean;
  errorMessage?: string | null;
  categorizationStatus?: VesselImportCategorizationStatus;
  categorizationCaptainId?: string | null;
  categorizationJobId?: string | null;
  categorizationPrompt?: string | null;
  categorizationApplyAutomatically?: boolean;
  categorizationError?: string | null;
  categorizationStartedUtc?: string | null;
  categorizationCompletedUtc?: string | null;
}

export interface VesselImportItem {
  id: string;
  tenantId: string | null;
  batchId: string | null;
  path: string;
  proposedName: string;
  remoteUrl: string | null;
  defaultBranch: string | null;
  candidateStatus: VesselImportCandidateStatus;
  existingVesselId: string | null;
  outcome: VesselImportOutcome;
  outcomeReason: string | null;
  outcomeMessage: string | null;
  vesselId: string | null;
  selected?: boolean;
  createdUtc: string;
  lastUpdateUtc: string;
}

export interface VesselImportHint {
  code: string;
  message: string;
}

export interface VesselDiscoveryRequest {
  Directories?: string[];
  Roots?: string[];
  MaxDepth?: number;
  RunInBackground?: boolean;
}

export interface VesselImportDiscoverResponse {
  batchId: string;
  jobId?: string | null;
  runsInBackground?: boolean;
  batch: VesselImportBatch;
  candidates: VesselImportItem[];
  truncated: boolean;
  hints: VesselImportHint[];
}

export interface VesselImportRequest {
  BatchId: string;
  Paths: string[];
  FleetId?: string | null;
  Defaults?: {
    DefaultPipelineId?: string | null;
    LandingMode?: string | null;
  } | null;
  Categorization?: VesselImportCategorizationRequest | null;
}

/** Optional captain-driven fleet categorization requested with an import. */
export interface VesselImportCategorizationRequest {
  Enabled: boolean;
  CaptainId?: string | null;
  Prompt?: string | null;
  ApplyAutomatically?: boolean;
}

/** One fleet a captain recommended for an import batch. */
export interface VesselImportFleetRecommendation {
  id: string;
  tenantId: string | null;
  batchId: string;
  name: string;
  description: string | null;
  rationale: string | null;
  sortOrder: number;
  appliedFleetId: string | null;
  vesselIds: string[];
  createdUtc: string;
  lastUpdateUtc: string;
}

/** Body of POST /api/v1/vessels/import/batches/{id}/fleet-recommendations/apply. */
export interface FleetRecommendationApplyRequest {
  Fleets: Array<{ Name: string; Description?: string | null; VesselIds: string[] }>;
}

export interface FleetRecommendationAssignment {
  vesselId: string;
  vesselName: string | null;
  fleetId: string;
  fleetName: string;
  previousFleetId: string | null;
}

export interface FleetRecommendationApplyResult {
  batchId: string;
  fleets: Fleet[];
  createdFleetIds: string[];
  assignments: FleetRecommendationAssignment[];
  batch: VesselImportBatch | null;
}

export interface FleetCategorizationDefaultPrompt {
  templateName: string;
  prompt: string;
  timeoutMinutes: number;
}

export interface VesselImportResponse {
  batchId: string;
  jobId: string | null;
  runsInBackground: boolean;
  batch: VesselImportBatch;
  items: VesselImportItem[];
}

export interface VesselImportBatchDetail {
  batch: VesselImportBatch;
  items: VesselImportItem[];
  hints?: VesselImportHint[];
  fleetRecommendations?: VesselImportFleetRecommendation[];
}

/** Machine-readable error detail carried in `data` of vessel import error responses. */
export interface VesselImportErrorDetail {
  code: string;
  path: string | null;
}

// ---------------------------------------------------------------------------
// Fleet Actions
// ---------------------------------------------------------------------------

export type FleetActionKind = 'Command' | 'Mission';
export type FleetActionRunStatus = 'Pending' | 'Running' | 'Completed' | 'CompletedWithFailures' | 'Cancelled' | 'Failed';
export type FleetActionTargetStatus = 'Pending' | 'Skipped' | 'Running' | 'Succeeded' | 'Failed' | 'Cancelled' | 'TimedOut' | 'Findings';
/** Typed run-time input kinds; `package` is a shell-safe package identifier such as Newtonsoft.Json or @scope/name. */
export type FleetActionInputType = 'string' | 'semver' | 'enum' | 'package';

export interface FleetActionInput {
  name: string;
  type: FleetActionInputType;
  required: boolean;
  default?: string | null;
  allowedValues: string[];
  description?: string | null;
}
export interface FleetActionInputRequest {
  Name: string;
  Type: FleetActionInputType;
  Required?: boolean;
  Default?: string | null;
  AllowedValues?: string[];
  Description?: string | null;
}
export interface FleetAction {
  inputs?: FleetActionInput[];
  requiredTools?: string[];
  requiresNetwork?: boolean;
  commandWindows?: string | null;
  outputParser?: string | null;
  scanSourceActionKey?: string | null;
  /** Optional shell check run in each vessel working directory first; a non-zero exit skips it as NotApplicable. */
  applicabilityCommand?: string | null;
  applicabilityCommandWindows?: string | null;
  /** Mission kind only. Audit and Research are report-only: nothing lands and each target keeps the captain report. */
  missionMode?: MissionMode;
  id: string;
  tenantId: string | null;
  userId: string | null;
  name: string;
  description: string | null;
  kind: FleetActionKind;
  commandText: string | null;
  promptTemplate: string | null;
  pipelineId: string | null;
  employeeName: string | null;
  employeeId?: string | null;
  duty?: Duty | null;
  timeoutSeconds: number;
  defaultConcurrency: number;
  requiresCleanWorkingTree: boolean;
  isBuiltIn: boolean;
  builtInKey: string | null;
  active: boolean;
  createdUtc: string;
  lastUpdateUtc: string;
}

/** Create/update body. PascalCase keys because the server binds them as-is. */
export interface FleetActionUpsertRequest {
  Inputs?: FleetActionInputRequest[];
  RequiredTools?: string[];
  RequiresNetwork?: boolean;
  CommandWindows?: string | null;
  OutputParser?: string | null;
  ScanSourceActionKey?: string | null;
  /** Empty string clears it on update. Creating or editing an action with one requires tenant admin. */
  ApplicabilityCommand?: string | null;
  ApplicabilityCommandWindows?: string | null;
  /** Mission kind only; the server rejects a non-Implementation mode for Command actions. */
  MissionMode?: MissionMode | null;
  Name?: string;
  Description?: string | null;
  Kind?: FleetActionKind;
  CommandText?: string | null;
  PromptTemplate?: string | null;
  PipelineId?: string | null;
  Employee?: string | null;
  TimeoutSeconds?: number | null;
  DefaultConcurrency?: number | null;
  RequiresCleanWorkingTree?: boolean | null;
  duty?: Duty | null;
}

export interface FleetActionRunOverrides {
  ApprovalOptions?: RunApprovalOptions | null;
  TimeoutSeconds?: number | null;
  RequiresCleanWorkingTree?: boolean | null;
  PipelineId?: string | null;
}

export interface FleetActionRunRequest {
  InputValues?: Record<string, string>;
  /** Empty when FromRunId is set. */
  VesselIds: string[];
  /** Follow-up run: target the vessels of this earlier run whose target status is in FromTargetStatuses. */
  FromRunId?: string | null;
  /** Statuses to pick from FromRunId (server default Findings and Failed). */
  FromTargetStatuses?: FleetActionTargetStatus[] | null;
  Concurrency?: number | null;
  Overrides?: FleetActionRunOverrides | null;
  Definition?: FleetActionUpsertRequest | null;
}

export interface FleetActionRunStartResult {
  runId: string;
  actionId: string | null;
  kind: FleetActionKind;
  status: FleetActionRunStatus;
  targetCount: number;
  concurrency: number;
}

export interface FleetActionRun {
  inputs?: FleetActionInput[];
  findingsCount?: number;
  requiredTools?: string[];
  requiresNetwork?: boolean;
  commandWindows?: string | null;
  outputParser?: string | null;
  scanSourceActionKey?: string | null;
  applicabilityCommand?: string | null;
  applicabilityCommandWindows?: string | null;
  missionMode?: MissionMode;
  inputValues?: Record<string, string>;
  approvalOptions?: RunApprovalOptions | null;
  id: string;
  tenantId: string | null;
  userId: string | null;
  actionId: string | null;
  actionName: string;
  kind: FleetActionKind;
  commandText: string | null;
  promptTemplate: string | null;
  pipelineId: string | null;
  employeeName: string | null;
  employeeId?: string | null;
  duty?: Duty | null;
  timeoutSeconds: number;
  requiresCleanWorkingTree: boolean;
  concurrency: number;
  status: FleetActionRunStatus;
  targetCount: number;
  succeededCount: number;
  failedCount: number;
  skippedCount: number;
  cancelledCount: number;
  startedUtc: string | null;
  completedUtc: string | null;
  createdUtc: string;
  lastUpdateUtc: string;
}

export interface FleetActionRunTargetSummary {
  scanSummary?: string | null;
  /** Present only when the enumerate request asked for output (IncludeOutput). */
  outputText?: string | null;
  id: string;
  runId: string | null;
  vesselId: string;
  vesselName: string;
  status: FleetActionTargetStatus;
  skipReason: string | null;
  failureReason: string | null;
  exitCode: number | null;
  outputTruncated: boolean;
  outputLength: number;
  errorLength: number;
  renderedLength: number;
  voyageId: string | null;
  startedUtc: string | null;
  completedUtc: string | null;
  durationMs: number | null;
  createdUtc: string;
  lastUpdateUtc: string;
}

export interface FleetActionRunTarget {
  scanSummary?: string | null;
  id: string;
  tenantId: string | null;
  runId: string | null;
  vesselId: string;
  vesselName: string;
  status: FleetActionTargetStatus;
  skipReason: string | null;
  failureReason: string | null;
  renderedText: string | null;
  exitCode: number | null;
  outputText: string | null;
  errorText: string | null;
  outputTruncated: boolean;
  voyageId: string | null;
  startedUtc: string | null;
  completedUtc: string | null;
  durationMs: number | null;
  createdUtc: string;
  lastUpdateUtc: string;
}

/** A run read: targets are not embedded; page them with enumerateFleetActionRunTargets. */
export interface FleetActionRunDetail {
  run: FleetActionRun;
}

// ---------------------------------------------------------------------------
// Settings groups added for import and fleet actions
// ---------------------------------------------------------------------------

export interface VesselImportSettingsData {
  allowedRoots: string[];
  maxDepth: number;
  excludedDirectoryNames: string[];
  inlineBatchLimit: number;
  categorizationTimeoutMinutes?: number;
}

export interface FleetActionSettingsData {
  offline?: boolean;
  offlineHarborIds?: string[];
  maxConcurrency: number;
  defaultTimeoutSeconds: number;
  maxOutputBytes: number;
  runRetentionDays: number;
}

/** Server `Retention` settings group: days to keep each kind of data; 0 means never (0-3650). */
export interface RetentionSettingsData {
  conversationArchiveAfterDays: number;
  conversationDeleteAfterDays: number;
  jobRetentionDays: number;
  importBatchRetentionDays: number;
  cliPermissionRequestRetentionDays: number;
  /** Handled items of an employee's inbox (2.0.0). */
  inboxItemRetentionDays: number;
  /** Wakes of standing orders. */
  wakeRetentionDays: number;
  /** The log of a trigger. */
  triggerFireRetentionDays: number;
  /** The log of a notification endpoint. */
  notificationDeliveryRetentionDays: number;
  /** Reports and briefs leave the lists after this. */
  reportArchiveAfterDays: number;
  /** 0 keeps them. */
  reportDeleteAfterDays: number;
}

/** What Armada asks of the employees that check work. PUT replaces it whole, and only a signed-in person may send it. */
export interface VerificationSettingsData {
  /** For each tier of reviewed work, the share of planted defects a reviewer must have found, 0 to 1. Null is not set and refuses nobody. */
  minDetectionRate?: { economy?: number | null; standard?: number | null; premium?: number | null } | null;
}

/**
 * Server `Executives` settings group (conversations with executives). PUT changes only the fields it sends.
 */
export interface ExecutiveSettingsData {
  /** Recent messages replayed to the captain each turn (2-200, default 20). */
  historyTurns: number;
  /** Seconds between work-tracker sweeps (2-300, default 5). */
  trackerIntervalSeconds: number;
  /** The captain narrates milestones when idle (default true). */
  narrateMilestones: boolean;
  /** The captain posts a WorkReport when tracked work finishes (default true). */
  reportResultsOnCompletion: boolean;
  /** Seconds a milestone narration may take (10-600, default 60). */
  narrationTimeoutSeconds: number;
  /** Minutes a captain turn may run (1-120, default 15). */
  turnTimeoutMinutes: number;
  /** Captains that answer when neither the conversation nor the employee names one, in order (default empty: any). Absent on older servers. */
  captainPriorities?: EmployeeCaptainPriority[];
  /** What a turn does when no listed captain is free (default Wait). Absent on older servers. */
  priorityExhaustion?: EmployeePriorityExhaustion;
}

// ---------------------------------------------------------------------------
// Conversations with executives (docs/EXECUTIVES.md). The server sends PascalCase; the API client camelizes.
// Every field the plan does not pin down is optional so the UI tolerates a slightly different server shape.
// ---------------------------------------------------------------------------

export type ConversationMessageRole = 'User' | 'Assistant' | 'System';
export type ConversationMessageKind = 'Text' | 'ActionProposal' | 'ActionResult' | 'WorkUpdate' | 'Summary' | 'Error' | 'CliPermission' | 'WorkReport' | 'Question';
/** Wire values of ConversationQuestionKindEnum. Every kind also takes free text. */
export type ConversationQuestionKind = 'SingleChoice' | 'MultiChoice' | 'YesNo' | 'OpenText';
/** Wire values of ConversationQuestionStateEnum: Superseded means that the person wrote a message instead. */
export type ConversationQuestionState = 'Open' | 'Answered' | 'Dismissed' | 'Superseded';
export type ProposalStatus = 'Pending' | 'Approved' | 'Rejected' | 'Expired' | 'Executed' | 'Failed' | 'Stale';
export type ProposalSource = 'Captain' | 'QuickAction';
export type TrackedEntityType = 'Voyage' | 'Mission' | 'FleetActionRun' | 'Job' | 'VesselImportBatch' | 'BlackBox';
export type TrackedWorkState = 'Active' | 'Succeeded' | 'Failed' | 'Cancelled';
export type TurnPhase = 'started' | 'completed' | 'failed' | 'cancelled';

export interface Conversation {
  id: string;
  tenantId?: string | null;
  userId?: string | null;
  /** Name of the person who started a shared conversation. */
  userName?: string | null;
  title: string;
  /** Executive (emp_) the conversation is with. */
  employeeId?: string | null;
  /** Folder (cfl_) its owner keeps it in, or null. Nobody else gets it. */
  folderId?: string | null;
  /** Order in the folder, lowest first. Only its owner gets it. */
  folderPosition?: number;
  /** Vessel the conversation is about. */
  vesselId?: string | null;
  /** Objective the conversation is focused on. */
  objectiveId?: string | null;
  /** The owner and members of the office read it and write in it; only the person who started it changes it. */
  shared?: boolean;
  captainId: string | null;
  summaryText?: string | null;
  summaryUtc?: string | null;
  pinned: boolean;
  archived: boolean;
  lastMessageUtc?: string | null;
  messageCount?: number;
  unreadCount?: number;
  /** UI assumption: number of tracked items still Active (drives the "working" dot). */
  activeWorkCount?: number;
  /** UI assumption: id of the captain turn currently running, when one is. */
  activeTurnId?: string | null;
  /** The thread's CLI tool permission policy override; null inherits from the captain and the server default. */
  cliPermissionPolicy?: CliPermissionPolicy | null;
  /** The resolved CLI tool permission policy for this thread's captain turns (computed by the server). */
  cliPermission?: CliPermissionResolution | null;
  /** The Harbor (hbr_) that runs this conversation's turns on the user's machine, or null for the Admiral host. */
  harborId?: string | null;
  /** The folder the captain runs in on the machine that runs the turn, or null for a temporary scratch folder. */
  workingDirectory?: string | null;
  /** The reading dock (dck_) the conversation's turns read the vessel in, while it holds one (AG-3.13). Nothing in it is landed. */
  dockId?: string | null;
  /** Playbooks the conversation's turns are given, each with how it is delivered (needs a vessel). */
  selectedPlaybooks?: SelectedPlaybook[];
  createdUtc?: string;
  lastUpdateUtc?: string;
}

/** A folder in which one person keeps conversations with one executive. Only that person sees it. */
export interface ConversationFolder {
  id: string;
  tenantId?: string | null;
  userId?: string | null;
  /** Executive (emp_) whose conversations it holds. */
  employeeId: string;
  /** Folder it is in, or null at the top level. */
  parentFolderId: string | null;
  name: string;
  /** Order among the folders with the same parent, lowest first. */
  position: number;
  /** Shown closed. */
  collapsed: boolean;
  /** Level in the tree: 1 at the top, 5 at most. */
  depth: number;
  /** Conversations directly in it, without archived ones. */
  conversationCount: number;
  /** Folders below it, at every level. */
  totalFolders: number;
  /** Conversations in it and below it, without archived ones. */
  totalConversations: number;
  /** Unread messages in those conversations. */
  totalUnread: number;
  /** Archived conversations in it and below it. A delete takes these too. */
  totalArchived: number;
  /** Pinned conversations in it and below it, archived ones included. */
  totalPinned: number;
  createdUtc?: string;
  lastUpdateUtc?: string;
}

export interface ConversationFolderQuery extends PageParams {
  /** Only the folders for this executive. */
  employeeId?: string | null;
}

export interface ConversationFolderCreateRequest {
  /** 1 to 100 characters after trimming; may repeat. */
  name: string;
  /** Executive; that of the parent folder, or the built-in one, when left out. */
  employeeId?: string | null;
  parentFolderId?: string | null;
}

/** Fields that are left out stay as they are. */
export interface ConversationFolderUpdateRequest {
  name?: string;
  collapsed?: boolean;
  /** Folder to move it into; empty or null for the top level. */
  parentFolderId?: string | null;
  /** Folder with the same parent to put it in front of; empty for the last place. */
  beforeFolderId?: string;
}

/** What one delete request did. Send it again until `complete`, or until it deletes nothing more. */
export interface ConversationFolderDeleteResult {
  complete: boolean;
  deletedFolders: number;
  deletedConversations: number;
  /** Conversations still in the folder and below it. */
  remainingConversations: number;
  skipped: { id: string; reason: string }[];
}

export interface ConversationMoveRequest {
  /** At most 1000, in the order they get. */
  conversationIds: string[];
  /** Folder to put them in; null takes them out of theirs. */
  folderId: string | null;
  /** Conversation in the folder to put them in front of; left out for the top, empty for the end. */
  beforeConversationId?: string;
}

export interface ConversationMoveResult {
  folderId: string | null;
  moved: number;
}

export interface ConversationToolCall {
  id?: string;
  messageId?: string;
  conversationId?: string;
  callId: string;
  toolName: string;
  argumentsText?: string | null;
  resultText?: string | null;
  ok?: boolean | null;
  elapsedMs?: number | null;
  /** True when the CLI refused the call because the turn's CLI tool permission policy did not grant it. */
  permissionDenied?: boolean | null;
}

export interface Proposal {
  id: string;
  conversationId: string;
  /** Executive the action was proposed for. */
  employeeId?: string | null;
  /** Turn that proposed it. */
  turnId?: string | null;
  /** Lineage of the work it belongs to. */
  lineageId?: string | null;
  messageId?: string | null;
  toolName: string;
  argumentsText?: string | null;
  /** Hash of the tool and its arguments. Send it back with an approval: a proposal that asks for something else by then is refused with ProposalChanged. */
  argumentsBasis?: string;
  summaryText?: string | null;
  source: ProposalSource | string;
  status: ProposalStatus | string;
  resultText?: string | null;
  errorText?: string | null;
  decidedByUserId?: string | null;
  /** The manager that took the request on (act_for_team), when an employee answered it. */
  decidedByEmployeeId?: string | null;
  decidedUtc?: string | null;
  executedUtc?: string | null;
  /** Set only when the employee put a deadline on its offer. A lapsed offer is Expired, never a denial. */
  expiresUtc?: string | null;
  createdUtc?: string;
  /** Executive whose owner and approvers answer it. */
  executiveId?: string | null;
  /** Mission whose run asked. */
  missionId?: string | null;
  /** Why the act needed an approval. */
  reason?: string | null;
  /** Authority that would have allowed it. */
  missingKind?: string | null;
  /** The employee's own words. */
  reasonText?: string | null;
  /** What the answer is based on: BranchHead, MissionRun or EmployeeRevision. */
  basisKind?: string | null;
  basisReference?: string | null;
  basisValue?: string | null;
  /** WaitingForApproval, or WaitingForApprover when the person who asked could not do it. */
  waitReason?: string | null;
  decidedClient?: string | null;
  decidedCredentialId?: string | null;
  decisionReason?: string | null;
  grantedItemId?: string | null;
  /** The standing approval (sap_) that approved it at once in the name of decidedByUserId, or null when somebody answered it. */
  standingApprovalId?: string | null;
  diffText?: string | null;
  filesChanged?: number;
  linesAdded?: number;
  linesRemoved?: number;
  /** People who may approve it; only on a read of one item. */
  approvers?: ProposalApprover[] | null;
  /** What "approve and allow from now on" would create; only on a read of one item. */
  standingAllow?: StandingAllowPreview | null;
  /** For a pending proposal whose permission does not reach the act (reason OutOfScope): that place, each part named. */
  missingPlace?: AuthorityPlace[] | null;
}

export interface ProposalApprover {
  kind: string;
  id: string;
  name: string;
  because: string;
}

/** The authority item that "approve and allow from now on" creates, as narrow as the act. */
export interface StandingAllowPreview {
  employeeId: string;
  employeeName: string;
  kind: string;
  kindText: string;
  scopes: { kind: string; value: string }[];
  /** Where to take it back. */
  revokeHref: string;
  approvedBefore: number;
  deniedBefore: number;
}

/** An answer a kind of inbox item takes. */
export interface InboxOption {
  name: string;
  /** Only a signed-in person may give it. */
  personOnly: boolean;
  /** Approval a person may lend a harness token for it. */
  lendableKind?: string | null;
  needsElevation: boolean;
  needsConfirmation: boolean;
}

export interface InboxItemDetail {
  id: string;
  kind: string;
  options: InboxOption[];
  proposal?: Proposal | null;
  questionSet?: ConversationQuestionSet | null;
  escalation?: Escalation | null;
  dispute?: Dispute | null;
  /** Name of the peer whose task waits for this answer, or null when no peer does. */
  waitingPeerName?: string | null;
  /** Who answered it, for an item that no longer waits but can still be read, such as a proposal. */
  answered?: AlreadyAnsweredDetail | null;
}

/** Who answered an item first, what and when. It is the data of the 409 (code AlreadyAnswered) that a second answer gets. */
export interface AlreadyAnsweredDetail {
  /** AlreadyAnswered, DisputeDecided, or Stale when what the question was based on moved. */
  code: string;
  /** With Stale: what moved. */
  moved?: string | null;
  /** The answer, such as Approved or the label of the chosen option, or null when it is not kept. */
  answer?: string | null;
  answeredByUserId?: string | null;
  answeredByEmployeeId?: string | null;
  answeredByName?: string | null;
  /** Person, Employee, or Server when no person is recorded (a freeze the server or a credential naming no person released). */
  answeredByKind?: 'Person' | 'Employee' | 'Server' | null;
  answeredUtc?: string | null;
}

export interface InboxAnswerRequest {
  option: string;
  reason?: string | null;
  /** The choice some options need, such as the action of a model alert. */
  choice?: string | null;
  /** The waitingSinceUtc of the item that was read. A review that was asked anew since is refused with the code Stale. */
  seenUtc?: string | null;
  /** For a proposal: its argumentsBasis as it was shown. When it asks for something else by now, the approval is refused with ProposalChanged. */
  argumentsBasis?: string | null;
  /** Needed for approve_and_allow, after the standing allow was shown. */
  confirm?: boolean;
  /** When an authority created by approve_and_allow ends. */
  expiresUtc?: string | null;
}

export interface InboxAnswer {
  itemId: string;
  kind: string;
  option: string;
  message?: string | null;
  proposal?: Proposal | null;
}

export interface InboxSnooze {
  userId: string;
  entityId: string;
  kind: string;
  untilUtc: string;
}

/** One mission row on a voyage (or mission) work card. */
export interface TrackedWorkMissionSnapshot {
  id: string;
  title?: string | null;
  status: string;
  vesselId?: string | null;
  employeeName?: string | null;
  pipelineStage?: string | null;
  captainId?: string | null;
  captainName?: string | null;
  branchName?: string | null;
  checkRunId?: string | null;
  checkRunStatus?: string | null;
  mergeEntryId?: string | null;
  mergeQueueStatus?: string | null;
  prUrl?: string | null;
  landingOutcome?: string | null;
  failureReason?: string | null;
  startedUtc?: string | null;
  completedUtc?: string | null;
}

/** One target row on a fleet action run work card. */
export interface TrackedWorkTargetSnapshot {
  id: string;
  vesselId?: string | null;
  vesselName?: string | null;
  status: string;
  reason?: string | null;
  missionId?: string | null;
  voyageId?: string | null;
}

/**
 * The live card data for one tracked item. Voyage and Mission snapshots fill `missions`; FleetActionRun fills
 * `targets`; Job and VesselImportBatch use `completedCount` / `totalCount` and `errorText`.
 */
export interface TrackedWorkSnapshot {
  trackedWorkId?: string;
  entityType: TrackedEntityType | string;
  entityId: string;
  title?: string | null;
  status: string;
  state?: TrackedWorkState | string;
  /** Count of children by status (missions or targets); keys are status names. */
  counts?: Record<string, number> | null;
  totalCount?: number | null;
  completedCount?: number | null;
  failedCount?: number | null;
  /** Number of mission rows (voyage or mission work); the rows are paged with enumerateTrackedWorkMissions. */
  missionCount?: number | null;
  /** Number of target rows (fleet action runs); the rows are paged with enumerateTrackedWorkTargets. */
  targetCount?: number | null;
  /** Client-side: the first page of mission rows, read with enumerateTrackedWorkMissions (the server never embeds them). */
  missions?: TrackedWorkMissionSnapshot[] | null;
  /** Client-side: the first page of target rows, read with enumerateTrackedWorkTargets (the server never embeds them). */
  targets?: TrackedWorkTargetSnapshot[] | null;
  /** Client-side: how many rows exist in all when only the first page is loaded. */
  rowTotal?: number | null;
  errorText?: string | null;
  startedUtc?: string | null;
  completedUtc?: string | null;
  capturedUtc?: string | null;
  /** The black box card of BlackBox work; null for every other kind. */
  blackBox?: ConversationBlackBoxCard | null;
}

/** The black box summary on an Ask card (server BlackBoxDigest, MCP get_blackbox format summary). */
export interface ConversationBlackBoxDigest {
  entryId: string;
  subjectType?: string;
  missionId?: string | null;
  voyageId?: string | null;
  title?: string | null;
  vesselName?: string | null;
  attempt?: number;
  captureMode?: string;
  state?: string;
  phase?: string;
  step?: string;
  host?: string | null;
  sourceFile?: string | null;
  sourceLine?: number | null;
  method?: string | null;
  kind?: string | null;
  reason?: string | null;
  mechanism?: string | null;
  statusBefore?: string | null;
  statusAfter?: string | null;
  triage?: string;
  triageConfidence?: string | null;
  triageSuspected?: boolean;
  resilienceInScope?: boolean;
  selfHealable?: string;
  selfHealingProposal?: string | null;
  detectionGap?: string | null;
  resilienceSeverity?: string;
  topProposedChange?: BlackBoxProposedChange | null;
  summary?: string | null;
  why?: BlackBoxFinding[];
  recoveryPaths?: BlackBoxRecoveryPath[];
  conflictedFileTotal?: number;
  objectCount?: number;
  resolution?: string;
  createdUtc?: string;
}

/** One configuration recommendation on the Ask black box card. */
export interface ConversationBlackBoxRecommendation {
  id: string;
  setting: string;
  scope?: string;
  currentValue?: string | null;
  suggestedValue?: string | null;
  rationale?: string | null;
  ruleId?: string | null;
  /** Armada can apply it (proposed as apply_blackbox_recommendation); otherwise howToApply says how. */
  canApply?: boolean;
  howToApply?: string | null;
}

/** A follow-up the card offers: a tool becomes a proposal the user approves; a prompt is sent to the captain. */
export interface ConversationBlackBoxFollowUp {
  /** fix, apply, armada-fix or compare. */
  name: string;
  /** English key rendered through t. */
  label: string;
  description?: string | null;
  toolName?: string | null;
  /** The tool's arguments as JSON object text. */
  argumentsText?: string | null;
  prompt?: string | null;
}

/** The Ask black box card (MISSION_BLACKBOX_PLAN.md 10.3). */
export interface ConversationBlackBoxCard {
  digest: ConversationBlackBoxDigest;
  fingerprint?: string | null;
  conflictingMissions?: BlackBoxConflictingMission[];
  conflictedFiles?: string[];
  recommendations?: ConversationBlackBoxRecommendation[];
  followUps?: ConversationBlackBoxFollowUp[];
  noteCount?: number;
}

export interface TrackedWork {
  id: string;
  conversationId: string;
  entityType: TrackedEntityType | string;
  entityId: string;
  title?: string | null;
  status?: string | null;
  state: TrackedWorkState | string;
  lastChangeUtc?: string | null;
  completedUtc?: string | null;
  createdUtc?: string;
  /** UI assumption: the latest snapshot, when the server includes it. */
  snapshot?: TrackedWorkSnapshot | null;
}

/** Where a message of a conversation was written, when it was in a chat. */
export interface ChatMessageSource {
  provider: ChatProvider;
  connectionId: string;
  connectionName?: string | null;
  linkId?: string | null;
  /** Null for a direct message, or when the service did not say. */
  channelName?: string | null;
  isDirect: boolean;
  /** When the writer changed it in the chat. Armada keeps the first text. */
  editedUtc?: string | null;
  deletedUtc?: string | null;
}

export interface ConversationMessage {
  id: string;
  conversationId: string;
  /** Person who wrote it, when the role is User. */
  userId?: string | null;
  /** Name of the person who wrote it, in a conversation that other people write in too. */
  userName?: string | null;
  sequence: number;
  role: ConversationMessageRole | string;
  kind: ConversationMessageKind | string;
  contentText?: string | null;
  thinkingText?: string | null;
  proposalId?: string | null;
  trackedWorkId?: string | null;
  captainId?: string | null;
  durationMs?: number | null;
  /** Telemetry of the captain turn that wrote this reply; null for user messages, cards, and older replies. */
  metrics?: CaptainChatMetrics | null;
  createdUtc?: string;
  /** Number of tool calls the captain made while writing the message; the calls are paged with enumerateConversationToolCalls. */
  toolCallCount?: number;
  /** Client-side: every tool call of the message, read from its pages (the server never embeds them). */
  toolCalls?: ConversationToolCall[] | null;
  proposal?: Proposal | null;
  trackedWork?: TrackedWork | null;
  /** CliPermission cards: the linked CLI permission request. */
  cliPermissionRequest?: CliPermissionRequest | null;
  /** Question messages: the questions with their state and answers. */
  questionSet?: ConversationQuestionSet | null;
  /** Where a person wrote it when that was in Slack or Teams, or null. */
  chatSource?: ChatMessageSource | null;
  /** Client-only: true for an optimistic user message not yet persisted by the server. Never sent by the server. */
  isLocal?: boolean;
}

export interface ConversationQuestionOption {
  label: string;
  /** What choosing it means. */
  detail?: string | null;
}

export interface ConversationQuestion {
  question: string;
  kind: ConversationQuestionKind | string;
  /** Its subject in a few words. */
  header?: string | null;
  /** Numbered from 1 in this order; empty for YesNo (1 is yes, 2 is no) and OpenText. */
  options: ConversationQuestionOption[];
  /** Number of the option the employee recommends, from 1. */
  recommendation?: number | null;
}

/** The answer to one question: options, text or both. */
export interface ConversationQuestionAnswer {
  /** Number of the question, from 1. */
  question: number;
  /** Option numbers from 1; more than one only for MultiChoice. */
  choices?: number[];
  text?: string | null;
}

/** The questions of one ask_user call (docs/REST_API.md). A conversation has one open set at most. */
export interface ConversationQuestionSet {
  id: string;
  conversationId: string;
  /** The Question message that shows it. */
  messageId: string;
  turnId?: string | null;
  employeeId?: string | null;
  state: ConversationQuestionState | string;
  questions: ConversationQuestion[];
  /** In the order of the questions; empty unless it was answered. */
  answers: ConversationQuestionAnswer[];
  /** The person's message that closed it; null when dismissed. */
  answerMessageId?: string | null;
  closedByUserId?: string | null;
  createdUtc: string;
  closedUtc?: string | null;
}

export interface ConversationQuestionAnswerResult {
  questionSet: ConversationQuestionSet;
  /** The person's message with the answer as text. */
  messageId: string;
  /** The turn that was started for it, or null when it waits. */
  turnId?: string | null;
  /** Its place in the queue from 1 while a turn is under way. */
  queuePosition?: number | null;
}

/** What the captain turn still running in a conversation has streamed so far (the reply is persisted only when it ends). */
export interface ConversationTurnProgress {
  turnId: string;
  /** The reply message reserved for the turn. */
  messageId?: string | null;
  text?: string | null;
  thinkingText?: string | null;
  /** Number of tool calls so far; the calls are paged with enumerateConversationToolCalls and the turn. */
  toolCallCount?: number;
  /** Client-side: the running turn's tool calls read from their pages; a call still running has a null `ok`. */
  toolCalls?: ConversationToolCall[] | null;
  startedUtc?: string;
  /** Why the turn has not started; null or absent once it runs. */
  waitReason?: string | null;
  /** The wait in one sentence, with what would change it. */
  waitDetail?: string | null;
}

/** A conversation as the server returns it: counts of its collections, which are paged separately. */
export interface ConversationDetail {
  conversation: Conversation;
  trackedWorkCount?: number;
  pendingProposalCount?: number;
  pendingCliPermissionCount?: number;
  /** The questions that wait for a person, or null. */
  openQuestions?: ConversationQuestionSet | null;
  /** The running turn's streamed reply, thinking, and tool call count so far; null or absent when no turn is running. */
  activeTurn?: ConversationTurnProgress | null;
  /** Messages that wait for the next answer, oldest first. */
  queue?: QueuedMessage[];
}

/** A message that waits for the next answer of an executive. */
export interface QueuedMessage {
  itemId: string;
  messageId: string;
  /** Place in the queue, from 1. */
  position: number;
  createdUtc: string;
}

/** Client-side view of a conversation: the detail plus every tracked work item, pending proposal, and pending CLI
 * permission request, each read from its paged enumeration (see lib/askPaging). */
export interface ConversationView extends ConversationDetail {
  trackedWork?: TrackedWork[] | null;
  pendingProposals?: Proposal[] | null;
  pendingCliPermissions?: CliPermissionRequest[] | null;
}

export interface ConversationMessagePage {
  messages: ConversationMessage[];
  hasMore: boolean;
}

export interface ConversationMessageSendResult {
  messageId: string;
  /** The turn that answers it; null when the message waits for the turn under way. */
  turnId?: string | null;
  /** Place in the queue, from 1; null when a turn was started for the message. */
  queuePosition?: number | null;
}

export interface ConversationQuery extends PageParams {
  /** Only the conversations directly in this folder, in its order. */
  folderId?: string | null;
  /** Only the conversations outside folders. */
  unfiled?: boolean;
  search?: string;
  includeArchived?: boolean;
  /** The conversations other people shared in the offices the caller owns or is a member of, instead of the caller's own. */
  sharedWithMe?: boolean;
  employeeId?: string | null;
  vesselId?: string | null;
  objectiveId?: string | null;
}

/** One message's tool calls, or those of the running turn. Name exactly one of the two. */
export interface ConversationToolCallQuery extends PagedQuery {
  messageId?: string;
  turnId?: string;
}

export interface ConversationCreateRequest {
  title?: string;
  /** Employee to talk to, any the caller can see; the built-in executive when left out. */
  employeeId?: string | null;
  /** Folder (cfl_) of the caller to start it in, at the top. Without employeeId it is with the executive of the folder. */
  folderId?: string | null;
  vesselId?: string | null;
  objectiveId?: string | null;
  /** Playbooks for the conversation's turns (needs a vessel). */
  selectedPlaybooks?: SelectedPlaybook[] | null;
  shared?: boolean;
  captainId?: string | null;
  harborId?: string | null;
  workingDirectory?: string | null;
}

// ---- Authority and creating executives (2.0.0) ----

/** What an employee can be allowed to do without asking. */
export type AuthorityKind =
  | 'Dispatch' | 'ChoosePipeline' | 'ChooseCaptain' | 'Hire' | 'Retune' | 'Retire' | 'Land' | 'OpenPullRequest'
  | 'Publish' | 'PostOutward' | 'CreateVessel' | 'UseToolServer' | 'ConsultOutside' | 'ActForTeam' | 'ReadAcross' | 'SetStandingOrders' | 'UseChat';

/** One limit of an authority, such as a vessel. The value `*` allows any of the kind. */
export interface AuthorityScope {
  kind: string;
  value: string;
}

/** One part of a place, with the display name of what its id points at (null when the value is a word or the record is gone). */
export interface AuthorityPlace extends AuthorityScope {
  name?: string | null;
}

export interface AuthorityGrantRequest {
  kind: AuthorityKind;
  scopes?: AuthorityScope[];
  delegable?: boolean;
  parallelLimit?: number | null;
  headcountLimit?: number | null;
  depthLimit?: number | null;
  /** Retune only: retunes the holder may make in its team per period. */
  retuneLimit?: number | null;
  /** Retune only: hours of the RetuneLimit period (default 24). */
  retunePeriodHours?: number | null;
  /** Retune only: every retune under this item must be tried first. */
  trialRequired?: boolean;
  /** PostOutward only: a run that has read text from strangers may still post without a person reading it first. Needs named channels and a rate. */
  afterUntrusted?: boolean;
  /** PostOutward only: most posts an hour on each channel. */
  ratePerHour?: number | null;
  expiresUtc?: string | null;
  reason?: string | null;
}

/** Whether an authority item applies now. Stopped: the person who gave it lost the right, or its source no longer applies. */
export type AuthorityItemState = 'Active' | 'Expired' | 'Revoked' | 'Stopped';

/** One kind of act an employee may do without asking, and where. */
export interface AuthorityItem {
  id: string;
  tenantId: string | null;
  employeeId: string;
  kind: AuthorityKind;
  scopes: AuthorityScope[];
  /** Its manager may pass it on to an employee below. */
  delegable: boolean;
  parallelLimit: number | null;
  headcountLimit: number | null;
  depthLimit: number | null;
  retuneLimit?: number | null;
  retunePeriodHours?: number | null;
  trialRequired?: boolean;
  afterUntrusted?: boolean;
  ratePerHour?: number | null;
  grantedByUserId: string | null;
  grantedByEmployeeId: string | null;
  /** The item it was passed down from. */
  sourceItemId: string | null;
  reason: string | null;
  expiresUtc: string | null;
  revokedUtc: string | null;
  revokedByUserId: string | null;
  stoppedNoticeUtc: string | null;
  state: AuthorityItemState;
  createdUtc: string;
  /** The proposal whose "approve and allow from now on" created it; filled on a list read. */
  fromProposalId?: string | null;
  /** When an act of the employee last went ahead on it; null when none has. Filled on a list read. */
  lastUsedUtc?: string | null;
}

export interface AuthorityItemQuery extends PageParams {
  order?: 'CreatedAscending' | 'CreatedDescending';
}

/** Whose proposals a standing approval answers. */
export type StandingApprovalScope = 'Tenant' | 'Team' | 'Employee';

/** A kind of act on a host that an employee can only propose, and that a standing approval may answer. */
export type HostCommandActKind = 'StoreCommand' | 'CheckCommand' | 'FleetActionCommand';

/** A person's standing approval of the employees' proposals for commands on hosts. */
export interface StandingApproval {
  id: string;
  tenantId: string | null;
  scope: StandingApprovalScope;
  /** The employee of a Team or Employee scope, or null for the tenant. */
  employeeId: string | null;
  acts: HostCommandActKind[];
  reason: string | null;
  /** The person who turned it on; the proposals it approves are approved in their name. */
  grantedByUserId: string | null;
  grantedByServerAdmin: boolean;
  createdUtc: string;
  revokedUtc: string | null;
  revokedByUserId: string | null;
  lastUsedUtc: string | null;
  useCount: number;
  active: boolean;
}

/** What a person asks for when they turn a standing approval on. */
export interface StandingApprovalRequest {
  scope: StandingApprovalScope;
  employeeId?: string | null;
  acts: HostCommandActKind[];
  reason?: string | null;
}

/** What Armada decided about a call of an employee. */
export type AgentActDecision = 'Allowed' | 'NeedsApproval' | 'Refused';

/** How the call ended. NotPerformed: it waited for an approval or was refused. */
export type AgentActResult = 'Started' | 'Succeeded' | 'Failed' | 'NotPerformed';

/** One call that an employee or a peer made. */
export interface AgentAct {
  id: string;
  tenantId: string | null;
  employeeId: string | null;
  peerId: string | null;
  /** The person it was done for. */
  userId: string | null;
  runTokenId: string | null;
  turnId: string | null;
  missionId: string | null;
  lineageId: string | null;
  tool: string;
  readOnly: boolean;
  decision: AgentActDecision;
  /** The authority item that allowed it. */
  authorityItemId: string | null;
  proposalId: string | null;
  result: AgentActResult;
  errorCode: string | null;
  subjectId: string | null;
  summary: string | null;
  durationMs: number | null;
  createdUtc: string;
}

/** Filters of the agent audit. Reads are left out unless `includeReads` is set. */
export interface AgentActQuery extends PageParams {
  employeeId?: string | null;
  userId?: string | null;
  turnId?: string | null;
  missionId?: string | null;
  lineageId?: string | null;
  tool?: string | null;
  decision?: AgentActDecision | null;
  result?: AgentActResult | null;
  /** Also the calls that only read. */
  includeReads?: boolean;
  createdAfter?: string | null;
  createdBefore?: string | null;
  order?: 'CreatedAscending' | 'CreatedDescending';
}

/** An email Armada owes the people of a tenant about a change to an account. */
export interface AccountNotice {
  id: string;
  tenantId: string;
  userId: string;
  email: string;
  change: 'Created' | 'Promoted' | 'PasswordReset' | 'Reactivated' | 'EmailChanged' | string;
  changedByUserId?: string | null;
  bySignUpService: boolean;
  recipients: string[];
  heldUntilUtc?: string | null;
  sentUtc?: string | null;
  createdUtc: string;
}

/** A one-time enrollment code exchanged for a token. */
export interface EnrollRequest {
  code: string;
  name?: string | null;
}

export interface AuthorityPreviewRequest {
  drafts?: AuthorityGrantRequest[];
  tool?: string | null;
  arguments?: string | null;
}

/** A sentence with its catalog key and values, so that a client can say it in its own language. */
export interface AuthorityPreviewLimit {
  text: string;
  textKey: string;
  textParams: Record<string, string> | null;
}

export interface AuthorityPreviewGrant {
  /** Null for authority that is not stored yet. */
  itemId: string | null;
  limits: AuthorityPreviewLimit[];
}

export interface AuthorityPreviewLine {
  kind: AuthorityKind;
  withoutAsking: boolean;
  text: string;
  itemIds: string[];
  grants: AuthorityPreviewGrant[];
  /** A captain that runs every command without asking can do it on its own computer, whatever Armada decides. */
  captainsCanAnyway: boolean;
  /** False for authority that a later version brings. */
  canBeGranted: boolean;
}

/** What the containment level in use protects, in words with their catalog keys. */
export interface ContainmentStatement {
  level: string;
  protects: string;
  protectsKey: string;
  reason: string;
  reasonKey: string;
  reasonParams: Record<string, string> | null;
  recommendation: string | null;
  recommendationKey: string | null;
}

export interface AuthorityPreview {
  employeeId: string;
  employeeName: string;
  lines: AuthorityPreviewLine[];
  containment: ContainmentStatement | null;
  /** What authority does not cover. Each sentence is its own catalog key. */
  notCovered: string[];
}

/** A named set of authority. Each adds to the one before it. */
export type ExecutiveStartingPoint = 'AskFirst' | 'Dispatch' | 'RunATeam' | 'Ship';

export interface ExecutiveTemplate {
  id: string;
  title: string;
  description: string;
  promptTemplateName: string;
  /** The standing order it brings as a draft. A cron schedule without a time zone takes the tenant's. */
  standingOrder: StandingOrderDefinition;
}

/** GET /api/v1/executives/templates. */
export interface ExecutiveTemplateList {
  templates: ExecutiveTemplate[];
}

/** POST /api/v1/executives and /executives/preview. Only the name is required, and only to create. */
export interface ExecutiveCreateRequest {
  name?: string | null;
  title?: string | null;
  description?: string | null;
  /** The person it answers to; the caller when left out. */
  ownerUserId?: string | null;
  /** Id of a template; a blank executive when left out. */
  template?: string | null;
  promptTemplateName?: string | null;
  captainPriorities?: EmployeeCaptainPriority[];
  /** Fleets and vessels it may work on. */
  reach?: AuthorityScope[];
  /** No authority when left out. */
  startingPoint?: ExecutiveStartingPoint | null;
  /** With Ship: how work reaches the main branch. */
  shipBy?: 'OpenPullRequest' | 'Land' | null;
  /** With RunATeam and Ship: most employees below it. */
  headcountLimit?: number | null;
  authority?: AuthorityGrantRequest[];
  /** Changes to the standing order of the template. */
  standingOrder?: StandingOrderRequest | null;
  /** Start that order now; otherwise it is kept as a draft. */
  startStandingOrder?: boolean;
  reason?: string | null;
}

/** Whether an employee can answer the caller now. With SignedOut and NoCaptain a message waits until somebody acts. */
export interface TurnReadiness {
  state: 'Ready' | 'Busy' | 'Paused' | 'SignedOut' | 'NoCaptain' | string;
  captainName?: string | null;
  untilUtc?: string | null;
  /** The caller can add a captain or sign one in. */
  canChange: boolean;
  /** Administrators who can, at most three. */
  people: string[];
  /** The captains the caller may choose, the soonest answer first; only when asked for. */
  captains?: CaptainReadiness[] | null;
}

/** Whether one captain that a person may choose for a conversation can answer now. */
export interface CaptainReadiness {
  captainId: string;
  captainName: string;
  state: 'Ready' | 'Busy' | 'Paused' | 'SignedOut' | string;
  untilUtc?: string | null;
}

export interface ExecutiveCaptains {
  allowed: number;
  supportApproval: number;
  supportedRuntimes: string[];
}

export interface ExecutivePreview extends AuthorityPreview {
  /** The starting point, written out item by item. */
  authority: AuthorityGrantRequest[];
  captains: ExecutiveCaptains;
}

/** A person in an executive's office. */
export interface OfficeMember {
  employeeId: string;
  userId: string;
  tenantId: string;
  canApprove: boolean;
  addedByUserId: string | null;
  createdUtc: string;
}

export interface ConversationUpdateRequest {
  title?: string;
  /** '' clears the vessel. */
  vesselId?: string;
  /** '' clears the objective. */
  objectiveId?: string;
  shared?: boolean;
  /** null clears the conversation's own command policy. */
  cliPermissionPolicy?: CliPermissionPolicy | null;
  captainId?: string | null;
  pinned?: boolean;
  archived?: boolean;
  /** The Harbor (hbr_) that runs the conversation's turns on the user's machine; '' clears it (run on the Admiral). */
  harborId?: string;
  /** The folder the captain runs in on the machine that runs the turn ('~' is that machine's home); '' clears it. */
  workingDirectory?: string;
  /** Playbooks for the conversation's turns; an empty list clears them. */
  selectedPlaybooks?: SelectedPlaybook[];
}

/** One entry of `GET /api/v1/conversations/actions`. */
export interface ConversationAction {
  /** Stable name, e.g. `dispatch`, `fleet-action`, `status`, `health`, `import`. */
  name: string;
  /** The slash command, e.g. `/dispatch`. */
  command?: string;
  title?: string;
  description?: string;
  /** The MCP tool the action runs; null for client-only actions such as `/import`. */
  toolName?: string | null;
  /** JSON schema of the tool arguments (object or JSON text). */
  argumentsSchema?: unknown;
}

// ---------------------------------------------------------------------------
// CLI tool permissions: how CLI captains (Claude Code, Codex, ...) handle shell, edit, and fetch tool calls that need
// permission. The server sends PascalCase; the API client camelizes. Enums travel as names.
// ---------------------------------------------------------------------------

/** Wire values of CliPermissionPolicyEnum. */
export type CliPermissionPolicy = 'Refuse' | 'ApproveInArmada' | 'Bypass';
/** Wire values of CliPermissionPolicySourceEnum: where the effective policy came from. */
export type CliPermissionPolicySource = 'RunApproval' | 'Conversation' | 'Employee' | 'Captain' | 'DenyRule' | 'ServerDefault';
/** Wire values of CliPermissionFallbackReasonEnum: why ApproveInArmada fell back to Refuse. */
export type CliPermissionFallbackReason = 'RuntimeUnsupported' | 'NoSessionToken' | 'RemoteHarbor';
/** Wire values of CliPermissionRequestStatusEnum. */
export type CliPermissionRequestStatus = 'Pending' | 'Allowed' | 'Denied' | 'Expired' | 'Cancelled';
/** Wire values of CliPermissionDecisionSourceEnum. */
export type CliPermissionDecisionSource = 'Approver' | 'AllowRule' | 'DenyRule' | 'ConversationBypass' | 'Timeout' | 'Cancelled' | 'DeliveryFailed';
/** Wire values of CliPermissionDecisionEnum. */
export type CliPermissionDecision = 'AllowOnce' | 'AllowAndRemember' | 'AllowForConversation' | 'Deny';
/** Wire values of CliPermissionRuleScopeEnum. */
export type CliPermissionRuleScope = 'Global' | 'Vessel' | 'Captain' | 'Employee';
/** Wire values of CliPermissionRuleActionEnum. */
export type CliPermissionRuleAction = 'Allow' | 'Deny';

/** The resolved CLI tool permission policy of an Ask thread (or mission). */
export interface CliPermissionResolution {
  requested: CliPermissionPolicy;
  effective: CliPermissionPolicy;
  source: CliPermissionPolicySource;
  fallbackReason?: CliPermissionFallbackReason | null;
  /** One-line English explanation from the server (display only; the dashboard builds its own from the typed fields). */
  note?: string | null;
}

/** A CLI tool call waiting on (or decided by) an approver in Armada. */
export interface CliPermissionRequest {
  /** Approve when the clock answers this request; null when the run stops and the request stays open instead. */
  timeoutDecision?: 'Deny' | 'Approve' | null;
  /** When the run was stopped to wait for the answer with its work kept, or null while it still runs. */
  parkedUtc?: string | null;
  /** When the run used the decision, or null. */
  appliedUtc?: string | null;
  /** Employee the run was for, or null. */
  employeeId?: string | null;
  /** Executive whose organization the run belongs to, or null. */
  executiveId?: string | null;
  id: string;
  tenantId?: string | null;
  userId?: string | null;
  captainId?: string | null;
  missionId?: string | null;
  voyageId?: string | null;
  vesselId?: string | null;
  conversationId?: string | null;
  messageId?: string | null;
  runtime?: string | null;
  toolName: string;
  /** The tool input as (redacted) JSON text. */
  inputText?: string | null;
  /** The command, URL, or path the tool acts on. */
  summaryText?: string | null;
  /** A rule pattern that would allow this call, e.g. Bash(git status:*). */
  suggestedRule?: string | null;
  status: CliPermissionRequestStatus | string;
  decisionSource?: CliPermissionDecisionSource | string | null;
  ruleId?: string | null;
  decidedByUserId?: string | null;
  decisionMessage?: string | null;
  expiresUtc?: string | null;
  decidedUtc?: string | null;
  createdUtc?: string;
  lastUpdateUtc?: string;
  captainName?: string | null;
  vesselName?: string | null;
  missionTitle?: string | null;
  conversationTitle?: string | null;
  /** True when the caller may allow or deny this request now. */
  canDecide?: boolean;
  /** True when the caller may also create an allow rule from it (Allow and remember). */
  canRemember?: boolean;
  /** True when the caller may allow every later call in the request's Ask conversation (Allow for this conversation). */
  canAllowForConversation?: boolean;
}

/** Body of POST /api/v1/cli-permissions/requests/{id}/decide. */
export interface CliPermissionDecisionRequest {
  decision: CliPermissionDecision;
  message?: string | null;
  rulePattern?: string | null;
  ruleScope?: CliPermissionRuleScope;
}

/** Filters and paging of POST /api/v1/cli-permissions/requests/enumerate; `limit` is the page size. */
export interface CliPermissionRequestQuery extends PageParams {
  status?: CliPermissionRequestStatus | null;
  missionId?: string | null;
  conversationId?: string | null;
  captainId?: string | null;
  vesselId?: string | null;
}

/** An allow or deny rule in Claude Code permission rule syntax, e.g. Bash(git status:*). */
export interface CliPermissionRule {
  id: string;
  tenantId?: string | null;
  scope: CliPermissionRuleScope;
  vesselId?: string | null;
  captainId?: string | null;
  employeeId?: string | null;
  pattern: string;
  action: CliPermissionRuleAction;
  description?: string | null;
  createdByUserId?: string | null;
  createdUtc?: string;
  lastUpdateUtc?: string;
}

/** Body of POST /api/v1/cli-permissions/rules. */
export interface CliPermissionRuleCreateRequest {
  pattern: string;
  action: CliPermissionRuleAction;
  scope: CliPermissionRuleScope;
  vesselId?: string | null;
  captainId?: string | null;
  employeeId?: string | null;
  tenantId?: string | null;
  description?: string | null;
}

/** Server `Permissions` settings group (global admin only). */
export interface CliPermissionSettingsData {
  /** Policy of an executive's turns (an Ask conversation included) when nothing nearer sets one. */
  turnDefaultPolicy: CliPermissionPolicy;
  missionDefaultPolicy: CliPermissionPolicy;
  allowOwnerApproval: boolean;
  /** Seconds a run waits for an answer before it is stopped with its work kept (10-3600, default 600). */
  promptParkSeconds: number;
}

// ==================== Vessel History ====================

/** Kind of change git reports for one path (server `GitChangeKindEnum`). */
export type GitChangeKind = 'Modified' | 'Added' | 'Deleted' | 'Renamed' | 'Copied' | 'TypeChanged' | 'Unmerged' | 'Unknown';

/** One changed path in a commit (server `GitChangedFile`). */
export interface GitChangedFile {
  kind: GitChangeKind;
  /** Repository-relative path; for a rename or copy, the new path. */
  path: string;
  /** Source path for a rename or copy; null otherwise. */
  oldPath: string | null;
  /** Added lines; null for binary files or when not measured. */
  addedLines: number | null;
  /** Deleted lines; null for binary files or when not measured. */
  deletedLines: number | null;
  isBinary: boolean;
}

/** Commit count for one calendar day (one heatmap cell). */
export interface VesselCommitActivityDay {
  /** yyyy-MM-dd in the requested UTC offset. */
  date: string;
  count: number;
}

/** Per-day commit counts for a vessel branch (GET /api/v1/vessels/{id}/history/activity). */
export interface VesselCommitActivity {
  vesselId: string;
  branch: string;
  /** First day, yyyy-MM-dd, inclusive. */
  from: string;
  /** Last day, yyyy-MM-dd, inclusive. */
  to: string;
  utcOffsetMinutes: number;
  /** One entry per day from..to inclusive, zero-filled, in date order. */
  days: VesselCommitActivityDay[];
  totalCommits: number;
  maxDayCount: number;
  /** Oldest commit date on the branch (whole history), or null when the branch has no commits. */
  firstCommitUtc: string | null;
  /** Newest commit date on the branch, or null when the branch has no commits. */
  lastCommitUtc: string | null;
  /** Error reading the repository (returned with HTTP 200), or null. */
  error: string | null;
}

/** One commit with what it changed (server `VesselCommit`). */
export interface VesselCommit {
  sha: string;
  shortSha: string;
  subject: string;
  body: string;
  authorName: string;
  authorEmail: string;
  authoredUtc: string;
  committerName: string;
  committerEmail: string;
  /** Commit date; history is ordered and filtered by it. */
  committedUtc: string;
  /** At most 64 entries; parentCount is the full count. */
  parentShas: string[];
  parentCount?: number;
  isMerge: boolean;
  /** All changed files, even when `files` is truncated. */
  filesChanged: number;
  addedLines: number;
  deletedLines: number;
  /** At most 200 entries. */
  files: GitChangedFile[];
  filesTruncated: boolean;
}

/** One page of commit history, newest first (GET /api/v1/vessels/{id}/history/commits). */
export interface VesselCommitPage {
  vesselId: string;
  branch: string;
  commits: VesselCommit[];
  /** Cursor for the next (older) page, or null on the last page. */
  nextCursor: string | null;
  /** Error reading the repository (returned with HTTP 200), or null. */
  error: string | null;
}

/** Query for `getVesselCommitActivity`. */
export interface VesselCommitActivityQuery {
  /** Branch; omitted for the vessel's default branch. */
  branch?: string | null;
  /** First day, yyyy-MM-dd; omitted for 364 days before `to`. */
  from?: string | null;
  /** Last day, yyyy-MM-dd; omitted for today in the offset. */
  to?: string | null;
  /** Offset to bucket days in (-840..840); omitted for UTC. */
  utcOffsetMinutes?: number | null;
}

/** Query for `getVesselCommits`. */
export interface VesselCommitQuery {
  /** Branch; omitted for the vessel's default branch. Ignored with `cursor`. */
  branch?: string | null;
  /** Exclusive upper bound on commit date (ISO 8601). Ignored with `cursor`. */
  before?: string | null;
  /** `nextCursor` from the previous page. */
  cursor?: string | null;
  /** Page size 1..200 (server default 50). */
  limit?: number | null;
}

/** Admin-only, explicitly synthetic demonstration import. */
export interface TokenUsageSyntheticRecord { model: string; runtime?: string | null; createdUtc: string; inputTokens: number; outputTokens: number; cachedTokens: number }
export interface TokenUsageSyntheticRequest { batchId: string; records: TokenUsageSyntheticRecord[] }
export interface TokenUsageSyntheticResult { batchId: string; sourceId: string; created: number; existing: number; fromUtc: string; toUtc: string; totalTokens: number }

// ==================== Stage outcomes and failure-cause rules ====================

/** Suspected cause of a stage attempt that fell short (FailureCauseEnum). */
export type FailureCause = 'None' | 'Protocol' | 'InstructionFollowing' | 'ToolUse' | 'Context' | 'Capability' | 'NotTheModel' | 'Unknown' | 'Mixed' | 'OwnershipViolation';

/** Where a stage outcome's cause came from (FailureCauseSourceEnum). */
export type FailureCauseSource = 'None' | 'Rule' | 'Judge' | 'Manual';

/** What Armada did after a stage attempt (StageDispositionEnum). */
export type StageDisposition = 'Completed' | 'Relaunched' | 'OutputRepair' | 'TieredUp' | 'Failed' | 'Interrupted' | 'Cancelled' | 'Pending';

/** One stage attempt: who ran it, what was observed, what Armada did next, and the suspected cause. */
export interface StageOutcome {
  id: string;
  tenantId?: string | null;
  userId?: string | null;
  missionId: string;
  voyageId?: string | null;
  vesselId?: string | null;
  captainId?: string | null;
  captainName?: string | null;
  /** Effective tier of the captain when it ran. */
  captainTier?: CaptainTier | null;
  /** Size band of the work. */
  sizeBand?: SizeBand | null;
  employeeName?: string | null;
  employeeId?: string | null;
  duty?: Duty | null;
  revisionId?: string | null;
  attempt: number;
  reworkRound: number;
  runtime?: string | null;
  model?: string | null;
  modelProvider?: string | null;
  modelEndpointId?: string | null;
  harborId?: string | null;
  contextTokens?: number | null;
  temperature?: number | null;
  topP?: number | null;
  toolsEnabled?: boolean | null;
  mcpToolsEnabled?: boolean | null;
  reasoningEffort?: string | null;
  runtimeVersion?: string | null;
  modelDigest?: string | null;
  promptVersion?: string | null;
  armadaVersion?: string | null;
  exitCode?: number | null;
  runtimeFailureKind?: string | null;
  stageCheckStatus?: string | null;
  stageCheckReason?: string | null;
  disposition: StageDisposition;
  failureKind?: string | null;
  failureReason?: string | null;
  judgeVerdict?: string | null;
  reviewedMissionId?: string | null;
  nextCaptainId?: string | null;
  suspectedCause: FailureCause;
  causeSource: FailureCauseSource;
  causeRuleId?: string | null;
  causeNote?: string | null;
  classifiedByUserId?: string | null;
  classifiedUtc?: string | null;
  isEvaluation: boolean;
  startedUtc?: string | null;
  endedUtc: string;
  durationMs?: number | null;
  createdUtc: string;
  lastUpdateUtc: string;
}

/** Filters for `listStageOutcomes` and `reclassifyStageOutcomes` (every field optional; reclassify ignores paging). */
export interface StageOutcomeQuery extends PageParams {
  /** Global admins only; ignored for everyone else. */
  tenantId?: string | null;
  missionId?: string | null;
  voyageId?: string | null;
  vesselId?: string | null;
  captainId?: string | null;
  employee?: string | null;
  duty?: Duty | null;
  model?: string | null;
  suspectedCause?: FailureCause | null;
  causeSource?: FailureCauseSource | null;
  disposition?: StageDisposition | null;
  isEvaluation?: boolean | null;
  /** ISO 8601 UTC, inclusive. */
  fromUtc?: string | null;
  /** ISO 8601 UTC, exclusive. */
  toUtc?: string | null;
}

/** What re-applying the rules did. */
export interface StageOutcomeReclassifyResult {
  examined: number;
  changed: number;
  skippedManual: number;
}

/** What a failure-cause rule matches: every criterion given must match; within a list any value matches. */
export interface FailureCauseRuleMatch {
  employees: string[];
  runtimes: string[];
  failureKinds: string[];
  runtimeFailureKinds: string[];
  stageCheckStatuses: string[];
  stageCheckReasons: string[];
  dispositions: StageDisposition[];
  textPattern?: string | null;
}

/** A rule that assigns a suspected cause to a stage attempt that fell short. */
export interface FailureCauseRule {
  id: string;
  /** Null applies the rule to every tenant. */
  tenantId?: string | null;
  name: string;
  description?: string | null;
  priority: number;
  enabled: boolean;
  isBuiltIn: boolean;
  match: FailureCauseRuleMatch;
  cause: FailureCause;
  createdByUserId?: string | null;
  createdUtc: string;
  lastUpdateUtc: string;
}

/** Body of `createFailureCauseRule` / `updateFailureCauseRule` (update replaces every field; tenantId is create-only). */
export interface FailureCauseRuleUpsertRequest {
  tenantId?: string | null;
  name: string;
  description?: string | null;
  priority?: number;
  enabled?: boolean;
  match: Partial<FailureCauseRuleMatch>;
  cause: FailureCause;
}

// ==================== Model probes (Evaluate) ====================

/** How deep an evaluation goes. Only Quick (mechanical probes) runs today; Full is rejected until Phase 5. */
export type ModelProbeDepth = 'Quick' | 'Full';

/** Which mechanical probe a result belongs to. */
export type ModelProbeKind = 'ServedContext' | 'OutputContract' | 'AsciiFormat' | 'ToolCalling' | 'Speed' | 'Determinism';

/** A probe's observation: CouldNotRun means the probe does not apply to the runtime, never a failure. */
export type ModelProbeOutcome = 'Passed' | 'Failed' | 'CouldNotRun';

/** Lifecycle of a probe run. */
export type ModelProbeRunStatus = 'Queued' | 'Running' | 'Completed' | 'Failed' | 'Cancelled';

/** What an evaluation targets. */
export type ModelProbeTarget = 'Captain' | 'ModelEndpoint';

/** Observations a probe recorded; only the fields of that probe are set. */
export interface ModelProbeMetrics {
  configuredContextTokens?: number | null;
  servedContextTokens?: number | null;
  contextMismatch?: boolean | null;
  compliant?: number | null;
  checked?: number | null;
  repairNeeded?: number | null;
  workerResultCompliant?: boolean | null;
  judgeVerdictCompliant?: boolean | null;
  judgeSectionsCompliant?: boolean | null;
  architectPlanCompliant?: boolean | null;
  violations?: number | null;
  emDashes?: number | null;
  smartQuotes?: number | null;
  ansiCodes?: number | null;
  otherNonAscii?: number | null;
  malformedCalls?: number | null;
  errorRecovered?: boolean | null;
  looping?: boolean | null;
  firstOutputMs4k?: number | null;
  outputTokensPerSecond4k?: number | null;
  firstOutputMs32k?: number | null;
  outputTokensPerSecond32k?: number | null;
  suggestedRequestTimeoutSeconds?: number | null;
  suggestedInactivityTimeoutSeconds?: number | null;
  suggestedStallTimeoutSeconds?: number | null;
  distinctOutputs?: number | null;
  answerAgreement?: boolean | null;
  minSimilarity?: number | null;
}

/** One probe's result within a run. */
export interface ModelProbeResult {
  id: string;
  runId: string;
  tenantId?: string | null;
  probe: ModelProbeKind;
  outcome: ModelProbeOutcome;
  summary?: string | null;
  /** Why the probe could not run (or failed). */
  reason?: string | null;
  attempts: number;
  tokensUsed: number;
  durationMs: number;
  metrics?: ModelProbeMetrics | null;
  outputExcerpt?: string | null;
  createdUtc: string;
}

/** One evaluation of a captain or model endpoint; evaluation runs never count in production stage outcomes. */
export interface ModelProbeRun {
  id: string;
  tenantId?: string | null;
  userId?: string | null;
  targetKind: ModelProbeTarget;
  captainId?: string | null;
  captainName?: string | null;
  modelEndpointId?: string | null;
  depth: ModelProbeDepth;
  status: ModelProbeRunStatus;
  isEvaluation: boolean;
  probeSetVersion: string;
  runtime?: string | null;
  runtimeVersion?: string | null;
  modelProvider?: string | null;
  model?: string | null;
  modelDigest?: string | null;
  configuredContextTokens?: number | null;
  servedContextTokens?: number | null;
  harborId?: string | null;
  inferenceHost?: string | null;
  tokenBudget: number;
  tokensUsed: number;
  passedCount: number;
  failedCount: number;
  couldNotRunCount: number;
  failureReason?: string | null;
  createdUtc: string;
  startedUtc?: string | null;
  completedUtc?: string | null;
  lastUpdateUtc: string;
  /** Battery run a Full Evaluate started (bat_ prefix), or null. */
  batteryRunId?: string | null;
  profileRevision?: Record<string, unknown>;
  profileError?: string;
  batteryError?: string;
  /** Client-enriched battery snapshot, requested by the evaluation progress panel. */
  batteryProgress?: {
    status: string;
    totalTasks: number;
    passedCount: number;
    failedCount: number;
    couldNotRunCount: number;
    pendingEvaluationCount: number;
    failureReason?: string | null;
  };
  /** Full Evaluate report, or null for Quick; a cancelled or timed-out Full run keeps a partial report (complete false). */
  report?: ModelEvaluationReport | null;
  /** Filled by getModelProbeRun; empty in list rows. */
  results: ModelProbeResult[];
}

/** Optional parameters of a Full Evaluate; every value has a server default. */
/** One task of a fixture battery pack. */
export interface BatteryTaskInfo {
  id: string;
  title?: string | null;
  employeeName?: string | null;
}

/** An installed fixture battery pack (GET /api/v1/battery/packs). */
export interface BatteryPackInfo {
  id: string;
  name?: string | null;
  version: number;
  domain?: string | null;
  description?: string | null;
  valid: boolean;
  errors: string[];
  tasks: BatteryTaskInfo[];
  taskCount: number;
}

export interface ModelEvaluationOptions {
  evaluatorCaptainId?: string | null;
  packs?: string[] | null;
  employees?: string[] | null;
  runCount?: number | null;
}

/** One mechanical count of a Full Evaluate report (the source of truth the narrative may cite). */
export interface ModelEvaluationCount {
  key: string;
  label: string;
  employeeName?: string | null;
  passed: number;
  failed: number;
  couldNotRun: number;
  pendingEvaluation: number;
  graded: number;
}

/** Per-employee battery outcomes: the total and one count per task. */
export interface ModelEvaluationEmployeeOutcome {
  employeeName: string;
  totals: ModelEvaluationCount;
  tasks: ModelEvaluationCount[];
}

/** A strength or weakness the evaluator wrote; its numbers equal the cited count. */
export interface ModelEvaluationFinding {
  text: string;
  key: string;
  passed: number;
  total: number;
}

/** The evaluator's grade of one battery attempt that needed subjective grading. */
export interface ModelEvaluationSubjectiveGrade {
  resultId: string;
  taskKey?: string | null;
  passed: boolean;
  note?: string | null;
}

/** Whether the evaluator's narrative was skipped, accepted after validation, or rejected. */
export type ModelEvaluationNarrativeStatus = 'Skipped' | 'Accepted' | 'Rejected';

/** The evaluator's narrative (only from the counts) and subjective grades. */
export interface ModelEvaluationNarrative {
  status: ModelEvaluationNarrativeStatus;
  reason?: string | null;
  strengths: ModelEvaluationFinding[];
  weaknesses: ModelEvaluationFinding[];
  observedProblems: string[];
  howToWork?: string | null;
  subjectiveGrades: ModelEvaluationSubjectiveGrade[];
  rejectedOutput?: string | null;
}

/** The report of a Full Evaluate. Advisory: nothing changes routing, employee captain lists or prompts. */
export interface ModelEvaluationReport {
  runId: string;
  complete: boolean;
  incompleteReason?: string | null;
  candidateFamily?: string | null;
  batteryRunId?: string | null;
  batteryCaptainId?: string | null;
  batteryStatus?: string | null;
  batteryTokensUsed: number;
  packs: string[];
  employees: string[];
  evaluatorCaptainId?: string | null;
  evaluatorCaptainName?: string | null;
  evaluatorFamily?: string | null;
  evaluatorExplicit: boolean;
  warnings: string[];
  notes: string[];
  probes: ModelEvaluationCount[];
  employeeOutcomes: ModelEvaluationEmployeeOutcome[];
  narrative: ModelEvaluationNarrative;
  profileId?: string | null;
  profileRevisionId?: string | null;
  createdUtc: string;
}

/** Filters for listModelProbeRuns. */
export interface ModelProbeRunQuery extends PageParams {
  captainId?: string | null;
  modelEndpointId?: string | null;
  status?: ModelProbeRunStatus | null;
}

/** Pack management returns raw JSON so invalid manifests remain editable. */
export interface BatteryPackDetail {
  id: string;
  manifestJson: string;
  info: BatteryPackInfo;
  files: { path: string; size: number }[];
}
export interface BatteryPackTextFile { path: string; content: string; }

/** One per-task battery result of a Full Evaluate (GET /api/v1/battery/runs/{id}/results), with its mission and voyage. */
export interface BatteryTaskResultInfo {
  output?: string | null;
  details?: Record<string, unknown> | null;
  id: string;
  runId: string;
  packId: string;
  packVersion: number;
  taskId: string;
  taskTitle?: string | null;
  employeeName?: string | null;
  employeeId?: string | null;
  attempt: number;
  outcome: 'Passed' | 'Failed' | 'CouldNotRun' | 'PendingEvaluation' | string;
  score?: number | null;
  summary?: string | null;
  reason?: string | null;
  vesselId?: string | null;
  voyageId?: string | null;
  missionId?: string | null;
  missionStatus?: string | null;
  durationMs: number;
  createdUtc: string;
  completedUtc?: string | null;
}

/** A model probe run with its battery task results, as the Evaluations detail page reads it. */
export interface ModelProbeRunWithBattery extends ModelProbeRun {
  batteryResults?: BatteryTaskResultInfo[];
  batteryResultsPage?: EnumerationResult<BatteryTaskResultInfo>;
  batteryResultsError?: string;
}

// ==================== Account usage capture ====================

export type UsageCaptureMode = 'Auto' | 'Disabled' | 'Custom';
export type UsageSnapshotStatus = 'Ok' | 'Unsupported' | 'AuthMissing' | 'Failed' | 'Estimated';

/** One provider limit window. Null numbers mean unknown, never zero. */
export interface UsageWindow {
  name: string;
  usedPercent: number | null;
  used: number | null;
  limit: number | null;
  unit: string | null;
  windowMinutes: number | null;
  resetsUtc: string | null;
  /** Adapter-declared reset semantics; absent or Unknown keeps continuous reservation accounting. */
  resetKind?: 'Unknown' | 'Rolling' | 'Fixed' | null;
  model: string | null;
  scope: string | null;
  configurationRevision?: string | null;
  coverageNote: string | null;
}

/** Sanitized latest or historical account observation, shared by every member captain. */
export interface UsageSnapshotView {
  accountId?: string | null;
  id: string | null;
  tenantId: string | null;
  hostId: string | null;
  harborId: string | null;
  runtime: string;
  provider: string | null;
  accountKey: string | null;
  /** Runtime login the snapshot was captured under (1.6.0); null for the host default login, absent on older servers. */
  loginId?: string | null;
  captainIds: string[];
  /** Names of captainIds in the same order; null when a captain no longer exists. */
  captainNames?: (string | null)[] | null;
  capturedUtc: string;
  status: UsageSnapshotStatus;
  errorCode: string | null;
  windows: UsageWindow[];
  stale: boolean;
  observedUtc: string | null;
  requestedIntervalSeconds: number;
  effectiveIntervalSeconds: number;
  capabilityReason: string | null;
  /** Armada's estimated reservations per observed window (latest reads); never part of observed usage. */
  reservationEstimates?: UsageReservationEstimate[];
  /** Estimated consumption could not be settled or attributed yet; selection treats the account as uncertain. */
  reservationUncertain?: boolean;
}

/** Armada's estimated reservation against one observed window (UsageReservationEstimate.cs). */
export interface UsageReservationEstimate {
  windowName: string;
  windowMinutes?: number | null;
  model?: string | null;
  activePercent: number;
  unsettledPercent: number;
}

export interface UsageCaptureReceipt {
  jobId: string | null;
  status: string;
  joinedExisting: boolean;
  nextEligibleUtc: string | null;
}

export interface UsageSeriesPoint {
  bucketStartUtc: string;
  bucketEndUtc: string;
  lastPercent: number | null;
  minPercent: number | null;
  maxPercent: number | null;
  meanPercent: number | null;
  lastResetUtc: string | null;
  observedUtc: string | null;
  observationAgeSeconds: number | null;
  observationCount: number;
  status: string | null;
  inputTokens: number;
  outputTokens: number;
  cachedTokens: number;
  totalTokens: number;
  reportedCost: number | null;
  costCurrency: string | null;
  estimated: boolean;
  /** API-equivalent cost in USD of the records priced from published Weathertop rates; null when pricing is off or nothing was priced. */
  estimatedCost?: number | null;
  /** Displayed cost (reported USD where present, else the estimate) with coverage; null when Weathertop pricing is off. */
  cost?: UsageCost | null;
}

export interface UsageSeries {
  provider: string | null;
  accountKey: string | null;
  /** The runtime login the account's latest observation was captured under (1.6.0), with its name and (masked) email. */
  loginId?: string | null;
  loginName?: string | null;
  accountEmail?: string | null;
  hostId: string | null;
  runtime: string | null;
  window: string | null;
  model: string | null;
  costCurrency: string | null;
  points: UsageSeriesPoint[];
  /** API-equivalent cost in USD of the records priced from published Weathertop rates; null when pricing is off or nothing was priced. */
  estimatedCost?: number | null;
  /** Displayed cost (reported USD where present, else the estimate) with coverage; null when Weathertop pricing is off. */
  cost?: UsageCost | null;
}

export interface UsageCoverage {
  unattributedRecords: number;
  excludedUnattributedRecords: number;
  nonMissionRecords: number;
  missionRecords: number;
  knownCostRecords: number;
  seriesTruncated: boolean;
  warning: string | null;
}

export interface UsageSeriesResult {
  fromUtc: string;
  toUtc: string;
  bucketMinutes: number;
  resolution: string;
  groupBy: string;
  series: UsageSeries[];
  coverage: UsageCoverage;
  /** Rate source; null when Weathertop pricing is off. */
  pricing?: UsagePricingAttribution | null;
}

export interface UsageMissionRow {
  missionId: string;
  title: string | null;
  status: string | null;
  vesselId: string | null;
  vesselName: string | null;
  captainId: string | null;
  captainName: string | null;
  accountKey: string | null;
  hostId: string | null;
  missionUrl: string | null;
  completedUtc: string;
  inputTokens: number;
  outputTokens: number;
  cachedTokens: number;
  totalTokens: number;
  reportedCost: number | null;
  costCurrency: string | null;
  estimated: boolean;
  costCoverage: number;
  /** API-equivalent cost in USD of the records priced from published Weathertop rates; null when pricing is off or nothing was priced. */
  estimatedCost?: number | null;
  /** Displayed cost (reported USD where present, else the estimate) with coverage; null when Weathertop pricing is off. */
  cost?: UsageCost | null;
}

export interface UsageMissionResult extends EnumerationResult<UsageMissionRow> {
  coverage: UsageCoverage;
  /** Rate source; null when Weathertop pricing is off. */
  pricing?: UsagePricingAttribution | null;
}

/** Identity filters shared by the usage reads; ranges are UTC ISO-8601 [from,to). */
export interface UsageFilter extends PageParams {
  sortBy?: string;
  sortDirection?: 'ascending' | 'descending';
  captainId?: string;
  harborId?: string;
  hostId?: string;
  runtime?: string;
  provider?: string;
  accountKey?: string;
  from?: string;
  to?: string;
}

export interface UsageSeriesFilter extends UsageFilter {
  from: string;
  to: string;
  metric: 'limits' | 'tokens';
  groupBy: 'account' | 'provider';
  bucketMinutes: 5 | 60 | 360;
  window?: string;
  model?: string;
}

export interface UsageMissionFilter extends UsageFilter {
  from: string;
  to: string;
  provider: string;
  window?: string;
  model?: string;
  sortBy?: string;
  sortDirection?: 'ascending' | 'descending';
}

/** Server-wide capture settings (GET/PUT /api/v1/settings usageCapture group). */
export interface UsageCaptureSettings {
  enabled: boolean | null;
  effectiveEnabled?: boolean;
  defaultsRevision?: number;
  minimumIntervalSeconds: number;
  allowPtyFallback: boolean | null;
  probeTimeoutSeconds: number;
  maximumConcurrentProbes: number;
  maximumConcurrentProbesPerHost: number;
  maximumBackoffSeconds: number;
  maximumExcerptBytes: number;
  rawSnapshotRetentionDays: number;
  rollupRetentionDays: number;
}

/** Authorized selection projection; internal account identities are never included. */
export interface CaptainSelectionCandidateView {
  captainId: string;
  captainName: string;
  captainAvailable: boolean;
  model?: string | null;
  band: 'Comfortable' | 'Constrained' | 'Unknown' | 'Blocked';
  reasonCode: string;
  canSelect: boolean;
  availablePercent?: number | null;
  capturedUtc?: string | null;
  nextReconsiderUtc?: string | null;
  rank: number;
  actualSelection: boolean;
  hypotheticalSelection: boolean;
  /** Runtime login the candidate runs as (1.6.0); null for the host default login. */
  loginId?: string | null;
  /** Why a selectable candidate lost (1.6.0), for example LessRemainingAllowance. */
  lossReasonCode?: string | null;
  /** Missions the captain was running when evaluated (1.7.0); with maxConcurrency it explains AtCapacity. */
  activeMissionCount?: number | null;
  /** The captain's mission slot limit when evaluated (1.7.0). */
  maxConcurrency?: number | null;
  /** Observed stage duration p50 in milliseconds for the mission's employee (R17-5.17), or null with too few samples. */
  stageP50Ms?: number | null;
}
export interface CaptainSelectionDecisionView {
  id: string;
  tenantId: string;
  missionId: string;
  executionAttemptId?: string | null;
  trigger: string;
  outcome: string;
  mode: UsageSelectionSettings['mode'];
  strategy: CaptainSelectionStrategy;
  selectedCaptainId?: string | null;
  selectedCaptainName?: string | null;
  selectedCaptainAvailable: boolean;
  intendedModel?: string | null;
  reportedModel?: string | null;
  modelReportingSource?: string | null;
  hypotheticalCaptainId?: string | null;
  reasonCode: string;
  algorithmVersion: string;
  policyRevisionId: string;
  evaluatedUtc: string;
  nextReconsiderUtc?: string | null;
  /** 1.6.0 explanation fields; absent on older decisions. */
  target?: CaptainTarget | null;
  targetSource?: CaptainTargetSource | null;
  effectiveStrategy?: CaptainSelectionStrategy | null;
  strategySource?: CaptainTargetSource | null;
  selectedLoginId?: string | null;
  selectedBand?: CaptainSelectionCandidateView['band'] | null;
  selectedAvailablePercent?: number | null;
  selectedRoutingBucket?: string | null;
  /** Who chose the captain. */
  chooser?: RoutingChooser | null;
  fitResult?: string | null;
  selectedTier?: CaptainTier | null;
  sizeBand?: SizeBand | null;
}
export interface UsageSelectionRecovery {
  id: string; missionId: string; actorUserId: string; reason: string; allowFallback: boolean; reserveException: boolean; revision: number; createdUtc: string;
}
export interface UsageSelectionRecoveryRequest {
  expectedRevision: number; allowFallback: boolean; reserveException: boolean; reason: string;
}
export interface CaptainSelectionSummary {
  recovery?: UsageSelectionRecovery | null;
  canManageRecovery?: boolean;
  missionId: string;
  currentMode: UsageSelectionSettings['mode'];
  currentStrategy: CaptainSelectionStrategy;
  historyAvailable: boolean;
  currentAttempt?: CaptainSelectionDecisionView | null;
  latestDecision?: CaptainSelectionDecisionView | null;
}
export interface CaptainSelectionDecisionDetail {
  recovery?: UsageSelectionRecovery | null;
  decision: CaptainSelectionDecisionView;
  policy: UsageSelectionSettings;
  candidates: EnumerationResult<CaptainSelectionCandidateView>;
  executionEvents: EnumerationResult<{ eventKind: string; actualModel?: string | null; reportingSource?: string | null; occurredUtc: string }>;
  /** Visible evaluated candidates counted by reason instead of stored individually, largest first. */
  omittedCandidates?: CaptainSelectionOmittedReason[];
}
export interface CaptainSelectionOmittedReason {
  reasonCode: string;
  count: number;
}
export interface CaptainSelectionPreview {
  isPreview?: boolean;
  algorithmVersion?: string;
  missionId: string;
  mode: UsageSelectionSettings['mode'];
  strategy: CaptainSelectionStrategy;
  evaluatedUtc: string;
  reasonCode: string;
  actualCaptainId?: string | null;
  hypotheticalCaptainId?: string | null;
  /** 1.6.0: the runner-up and the explanation fields (the target preview fills these). */
  runnerUpCaptainId?: string | null;
  target?: CaptainTarget | null;
  targetSource?: CaptainTargetSource | null;
  effectiveStrategy?: CaptainSelectionStrategy | null;
  strategySource?: CaptainTargetSource | null;
  selectedLoginId?: string | null;
  selectedBand?: CaptainSelectionCandidateView['band'] | null;
  selectedAvailablePercent?: number | null;
  selectedRoutingBucket?: string | null;
  /** Who chose the captain. */
  chooser?: RoutingChooser | null;
  fitResult?: string | null;
  selectedTier?: CaptainTier | null;
  sizeBand?: SizeBand | null;
  /** 1.6.0: captains the target matched, and how many of them could take work now. */
  candidateCount?: number;
  eligibleCount?: number;
  candidates: EnumerationResult<CaptainSelectionCandidateView>;
}
export interface CaptainSelectionHistoryQuery extends PageParams {
  outcome?: string;
  trigger?: string;
  from?: string;
  to?: string;
}

/** Where a model profile's served context came from (Armada.Core.Enums.ContextLengthSourceEnum). */
export type ContextLengthSource = 'Configured' | 'Discovered' | 'Measured';

/** Where an effective timeout came from (Armada.Core.Enums.TimeoutSourceEnum). */
export type TimeoutSource = 'Global' | 'Measured' | 'Profile';

/** Employee prompt variant a profile renders (Armada.Core.Enums.PromptVariantEnum). */
export type PromptVariant = 'Current' | 'Lean' | 'Compact';

/** Stable identity of a model profile (Armada.Core.Models.ModelProfileIdentity). */
export interface ModelProfileIdentity {
  runtime: string;
  provider: string | null;
  model: string | null;
  servedContextTokens: number | null;
  servedContextSource?: ContextLengthSource | null;
}

/** What the model can use as served: administrator values plus probe results (RS-8.1). */
export interface ModelProfileCapabilities {
  toolsAvailable: boolean | null;
  mcpAvailable: boolean | null;
  probedToolsAvailable?: boolean | null;
  probedMcpAvailable?: boolean | null;
  probedUtc?: string | null;
}

/** Rendering overrides; null means no override. */
export interface ModelProfileRendering {
  template: string | null;
  repeatContractAtEnd: boolean | null;
  maxFilesPerMission: number | null;
}

/** Per-model recovery overrides (RS-5.5); null uses the global setting. */
export interface ModelProfileRecovery {
  maxResumes: number | null;
  unclassifiedResumes: number | null;
  transientGraceMinutes: number | null;
  judgeReworkRounds: number | null;
  outputRepairAttempts: number | null;
  tierUpAfterResumes: number | null;
}

/** The recovery policy in effect (global settings with the profile overrides applied). */
export interface RecoveryPolicy {
  modelProfileId: string | null;
  maxResumes: number;
  unclassifiedResumes: number;
  transientGraceMinutes: number;
  judgeReworkRounds: number;
  outputRepairAttempts: number;
  tierUpAfterResumes: number;
}

/** Per-model timeout overrides in minutes (RS-8.8); null uses the measured-speed default or the global setting. */
export interface ModelProfileTimeouts {
  stallThresholdMinutes: number | null;
  toolWaitHardLimitMinutes: number | null;
  maxRuntimeMinutes: number | null;
  firstOutputMinutes: number | null;
}

/** The timeouts in effect, with where each came from. */
export interface TimeoutPolicy {
  modelProfileId: string | null;
  speedScale: number;
  stallThresholdMinutes: number;
  stallThresholdSource: TimeoutSource;
  toolWaitHardLimitMinutes: number;
  toolWaitHardLimitSource: TimeoutSource;
  maxRuntimeMinutes: number;
  maxRuntimeSource: TimeoutSource;
  firstOutputMinutes: number;
  firstOutputSource: TimeoutSource;
}

/** The newest speed measurement from a probe run (server-owned). */
export interface ModelProfileSpeed {
  tokensPerSecond: number | null;
  firstOutputMs: number | null;
  measuredUtc: string | null;
}

/** The administrator's tier and the outcome-data suggestion (RS-8.5); only tier is editable. */
export interface ModelProfileTiering {
  tier: CaptainTier | null;
  suggestedTier: CaptainTier | null;
  suggestedReason: string | null;
  suggestedSamples: number | null;
  suggestedUtc: string | null;
}

/** One immutable revision of a model profile (runtime version, digest). */
export interface ModelProfileRevisionSummary {
  id: string;
  runtimeVersion: string | null;
  modelDigest: string | null;
  firstSeenUtc: string;
  evaluationRunId?: string | null;
}

/** The model as served (Armada.Core.Models.ModelProfile). */
export interface ModelProfile {
  id: string;
  tenantId: string | null;
  identity: ModelProfileIdentity;
  capabilities: ModelProfileCapabilities;
  rendering: ModelProfileRendering;
  recovery: ModelProfileRecovery;
  tiering: ModelProfileTiering;
  effectiveRecovery?: RecoveryPolicy | null;
  timeouts: ModelProfileTimeouts;
  speed: ModelProfileSpeed;
  effectiveTimeouts?: TimeoutPolicy | null;
  notes: string | null;
  revisions?: ModelProfileRevisionSummary[];
  createdUtc: string;
  lastUpdateUtc: string;
}

/** Body of PUT /api/v1/model-profiles/{id}: a section the body carries replaces it whole; omitted sections keep their value. */
export interface ModelProfileUpdateRequest {
  capabilities?: { toolsAvailable: boolean | null; mcpAvailable: boolean | null };
  rendering?: ModelProfileRendering;
  recovery?: ModelProfileRecovery;
  timeouts?: ModelProfileTimeouts;
  tiering?: { tier: CaptainTier | null };
  notes?: string;
}

/** Filters of GET /api/v1/model-profiles. */
export interface ModelProfileListQuery extends PageParams {
  runtime?: string;
  provider?: string;
  model?: string;
}

/** Tokens and cost of a run or a stage in a mission's journey. cost is null when nothing has a price. */
export interface MissionFlowUsage {
  inputTokens: number;
  outputTokens: number;
  cachedTokens: number;
  /** Some of the tokens were estimated because the runtime did not report them. */
  estimated: boolean;
  cost: UsageCost | null;
}

/** One run of a stage. A retried, repaired or tiered-up stage has several. */
export interface MissionFlowRun {
  attempt: number;
  captainId: string | null;
  captainName: string | null;
  runtime: string | null;
  model: string | null;
  /** What Armada did when the run ended, or null while it waits or works. */
  disposition: string | null;
  verdict: string | null;
  failureReason: string | null;
  failureKind: string | null;
  startedUtc: string | null;
  endedUtc: string | null;
  usage: MissionFlowUsage | null;
}

/** One stage of a mission's journey: a mission of its own with every run it took. What was not recorded is null. */
export interface MissionFlowStage {
  missionId: string;
  title: string;
  status: string;
  employeeId: string | null;
  employeeName: string | null;
  duty: Duty | null;
  dependsOnMissionId: string | null;
  rescueOfMissionId: string | null;
  reworkRound: number;
  reworkTieredUp: boolean;
  tierUpCount: number;
  createdUtc: string;
  startedUtc: string | null;
  completedUtc: string | null;
  branchName: string | null;
  commitHash: string | null;
  prUrl: string | null;
  landingHeld: boolean;
  failureReason: string | null;
  failureKind: string | null;
  blackBoxEntryId: string | null;
  /** The newest runs, oldest first; runCount is the full count. */
  runs: MissionFlowRun[];
  runCount: number;
  usage: MissionFlowUsage | null;
  diff: { files: number; added: number; removed: number } | null;
  submissionKind: string | null;
  submissionSummary: string | null;
  verdict: string | null;
  findingCount: number | null;
  planMissionCount: number | null;
  artifactCount: number;
}

/** Who or what asked for the work of a mission's journey. */
export interface MissionFlowRequest {
  rootKind: string | null;
  employeeId: string | null;
  employeeName: string | null;
  userId: string | null;
  userName: string | null;
  lineageId: string | null;
  /** The start of the brief; briefLength is the full length. */
  brief: string | null;
  briefLength: number;
  createdUtc: string;
}

/** A mission beside a mission's journey: its parent, a child, or another slice of the same plan. */
export interface MissionFlowLink {
  missionId: string;
  kind: 'Parent' | 'Child' | 'Slice';
  stageMissionId: string;
  title: string;
  status: string;
  employeeName: string | null;
  duty: Duty | null;
}

/** The journey of one logical mission (GET /api/v1/missions/{id}/flow), the same from every one of its stages. */
export interface MissionFlow {
  missionId: string;
  title: string;
  voyageId: string | null;
  voyageTitle: string | null;
  vesselId: string | null;
  request: MissionFlowRequest;
  stages: MissionFlowStage[];
  truncated: boolean;
  /** At most 50; linkCount is the full count. */
  links: MissionFlowLink[];
  linkCount: number;
  generatedUtc: string;
}

/** One logical mission of a voyage's flow: the mission and its later stages, with every rework and rescue. */
export interface VoyageFlowMission {
  /** The first stage, which stands for the whole mission. */
  missionId: string;
  title: string;
  vesselId: string | null;
  /** Any stage of the mission this one was filed under; it starts after that one's last stage. */
  parentMissionId: string | null;
  branchStrategy: 'New' | 'ContinueParent' | 'ForkFromParent';
  /** An integration mission: it starts after every other mission of the voyage. */
  waitForVoyageWorkers: boolean;
  stages: MissionFlowStage[];
}

/** Every mission of a voyage with every stage and run, as summaries. What was not recorded is null. */
export interface VoyageFlow {
  voyageId: string;
  title: string;
  status: string;
  vesselId: string | null;
  createdUtc: string;
  completedUtc: string | null;
  request: MissionFlowRequest;
  /** Logical missions, oldest first; missionCount is the full count. */
  missions: VoyageFlowMission[];
  missionCount: number;
  /** Stages were left out, because the voyage has more than one answer holds. */
  truncated: boolean;
  generatedUtc: string;
}

/** One stage attempt of a mission (GET /api/v1/missions/{id}/attempts, Armada.Core.Models.MissionAttempt). */
export interface MissionAttempt {
  outcomeId: string;
  attempt: number;
  reworkRound: number;
  captainId: string | null;
  captainName: string | null;
  runtime: string | null;
  model: string | null;
  modelProvider: string | null;
  modelEndpointId: string | null;
  disposition: string;
  failureKind: string | null;
  failureReason: string | null;
  runtimeFailureKind: string | null;
  contractRepairKind: string | null;
  isRepair: boolean;
  tieredUp: boolean;
  nextCaptainId: string | null;
  judgeVerdict: string | null;
  suspectedCause: string | null;
  isEvaluation: boolean;
  startedUtc: string | null;
  endedUtc: string;
  durationMs: number | null;
}

/** A mission's attempt history with its tier-up and recovery counters (RS-12.1). */
export interface MissionAttemptHistory {
  missionId: string;
  voyageId: string | null;
  employeeName: string | null;
  mode: MissionMode;
  status: string;
  captainId: string | null;
  tier: CaptainTier | null;
  tierUpCount: number;
  tieredUpFromCaptainId: string | null;
  tieredUpFromModel: string | null;
  reworkTieredUp: boolean;
  redispatchAttempts: number;
  outputRepairAttempts: number;
  noOpRedispatchAttempts: number;
  stallRecoveryAttempts: number;
  /** Recoveries per cause (1.7.0, R17-2.4); absent on older servers. */
  modelTimeoutRecoveries?: number;
  processExitRecoveries?: number;
  admiralRestartRecoveries?: number;
  hostLostRecoveries?: number;
  attempts: MissionAttempt[];
}

/** A finding in a submitted verdict or result (Armada.Core.Models.StageFinding). */
export interface StageFinding {
  file: string | null;
  line: number | null;
  severity: string;
  scenario: string;
  requiredFix: string | null;
}

/** A submitted Judge verdict (Armada.Core.Models.StageVerdictSubmission). */
export interface StageVerdictSubmission {
  verdict: string;
  correctness: string;
  blastRadius: string;
  sourceFidelity: string;
  summary: string | null;
  findings: StageFinding[];
  specConflict: string | null;
}

/** A submitted stage result (Armada.Core.Models.StageResultSubmission). */
export interface StageResultSubmission {
  status: string;
  summary: string;
  /** Report sections (Armada.Core.Models.StageReportSection). */
  sections?: { heading: string; body: string }[] | null;
  findings: StageFinding[];
}

/** What a Research stage submits (Armada.Core.Models.StageReportSubmission, 2.0.0). */
export interface StageReportSubmission {
  summary: string;
  body?: string | null;
  bodyArtifactId?: string | null;
  sources: { title: string; url: string; note?: string | null }[];
  confidence: string;
  confidenceReason?: string | null;
}

/** What a Triage stage submits (Armada.Core.Models.StageTriageSubmission, 2.0.0). */
export interface StageTriageSubmission {
  classification: string;
  priority: string;
  duplicates: { reference: string; note?: string | null }[];
  routing: { decision: string; target?: string | null; reason: string };
  summary: string;
}

/** What a Release stage submits (Armada.Core.Models.StageReleaseSubmission, 2.0.0). */
export interface StageReleaseSubmission {
  version: string;
  versionReason?: string | null;
  artifacts: { fileName: string; sha256: string; registry?: string | null; url?: string | null }[];
  tag?: string | null;
  notes?: string | null;
  evidence: string[];
  summary: string;
}

/** The typed body of a stage submission: exactly one of plan, verdict, result, report, triage or release is set. */
export interface StageSubmissionEnvelope {
  kind: string;
  plan?: unknown;
  verdict?: StageVerdictSubmission | null;
  result?: StageResultSubmission | null;
  report?: StageReportSubmission | null;
  triage?: StageTriageSubmission | null;
  release?: StageReleaseSubmission | null;
}

/** A plan, verdict, or result a captain submitted (GET /api/v1/missions/{id}/submissions), newest first. */
export interface StageSubmission {
  /** Submission id (prefix sbm_). */
  id?: string;
  tenantId: string | null;
  missionId: string;
  attemptId: string;
  employeeName: string;
  employeeId?: string | null;
  kind: string;
  source: string;
  submission: StageSubmissionEnvelope;
  createdUtc: string;
}

// ==================== Runtime logins (1.6.0) ====================

/** Harness login mode (Armada.Core.Enums.RuntimeLoginModeEnum). */
export type RuntimeLoginMode = 'HostDefault' | 'ConfigDirectory' | 'ApiKey';
/** Observed login status (Armada.Core.Enums.RuntimeLoginStatusEnum). */
export type RuntimeLoginStatus = 'Unverified' | 'SignedIn' | 'SignedOut' | 'Expired' | 'Unreachable' | 'Error';
/** Host platform a login was last probed on (Armada.Core.Enums.HostPlatformEnum). */
export type HostPlatform = 'Unknown' | 'MacOs' | 'Windows' | 'Linux';
/** Shell a sign-in command is written for (Armada.Core.Enums.HostShellEnum). */
export type HostShell = 'Posix' | 'PowerShell' | 'Cmd';
/** How account emails are shown (Armada.Core.Enums.RuntimeLoginIdentityDisplayEnum). */
export type RuntimeLoginIdentityDisplay = 'Full' | 'Masked';
/** Outcome of the last idle renewal (Armada.Core.Enums.RuntimeLoginRenewalOutcomeEnum). */
export type RuntimeLoginRenewalOutcome = 'NotNeeded' | 'Renewed' | 'InUse' | 'Rejected' | 'Failed';
/** Import source (Armada.Core.Enums.RuntimeLoginImportSourceEnum). */
export type RuntimeLoginImportSource = 'CurrentLogin' | 'CredentialFile';
/** Login list sort field (Armada.Core.Enums.RuntimeLoginSortEnum). */
export type RuntimeLoginSort = 'CreatedUtc' | 'Name' | 'LastVerifiedUtc' | 'LoginExpiresUtc' | 'Usage';
/** login.changed kind (Armada.Core.Enums.RuntimeLoginChangeKindEnum). */
export type RuntimeLoginChangeKind = 'Created' | 'Updated' | 'StatusChanged' | 'CaptainBound' | 'CaptainUnbound' | 'Deleted';

/** One vendor account for one harness on one host. Never carries a credential. */
export interface RuntimeLogin {
  id: string;
  tenantId?: string | null;
  userId?: string | null;
  name: string;
  runtime: string;
  /** Harbor that hosts the login; null for the Admiral host. */
  harborId?: string | null;
  /** The Harbor's name, or Admiral; sent by newer servers so a row needs no Harbor lookup. */
  hostName?: string | null;
  hostPlatform: HostPlatform;
  mode: RuntimeLoginMode;
  configDirectory?: string | null;
  hasApiKey: boolean;
  /** Last four characters of the API key; never the key. */
  apiKeyPreview?: string | null;
  apiKeyUpdatedUtc?: string | null;
  /** Per RuntimeLogins.IdentityDisplay: full, or masked as p***@example.com. */
  accountEmail?: string | null;
  accountOrganization?: string | null;
  accountPlan?: string | null;
  status: RuntimeLoginStatus;
  statusDetail?: string | null;
  loginExpiresUtc?: string | null;
  lastVerifiedUtc?: string | null;
  lastRenewedUtc?: string | null;
  lastRenewalAttemptUtc?: string | null;
  lastRenewalOutcome?: RuntimeLoginRenewalOutcome | null;
  renewalFailureStreak?: number;
  maxConcurrentMissions?: number | null;
  notes?: string | null;
  active: boolean;
  createdUtc: string;
  lastUpdateUtc: string;
  /** Compact usage summary, present only when the list asked for includeUsage. */
  usage?: RuntimeLoginUsageSummary | null;
}

/** Compact usage of a login's captains (includeUsage on list and enumerate). Percents are 0 to 100 or null. */
export interface RuntimeLoginUsageSummary {
  fiveHourUsedPercent?: number | null;
  fiveHourResetsUtc?: string | null;
  weeklyUsedPercent?: number | null;
  weeklyResetsUtc?: string | null;
  remainingPercent?: number | null;
  band?: CaptainSelectionCandidateView['band'];
  observedUtc?: string | null;
  stale?: boolean;
  status?: UsageSnapshotView['status'] | null;
  snapshotCount?: number;
  /**
   * The same windows per model group, for an account with separate limits per group (Antigravity); null for every other
   * runtime. The percents above are then the fullest of any group.
   */
  groups?: RuntimeLoginUsageGroup[] | null;
}

/** The windows of one model group of a login. Percents are 0 to 100, or null when unknown. */
export interface RuntimeLoginUsageGroup {
  key: string;
  name: string;
  fiveHourUsedPercent?: number | null;
  fiveHourResetsUtc?: string | null;
  weeklyUsedPercent?: number | null;
  weeklyResetsUtc?: string | null;
}

/** POST /api/v1/runtime-logins/{id}/open-terminal. */
export interface RuntimeLoginTerminalResult {
  loginId: string;
  harborId?: string | null;
  hostPlatform: HostPlatform;
  /** False when the host tried and no terminal started; run `command` by hand. */
  opened: boolean;
  message?: string | null;
  command?: string | null;
  workingDirectory?: string | null;
}

/** GET /api/v1/runtimes/installed: the Admiral host's harnesses, in the shape a Harbor advertises them. */
export interface AdmiralRuntimeInventory {
  runtimes: HarborCapability[];
  checkedUtc: string;
}

/** Read-only login summary carried on captain reads. */
export interface RuntimeLoginSummary {
  id: string;
  name: string;
  runtime: string;
  harborId?: string | null;
  /** The Harbor's name, or Admiral. */
  hostName: string;
  mode: RuntimeLoginMode;
  accountEmail?: string | null;
  status: RuntimeLoginStatus;
  active: boolean;
}

/** Why a login needs an operator (the summary route's reasons, most urgent first). */
export type RuntimeLoginAttentionReason = 'SignedOut' | 'Expired' | 'Unreachable' | 'Error' | 'RenewalFailing' | 'Expiring';

/** One login that needs an operator, from GET /api/v1/runtime-logins/summary. */
export interface RuntimeLoginAttentionItem {
  login: RuntimeLoginSummary;
  reason: RuntimeLoginAttentionReason;
  loginExpiresUtc?: string | null;
}

/** The active login with the least allowance left in one window, from GET /api/v1/runtime-logins/summary. */
export interface RuntimeLoginClosestToLimit {
  login: RuntimeLoginSummary;
  leftPercent: number;
  resetsUtc?: string | null;
}

/**
 * GET /api/v1/runtime-logins/summary (1.6.0): every login that matches the filters, aggregated in one small read for
 * the Logins summary strip. At most 25 attention rows are named; attentionCount counts them all.
 */
export interface RuntimeLoginOverview {
  total: number;
  active: number;
  signedIn: number;
  byStatus: { status: RuntimeLoginStatus; count: number }[];
  byRuntime: { runtime: string; count: number; signedIn: number }[];
  byHost: { harborId?: string | null; hostName: string; count: number; signedIn: number }[];
  attentionCount: number;
  attention: RuntimeLoginAttentionItem[];
  closestWeekly?: RuntimeLoginClosestToLimit | null;
  closestFiveHour?: RuntimeLoginClosestToLimit | null;
  expiryWarningDays: number;
  computedUtc: string;
  totalMs?: number;
}

/** Body of POST and PUT /api/v1/runtime-logins. On PUT, omitted fields keep their values. */
export interface RuntimeLoginRequest {
  name?: string;
  runtime?: string;
  /** Omit for the Admiral host; an empty string on PUT moves back to the Admiral host. */
  harborId?: string | null;
  mode?: RuntimeLoginMode;
  /** Omitted with ConfigDirectory mode, the host picks a managed directory. */
  configDirectory?: string | null;
  /** Write-only API key for ApiKey logins; never returned. */
  apiKey?: string | null;
  /** 1 to 64; 0 on PUT clears the cap. */
  maxConcurrentMissions?: number | null;
  notes?: string | null;
  active?: boolean;
}

/** Querystring filters of GET /api/v1/runtime-logins. */
export interface RuntimeLoginQuery extends PageParams {
  order?: 'CreatedAscending' | 'CreatedDescending';
  runtime?: string;
  harborId?: string;
  admiralHostOnly?: boolean;
  status?: RuntimeLoginStatus;
  name?: string;
  accountEmail?: string;
  active?: boolean;
  sortBy?: RuntimeLoginSort;
  /** Adds each row's compact usage summary (Usage). */
  includeUsage?: boolean;
}

/** An untracked login location on a host. */
export interface RuntimeLoginCandidate {
  runtime: string;
  harborId?: string | null;
  mode: RuntimeLoginMode;
  configDirectory?: string | null;
  status: RuntimeLoginStatus;
  accountEmail?: string | null;
  accountPlan?: string | null;
  probedUtc: string;
}

export interface RuntimeLoginDiscoveryResult {
  harborId?: string | null;
  discoveredUtc: string;
  candidates: RuntimeLoginCandidate[];
}

/** Body of POST /api/v1/runtime-logins/adopt. */
export interface RuntimeLoginAdoptRequest {
  name: string;
  runtime?: string;
  harborId?: string | null;
  mode?: RuntimeLoginMode;
  configDirectory?: string | null;
}

export interface RuntimeLoginShellCommand {
  shell: HostShell;
  command: string;
}

/** GET /api/v1/runtime-logins/{id}/sign-in: commands for the login's host, the preferred shell first. */
export interface RuntimeLoginSignIn {
  loginId: string;
  hostPlatform: HostPlatform;
  configDirectory?: string | null;
  commands: RuntimeLoginShellCommand[];
  /** English notes; shown as is when the server sends no note details. */
  notes: string[];
  /** The notes with their catalog template and parameters (1.6.0), so each one can be shown translated. */
  noteDetails?: RuntimeLoginSignInNote[] | null;
  canOpenTerminal: boolean;
}

/** One sign-in note: a stable key (runtimeLogins.signIn.*), an English template that is a catalog phrase, its parameters and the English text. */
export interface RuntimeLoginSignInNote {
  key?: string | null;
  template?: string | null;
  parameters?: Record<string, string> | null;
  text: string;
}

/** One priority row of a employee priority preview, counted by the router's own eligibility predicate. */
export interface EmployeePriorityMatch {
  index: number;
  priority: EmployeeCaptainPriority;
  /** False when an earlier priority already wins or availability stops at priority 1. */
  considered: boolean;
  matchCount: number;
  eligibleCount: number;
  freeCount: number;
  reasonCode?: string | null;
}

/** GET /api/v1/runtime-logins/{id}/usage. */
export interface RuntimeLoginUsage {
  loginId: string;
  captainIds: string[];
  snapshots: UsageSnapshotView[];
  evaluatedUtc: string;
}

export interface RuntimeLoginDeleteOptions {
  replacementLoginId?: string;
  unbind?: boolean;
}

export interface RuntimeLoginDeleteResult {
  loginId: string;
  replacementLoginId?: string | null;
  captainIds: string[];
}

/** Error Data for login-specific failures (RuntimeLoginInUse, RuntimeLoginBusy, RuntimeLoginMismatch, ...). */
export interface RuntimeLoginErrorDetail {
  code: string;
  loginId?: string | null;
  reason?: string | null;
  captainIds: string[];
  runningMissionIds: string[];
}

export interface RuntimeLoginImportRequest {
  source?: RuntimeLoginImportSource;
  path?: string;
}

export interface RuntimeLoginApiKeyResult {
  loginId: string;
  hasApiKey: boolean;
  apiKeyPreview?: string | null;
  apiKeyUpdatedUtc?: string | null;
}

export interface RuntimeLoginDrainResult {
  loginId: string;
  active: boolean;
  /** At most 1000 ids; runningMissionCount is the full count. */
  runningMissionIds: string[];
  runningMissionCount?: number;
  idle: boolean;
  /** False when the login was already inactive. */
  changed?: boolean;
  /** The blocker admission holds new missions with (LoginInactive). */
  holdReasonCode?: string;
  checkedUtc?: string;
}

/** RuntimeLogins block of GET /api/v1/status/health. */
export interface RuntimeLoginHealth {
  status: string;
  total: number;
  signedOut: number;
  expired: number;
  expiring: number;
  unreachable: number;
  message?: string | null;
}

/** login.changed WebSocket payload. */
export interface RuntimeLoginChange {
  loginId: string;
  name: string;
  runtime: string;
  harborId?: string | null;
  kind: RuntimeLoginChangeKind;
  status: RuntimeLoginStatus;
  captainId?: string | null;
  changedUtc: string;
}

/** Settings tree RuntimeLogins.Launch. */
export interface RuntimeLoginLaunchSettings {
  inheritedCredentialVariables?: string[];
  apiKeyFileName?: string;
  maxApiKeyFileBytes?: number;
  apiKeyVariables?: Record<string, string>;
  geminiForceFileStorage?: boolean;
}

/** Settings tree RuntimeLogins (Armada.Core.Settings.RuntimeLoginSettings). */
export interface RuntimeLoginSettings {
  managedRoot: string;
  verifyIntervalMinutes: number;
  /** Periodic verification of every login (default true). */
  verificationEnabled?: boolean;
  /** Automatic renewal of expiring sign-ins (default true). */
  renewalEnabled?: boolean;
  /** Admiral-host logins can open a sign-in terminal on the Admiral desktop (default false). */
  admiralOpensSignInTerminal?: boolean;
  probeTimeoutSeconds: number;
  expiryWarningDays: number;
  identityDisplay: RuntimeLoginIdentityDisplay;
  renewalLeadMinutes: number;
  usageRefreshMinutes: number;
  launch?: RuntimeLoginLaunchSettings;
  antigravityMinimumVersion: string;
  antigravityKnownGoodVersions: string[];
  antigravityProbeTimeoutSeconds: number;
}

// ==================== Captain targets (1.6.0) ====================

export type CaptainTargetKind = 'Captain' | 'Login' | 'Runtime';
/** Where a target or strategy came from (Armada.Core.Enums.CaptainTargetSourceEnum). */
export type CaptainTargetSource = 'Mission' | 'Voyage' | 'Stage' | 'Employee' | 'Server' | 'Executive';

/** What a dispatch, mission, voyage, stage or preview asks for when choosing a captain. */
export interface CaptainTarget {
  kind: CaptainTargetKind;
  captainId?: string | null;
  loginId?: string | null;
  runtime?: string | null;
  model?: string | null;
  /** Null uses the server setting. */
  strategy?: CaptainSelectionStrategy | null;
  /** Wait for a matching captain instead of falling back to other routing. */
  strict?: boolean;
}

/** Body of POST /api/v1/captain-selection/preview. */
export interface CaptainTargetPreviewRequest extends PageParams {
  target?: CaptainTarget | null;
  employee?: string;
  duty?: Duty | null;
  vesselId?: string;
  tier?: CaptainTier;
}

// ==================== Lineages and freezes (2.0.0) ====================
export type LineageRootKind = 'Person' | 'Objective' | 'Schedule' | 'Trigger' | 'Peer' | 'Release';
export type LineageState = 'Open' | 'Frozen' | 'Closed';
export type FreezeScope = 'Employee' | 'Subtree' | 'Lineage' | 'Tenant' | 'Server';
export type FreezeState = 'Active' | 'Released';
export type FreezePlacer = 'Person' | 'Manager' | 'Guard';
export type GuardName = 'LineageWork' | 'LineageAge' | 'RootsOpened' | 'RunsPerDay' | 'DelegationDepth' | 'RetuneInterval' | 'RetuneOscillation' | 'ShadowReplays' | 'HopLimit' | 'ConsultStack' | 'ConsultTime' | 'ThreadSize' | 'SendRate' | 'TreeDepth' | 'Span' | 'Headcount' | 'HireRate' | 'FanOutWidth' | 'RepeatEscalation' | 'ReviewRounds' | 'NoProgress' | 'PingPong' | 'WakeRate' | 'EscalationServiceTime' | 'ReEscalation' | 'InboundPeerRate' | 'ChatPostRate' | 'ChatReplies' | 'Budget';
export type FreezableWorkKind = 'Mission' | 'Turn' | 'CheckRun' | 'FleetActionRun' | 'BatteryRun';
export type GuardAction = 'Refuse' | 'FreezeLineage' | 'FreezeOrganization' | 'RequestApproval' | 'Skip' | 'Escalate' | 'Stop' | 'FreezeThread' | 'CloseThread' | 'ReturnOpen' | 'FreezeScope' | 'Warn';
export type GuardLimitScope = 'Server' | 'Tenant' | 'Subtree' | 'Lineage';

/** A person that a lineage runs for. */
export interface LineagePerson {
  userId: string;
  addedUtc: string;
}

/** Everything that one piece of work caused. */
export interface Lineage {
  id: string;
  /** What was asked, in the words of its first mission, or null when no mission came of it. */
  title?: string | null;
  tenantId: string | null;
  rootKind: LineageRootKind;
  rootReference: string | null;
  rootEmployeeId: string | null;
  /** True when no executive runs the work: a person dispatched it. */
  direct: boolean;
  people: LineagePerson[];
  causedByLineageId: string | null;
  rootLineageId: string;
  originHop: number;
  originDepth: number;
  missionCount: number;
  turnCount: number;
  highestHop: number;
  greatestDepth: number;
  state: LineageState;
  createdUtc: string;
  lastActivityUtc: string;
  closedUtc: string | null;
  closedByUserId: string | null;
  /** W3C trace context of the root span, or null while nothing collected traces. The second part is the trace id. */
  traceParent?: string | null;
}

export interface LineageMission {
  id: string;
  title: string;
  status: string;
  employeeId: string | null;
  voyageId: string | null;
  hop: number;
  depth: number;
  createdUtc: string;
}

export interface LineageTotals {
  lineages: number;
  turns: number;
  missions: number;
  highestHop: number;
  greatestDepth: number;
  work: number;
}

/** The freeze that holds a piece of work. */
export interface FreezeHold {
  freezeId: string;
  cancelsRunningWork: boolean;
  reason: string | null;
}

/** A guard that refused or froze something. */
export interface GuardEvent {
  id: string;
  tenantId: string | null;
  guard: GuardName;
  action: GuardAction;
  /** Budget that was used up, when the guard is Budget. */
  budgetId: string | null;
  lineageId: string | null;
  rootLineageId: string | null;
  employeeId: string | null;
  freezeId: string | null;
  limit: number;
  used: number;
  detail: string;
  /** What the two employees exchanged messages about, for a guard that counts by subject. */
  subject: string | null;
  otherEmployeeId: string | null;
  escalationId: string | null;
  /** The acts that led to the trip, the root first. */
  chain: GuardAct[];
  createdUtc: string;
}

/** One act in the chain that led to a guard trip. */
export interface GuardAct {
  kind: 'Lineage' | 'Mission' | 'Turn';
  id: string;
  title: string;
  employeeId: string | null;
  hop: number | null;
  createdUtc: string;
}

/** A limit as it applies to one subject, and where it comes from. */
export interface GuardLimitInForce {
  setting: string;
  unit: string;
  enabled: boolean;
  limit: number;
  source: GuardLimitScope;
  sourceId: string | null;
  used: number | null;
}

/** What a guard counts, what it does, and the limits that apply. */
export interface GuardExplanation {
  guard: GuardName;
  counts: string;
  action: GuardAction;
  escalates: boolean;
  tripsAtLimit: boolean;
  advice: string;
  limits: GuardLimitInForce[];
}

export interface GuardsInForce {
  employeeId: string | null;
  lineageId: string | null;
  guards: GuardExplanation[];
}

/** A limit that a person set for a tenant, a team or one lineage. */
export interface GuardLimit {
  tenantId: string;
  scope: GuardLimitScope;
  scopeId: string;
  setting: string;
  enabled: boolean;
  limit: number;
  setByUserId: string | null;
  setUtc: string;
}

/** The server's limits and what was set over them. */
export interface GuardTable {
  server: GuardExplanation[];
  set: GuardLimit[];
  /** True on a hosted server, where a tenant may only be stricter. */
  stricterOnly: boolean;
}

export interface GuardSetRequest {
  setting: string;
  limit?: number | null;
  enabled?: boolean | null;
  employeeId?: string | null;
}

export interface GuardSubject {
  guard?: GuardName | null;
  employeeId?: string | null;
  lineageId?: string | null;
}

export interface GuardEventQuery extends PageParams {
  guard?: GuardName | null;
  employeeId?: string | null;
  lineageId?: string | null;
  rootLineageId?: string | null;
  freezeId?: string | null;
}

/** How a freeze is settled. `limit` and `CloseLineage` are for a lineage that a guard froze. */
export interface FreezeReleaseRequest {
  reason?: string | null;
  action?: 'Release' | 'CloseLineage';
  limit?: number | null;
}

export interface LineageDetail {
  lineage: Lineage;
  rootTotals: LineageTotals;
  hold: FreezeHold | null;
  missions: LineageMission[];
  caused: Lineage[];
  guardEvents: GuardEvent[];
}

export interface LineageQuery extends PageParams {
  order?: 'CreatedAscending' | 'CreatedDescending';
  createdAfter?: string | null;
  createdBefore?: string | null;
  status?: LineageState | null;
  rootKind?: LineageRootKind | null;
  rootReference?: string | null;
  rootEmployeeId?: string | null;
  rootLineageId?: string | null;
  causedByLineageId?: string | null;
}

// ==================== Standing orders and wakes (2.0.0) ====================
/** The state of a standing order. Frozen: a freeze holds its employee, and it comes back when the freeze is released. */
export type StandingOrderState = 'Draft' | 'Active' | 'Paused' | 'Frozen';
/** How a standing order comes due. */
export type StandingOrderSchedule = 'Interval' | 'Cron';
/** What a wake does: the employee's turn, or a fixed dispatch of one pipeline. */
export type StandingOrderAction = 'Wake' | 'Dispatch';
/** What a standing order does about wakes it missed during a gap. */
export type WakeCatchUp = 'Skip' | 'RunOnce';
/** Who made a change of a standing order. */
export type StandingOrderOrigin = 'Person' | 'Employee' | 'Manager' | 'Admiral';
/** The state of a wake. */
export type WakeState = 'Waiting' | 'Claimed' | 'Running' | 'Ended';
/** How a wake ended. */
export type WakeOutcome = 'Quiet' | 'Acted' | 'Attention' | 'Escalated' | 'Failed' | 'Skipped' | 'Unreported';
/** What started a wake. */
export type WakeSource = 'Schedule' | 'Manual' | 'Webhook' | 'Event' | 'GitHub' | 'Once' | 'Chat';

/** What a standing order says, as each revision records it. */
export interface StandingOrderDefinition {
  title: string;
  objective: string;
  healthy: string | null;
  mayDo: string | null;
  escalateTo: string | null;
  schedule: StandingOrderSchedule;
  minIntervalMinutes: number | null;
  maxIntervalMinutes: number | null;
  cronExpression: string | null;
  timeZone: string | null;
  action: StandingOrderAction;
  vesselId: string | null;
  pipeline: string | null;
  /** Who does the work of a Dispatch order, instead of a pipeline. */
  workEmployeeId?: string | null;
  /** The duty of that work; with no workEmployeeId, whoever holds it does the work. */
  workDuty?: Duty | null;
  instructions: string | null;
  catchUp: WakeCatchUp;
}

/** A standing order on an employee, with its scheduler state. */
export interface StandingOrder {
  id: string;
  tenantId: string;
  employeeId: string;
  /** The employee's name when the order was read. */
  employeeName?: string | null;
  definition: StandingOrderDefinition;
  state: StandingOrderState;
  revision: number;
  origin: StandingOrderOrigin;
  /** The person on whose request it was made; its wakes act within that person's permissions. */
  requestedByUserId: string | null;
  createdByEmployeeId: string | null;
  currentIntervalMinutes: number;
  nextDueUtc: string | null;
  lastWakeUtc: string | null;
  lastOutcome: WakeOutcome | null;
  lastWakeId: string | null;
  consecutiveFailures: number;
  heldByWakeId: string | null;
  heldCondition: string | null;
  heldItemId: string | null;
  pausedReason: string | null;
  isHeld: boolean;
  createdUtc: string;
  lastUpdateUtc: string;
}

/** One change of a standing order. */
export interface StandingOrderRevision {
  standingOrderId: string;
  number: number;
  tenantId: string;
  origin: StandingOrderOrigin;
  userId: string | null;
  employeeId: string | null;
  change: string;
  reason: string | null;
  state: StandingOrderState;
  definition: StandingOrderDefinition;
  createdUtc: string;
}

/** One wake: of a standing order, a one-time wake with the source Once, or one for the messages of a listened channel with the source Chat. */
export interface Wake {
  id: string;
  tenantId: string;
  /** Empty for a one-time wake and for one that messages in a listened channel caused. */
  standingOrderId: string;
  employeeId: string;
  dueUtc: string;
  source: WakeSource;
  sourceReference: string | null;
  note: string | null;
  /** When a one-time wake was asked for; null for every other wake. */
  askedUtc: string | null;
  /** The conversation a one-time wake was asked for in, where its turn answers. */
  conversationId: string | null;
  /** The mission a one-time wake was asked for in. */
  missionId: string | null;
  /** The note and the outcome text were left out: it was asked for in another person's conversation. */
  isPrivate: boolean;
  state: WakeState;
  outcome: WakeOutcome | null;
  summary: string | null;
  condition: string | null;
  requestedNextUtc: string | null;
  attempt: number;
  claimedBy: string | null;
  inboxItemId: string | null;
  turnId: string | null;
  voyageId: string | null;
  lineageId: string | null;
  requestedByUserId: string | null;
  intervalMinutes: number | null;
  createdUtc: string;
  startedUtc: string | null;
  endedUtc: string | null;
  lastUpdateUtc: string;
}

/** A standing order with its bounds, the wake that runs and its latest wakes. */
export interface StandingOrderDetail {
  order: StandingOrder;
  employeeName: string | null;
  minIntervalMinutes: number;
  maxIntervalMinutes: number;
  openWake: Wake | null;
  recentWakes: Wake[];
}

/** A new standing order, or the fields of one to change. */
export interface StandingOrderRequest {
  employeeId?: string | null;
  title?: string | null;
  objective?: string | null;
  healthy?: string | null;
  mayDo?: string | null;
  escalateTo?: string | null;
  schedule?: StandingOrderSchedule | null;
  minIntervalMinutes?: number | null;
  maxIntervalMinutes?: number | null;
  cronExpression?: string | null;
  timeZone?: string | null;
  action?: StandingOrderAction | null;
  vesselId?: string | null;
  pipeline?: string | null;
  /** Who does the work of a Dispatch order, by id or name, instead of a pipeline. Empty clears it and the duty. */
  workEmployee?: string | null;
  /** The duty of that work, instead of a pipeline. */
  workDuty?: Duty | null;
  instructions?: string | null;
  catchUp?: WakeCatchUp | null;
  /** Draft or Active, on create only. */
  state?: StandingOrderState | null;
  reason?: string | null;
}

/** When an employee wakes by itself next. With no dueUtc and no triggers, nothing wakes it. */
export interface NextWake {
  employeeId: string;
  dueUtc: string | null;
  /** Schedule for a standing order, Once for a one-time wake, Chat for messages that wait. */
  source: WakeSource | null;
  standingOrderId: string | null;
  title: string | null;
  wakeId: string | null;
  frozen: boolean;
  triggers: number;
  /** Chat channels it listens to: a message there wakes it. */
  channels: number;
  drafts: number;
  paused: number;
}

/** A one-time wake of an employee: at a time, or after a delay. */
export interface ScheduleWakeRequest {
  employeeId?: string | null;
  /** What to look at or do then. */
  note: string;
  /** Give this or afterMinutes. */
  atUtc?: string | null;
  afterMinutes?: number | null;
}

export interface StandingOrderQuery extends PageParams {
  order?: 'CreatedAscending' | 'CreatedDescending';
  createdAfter?: string | null;
  createdBefore?: string | null;
  /** The order's state. */
  status?: StandingOrderState | null;
  employeeId?: string | null;
  action?: StandingOrderAction | null;
}

export interface WakeQuery extends PageParams {
  order?: 'CreatedAscending' | 'CreatedDescending';
  createdAfter?: string | null;
  createdBefore?: string | null;
  /** The wake's state. */
  status?: WakeState | null;
  outcome?: WakeOutcome | null;
  source?: WakeSource | null;
  employeeId?: string | null;
  standingOrderId?: string | null;
  lineageId?: string | null;
}

// ==================== Consults and messages (2.0.0) ====================
/** Where a consult stands. Unanswered: the consult time ran out. */
export type ConsultState = 'Queued' | 'Running' | 'Answered' | 'Unanswered' | 'Failed' | 'Cancelled';

/** A question one employee asked another with the MCP tool consult_employee, answered in a read-only turn. */
export interface Consult {
  id: string;
  tenantId: string | null;
  state: ConsultState;
  askerEmployeeId: string;
  askerName: string | null;
  /** Name of the employee that answers. */
  employeeName: string | null;
  askerUserId: string | null;
  askerConversationId: string | null;
  askerTurnId: string | null;
  askerMissionId: string | null;
  questionText: string;
  references: string[];
  /** The consult whose answerer asked this one. */
  parentConsultId: string | null;
  depth: number;
  hop: number;
  taskId: string | null;
  /** The answerer's turn. */
  turnId: string | null;
  answerText: string | null;
  /** Why there is no answer. */
  errorText: string | null;
  inboxItemId: string | null;
  /** When the asker stopped waiting, so that the answer comes as a ticket. */
  ticketedUtc: string | null;
  /** The employee that answers. */
  employeeId: string | null;
  revisionId: string | null;
  executiveId: string | null;
  lineageId: string | null;
  objectiveId: string | null;
  duty: Duty | null;
  triggerKind: string | null;
  loginId: string | null;
  createdUtc: string;
  startedUtc: string | null;
  completedUtc: string | null;
  lastUpdateUtc: string;
}

export interface ConsultQuery extends PageParams {
  order?: 'CreatedAscending' | 'CreatedDescending';
  createdAfter?: string | null;
  createdBefore?: string | null;
  status?: ConsultState | null;
  /** Employee that asked or answered. */
  employeeId?: string | null;
  lineageId?: string | null;
  parentConsultId?: string | null;
}

export type MessageThreadState = 'Open' | 'Frozen' | 'Closed';

/** A thread of messages between employees and people. */
export interface MessageThread {
  id: string;
  tenantId: string | null;
  subject: string;
  state: MessageThreadState;
  closedReason: string | null;
  messageCount: number;
  /** Null when a person started it. */
  createdByEmployeeId: string | null;
  createdByUserId: string | null;
  lineageId: string | null;
  createdUtc: string;
  lastMessageUtc: string;
  lastUpdateUtc: string;
}

/** One recipient of a message: an employee or a person. */
export interface AgentMessageRecipient {
  id: string;
  messageId: string;
  employeeId: string | null;
  userId: string | null;
  name: string | null;
  inboxItemId: string | null;
  /** When a turn of the employee took it up. */
  deliveredUtc: string | null;
}

/** A message from an employee or a person. */
export interface AgentMessage {
  id: string;
  tenantId: string | null;
  messageThreadId: string;
  sequence: number;
  /** Null when a person sent it. */
  senderEmployeeId: string | null;
  senderUserId: string | null;
  senderName: string | null;
  subject: string | null;
  bodyText: string;
  urgency: InboxUrgency;
  hop: number;
  recipients: AgentMessageRecipient[];
  employeeId: string | null;
  revisionId: string | null;
  executiveId: string | null;
  lineageId: string | null;
  objectiveId: string | null;
  duty: Duty | null;
  triggerKind: string | null;
  loginId: string | null;
  createdUtc: string;
}

export interface MessageSendRequest {
  /** Employees by ID, name or handle. Leave it out in an answer to reach everybody else in the thread. */
  to?: string[] | null;
  messageThreadId?: string | null;
  subject?: string | null;
  body: string;
  urgency?: InboxUrgency;
}

/** A thread with its messages, oldest first, at most the latest 200. */
export interface MessageThreadDetail {
  thread: MessageThread;
  messages: AgentMessage[];
}

export interface AgentMessageQuery extends PageParams {
  order?: 'CreatedAscending' | 'CreatedDescending';
  createdAfter?: string | null;
  createdBefore?: string | null;
  messageThreadId?: string | null;
  /** Employee that sent or got it. */
  employeeId?: string | null;
  urgency?: InboxUrgency | null;
  lineageId?: string | null;
}

export interface MessageThreadQuery extends PageParams {
  order?: 'CreatedAscending' | 'CreatedDescending';
  createdAfter?: string | null;
  createdBefore?: string | null;
  status?: MessageThreadState | null;
  /** Employee that takes part in it. */
  employeeId?: string | null;
  lineageId?: string | null;
}

// ==================== Agent tasks (2.0.0) ====================
/** The states of a task, as A2A names them. */
/** Who holds an escalation or a dispute (Armada.Core.Enums.EscalationLevelEnum). */
export type EscalationLevel = 'Manager' | 'Executive' | 'Person';

export type EscalationState = 'Open' | 'Answered' | 'Cancelled';

export type EscalationSeverity = 'Normal' | 'High' | 'Critical';

export type EscalationStepKind = 'Raised' | 'RaisedAgain' | 'SkippedLevel' | 'PassedUp' | 'TimedOut' | 'Answered' | 'Cancelled';

/** One choice of an escalation. Its number is its place in the list, from 1. */
export interface EscalationOption {
  label: string;
  detail?: string | null;
}

/** A question an employee could not settle (Armada.Core.Models.Escalation). */
export interface Escalation {
  id: string;
  tenantId?: string | null;
  state: EscalationState;
  question: string;
  context?: string | null;
  options: EscalationOption[];
  /** Number of the option the employee recommends. */
  recommendation?: number | null;
  severity: EscalationSeverity;
  /** Whether the work that raised it waits for the answer. */
  blocking: boolean;
  language?: string | null;
  level: EscalationLevel;
  /** The manager that holds it, or null when a person does. */
  holderEmployeeId?: string | null;
  heldSinceUtc: string;
  missionId?: string | null;
  voyageId?: string | null;
  conversationId?: string | null;
  turnId?: string | null;
  userId?: string | null;
  questionKey?: string;
  answerOption?: number | null;
  answerText?: string | null;
  answeredByEmployeeId?: string | null;
  answeredByUserId?: string | null;
  answeredUtc?: string | null;
  createdUtc: string;
  lastUpdateUtc: string;
  /** The employee that raised it. */
  employeeId?: string | null;
  revisionId?: string | null;
  executiveId?: string | null;
  lineageId?: string | null;
  objectiveId?: string | null;
  duty?: string | null;
  triggerKind?: string | null;
  loginId?: string | null;
}

export interface EscalationStep {
  id: string;
  escalationId: string;
  step: EscalationStepKind;
  byEmployeeId?: string | null;
  byUserId?: string | null;
  toEmployeeId?: string | null;
  text?: string | null;
  createdUtc: string;
}

export interface EscalationDetail {
  escalation: Escalation;
  steps: EscalationStep[];
}

export interface EscalationQuery extends PageParams {
  status?: EscalationState | null;
  level?: EscalationLevel | null;
  employeeId?: string | null;
  lineageId?: string | null;
  voyageId?: string | null;
  missionId?: string | null;
}

export interface EscalationAnswerRequest {
  option?: number | null;
  answer?: string | null;
}

export interface EscalationPassUpRequest {
  reason: string;
  question?: string | null;
  options?: EscalationOption[] | null;
  recommendation?: number | null;
  language?: string | null;
}

export type DisputeState = 'Open' | 'Decided' | 'Cancelled';

export type DisputeDecision = 'Uphold' | 'Overrule' | 'AmendPlan' | 'AmendSpecification' | 'Escalate';

export interface DisputePosition {
  employeeId?: string | null;
  text: string;
  evidence?: string | null;
}

/** A finding two employees disagree about; its id is the id of the finding (Armada.Core.Models.Dispute). */
export interface Dispute {
  id: string;
  tenantId?: string | null;
  state: DisputeState;
  subject: string;
  blocking: boolean;
  /** The one who raised the finding. */
  author: DisputePosition;
  /** The one who rejects it. */
  addressee: DisputePosition;
  level: EscalationLevel;
  holderEmployeeId?: string | null;
  heldSinceUtc: string;
  missionId?: string | null;
  voyageId?: string | null;
  userId?: string | null;
  findingKey?: string | null;
  decision?: DisputeDecision | null;
  decisionReason?: string | null;
  decidedByEmployeeId?: string | null;
  decidedByUserId?: string | null;
  decidedUtc?: string | null;
  createdUtc: string;
  lastUpdateUtc: string;
  employeeId?: string | null;
  revisionId?: string | null;
  executiveId?: string | null;
  lineageId?: string | null;
  objectiveId?: string | null;
  duty?: string | null;
  triggerKind?: string | null;
  loginId?: string | null;
}

export interface DisputeQuery extends PageParams {
  status?: DisputeState | null;
  level?: EscalationLevel | null;
  employeeId?: string | null;
  lineageId?: string | null;
  voyageId?: string | null;
  missionId?: string | null;
}

export interface DisputeDecisionRequest {
  decision: DisputeDecision;
  reason: string;
}

export interface InboxDismissRequest {
  ids?: string[];
}

export interface InboxDismissResult {
  dismissed: string[];
  kept: string[];
}

export type AgentTaskState = 'Submitted' | 'Working' | 'InputRequired' | 'AuthRequired' | 'Completed' | 'Failed' | 'Canceled' | 'Rejected';
/** What a task asks for. */
export type AgentTaskKind = 'Objective' | 'Voyage' | 'Mission' | 'Question' | 'Consult';
/** Who asked for a task. */
export type AgentTaskCallerKind = 'Employee' | 'Person' | 'Peer';

/** One request to an employee: a manager's assignment to a direct report, made with the MCP tool assign_work. */
/** A key that signs a tenant's Agent Cards (AG-4.6). Only the public half is ever served. */
export interface A2ASigningKey {
  id: string;
  tenantId: string;
  algorithm: string;
  /** The public key as a JSON Web Key. */
  publicJwk: string;
  secretId: string | null;
  state: 'Active' | 'Previous' | 'Retired';
  createdByUserId: string | null;
  createdUtc: string;
  retiredUtc: string | null;
  /** Until when a Previous key still verifies a card. */
  validUntilUtc: string | null;
}

export interface AgentTask {
  id: string;
  tenantId: string | null;
  kind: AgentTaskKind;
  state: AgentTaskState;
  callerKind: AgentTaskCallerKind;
  /** Employee that assigned it. */
  callerEmployeeId: string | null;
  callerUserId: string | null;
  /** Conversation of the run that assigned it, where its completion notice goes. */
  callerConversationId: string | null;
  contextId: string | null;
  title: string;
  instructions: string | null;
  vesselId: string | null;
  /** Voyage it dispatched, for a Voyage or a Mission. */
  voyageId: string | null;
  missionId: string | null;
  /** Management thread of the employee it was filed in, for an Objective or a Question. */
  conversationId: string | null;
  inboxItemId: string | null;
  turnId: string | null;
  parentTaskId: string | null;
  /** Fan-out (`tfo_`) it is a branch of, or null. */
  fanOutId: string | null;
  hop: number;
  /** How many assignments deep it is; 1 for one a manager made outside any other. */
  depth: number;
  resultText: string | null;
  errorText: string | null;
  /** Employee it was assigned to. */
  employeeId: string | null;
  revisionId: string | null;
  executiveId: string | null;
  lineageId: string | null;
  objectiveId: string | null;
  duty: Duty | null;
  triggerKind: string | null;
  loginId: string | null;
  createdUtc: string;
  lastUpdateUtc: string;
  completedUtc: string | null;
}

/** What a step of a task's history is: a state, something said, or a result. */
export type AgentTaskEventKind = 'State' | 'Message' | 'Artifact';

/** One step of a task's history. */
export interface AgentTaskEvent {
  id: string;
  taskId: string;
  tenantId: string | null;
  sequence: number;
  state: AgentTaskState;
  text: string | null;
  kind?: AgentTaskEventKind;
  /** What a Message or Artifact step carries, as JSON. */
  payload?: string | null;
  turnId: string | null;
  createdUtc: string;
}

/** What an A2A stream says next about a task: its state, and the text that came with it. */
export interface A2AStreamUpdate {
  /** The task's id in the protocol, which is not the id of its record in Armada. */
  taskId: string | null;
  contextId: string | null;
  /** Null when only a result arrived. */
  state: AgentTaskState | null;
  text: string | null;
  /** True when `text` is a result of the task, not a message about it. */
  artifact: boolean;
  /** Armada's code for a refusal, such as NoFittingDuty. */
  code: string | null;
}

/** A message to an employee over A2A. */
export interface A2AMessageRequest {
  text: string;
  /** Answer this task, which waits for input, instead of making a new one. */
  taskId?: string | null;
  contextId?: string | null;
  /** Ask for work in this vessel instead of an answer. */
  vesselId?: string | null;
  title?: string | null;
}

/** What a person asks one employee. */
export interface AgentTaskCreateRequest {
  /** The employee, by id or name. */
  employee: string;
  /** What to do or answer. */
  text: string;
  /** Null takes the first line of the text. */
  title?: string | null;
}

/** A task with its history, oldest step first. */
export interface AgentTaskDetail {
  task: AgentTask;
  events: AgentTaskEvent[];
  /** The fan-out it is a branch of, or null. */
  fanOut: AgentTaskFanOut | null;
}

/** How many branches of a fan-out must complete. */
export type JoinPolicy = 'All' | 'Any' | 'Quorum';
export type FanOutState = 'Open' | 'Met' | 'Failed' | 'TimedOut';

/** Several assignments made in one act, and the join that decides when they are done. */
export interface AgentTaskFanOut {
  id: string;
  tenantId: string | null;
  callerEmployeeId: string | null;
  callerUserId: string | null;
  callerConversationId: string | null;
  lineageId: string | null;
  kind: AgentTaskKind;
  title: string;
  join: JoinPolicy;
  /** Branches that must complete. */
  required: number;
  branches: number;
  deadlineUtc: string;
  state: FanOutState;
  /** What every branch answered, once it closed. */
  resultText: string | null;
  createdUtc: string;
  lastUpdateUtc: string;
  completedUtc: string | null;
}

export type RepositoryVisibility = 'Private' | 'Internal' | 'Public';
export type VesselScaffoldState = 'Scaffolding' | 'Publishing' | 'Registered' | 'Failed';
export type VesselScaffoldOutcome = 'Registered' | 'Scaffolding' | 'Proposed' | 'Refused';

/** A new repository to create and register as a vessel. */
export interface VesselScaffoldRequest {
  name: string;
  /** User or organization that owns it. */
  account: string;
  visibility?: RepositoryVisibility;
  fleetId: string;
  /** Template the Admiral offers; omit to start from nothing. */
  template?: string | null;
  description?: string | null;
  /** What a mission writes before the first commit. */
  instructions?: string | null;
  defaultBranch?: string | null;
}

export interface VesselScaffold {
  id: string;
  tenantId: string | null;
  userId: string | null;
  employeeId: string | null;
  lineageId: string | null;
  name: string;
  account: string;
  visibility: RepositoryVisibility;
  fleetId: string;
  template: string | null;
  description: string | null;
  instructions: string | null;
  defaultBranch: string;
  state: VesselScaffoldState;
  missionId: string | null;
  remoteUrl: string | null;
  webUrl: string | null;
  vesselId: string | null;
  authorityItemId: string | null;
  errorText: string | null;
  createdUtc: string;
  lastUpdateUtc: string;
  completedUtc: string | null;
}

/** What authority said about an act: whether it may run, and what was missing. */
export interface AuthorityDecision {
  outcome: string;
  reason: string;
  code: string | null;
  act: string;
  message: string;
  itemIds: string[];
  missingKind: AuthorityKind | null;
  missingScopes: AuthorityScope[];
  isAllowed: boolean;
}

export interface VesselScaffoldPreview {
  outcome: VesselScaffoldOutcome;
  request: VesselScaffoldRequest;
  /** Where it would be created, such as GitHub. */
  host: string | null;
  remoteUrl: string | null;
  authorityItemId: string | null;
  decision: AuthorityDecision | null;
  problems: string[];
  message: string;
}

export interface VesselScaffoldResult {
  outcome: VesselScaffoldOutcome;
  scaffold: VesselScaffold | null;
  vessel: Vessel | null;
  proposalId: string | null;
  decision: AuthorityDecision | null;
  problems: string[];
  message: string;
}

export interface AgentTaskQuery extends PageParams {
  order?: 'CreatedAscending' | 'CreatedDescending';
  createdAfter?: string | null;
  createdBefore?: string | null;
  /** The task state. */
  status?: AgentTaskState | null;
  kind?: AgentTaskKind | null;
  /** Employee that assigned or was assigned the task. */
  employeeId?: string | null;
  lineageId?: string | null;
  voyageId?: string | null;
  missionId?: string | null;
  objectiveId?: string | null;
}

/* Findings (AG-7.1): what one employee found wrong with the work of another. */

/** Open and Reopened wait for the addressee, Answered for the author, Disputed for somebody who decides. */
export type FindingState = 'Open' | 'Answered' | 'Reopened' | 'Disputed' | 'Closed';

export type FindingSubjectKind = 'Change' | 'Plan' | 'Specification' | 'Instructions' | 'Report' | 'Release';

export type FindingSeverity = 'Blocking' | 'NonBlocking';

export type FindingDisposition = 'Fixed' | 'Rejected' | 'Deferred' | 'Duplicate';

export type FindingVerification = 'Verified' | 'Reopened';

export type FindingAct = 'Filed' | 'Disposed' | 'Verified' | 'Reopened' | 'Decided' | 'AmendmentStarted' | 'AmendmentRefused' | 'Escalated';

/** One finding. */
export interface Finding {
  /** fnd_... */
  id: string;
  tenantId: string | null;
  state: FindingState;
  subjectKind: FindingSubjectKind;
  severity: FindingSeverity;
  /** The situation, what it breaks, and the expected and actual behavior. */
  scenario: string;
  requiredFix: string | null;
  evidence: string | null;
  file: string | null;
  line: number | null;
  /** The mission that made what the finding is about. */
  subjectMissionId: string | null;
  /** For a plan: the slice, counted from 1. */
  subjectSlice: number | null;
  subjectArtifactId: string | null;
  authorEmployeeId: string | null;
  authorEmployeeName: string | null;
  authorMissionId: string | null;
  authorUserId: string | null;
  addresseeEmployeeId: string | null;
  addresseeEmployeeName: string | null;
  /** The person who must answer, when no employee made the subject. */
  addresseeUserId: string | null;
  voyageId: string | null;
  vesselId: string | null;
  disposition: FindingDisposition | null;
  dispositionReason: string | null;
  commitHash: string | null;
  /** For Deferred: the objective that holds it. */
  deferredObjectiveId: string | null;
  duplicateOfFindingId: string | null;
  disposedMissionId: string | null;
  disposedUtc: string | null;
  verification: FindingVerification | null;
  verificationEvidence: string | null;
  verifiedUtc: string | null;
  disputeUpheld: boolean | null;
  /** Whether the finding turned out right, or null while that is open. */
  upheld: boolean | null;
  /** For a plan: the planner's run that answers it. */
  amendmentMissionId: string | null;
  revisionId: string | null;
  executiveId: string | null;
  lineageId: string | null;
  objectiveId: string | null;
  duty: string | null;
  triggerKind: string | null;
  loginId: string | null;
  createdUtc: string;
  lastUpdateUtc: string;
  closedUtc: string | null;
}

/** One step in the history of a finding. */
export interface FindingEvent {
  /** fne_... */
  id: string;
  findingId: string;
  act: FindingAct;
  state: FindingState;
  disposition: FindingDisposition | null;
  text: string | null;
  actorEmployeeId: string | null;
  actorUserId: string | null;
  missionId: string | null;
  createdUtc: string;
}

/** A finding and its history, oldest step first. */
export interface FindingDetail {
  finding: Finding;
  events: FindingEvent[];
}

export interface FindingQuery extends PageParams {
  /** Keep only findings in this state. */
  status?: FindingState | null;
  /** Leave out the closed ones. */
  unsettledOnly?: boolean;
  subjectKind?: FindingSubjectKind | null;
  severity?: FindingSeverity | null;
  /** Findings this employee raised or must answer. */
  employeeId?: string | null;
  lineageId?: string | null;
  voyageId?: string | null;
  missionId?: string | null;
  vesselId?: string | null;
}

/** The answer to a finding. */
export interface FindingDisposeRequest {
  disposition: FindingDisposition;
  /** Required unless it is fixed. */
  reason?: string | null;
  /** For Fixed on a change: the commit. */
  commitHash?: string | null;
  /** For Deferred: an objective that already holds it. Left out, one is created. */
  objectiveId?: string | null;
  /** For Duplicate: the finding that says the same. */
  duplicateOfFindingId?: string | null;
}

/** What was checked about an answer. Required when reopening. */
export interface FindingVerifyRequest {
  evidence?: string | null;
}

/** What to hold. `scopeId` is an employee or a lineage; the scopes Tenant and Server take none. */
export interface FreezeRequest {
  scope: FreezeScope;
  scopeId?: string | null;
  /** Another tenant, with the scope Tenant (global admin only). */
  tenantId?: string | null;
  reason?: string | null;
  /** Also stop the work that runs now. */
  cancel?: boolean;
}

export interface Freeze {
  id: string;
  tenantId: string | null;
  scope: FreezeScope;
  scopeId: string | null;
  reason: string;
  cancel: boolean;
  placedBy: FreezePlacer;
  placedByUserId: string | null;
  placedByEmployeeId: string | null;
  guard: GuardName | null;
  /** Budget that placed it, when the guard is Budget. */
  budgetId: string | null;
  placedFrom: string | null;
  createdUtc: string;
  releasedUtc: string | null;
  releasedByUserId: string | null;
  releasedFrom: string | null;
  releaseReason: string | null;
  /** For a lineage, the title of the first work in it, for the people who may open it. */
  subjectTitle: string | null;
  /** In a list, on active freezes the caller may look into. */
  heldCount: number | null;
  runningCount: number | null;
  /** Whether you may release it, while it holds. */
  mayRelease?: boolean | null;
  state: FreezeState;
}

export interface FreezableWorkItem {
  kind: FreezableWorkKind;
  id: string;
  title: string;
  status: string;
  running: boolean;
  employeeId: string | null;
  lineageId: string | null;
}

export interface FreezeWork {
  heldCount: number;
  runningCount: number;
  held: FreezableWorkItem[];
  running: FreezableWorkItem[];
}

export interface FreezeDetail {
  freeze: Freeze;
  work: FreezeWork;
  /** Running work that did not confirm its stop. Armada tries it again. */
  failures: string[];
}

export interface FreezePreview {
  scope: FreezeScope;
  scopeId: string | null;
  tenantId: string | null;
  cancel: boolean;
  work: FreezeWork;
}

export interface FreezeQuery extends PageParams {
  order?: 'CreatedAscending' | 'CreatedDescending';
  createdAfter?: string | null;
  createdBefore?: string | null;
  status?: FreezeState | null;
  scope?: FreezeScope | null;
  scopeId?: string | null;
  placedBy?: FreezePlacer | null;
}

/** What became of the findings of a lineage. `recorded` is false when the server records none. */
export interface RetrospectiveFindings {
  recorded: boolean;
  total: number;
  fixed: number;
  rejected: number;
  deferred: number;
  duplicate: number;
  open: number;
  upheld: number;
}

/** What a lineage took. The one of a root counts every lineage under it. */
export interface LineageRetrospective {
  id: string;
  tenantId: string | null;
  lineageId: string;
  rootLineageId: string;
  rootEmployeeId: string | null;
  /** False while the lineage is open: counted now and not stored. */
  final: boolean;
  lineages: number;
  missions: number;
  missionsFailed: number;
  turns: number;
  reworkRounds: number;
  findings: RetrospectiveFindings;
  disputes: number;
  escalations: number;
  guardTrips: number;
  /** Decisions by people, and how long they waited in all. */
  attentionActs: number;
  attentionWaitedMs: number;
  tokens: number;
  employeeIds: string[];
  openedUtc: string;
  closedUtc: string;
  elapsedMs: number;
  createdUtc: string;
}

// ==================== Budgets (2.0.0) ====================
export type BudgetScope = 'Employee' | 'Subtree' | 'Lineage' | 'Tenant';
export type BudgetMeasure = 'Tokens' | 'Cost' | 'Allowance';
export type BudgetPeriod = 'FiveHours' | 'Day' | 'Week' | 'Month' | 'Total';
export type BudgetAction = 'Warn' | 'Freeze';

/** Every value is required but `scopeId` (none for Tenant), `loginId` (only for Allowance) and `reason`. Armada suggests no limit. */
export interface BudgetRequest {
  scope: BudgetScope;
  scopeId?: string | null;
  measure: BudgetMeasure;
  loginId?: string | null;
  period: BudgetPeriod;
  /** Tokens, US dollars, or percent of the login's window. */
  limit: number;
  action: BudgetAction;
  reason?: string | null;
}

export interface BudgetStatus {
  /** Null while it cannot be measured; `note` says why. */
  used: number | null;
  /** The limit in force: higher than the budget's own after a release of its freeze. */
  limit: number;
  estimated: boolean;
  note: string | null;
  periodStartUtc: string | null;
  periodEndUtc: string | null;
  reached: boolean;
  /** The freeze it placed that nobody has released. */
  freezeId: string | null;
}

export interface Budget {
  id: string;
  tenantId: string;
  scope: BudgetScope;
  scopeId: string | null;
  measure: BudgetMeasure;
  loginId: string | null;
  period: BudgetPeriod;
  limit: number;
  action: BudgetAction;
  reason: string | null;
  setByUserId: string | null;
  warnedUtc: string | null;
  createdUtc: string;
  lastUpdateUtc: string;
  status: BudgetStatus | null;
}

export interface BudgetQuery extends PageParams {
  order?: 'CreatedAscending' | 'CreatedDescending';
  createdAfter?: string | null;
  createdBefore?: string | null;
  scope?: BudgetScope | null;
  scopeId?: string | null;
  measure?: BudgetMeasure | null;
}

// ==================== Directory, Agent Cards, skills and team connections (2.0.0) ====================
export type SkillReach = 'Tenant' | 'Subtree' | 'Employee';
export type DirectoryReachKind = 'Self' | 'Direct' | 'ThroughManager' | 'Unreachable';
export type DirectoryLine = 'Manager' | 'Report' | 'TeamConnection' | 'Shared';
export type AgentCardLintCode = 'MissingDescription' | 'SkillWithoutExample' | 'OverSizeLimit' | 'NoSkills';

/** How the searching employee reaches a directory entry. */
export interface DirectoryReach {
  kind: DirectoryReachKind;
  line?: DirectoryLine | null;
  viaEmployeeId?: string | null;
  viaEmployeeName?: string | null;
  teamConnectionId?: string | null;
  text: string;
}

/** One employee found in the directory. */
export interface DirectoryEntry {
  employeeId: string;
  name: string;
  handle: string | null;
  title: string | null;
  /** Set when the entry is read in full (chain, subtree, connected or shared employees, and people). */
  description: string | null;
  duties: Duty[];
  skills: string[];
  tags: string[];
  shared: boolean;
  hasOffice: boolean;
  managerEmployeeId: string | null;
  managerName: string | null;
  full: boolean;
  /** Null for a person who names no employee to search from. */
  reach: DirectoryReach | null;
}

/** Filters of the directory. */
export interface DirectorySearchQuery extends PageParams {
  duty?: Duty | null;
  /** Skill ID or name. */
  skill?: string | null;
  /** A duty or a skill category, lowercase. */
  tag?: string | null;
  /** Words that must all appear in the name, handle, title or description. */
  text?: string | null;
  /** For a person: the employee to measure reach from. */
  from?: string | null;
}

export interface AgentCardInterface { url: string; protocolBinding: string; protocolVersion: string }
export interface AgentCardProvider { organization: string; url: string }
export interface AgentCardCapabilities { streaming: boolean; pushNotifications: boolean; extendedAgentCard: boolean }
export interface AgentCardSkill { id: string; name: string; description: string; tags: string[]; examples?: string[] | null }

/** An A2A 1.0 Agent Card, as Armada generates it for an employee. */
export interface AgentCard {
  name: string;
  description: string;
  supportedInterfaces: AgentCardInterface[];
  provider?: AgentCardProvider | null;
  version: string;
  documentationUrl?: string | null;
  capabilities: AgentCardCapabilities;
  defaultInputModes: string[];
  defaultOutputModes: string[];
  skills: AgentCardSkill[];
  iconUrl?: string | null;
}

export interface AgentCardSkillOverride {
  id: string;
  name?: string | null;
  description?: string | null;
  tags?: string[] | null;
  examples?: string[] | null;
  hidden?: boolean;
}

/** What a person or a manager wrote over a generated card. */
export interface AgentCardOverrides {
  description?: string | null;
  documentationUrl?: string | null;
  iconUrl?: string | null;
  providerOrganization?: string | null;
  providerUrl?: string | null;
  defaultInputModes?: string[] | null;
  defaultOutputModes?: string[] | null;
  skills?: AgentCardSkillOverride[];
}

export interface AgentCardLintFinding { code: AgentCardLintCode; field: string | null; message: string }
export interface AgentCardLint { passed: boolean; sizeBytes: number; limitBytes: number; findings: AgentCardLintFinding[] }

/** An employee's card with its overrides and lint. */
export interface AgentCardDetail {
  employeeId: string;
  handle: string;
  exposure: string;
  revisionNumber: number | null;
  card: AgentCard;
  overrides: AgentCardOverrides;
  lint: AgentCardLint;
}

/** The skills an employee has: attached ones, and those whose reach takes them to it. */
export interface EmployeeSkills { employeeId: string; attached: Skill[]; reaching: Skill[] }

/** A line between two teams, the subtrees under two employees. */
export interface TeamConnection {
  id: string;
  tenantId: string | null;
  firstEmployeeId: string;
  firstEmployeeName?: string | null;
  secondEmployeeId: string;
  secondEmployeeName?: string | null;
  reason: string | null;
  createdByUserId: string | null;
  createdByEmployeeId: string | null;
  createdUtc: string;
  lastUpdateUtc: string;
}

// ==================== Hiring and employee templates (2.0.0, AG-3.1, AG-3.2) ====================

/** Where an employee template came from. */
export type EmployeeTemplateSource = 'BuiltIn' | 'Library' | 'Imported' | 'Custom';

/** What came of a hire. */
export type HireOutcome = 'Hired' | 'Requested' | 'Refused';

/** A job description an employee is hired from. */
export interface EmployeeTemplate {
  id: string;
  tenantId: string | null;
  name: string;
  title: string;
  description: string | null;
  category: string | null;
  duties: Duty[];
  /** Duties the role names that this version does not have yet. */
  plannedDuties: string[];
  instructions: string | null;
  promptTemplateName: string | null;
  suggestedSkills: string[];
  suggestedEnvelope: string | null;
  suggestedRouting: EmployeeCaptainPriority[];
  /** Name of the role it usually reports to. */
  reportsTo: string | null;
  source: EmployeeTemplateSource;
  libraryName: string | null;
  createdByUserId: string | null;
  createdUtc: string;
  lastUpdateUtc: string;
}

export interface TeamConnectionRequest { firstEmployeeId: string; secondEmployeeId: string; reason?: string | null }

export interface TeamConnectionQuery extends PageParams {
  /** Only connections that reach this employee. */
  employeeId?: string | null;
  createdAfter?: string | null;
  createdBefore?: string | null;
}

// ==================== Organization manifests, advice and stage resolution (2.0.0) ====================

/** Kind of a step of a manifest apply. */
export type ManifestStepKind = 'Create' | 'Change' | 'Move' | 'Retire' | 'GrantAuthority' | 'CreateTemplate' | 'ChangeTemplate' | 'SetSkills' | 'SetCard' | 'ConnectTeams' | 'SetStandingOrder' | 'SetEnvelope';
/** What became of a step of a manifest apply. */
export type ManifestStepOutcome = 'Planned' | 'Applied' | 'Requested' | 'Refused' | 'Failed' | 'Reverted' | 'NotReverted';
/** State of a manifest apply. */
export type ManifestApplyStatus = 'Applied' | 'PartlyApplied' | 'Reverted' | 'PartlyReverted';
/** How a revert undoes a step. */
export type ManifestInverseKind = 'None' | 'Retire' | 'Rollback' | 'Restore' | 'Move' | 'Revoke' | 'RestoreTemplate' | 'RestoreSkills' | 'RestoreCard' | 'Disconnect'
  | 'PauseStandingOrder' | 'RestoreStandingOrder' | 'RestoreEnvelope';
/** Kind of an item of the setup checklist. */
export type ManifestChecklistKind = 'Captain' | 'Login' | 'Authority' | 'Approval' | 'Executive' | 'Skill' | 'AgentCard' | 'TeamConnection' | 'Retired';
/** Kind of organization advice. */
export type OrganizationAdviceKind = 'Idle' | 'AtSpanLimit' | 'DuplicateDefinition' | 'NoCaptain' | 'CardLint';
/** Which rule chose the employee of a stage. */
export type StageEmployeeSource = 'None' | 'Assignment' | 'Stage' | 'Subtree' | 'Shared' | 'BuiltIn';

export interface ManifestExport {
  apiVersion: string;
  /** The manifest, YAML. */
  text: string;
  employeeCount: number;
  notes: string[];
}

export interface ManifestApplyRequest {
  /** The manifest, YAML starting with apiVersion. */
  manifest: string;
  reason?: string | null;
  /** Grant the authority the manifest asks for (a signed-in person with an elevation). */
  grantAuthority?: boolean;
  /** Apply only these employees of the manifest, by name. */
  only?: string[];
}

export interface ManifestValidationError {
  line: number;
  column: number;
  path: string;
  message: string;
}

export interface ManifestFieldChange {
  field: string;
  before: string | null;
  after: string | null;
}

export interface ManifestInverse {
  kind: ManifestInverseKind;
  employeeId: string | null;
  revisionNumber: number | null;
  appliedRevisionId: string | null;
  restoresPlace: boolean;
  title: string | null;
  description: string | null;
  parentEmployeeId: string | null;
  shared: boolean;
  itemId: string | null;
  templateName: string | null;
  templateContent: string | null;
  appliedContentHash: string | null;
  /** Skill ids attached before the apply, for RestoreSkills. */
  skills?: string[] | null;
  /** What was written over the Agent Card before the apply, for RestoreCard. */
  card?: AgentCardOverrides | null;
  /** The standing order before the apply, for RestoreStandingOrder. */
  standingOrder?: StandingOrderDefinition | null;
  /** The envelope before the apply, for RestoreEnvelope; without limits when there was none. */
  envelope?: ManifestEnvelope | null;
}

/** The largest task an employee does reliably for a duty and a tier, in a manifest. */
export interface ManifestEnvelope {
  duty?: Duty | null;
  tier?: CaptainTier | null;
  maxFiles?: number | null;
  maxSteps?: number | null;
  maxContextTokens?: number | null;
  capabilities: string[];
  reason?: string | null;
}

export interface ManifestStep {
  order: number;
  kind: ManifestStepKind;
  employeeName: string;
  employeeId: string | null;
  /** Line of the manifest the step comes from. */
  line: number;
  changes: ManifestFieldChange[];
  outcome: ManifestStepOutcome;
  message: string | null;
  inverse: ManifestInverse | null;
}

export interface ManifestChecklistItem {
  order: number;
  kind: ManifestChecklistKind;
  text: string;
  employees: string[];
  command: string | null;
}

export interface ManifestPlan {
  valid: boolean;
  apiVersion: string | null;
  name: string | null;
  errors: ManifestValidationError[];
  steps: ManifestStep[];
  checklist: ManifestChecklistItem[];
  widensAuthority: boolean;
}

/** What one step of the reorganization into the company structure does. */
export type CompanyReorganizationStepKind = 'Rename' | 'KeepName' | 'Hire' | 'Move';

/** One step of the reorganization into the company structure, as planned and, after an apply, as it went. */
export interface CompanyReorganizationStep {
  kind: CompanyReorganizationStepKind;
  roleKey: string;
  employeeId: string | null;
  employeeName: string;
  newName: string | null;
  managerName: string | null;
  note: string | null;
  done: boolean;
  error: string | null;
}

/** What reorganizing the built-in employees into the company structure changes; no steps means it is in place. */
export interface CompanyReorganizationPlan {
  tenantId: string;
  steps: CompanyReorganizationStep[];
  inPlace: boolean;
  applied: boolean;
  proposalId: string | null;
  proposalStatus: ProposalStatus | null;
  declined: boolean;
}

/** A request to reorganize into the company structure. */
export interface CompanyReorganizationRequest {
  dryRun?: boolean;
  reason?: string | null;
}

export interface ManifestApply {
  id: string;
  tenantId: string;
  userId: string | null;
  employeeId: string | null;
  lineageId: string | null;
  manifestName: string | null;
  apiVersion: string;
  manifestHash: string;
  reason: string | null;
  status: ManifestApplyStatus;
  steps: ManifestStep[];
  checklist: ManifestChecklistItem[];
  proposalId: string | null;
  createdUtc: string;
  revertedUtc: string | null;
  revertedByUserId: string | null;
  revertReason: string | null;
}

export interface ManifestApplyQuery extends PageParams {
  order?: 'CreatedAscending' | 'CreatedDescending';
  createdAfter?: string | null;
  createdBefore?: string | null;
}

export interface OrganizationAdvice {
  kind: OrganizationAdviceKind;
  employeeId: string;
  employeeName: string;
  relatedEmployeeId: string | null;
  relatedEmployeeName: string | null;
  message: string;
  suggestion: string;
}

export interface OrganizationAdviceQuery extends PageParams {
  kind?: OrganizationAdviceKind | null;
  employeeId?: string | null;
}

export interface StageResolutionPreviewRequest {
  /** Employee id or name whose dispatch to preview. */
  dispatchingEmployee?: string | null;
  /** Employee assigned to the work. */
  employee?: string | null;
  duty?: Duty | null;
  /** The mission, to see whether its dispatch would be rerouted. */
  title?: string | null;
  description?: string | null;
  mode?: MissionMode | null;
  ownedPaths?: string[] | null;
  workspaceKind?: WorkspaceKind | null;
  /** True when the pipeline is only the default of the vessel or its fleet. */
  pipelineIsDefault?: boolean;
}

export interface StageResolutionLine {
  order: number;
  duty: Duty | null;
  employeeId: string | null;
  employeeName: string | null;
  source: StageEmployeeSource;
  explanation: string;
}

export interface StageResolutionPreview {
  pipelineId: string;
  pipelineName: string;
  dispatchingEmployeeId: string | null;
  stages: StageResolutionLine[];
  routingAdvice?: RoutingAdvice | null;
}

/** How large a slice is expected to be (AG-6.2). */
export interface SliceEstimate {
  files?: number | null;
  steps?: number | null;
  contextTokens?: number | null;
}

/** Result of the fit check; only TooLarge and NoCandidate keep a plan from being dispatched. */
export type SliceFitResult = 'Fits' | 'TooLarge' | 'NoCandidate' | 'Unknown';
export type SliceChoiceSource = 'Planner' | 'Person' | 'Executive' | 'Default';
export type EnvelopeSource = 'Configured' | 'AcceptedMeasured';
export type PlanSliceFindingCode =
  | 'NeedsContractV5' | 'UnknownDuty' | 'InvalidTier' | 'InvalidEstimate' | 'InvalidCaptainTarget' | 'UnknownEmployee'
  | 'EmployeeLacksDuty' | 'CaptainOutOfScope' | 'UnknownVerifier' | 'VerifierIsBuilder' | 'TooLarge' | 'NoCandidate';

/** The largest task an employee does reliably for one duty and tier, or one captain target (AG-6.1). */
export interface EmployeeEnvelope {
  employeeId: string;
  duty: Duty | null;
  tier: CaptainTier | null;
  captainTarget: CaptainTarget | null;
  maxFiles: number | null;
  maxSteps: number | null;
  maxContextTokens: number | null;
  capabilities: string[];
  source: EnvelopeSource;
  reason: string | null;
  setByUserId: string | null;
  setByEmployeeId: string | null;
  createdUtc: string;
  lastUpdateUtc: string;
}

/** What the employee's own finished slices show; advice until accepted. */
export interface EnvelopeMeasurement {
  duty: Duty | null;
  tier: CaptainTier | null;
  sizeBand: 'Small' | 'Medium' | 'Large' | null;
  maxFiles: number | null;
  maxSteps: number | null;
  maxContextTokens: number | null;
  sampleCount: number;
  firstPassCount: number;
  attemptsRead: number;
  accepted: boolean;
  summary: string;
}

export interface EmployeeEnvelopeView {
  employeeId: string;
  employeeName: string;
  configured: EmployeeEnvelope[];
  measured: EnvelopeMeasurement[];
}

/** One scope's limits. No limit clears the scope; acceptMeasured takes the measured ones. */
export interface EmployeeEnvelopeRequest {
  duty?: Duty | null;
  tier?: CaptainTier | null;
  captainTarget?: CaptainTarget | null;
  maxFiles?: number | null;
  maxSteps?: number | null;
  maxContextTokens?: number | null;
  capabilities?: string[] | null;
  acceptMeasured?: boolean;
  reason?: string | null;
}

export interface PlanAcceptanceCriterion {
  id: string;
  scenario: string;
  expected: string;
  verification: string;
  requirementIds: string[];
  decisionIndexes?: number[];
  negativeCases?: string[];
  negativeCasesNotApplicableReason?: string | null;
}

/** One slice of a plan (contract v5). */
export interface PlanMission {
  title: string;
  description: string;
  kind?: 'implementation' | 'investigation' | 'integration';
  acceptanceCriteria?: PlanAcceptanceCriterion[];
  decisionIndexes?: number[];
  validationCommands?: string[];
  parent?: number | null;
  ownedPaths?: string[];
  readsPaths?: string[];
  branchStrategy?: string | null;
  waitForOtherMissions?: boolean;
  workerEnvelope?: { maxFiles?: number | null; maxSteps?: number | null; minServedContextTokens?: number | null; requiredTools?: string[] } | null;
  duty?: string | null;
  employee?: string | null;
  captainTarget?: CaptainTarget | null;
  tier?: string | null;
  estimate?: SliceEstimate | null;
  verifier?: string | null;
}

/** A plan as an Architect submits it. */
export interface Plan {
  contractVersion: number;
  requirements?: string[];
  decisions?: string[];
  missions: PlanMission[];
}

export interface PlanFitPreviewRequest {
  plan: Plan;
  /** Vessel the plan is for; its WorkerEnvelope is a ceiling. */
  vesselId?: string | null;
  /** Executive that would dispatch it; its ChooseCaptain scope is checked. */
  executive?: string | null;
}

export interface PlanSliceFinding {
  slice: number;
  /** For example `missions[2].estimate`. */
  field: string;
  code: PlanSliceFindingCode;
  message: string;
}

export interface SliceLimit {
  maxFiles: number | null;
  maxSteps: number | null;
  maxContextTokens: number | null;
  capabilities: string[];
  /** Where each limit came from. */
  sources: string[];
}

export interface SliceFit {
  slice: number;
  title: string | null;
  duty: Duty;
  employeeId: string | null;
  employeeName: string | null;
  chosenBy: SliceChoiceSource;
  captainTarget: CaptainTarget | null;
  tier: CaptainTier | null;
  /** The tier is the lowest one whose envelope fits; nobody named it. */
  tierFromEnvelope?: boolean;
  estimate: SliceEstimate | null;
  verifier: string | null;
  limit: SliceLimit;
  result: SliceFitResult;
  reasons: string[];
  /** The first 25; candidateCaptainCount is the full count. */
  candidateCaptainIds: string[];
  candidateCaptainCount?: number;
}

export interface PlanFitReport {
  planId: string | null;
  contractVersion: number | null;
  fits: boolean;
  result: SliceFitResult;
  slices: SliceFit[];
  findings: PlanSliceFinding[];
  /** Contract errors that name no slice field (a preview only). */
  contractErrors: string[];
  summary: string;
}

export interface SliceTargetRequest {
  employee?: string | null;
  captainTarget?: CaptainTarget | null;
  tier?: CaptainTier | null;
  reason?: string | null;
}

/** Who chose the captain of a mission (AG-6.5). */
export type RoutingChooser = 'Person' | 'Executive' | 'Planner' | 'Default' | 'Ladder';
/** Size of a piece of work (AG-6.5). */
export type SizeBand = 'Tiny' | 'Small' | 'Medium' | 'Large' | 'Huge';

export interface FirstPassRate {
  employeeId: string | null;
  duty: Duty;
  captainId: string | null;
  tier: CaptainTier | null;
  sizeBand: SizeBand | null;
  verified: number;
  firstPass: number;
  rate: number | null;
  recentVerified: number;
  recentFirstPass: number;
}

/** A captain the assignment passed over, and why. */
export interface AssignmentCandidate {
  captainId: string;
  captainName: string | null;
  model: string | null;
  reason: string;
  eligible: boolean;
}

/** Why this employee runs a mission on this captain. */
export interface MissionAssignmentExplanation {
  missionId: string;
  status: MissionStatus;
  employeeId: string | null;
  employeeName: string | null;
  duty: Duty;
  employeeReason: string;
  captainId: string | null;
  captainName: string | null;
  runtime: string | null;
  model: string | null;
  loginId: string | null;
  tier: CaptainTier | null;
  chooser: RoutingChooser;
  reasonCode: string | null;
  summary: string;
  target: CaptainTarget | null;
  targetSource: CaptainTargetSource | null;
  fitResult: string | null;
  sizeBand: SizeBand | null;
  tierUpCount: number;
  tieredUpFromModel: string | null;
  decisionId: string | null;
  decidedUtc: string | null;
  passedOver: AssignmentCandidate[];
  trackRecord: FirstPassRate[];
}

/** A rule of the composition policy (AG-6.6). */
export type PipelineCompositionRule =
  | 'Empty' | 'TooManyStages' | 'NoVerifierBeforeLanding' | 'VerifierNotIndependent' | 'DutyRepeats' | 'DutyUnreachable' | 'DutyNotAStage';

export interface PipelineCompositionFinding {
  stageOrder: number | null;
  rule: PipelineCompositionRule;
  message: string;
}

export interface PipelineComposeRequest {
  description?: string | null;
  /** Stages in order; each names an employee, a duty, or both. */
  stages: Partial<PipelineStage>[];
  judgeStrength?: JudgeStrengthPolicy | null;
}

export interface PipelineComposition {
  valid: boolean;
  findings: PipelineCompositionFinding[];
  pipeline: Pipeline | null;
  stored: boolean;
}

export interface PipelineSuggestRequest {
  title?: string | null;
  description?: string | null;
  /** 1 to 50, default 5. */
  maxResults?: number;
}

export interface PipelineSuggestion {
  pipelineId: string;
  pipelineName: string;
  /** 0 to 1; a pipeline with no record scores one half. */
  score: number;
  similarVoyages: number;
  similarCompleted: number;
  voyages: number;
  completed: number;
  reason: string;
}

export interface PipelineSuggestions {
  windowDays: number;
  suggestions: PipelineSuggestion[];
}

/** A class of change to an employee's definition (AG-3.6). */
export type RetuneClass = 'Instructions' | 'Skills' | 'Tools' | 'Routing' | 'Duties' | 'StandingOrder' | 'WakeTuning' | 'Envelope';

/** What a retune does. */
export type RetuneEffect = 'Activates' | 'StartsTrial' | 'StartsShadowRun' | 'WritesProjectOverride' | 'BecomesRequest' | 'Refused';

export type RetuneTrialKind = 'Trial' | 'Shadow';
export type RetuneTrialState = 'Running' | 'Finished' | 'Stopped';
export type RetuneTrialOutcome = 'Better' | 'Worse' | 'Inconclusive' | 'Stopped';
export type TreeOperationKind = 'Move' | 'Retire' | 'Restore';

/** Why an organization change was refused; code is Locked, EvidenceRequired, TrialRequired, Cycle and the like. */
export interface OrganizationRefusal {
  code: string;
  message: string;
}

export interface DefinitionChange {
  field: string;
  class: RetuneClass | null;
  before: string | null;
  after: string | null;
}

/** How to try a retune first. */
export interface RetuneTrialOptions {
  kind?: RetuneTrialKind;
  /** Share of real missions, 1 to 100 (default 20; above 20 a person's). */
  sharePercent?: number | null;
  windowMissions?: number | null;
  maxHours?: number | null;
  /** Shadow runs: finished missions to replay (default 10). */
  replayCount?: number | null;
  missionIds?: string[] | null;
  packId?: string | null;
}

export interface RetuneRouting {
  defaultCaptainId?: string | null;
  captainPriorities?: EmployeeCaptainPriority[] | null;
  ladder?: EmployeeCaptainPriority[] | null;
  selectionStrategy?: string | null;
  priorityAvailability?: string | null;
  priorityExhaustion?: string | null;
  firstResponseTimeoutMs?: number | null;
  stageBudgetMinutes?: number | null;
  overrunAction?: string | null;
}

/** A change to an employee's definition by class. */
export interface RetuneRequest {
  promptTemplateName?: string | null;
  instructions?: string | null;
  additionalInstructions?: string | null;
  duties?: Duty[] | null;
  routing?: RetuneRouting | null;
  skillIds?: string[] | null;
  vesselId?: string | null;
  fleetId?: string | null;
  reason?: string | null;
  evidence?: string[] | null;
  confirmationMessageId?: string | null;
  trial?: RetuneTrialOptions | null;
}

export interface RetuneEvidenceCheck {
  id: string;
  kind: string;
  found: boolean;
  concernsEmployee: boolean;
  recurred: boolean;
  detail: string | null;
}

export interface RetunePreview {
  employeeId: string;
  employeeName: string;
  classes: RetuneClass[];
  changes: DefinitionChange[];
  origin: EmployeeRevisionOrigin;
  evidence: RetuneEvidenceCheck[];
  lockedFields: string[];
  /** How the employee did in the last thirty days. Empty when the caller may not read it. */
  performance?: InsightValue[];
  matchesRevision: number | null;
  effect: RetuneEffect;
  allowed: boolean;
  needsApproval: boolean;
  refusals: OrganizationRefusal[];
  projectProfileId: string | null;
  explanation: string;
}

/** A trial or shadow run of a draft revision. */
export interface RetuneTrial {
  id: string;
  tenantId: string | null;
  employeeId: string;
  kind: RetuneTrialKind;
  state: RetuneTrialState;
  outcome: RetuneTrialOutcome | null;
  revisionId: string;
  revisionNumber: number;
  baselineRevisionId: string | null;
  origin: EmployeeRevisionOrigin;
  sharePercent: number;
  windowMissions: number;
  deadlineUtc: string | null;
  sourceMissionIds: string[];
  packId: string | null;
  voyageId: string | null;
  candidateRuns: number;
  candidatePassed: number;
  baselineRuns: number;
  baselinePassed: number;
  summary: string | null;
  reason: string | null;
  createdUtc: string;
  finishedUtc: string | null;
}

export interface RetuneResult {
  preview: RetunePreview;
  employee: Employee | null;
  revision: EmployeeRevision | null;
  trial: RetuneTrial | null;
  projectProfile: ProjectProfile | null;
  proposalId: string | null;
}

export interface EmployeeLock {
  employeeId: string;
  field: string;
  lockedByUserId: string | null;
  reason: string | null;
  createdUtc: string;
}

export interface EmployeeLocks {
  employeeId: string;
  locks: EmployeeLock[];
  lockableFields: string[];
}

export interface TrialStartRequest {
  revisionNumber: number;
  options?: RetuneTrialOptions;
  reason?: string | null;
}

export interface TrialQuery extends PageParams {
  employeeId?: string;
  kind?: RetuneTrialKind;
  status?: RetuneTrialState;
}

export interface EvaluationSetApproval {
  tenantId: string;
  packId: string;
  approvedByUserId: string | null;
  authorEmployeeId: string | null;
  reason: string | null;
  createdUtc: string;
}

export interface MoveRequest {
  managerId?: string | null;
  ownerUserId?: string | null;
  reason?: string | null;
}

export interface RetireRequest {
  successorId?: string | null;
  reason?: string | null;
}

export interface AuthorityChange {
  itemId: string;
  employeeId: string;
  employeeName: string;
  kind: AuthorityKind;
  reason: string;
}

export interface MovePreview {
  employeeId: string;
  employeeName: string;
  fromManagerId: string | null;
  fromManagerName: string | null;
  toManagerId: string | null;
  toManagerName: string | null;
  moving: number;
  authorityLost: AuthorityChange[];
  refusals: OrganizationRefusal[];
}

export interface OrganizationMember {
  id: string;
  name: string;
  title: string | null;
}

export interface OpenWorkItem {
  kind: string;
  id: string;
  title: string;
  status: string;
}

export interface RetirePreview {
  employeeId: string;
  employeeName: string;
  successorId: string | null;
  successorName: string | null;
  directReports: OrganizationMember[];
  openWork: OpenWorkItem[];
  standingOrders: string[];
  secretGrants: string[];
  authority: AuthorityChange[];
  refusals: OrganizationRefusal[];
}

export interface TreeOperationResult {
  kind: TreeOperationKind;
  employee: Employee | null;
  authorityRevoked: AuthorityChange[];
  reportsMoved: string[];
  inboxItemsClosed: number;
}

/** A template to create, or the fields to change. */
export interface EmployeeTemplateRequest {
  name?: string | null;
  title?: string | null;
  description?: string | null;
  category?: string | null;
  duties?: Duty[] | null;
  instructions?: string | null;
  promptTemplateName?: string | null;
  suggestedSkills?: string[] | null;
  suggestedEnvelope?: string | null;
  suggestedRouting?: EmployeeCaptainPriority[] | null;
  reportsTo?: string | null;
}

/** A role file to import, or a library name. */
export interface EmployeeTemplateImportRequest {
  markdown?: string | null;
  libraryName?: string | null;
  name?: string | null;
}

/** Filters of the template list. */
export interface EmployeeTemplateQuery extends PageParams {
  order?: 'CreatedAscending' | 'CreatedDescending';
  createdAfter?: string | null;
  createdBefore?: string | null;
  source?: EmployeeTemplateSource | null;
  duty?: Duty | null;
}

/** A role of the library that ships with Armada. */
export interface EmployeeTemplateLibraryEntry {
  name: string;
  title: string;
  category: string | null;
  description: string | null;
  duties: Duty[];
  plannedDuties: string[];
  reportsTo: string | null;
  /** Place in the order a whole company is hired in, from 1. */
  order: number;
  /** Whether the caller's tenant has added it. */
  added: boolean;
  /** The whole file, on a single entry only. */
  markdown: string | null;
}

/** A hire. */
export interface HireRequest {
  name?: string | null;
  title?: string | null;
  description?: string | null;
  templateId?: string | null;
  duties?: Duty[] | null;
  instructions?: string | null;
  promptTemplateName?: string | null;
  parentEmployeeId?: string | null;
  defaultCaptainId?: string | null;
  captainPriorities?: EmployeeCaptainPriority[] | null;
  authority?: AuthorityGrantRequest[] | null;
  reason?: string | null;
}

/** An authority item asked for and what it was cut down to. */
export interface HireAuthorityLine {
  asked: AuthorityGrantRequest;
  granted: AuthorityItem | null;
  cut: boolean;
  why: string | null;
}

/** One hire guard with its limit and what it would count with the hire. */
export interface HireGuardLine {
  guard: GuardName;
  enabled: boolean;
  limit: number;
  used: number;
  passes: boolean;
  action: 'Refuse' | 'RequestApproval';
}

/** What a hire would do. */
export interface HirePreview {
  outcome: HireOutcome;
  message: string | null;
  code: string | null;
  guard: GuardName | null;
  employee: Employee;
  templateId: string | null;
  origin: EmployeeRevisionOrigin;
  hirerEmployeeId: string | null;
  authority: HireAuthorityLine[];
  guards: HireGuardLine[];
}

/** What a hire did. */
export interface HireResult {
  outcome: HireOutcome;
  employee: Employee | null;
  revision: EmployeeRevision | null;
  authority: AuthorityItem[];
  hireRequestId: string | null;
  guard: GuardName | null;
  message: string;
}

/** A hire waiting for a person, or decided. */
export interface HireRequestRecord {
  id: string;
  tenantId: string | null;
  status: ProposalStatus;
  employeeId: string | null;
  employeeName: string | null;
  conversationId: string | null;
  lineageId: string | null;
  hire: HireRequest;
  summary: string;
  /** Hash of the hire as it is asked now; an approval sends it back. */
  argumentsBasis?: string | null;
  reasonText: string | null;
  missingKind: AuthorityKind | null;
  decidedByUserId: string | null;
  decidedUtc: string | null;
  decisionReason: string | null;
  resultText: string | null;
  createdUtc: string;
}

/** Filters of the hire request list. */
export interface HireRequestQuery extends PageParams {
  order?: 'CreatedAscending' | 'CreatedDescending';
  employeeId?: string | null;
  status?: ProposalStatus | null;
}

/** A person's answer to a hire request: the hire as edited, and why. */
export interface HireRequestAnswer {
  hire?: HireRequest | null;
  reason?: string | null;
  /** The request's argumentsBasis as it was read, before any edit. A request that asks for another hire by now is refused with ProposalChanged. */
  argumentsBasis?: string | null;
}

// ==================== Peers, remote employees and employees as MCP tools (AG-4.12 to AG-4.15) ====================

export type A2APeerState = 'Active' | 'Suspended' | 'Removed';
export type RemoteProtocol = 'A2A' | 'Mcp';
export type RemoteAgentState = 'Draft' | 'Available' | 'CardChanged' | 'Unavailable';

/** Another agent system that may send tasks to this Admiral's exposed employees. */
export interface A2APeer {
  id: string;
  tenantId: string | null;
  name: string;
  description: string | null;
  state: A2APeerState;
  /** Employees (IDs) it may address; empty with no duties means none. */
  employees: string[];
  /** Duties it may ask for. */
  duties: Duty[];
  tasksPerHour: number;
  tasksAtOnce: number;
  tasksPerDay: number;
  credentialPreview: string | null;
  /** The vault secret (PeerCredential) that holds its credential; a new value rotates it. */
  secretId: string;
  createdByUserId: string | null;
  lastSeenUtc: string | null;
  createdUtc: string;
  lastUpdateUtc: string;
}

export interface A2APeerRequest {
  name?: string | null;
  description?: string | null;
  employees?: string[] | null;
  duties?: Duty[] | null;
  tasksPerHour?: number | null;
  tasksAtOnce?: number | null;
  tasksPerDay?: number | null;
  state?: A2APeerState | null;
  reason?: string | null;
}

/** A registered peer and its credential, shown once. */
export interface A2APeerRegistration { peer: A2APeer; credential: string }

export interface A2APeerQuery extends PageParams {
  state?: A2APeerState | null;
  createdAfter?: string | null;
  createdBefore?: string | null;
}

/** The agent behind a remote employee. */
export interface RemoteAgent {
  employeeId: string;
  tenantId: string | null;
  protocol: RemoteProtocol;
  endpoint: string;
  mcpTool: string | null;
  credentialSecretId: string | null;
  state: RemoteAgentState;
  cardJson: string | null;
  cardETag: string | null;
  cardSigned: boolean;
  cardVerified: boolean;
  cardNote: string | null;
  pendingCardJson: string | null;
  pendingCardVerified: boolean;
  cardFetchedUtc: string | null;
  cardRefreshUtc: string | null;
  announcedByPeerId: string | null;
  announcementExpiresUtc: string | null;
  acceptedUtc: string | null;
  lastError: string | null;
  createdUtc: string;
  lastUpdateUtc: string;
}

export interface RemoteEmployee {
  employee: Employee;
  agent: RemoteAgent;
  /** The changes of a refreshed card that waits for a person, one line each. */
  cardChanges: string[];
  /** Names the changed card that waits. Send it back to accept that card. */
  pendingCardHash?: string | null;
}

export interface RemoteCardAcceptRequest { pendingCardHash?: string | null }

export interface RemoteEmployeeRequest {
  name?: string | null;
  description?: string | null;
  protocol: RemoteProtocol;
  endpoint: string;
  mcpTool?: string | null;
  credentialSecretId?: string | null;
  duties?: Duty[] | null;
  parentEmployeeId?: string | null;
  reason?: string | null;
}

export interface RemoteHireRequest { parentEmployeeId?: string | null; duties?: Duty[] | null; reason?: string | null }

export interface RemoteAnnouncement { cardUrl: string; lifetimeSeconds?: number; duties?: Duty[] | null }

export interface RemoteAnnouncementResult { employeeId: string; accepted: boolean; expiresUtc: string }

/** An employee offered as a tool on the Admiral's MCP server. */
export interface EmployeeTool {
  employeeId: string;
  tenantId: string | null;
  toolName: string;
  description: string | null;
  createdByUserId: string | null;
  createdUtc: string;
  lastUpdateUtc: string;
}

export interface EmployeeToolRequest { toolName?: string | null; description?: string | null }

export interface EmployeeToolWithdrawal { withdrawn: boolean }

// ==================== Publishing (2.0.0, AG-8.16 to AG-8.21) ====================
export type PropagationState = 'Open' | 'Completed';
export type PropagationTargetState = 'Waiting' | 'Running' | 'Updated' | 'Failed' | 'Skipped' | 'LeftForPerson';
export type PropagationHoldReason = 'Cycle' | 'PropagatesBack' | 'PipelinePublishes';
export type PackageEcosystem = 'NuGet' | 'Npm' | 'PyPi' | 'ContainerImage';
export type OutwardPostKind = 'IssueComment' | 'PullRequestComment' | 'ReleaseNotes' | 'DiscussionReply';
export type OutwardPostState = 'Sending' | 'Posted' | 'Failed' | 'Unconfirmed';
export type ReleasePublisher = 'Agent' | 'WorkflowDispatch' | 'WorkflowOnTag';
export type ReleaseWorkflowState = 'Claimed' | 'Started' | 'Running' | 'Succeeded' | 'Failed';
export type RemoteProtectionState = 'Protected' | 'Unprotected' | 'Unknown';
export type ReleaseAuditActKind = 'Approval' | 'Build' | 'Verify' | 'Publish' | 'OtherStage' | 'SecretDelivery' | 'RegistryPush' | 'OutwardPost' | 'DependentUpdates';

/** One use of a package by a vessel. With PublisherVesselId set, another vessel of the tenant publishes that package (AG-8.16). */
export interface FleetDependency {
  /** Tenant. */
  tenantId: string;
  /** The vessel that uses the package. */
  vesselId: string;
  /** Name of that vessel, when it was read with the row. */
  vesselName: string | null;
  /** Where the package comes from. */
  ecosystem: PackageEcosystem;
  /** Name as it is written in the manifest. */
  packageName: string;
  /** The version or range the manifest asks for, or null when it names none. */
  versionSpec: string | null;
  /** The file that names it, from the root of the repository. */
  manifestPath: string;
  /** The vessel that publishes the package, or null when no vessel of the tenant does. */
  publisherVesselId: string | null;
  /** Name of that vessel. */
  publisherVesselName: string | null;
  /** Whether the two vessels depend on each other, directly or through others. A propagation leaves such a vessel for a person. */
  inCycle: boolean;
  /** When the manifest was read. */
  scannedUtc: string;
}

/** What a scan of the manifests of a fleet found (AG-8.16). */
export interface FleetDependencyScanResult {
  /** The fleet, or null when the whole tenant was scanned. */
  fleetId: string | null;
  /** Vessels whose manifests were read. */
  scanned: number;
  /** Packages those vessels publish. */
  packages: number;
  /** Uses of packages that other vessels of the tenant publish. */
  dependencies: number;
  /** Vessels that could not be read, each with the reason. What was known about them before is kept. */
  unread: string[];
}

/** One repository of a propagation: a vessel that uses what was released (AG-8.16). */
export interface PropagationTarget {
  /** The propagation. */
  propagationId: string;
  /** Tenant. */
  tenantId: string;
  /** The vessel. */
  vesselId: string;
  /** Its name when the propagation opened. */
  vesselName: string;
  /** Place in the order, from 0. A repository comes after the ones it depends on. */
  position: number;
  /** The batch it belongs to, from 0. A batch starts when the one before it has finished. */
  batch: number;
  /** Where it stands. */
  state: PropagationTargetState;
  /** Why it was left for a person, or null. */
  holdReason: PropagationHoldReason | null;
  /** What happened, or what holds it, in a sentence. */
  message: string | null;
  /** What it uses of the release, with the version each manifest asks for. */
  uses: string;
  /** The lineage of its update, caused by the release, or null while it has none. */
  lineageId: string | null;
  /** The fleet action run that dispatched it, or null. */
  fleetActionRunId: string | null;
  /** The voyage of its update, or null. */
  voyageId: string | null;
  /** Created. */
  createdUtc: string;
  /** Last changed. */
  lastUpdateUtc: string;
  /** When it finished, or null. */
  completedUtc: string | null;
}

/** The update work that one release opened in the repositories that depend on it (AG-8.16, docs/PUBLISHING.md). Every update is a lineage caused by the release, so all of it counts on one root. A propagation updates and never releases: a dependent's own release needs its own approval. */
export interface Propagation {
  /** Unique identifier (prefix: pgn_). */
  id: string;
  /** Tenant. */
  tenantId: string;
  /** The release. */
  releaseId: string;
  /** The vessel that was released. */
  sourceVesselId: string;
  /** Its name when the propagation opened. */
  sourceVesselName: string;
  /** The version that was released. */
  version: string | null;
  /** The packages that were published. */
  packages: string[];
  /** Where it stands. */
  state: PropagationState;
  /** What it waits for, or how it ended, in a sentence. */
  message: string | null;
  /** The lineage of the release. Every update records it as its cause. */
  causeLineageId: string;
  /** The root everything is counted on. */
  rootLineageId: string;
  /** Agent-to-agent hands between the root and the updates. */
  hop: number;
  /** Delegations between the root and the updates. */
  depth: number;
  /** Most updates in one batch: the fan-out width when it opened. */
  batchWidth: number;
  /** The employee that released, or null. */
  employeeId: string | null;
  /** That employee's revision at the time. */
  revisionId: string | null;
  /** The root of that employee's tree at the time. */
  executiveId: string | null;
  /** The person it runs for, or null. */
  userId: string | null;
  /** Repositories in it. */
  targetCount: number;
  /** Repositories left for a person. */
  leftForPersonCount: number;
  /** The repositories in order. Filled when one propagation is read, and empty in a list. */
  targets: PropagationTarget[];
  /** Created. */
  createdUtc: string;
  /** Last changed. */
  lastUpdateUtc: string;
  /** When it finished, or null. */
  completedUtc: string | null;
}

/** A tool that publishing relies on, as one host reports it (AG-8.17). */
export interface HostToolchain {
  /** Tenant of the Harbor, or null for the Admiral's own host. */
  tenantId: string | null;
  /** The Harbor (hbr_), or admiral. */
  hostId: string;
  /** Name of the host. */
  hostName: string;
  /** Name of the tool, such as dotnet or docker buildx. */
  tool: string;
  /** Whether the host has it. */
  available: boolean;
  /** The version it reports, or null. */
  version: string | null;
  /** Why the probe found none, or null. */
  message: string | null;
  /** When the host was asked. */
  probedUtc: string;
}

/** A post that an employee or a person made through Armada where outsiders read (AG-8.18). */
export interface OutwardPost {
  /** Unique identifier (prefix: owp_). */
  id: string;
  /** Tenant. */
  tenantId: string;
  /** What it is. */
  kind: OutwardPostKind;
  /** The channel, as an authority names it: github:owner/repository/issues, for example. */
  channel: string;
  /** The issue, pull request, discussion or tag in that channel. */
  target: string;
  /** The vessel whose token was used. */
  vesselId: string | null;
  /** The release it was made for, or null. */
  releaseId: string | null;
  /** The text as it was sent: after the redactor and with the footer. */
  text: string;
  /** SHA-256 of that text. */
  textHash: string;
  /** Whether the redactor took something out. */
  redacted: boolean;
  /** What became of it. */
  state: OutwardPostState;
  /** Link to the post, or null. */
  url: string | null;
  /** Why it failed, or null. */
  message: string | null;
  /** The employee that posted, or null for a person. */
  employeeId: string | null;
  /** That employee's name. */
  employeeName: string | null;
  /** That employee's revision at the time. */
  revisionId: string | null;
  /** The root of that employee's tree at the time. */
  executiveId: string | null;
  /** The person who posted or approved the post, or null. */
  userId: string | null;
  /** The mission it was made in, or null. */
  missionId: string | null;
  /** The conversation it was made in, or null. */
  conversationId: string | null;
  /** The lineage it belongs to, or null. */
  lineageId: string | null;
  /** Whether the run had read text from outside before it posted. */
  afterUntrusted: boolean;
  /** When it was sent. */
  createdUtc: string;
  /** When the other side answered, or null. */
  completedUtc: string | null;
}

/** A release that a workflow of the repository publishes (AG-8.20). */
export interface ReleaseWorkflow {
  /** The release. */
  releaseId: string;
  /** Tenant. */
  tenantId: string;
  /** The vessel. */
  vesselId: string;
  /** How the workflow is started. */
  publisher: ReleasePublisher;
  /** File name of the workflow, or null for a tag that any workflow may watch. */
  workflow: string | null;
  /** The approved version. */
  version: string;
  /** The approved commit. */
  commit: string;
  /** The tag of the release. */
  tagName: string;
  /** The approval it was started under. */
  approvalId: string;
  /** Where it stands. */
  state: ReleaseWorkflowState;
  /** The run at GitHub, or null until it is found. */
  runId: number | null;
  /** Link to the run. */
  runUrl: string | null;
  /** What it waits for, or why it failed. */
  message: string | null;
  /** The employee that started it, or null. */
  employeeId: string | null;
  /** The lineage it belongs to, or null. */
  lineageId: string | null;
  /** When it was started. */
  createdUtc: string;
  /** Last changed. */
  lastUpdateUtc: string;
  /** When the run finished, or null. */
  completedUtc: string | null;
}

/** What the remote of a vessel stops, as Armada read it (AG-8.19). Nothing is changed on the remote. */
export interface RemoteProtection {
  /** The vessel. */
  vesselId: string;
  /** Owner and name of the repository, or null when the remote is not one Armada can ask. */
  repository: string | null;
  /** The branch releases are made from. */
  branch: string;
  /** Whether a person with push access can move that branch. */
  branchState: RemoteProtectionState;
  /** The tags of releases, such as v*. */
  tagPattern: string;
  /** Whether a person with push access can move or delete such a tag. */
  tagState: RemoteProtectionState;
  /** Whether a person with push access is stopped from pushing a new such tag. It matters where a workflow publishes on a tag. */
  tagCreationState: RemoteProtectionState;
  /** Who publishes this vessel's releases. */
  publisher: ReleasePublisher;
  /** Whether the remote protects what the vessel's way of publishing relies on. */
  readyToPublish: boolean;
  /** What is open or could not be read, one sentence each, with what to do. */
  findings: string[];
  /** When it was read. */
  checkedUtc: string;
}

/** One act in the record of a release (AG-8.21). */
export interface ReleaseAuditAct {
  /** What it was. */
  kind: ReleaseAuditActKind;
  /** What happened, in a sentence. */
  summary: string;
  /** How it ended, or null. */
  outcome: string | null;
  /** The person who did it, or null. */
  personId: string | null;
  /** That person's name. */
  personName: string | null;
  /** The employee that did it, or null. */
  employeeId: string | null;
  /** That employee's name at the time. */
  employeeName: string | null;
  /** The employee's revision at the time. */
  revisionId: string | null;
  /** The mission, or null. */
  missionId: string | null;
  /** The secret grant it used, or null. */
  grantId: string | null;
  /** The name of the secret, never its value. */
  secretName: string | null;
  /** The host it ran on: a Harbor, or admiral. */
  hostId: string | null;
  /** The hash of what was built, pushed or posted, or null. */
  hash: string | null;
  /** Where it can be seen, or null. */
  url: string | null;
  /** The record behind it: an approval, a publish intent, a post, a propagation. */
  referenceId: string | null;
  /** When. */
  occurredUtc: string;
}

/** The exportable record of one release: who approved the version, which employees built, verified and published it, under which grant, on which host, with which hashes, to which addresses, and what was posted for it (AG-8.21). It holds names and hashes and never a secret value. */
export interface ReleaseAudit {
  /** The release. */
  releaseId: string;
  /** Tenant. */
  tenantId: string | null;
  /** The vessel. */
  vesselId: string | null;
  /** Its name. */
  vesselName: string | null;
  /** Title of the release. */
  title: string | null;
  /** Version. */
  version: string | null;
  /** Tag. */
  tagName: string | null;
  /** Where the release stands. */
  status: ReleaseStatus;
  /** When it was published, or null. */
  publishedUtc: string | null;
  /** What was built. */
  artifacts: ReleaseArtifact[];
  /** What was done, in order. */
  acts: ReleaseAuditAct[];
  /** What the record cannot say, one sentence each. An approval that was never given is named here. */
  missing: string[];
  /** Whether there were more acts than the record keeps. */
  truncated: boolean;
  /** When it was put together. */
  generatedUtc: string;
}

/** Open the updates of the repositories that use what a release published (AG-8.16). */
export interface PropagationOpenRequest {
  /** The release (rel_), which has shipped. */
  releaseId?: string | null;
  /** The packages to update to its version, or empty for every package its repository publishes. */
  packages?: string[];
}

/** A post where outsiders read (AG-8.18). */
export interface OutwardPostRequest {
  /** What it is. */
  kind?: OutwardPostKind | null;
  /** The vessel whose repository it goes to. */
  vesselId?: string | null;
  /** The number of the issue, pull request or discussion, or the tag of the release. */
  target?: string | null;
  /** What it says, in Markdown. */
  text?: string | null;
  /** The release it is made for, or null. */
  releaseId?: string | null;
}

// Registries and the release pipeline (AG-8.9 to AG-8.15)

export type RegistryKind = 'NuGet' | 'Npm' | 'PyPi' | 'Oci' | 'GitHubReleases' | 'VsCodeMarketplace' | 'OpenVsx';

export type RegistryKeyState = 'Unknown' | 'Good' | 'Suspect';

/** One package that a vessel publishes to a registry (AG-8.9). */
export interface RegistryPackage {
  /** The registry. */
  registryId: string;
  /** The vessel that publishes the package. */
  vesselId: string;
  /** Tenant of both. */
  tenantId: string;
  /** Name of the package, as the registry knows it. */
  package: string;
  /** Which built files belong to it, as a file name pattern such as `Acme.Widgets.*.nupkg`. */
  artifactPattern: string;
  /** The command that pushes it, with `{version}`, `{package}`, `{artifact}` and `{url}`. The key is in the environment variable of the kind. Null uses the command of the kind. */
  publishCommand?: string | null;
  /** The command that installs it for Confirm, with the same placeholders. Null uses the command of the kind. */
  installCommand?: string | null;
  /** The command that withdraws a version, with the same placeholders. Null uses the act of the kind. */
  withdrawCommand?: string | null;
  /** For a container image of several platforms, the platforms separated by commas. Their images are pushed first and the index last. */
  platforms?: string | null;
}

export type RegistryKeyWindow = 'None' | 'Fine' | 'Notice' | 'Decision' | 'Expired';

/** How one registry key stands (AG-8.9): when it expires and what that would stop. It names the secret and never holds its value. */
export interface RegistryKeyStatus {
  /** The secret (`sec_`). */
  secretId: string;
  /** Name of the secret, or null when it was deleted. */
  secretName?: string | null;
  /** When the key expires. The date on the secret counts before the one on the registry. */
  expiresUtc?: string | null;
  /** When the value was set, which says how long its life is. */
  issuedUtc: string;
  /** How close the expiry is. */
  window: RegistryKeyWindow;
  /** What the registry said about the key the last time it was used. */
  state: RegistryKeyState;
  /** Why it is suspect. */
  suspectReason?: string | null;
  /** Page where a person makes a new key, or null. */
  keyPageUrl?: string | null;
  /** The chat connection (`chc_`) whose client secret this is, or null for the key of a registry. */
  chatConnectionId?: string | null;
  /** Every registry that uses this key. */
  registryIds: string[];
  /** The releases under way that need it. */
  blockedReleaseIds: string[];
}

/** A registry that packages are published to (AG-8.9): what kind it is, where it is, and which secret opens it. */
export interface PackageRegistry {
  /** Id (`reg_`). */
  id: string;
  /** Tenant. */
  tenantId: string;
  /** Name, unique in the tenant. */
  name: string;
  /** What kind of registry it is. */
  kind: RegistryKind;
  /** Address the packages go to: the v3 index of a NuGet feed or a folder, the root of an npm registry, a Python index or a container registry. */
  url: string;
  /** Address a push goes to, when it is not `Url`. A Python index uploads to another address than it serves from. */
  publishUrl?: string | null;
  /** Page of the registry where a person makes a new key. Null uses the one known for the kind. */
  keyPageUrl?: string | null;
  /** Secret in the vault that holds the key (`sec_`), or null for a registry that takes pushes without one. Never the value. */
  secretId?: string | null;
  /** What the key can push to at the registry, as the person entered it: its packages, or an owner. */
  keyReach?: string | null;
  /** When the key was made, which says how long its life is. */
  keyIssuedUtc?: string | null;
  /** When the key expires, as the person entered it. */
  keyExpiresUtc?: string | null;
  /** What the last publish said about the key. */
  keyState: RegistryKeyState;
  /** Why the key is suspect. */
  keySuspectReason?: string | null;
  /** Whether Armada pushes itself through `publish_package`, so the captain never holds the key. */
  brokered: boolean;
  /** Whether releases may publish here. */
  enabled: boolean;
  /** When it was added. */
  createdUtc: string;
  /** When it last changed. */
  lastUpdateUtc: string;
  /** The packages each vessel publishes here. */
  packages: RegistryPackage[];
  /** How its key stands, filled when the registry is read. Null for a registry that takes pushes without a key. */
  key?: RegistryKeyStatus | null;
}

/** Ask a registry about one version (AG-8.9). */
export interface RegistryProbeRequest {
  /** The package. */
  package: string;
  /** The version. */
  version: string;
}

export type RegistryVersionState = 'Absent' | 'Present' | 'Withdrawn' | 'NeedsCredential' | 'Unreachable';

/** One file, or one platform of a container image, that a registry holds for a version (AG-8.9). */
export interface RegistryFile {
  /** Name of the file or of the platform. */
  name: string;
  /** Its digest in the form of the kind, or null when the registry reports none. */
  digest?: string | null;
}

/** What a registry answered about one version of a package (AG-8.9). */
export interface RegistryProbeResult {
  /** The registry. */
  registryId: string;
  /** The package. */
  package: string;
  /** The version. */
  version: string;
  /** The answer. */
  state: RegistryVersionState;
  /** Digest of the version, or null when the registry reports none or holds several files. */
  digest?: string | null;
  /** The files or platforms of the version, for a kind that has several. */
  files: RegistryFile[];
  /** Whether the registry knows the package at all. Null when it did not say. False means this would be its first release. */
  packageExists?: boolean | null;
  /** Whether the registry says that it removed this version, where a removed version never returns. */
  removedForever: boolean;
  /** Whether the answer needed the key. */
  usedCredential: boolean;
  /** What the answer means, for a person. */
  message: string;
  /** When the registry was asked. */
  checkedUtc: string;
}

export type PublishIntentState = 'Intent' | 'Pushed' | 'Confirmed' | 'Abandoned' | 'Burned' | 'Partial';

export type PublishIntentPartState = 'Waiting' | 'Pushed';

/** One part of a publish that has several (AG-8.13), such as one platform of a container image. */
export interface PublishIntentPart {
  /** The intent. */
  intentId: string;
  /** Push order, from 0. */
  ordinal: number;
  /** The part, for example a platform. */
  name: string;
  /** Where it stands. */
  state: PublishIntentPartState;
  /** Digest of the part. */
  digest?: string | null;
  /** When the registry held it. */
  pushedUtc?: string | null;
}

/** The claim on one version of one package at one registry (AG-8.13), made before anything is pushed. One claim stands at a time, so two releases cannot both push. */
export interface PublishIntent {
  /** Id (`pin_`). */
  id: string;
  /** Tenant. */
  tenantId: string;
  /** The registry. */
  registryId: string;
  /** The vessel. */
  vesselId?: string | null;
  /** The package, as the registry compares names. */
  package: string;
  /** The version, as the registry compares versions. */
  version: string;
  /** Unique while the claim stands. Null once it is abandoned, which frees the version. */
  claimKey?: string | null;
  /** The release that claimed it. */
  releaseId: string;
  /** The lineage of that release. */
  lineageId?: string | null;
  /** The employee that claimed it. */
  employeeId?: string | null;
  /** The Publish mission that last held it. */
  missionId?: string | null;
  /** Where it stands. */
  state: PublishIntentState;
  /** Whether the registry already held this version with the digest that was built. */
  alreadyPublished: boolean;
  /** Digest of what was built, in the form the registry reports. */
  expectedDigest?: string | null;
  /** Digest the registry reported last. */
  registryDigest?: string | null;
  /** When a push could first have begun: the key was handed over, or Armada started the push itself. */
  pushStartedUtc?: string | null;
  /** When it was known to be pushed. */
  pushedUtc?: string | null;
  /** When the registry confirmed it. */
  confirmedUtc?: string | null;
  /** How often a push was started. */
  attempts: number;
  /** Why it was abandoned, burned or stopped. */
  reason?: string | null;
  /** When it was claimed. */
  createdUtc: string;
  /** When it last changed. */
  lastUpdateUtc: string;
  /** The parts of a publish with several, in push order. The index of a container image is last. */
  parts: PublishIntentPart[];
  /** Whether the version may have reached the registry. */
  mayHavePushed: boolean;
}

/** Give up a publish intent (AG-8.13). */
export interface PublishIntentAbandonRequest {
  /** Why. */
  reason?: string | null;
}

/** Start the pipeline of a release (AG-8.10), or rehearse one (AG-8.14). */
export interface ReleaseStartRequest {
  /** The vessel (`vsl_`). */
  vesselId: string;
  /** The employee that prepares and publishes. It holds the Release duty. Null picks the one resolution finds. */
  employeeId?: string | null;
  /** Title of the release record. */
  title?: string | null;
  /** Whether to stop before the push. */
  dryRun: boolean;
}

export type ReleaseStage = 'None' | 'Prepare' | 'ApproveVersion' | 'BuildAndTest' | 'Verify' | 'Publish' | 'Confirm' | 'TagAndNotes' | 'Propagate' | 'Finished';

/** One command a release would run (AG-8.14). */
export interface ReleaseCommandPreview {
  /** The stage that runs it. */
  stage: ReleaseStage;
  /** What it is. */
  label: string;
  /** The command. Keys are named by their variable and never shown. */
  command: string;
}

export type ReleaseApprovalLineKind = 'Alternative' | 'Breaking' | 'Feature' | 'Fix' | 'Other' | 'Package' | 'File' | 'Note';

/** One line of a release approval (AG-8.11). */
export interface ReleaseApprovalLine {
  /** The approval. */
  approvalId: string;
  /** Order on the card. */
  ordinal: number;
  /** What the line says. */
  kind: ReleaseApprovalLineKind;
  /** The alternative version, the change, the package, the file or the sentence. */
  label: string;
  /** The reason of an alternative, the commit of a change, or the registry of a package. */
  detail?: string | null;
  /** How far an alternative moves, or the id of the registry. */
  reference?: string | null;
}

/** One secret a release would deliver (AG-8.14), by name. */
export interface ReleaseSecretPreview {
  /** The registry. */
  registryId: string;
  /** Name of the secret. */
  secretName?: string | null;
  /** The variable it is delivered in, or null when Armada pushes itself. */
  variable?: string | null;
  /** What else the key could touch. */
  keyReach?: string | null;
  /** Whether the employee holds a grant for it. */
  granted: boolean;
}

export type ReleaseCondition = 'PublishAuthority' | 'ApprovedVersion' | 'VerifyPass' | 'SeparateEmployees' | 'ArtifactHashes' | 'RegistryGrant' | 'PublishIntent' | 'RegistryUsable' | 'PublishingHost' | 'CommandPolicy' | 'NotDryRun';

/** Whether one condition of a publish holds (AG-8.12). */
export interface ReleaseConditionResult {
  /** The condition. */
  condition: ReleaseCondition;
  /** The registry, for a condition of one registry. */
  registryId?: string | null;
  /** Whether it holds. */
  holds: boolean;
  /** What holds or what is missing, and who can fix it. */
  message: string;
}

/** A repository that a release would update (AG-8.14, AG-8.16). */
export interface ReleaseDependent {
  /** The vessel. */
  vesselId: string;
  /** Its name. */
  name: string;
  /** What it uses, or why it is left for a person. */
  detail?: string | null;
}

export type VersionBump = 'Patch' | 'Minor' | 'Major';

/** One change since the last release (AG-8.11). */
export interface ReleaseChange {
  /** Breaking, Feature, Fix or Other. */
  kind: ReleaseApprovalLineKind;
  /** First line of the commit message. */
  subject: string;
  /** The commit. */
  commitHash: string;
}

/** The version proposed for a release, with what it rests on (AG-8.11). */
export interface ReleaseProposal {
  /** The version released last. */
  currentVersion?: string | null;
  /** Its tag. */
  previousTag?: string | null;
  /** The version proposed. */
  version: string;
  /** How far it moves. */
  bump: VersionBump;
  /** Why. */
  reason: string;
  /** The commit it was made for. */
  commitHash: string;
  /** Hash of the changes. */
  changeSetHash: string;
  /** How many changes there are. */
  totalChanges: number;
  /** Patch, minor and major, each with the reason it would apply. */
  alternatives: ReleaseApprovalLine[];
  /** The changes, newest first. */
  changes: ReleaseChange[];
}

/** What a release would do (AG-8.14). It changes nothing. */
export interface ReleasePreview {
  /** The vessel. */
  vesselId: string;
  /** The release, when one is under way. */
  releaseId?: string | null;
  /** The employee that would publish. */
  employeeId?: string | null;
  /** The employee that would verify. */
  verifierEmployeeId?: string | null;
  /** The tag. */
  tagName?: string | null;
  /** Whether a package is published for the first time. */
  firstRelease: boolean;
  /** What cannot be undone. */
  permanenceNote: string;
  /** What holds against the captain that gets the key. */
  containment: string;
  /** Whether nothing is missing. */
  ready: boolean;
  /** The commands that would run. */
  commands: ReleaseCommandPreview[];
  /** The packages and the registries they go to. */
  packages: ReleaseApprovalLine[];
  /** The files that would change. */
  files: ReleaseApprovalLine[];
  /** The secrets that would be delivered, by name. */
  secrets: ReleaseSecretPreview[];
  /** What must hold and whether it does. */
  conditions: ReleaseConditionResult[];
  /** The repositories that would get update work. */
  dependents: ReleaseDependent[];
  /** The version proposed, or null when the repository could not be read. */
  proposal?: ReleaseProposal | null;
}

export type ReleaseRunState = 'Running' | 'WaitingForPerson' | 'Completed' | 'Failed' | 'Cancelled';

/** One file a release publishes (AG-8.10): what was built, its hashes and the registry it goes to. */
export interface ReleasePackage {
  /** The release. */
  releaseId: string;
  /** Order, which is the order of the pushes. */
  ordinal: number;
  /** The registry. */
  registryId: string;
  /** The package. */
  package: string;
  /** File that was built. */
  fileName: string;
  /** The stored file (`atf_`). */
  artifactId?: string | null;
  /** SHA-256 of the file. */
  sha256?: string | null;
  /** Digest in the form the registry reports. */
  digest?: string | null;
  /** Size in bytes. */
  sizeBytes: number;
  /** The publish intent. */
  publishIntentId?: string | null;
  /** Whether the Judge passed this file. */
  verified: boolean;
}

/** The pipeline of one release (AG-8.10): the stage it is in, what it was approved for and what it built. */
export interface ReleaseRun {
  /** The release (`rel_`). */
  releaseId: string;
  /** Tenant. */
  tenantId: string;
  /** The person it runs for. */
  userId?: string | null;
  /** The vessel. */
  vesselId: string;
  /** The lineage its missions run on. */
  lineageId?: string | null;
  /** The employee that prepares and publishes. It holds the Release duty. */
  employeeId?: string | null;
  /** The employee that verifies. It is another one. */
  verifierEmployeeId?: string | null;
  /** The stage it is in. */
  stage: ReleaseStage;
  /** Whether it moves. */
  state: ReleaseRunState;
  /** Whether it stops before the push. */
  dryRun: boolean;
  /** The branch Armada builds on. */
  branchName?: string | null;
  /** The commit the version was approved for. */
  baseCommit?: string | null;
  /** The commit that was built, with the approved version in its version locations. */
  releaseCommit?: string | null;
  /** The commit the Judge passed. */
  verifiedCommit?: string | null;
  /** Hash of the changes since the last release. */
  changeSetHash?: string | null;
  /** Tag of the last release. */
  previousTag?: string | null;
  /** Version of the last release. */
  previousVersion?: string | null;
  /** The version proposed. */
  proposedVersion?: string | null;
  /** Why that version. */
  proposalReason?: string | null;
  /** The version a person approved. */
  approvedVersion?: string | null;
  /** Who approved it. */
  approvedByUserId?: string | null;
  /** The approval that is open or was answered. */
  approvalId?: string | null;
  /** The Prepare mission. */
  prepareMissionId?: string | null;
  /** The Verify mission. */
  verifyMissionId?: string | null;
  /** The Publish mission. */
  publishMissionId?: string | null;
  /** The registry the Publish mission pushes to. One mission pushes to one registry. */
  publishRegistryId?: string | null;
  /** When the present stage was entered. */
  stageEnteredUtc?: string | null;
  /** How many Publish missions were started for that registry. */
  publishAttempts: number;
  /** Whether a person let the release go on although a registry holds what cannot be told apart. */
  publishConsent: boolean;
  /** How often the registries were asked. */
  confirmAttempts: number;
  /** When it is looked at again. */
  nextCheckUtc?: string | null;
  /** The condition that does not hold. */
  blockedCondition?: ReleaseCondition | null;
  /** What stopped it, or what it waits for. */
  message?: string | null;
  /** When the tag was pushed. */
  tagPushedUtc?: string | null;
  /** When it started. */
  createdUtc: string;
  /** When it last changed. */
  lastUpdateUtc: string;
  /** When it ended. */
  completedUtc?: string | null;
  /** What it builds and where each package goes. */
  packages: ReleasePackage[];
}

/** Propose a version for a release that is being prepared (AG-8.26). */
export interface ReleaseVersionProposalRequest {
  /** The release (`rel_`). */
  releaseId: string;
  /** The version. */
  version: string;
  /** Why that version. */
  reason: string;
}

/** Go on with a release that stopped (AG-8.10). */
export interface ReleaseResumeRequest {
  /** Whether the person accepts what stopped it: a registry that holds what cannot be told apart, or a smoke command that failed after the publish. Without it the stage is tried again. */
  accept: boolean;
}

/** Ask to withdraw a published version (AG-8.15). A person approves it. */
export interface ReleaseWithdrawRequest {
  /** Why it is withdrawn. */
  reason: string;
}

export type ReleaseApprovalKind = 'Version' | 'Withdrawal' | 'LostPush';

export type ReleaseApprovalState = 'Open' | 'Approved' | 'Rejected' | 'Stale' | 'Closed';

/** What a person approves about a release (AG-8.11, AG-8.15): the version before a publish, or a withdrawal after one. */
export interface ReleaseApproval {
  /** Id (`rap_`). */
  id: string;
  /** Tenant. */
  tenantId: string;
  /** The release. */
  releaseId: string;
  /** The vessel. */
  vesselId?: string | null;
  /** The lineage the approval is bound to. */
  lineageId?: string | null;
  /** What is asked. */
  kind: ReleaseApprovalKind;
  /** Where it stands. */
  state: ReleaseApprovalState;
  /** The version released last. */
  currentVersion?: string | null;
  /** The version proposed, or the published version to withdraw. */
  proposedVersion?: string | null;
  /** How far the proposed version moves. */
  proposedBump?: VersionBump | null;
  /** Why that version, or why the withdrawal. */
  reason?: string | null;
  /** The commit the approval is bound to. */
  commitHash?: string | null;
  /** Hash of the changes the approval is bound to. */
  changeSetHash?: string | null;
  /** Whether a package is published for the first time. */
  firstRelease: boolean;
  /** What cannot be undone, for the registries of this release. */
  permanenceNote?: string | null;
  /** The person it was asked for. */
  requestedByUserId?: string | null;
  /** The employee that proposed it. */
  requestedByEmployeeId?: string | null;
  /** The version the person picked or typed. */
  approvedVersion?: string | null;
  /** The person who answered. */
  answeredByUserId?: string | null;
  /** When it was answered. */
  answeredUtc?: string | null;
  /** What the person wrote. */
  comment?: string | null;
  /** When it was asked. */
  createdUtc: string;
  /** When it last changed. */
  lastUpdateUtc: string;
  /** The alternatives, the changes, the packages, the files and the notes. */
  lines: ReleaseApprovalLine[];
}

/** One place where a repository writes its version (AG-8.11). */
export interface VersionLocation {
  /** The vessel. */
  vesselId: string;
  /** Order. */
  ordinal: number;
  /** File, relative to the repository. */
  path: string;
  /** Regular expression whose first group is the version. */
  pattern: string;
  /** What the place is. */
  description?: string | null;
}

/** How a vessel is released (AG-8.10, AG-8.11): its tag, its smoke command and where its version is written. */
export interface VesselReleaseSettings {
  /** The vessel. */
  vesselId: string;
  /** Tenant. */
  tenantId: string;
  /** How a tag is made from a version. */
  tagPattern: string;
  /** Command that Confirm runs in the directory the package was installed into, with `{version}`. */
  smokeCommand?: string | null;
  /** Changelog that Verify reads, relative to the repository. */
  changelogPath?: string | null;
  /** Whether a mission outside a release that changes a version location is stopped. */
  guardVersions: boolean;
  /** When it last changed. */
  lastUpdateUtc: string;
  /** Where the version is written. */
  locations: VersionLocation[];
}

/** A version that a person lets the work of one objective write (AG-8.11). */
export interface ObjectiveVersionApproval {
  /** The objective. */
  objectiveId: string;
  /** Tenant. */
  tenantId: string;
  /** The version its work may write. */
  version: string;
  /** The person who approved it. */
  approvedByUserId: string;
  /** When. */
  approvedUtc: string;
}

/** The version a person lets the work of an objective write. */
export interface ObjectiveVersionRequest {
  /** The version, such as 1.4.0. */
  version: string;
}

/** A person's answer to a release approval (AG-8.11, AG-8.15). */
export interface ReleaseAnswerRequest {
  /** Whether it is approved. */
  approve: boolean;
  /** The version picked or typed. Null takes the proposed one. Ignored for a withdrawal. */
  version?: string | null;
  /** What the person wants to say. */
  comment?: string | null;
}

// ==================== Inboxes, desks, reports and notifications (2.0.0, AG-5.3 to AG-5.12) ====================

/** What an item of an employee's inbox is. */
export type EmployeeInboxKind = 'Message' | 'Note' | 'CompletionNotice' | 'Assignment' | 'ConsultTicket' | 'FindingNotice' | 'Escalation' | 'EscalationAnswer';
/** Where an item of an employee's inbox stands. */
export type EmployeeInboxState = 'Pending' | 'Delivered' | 'Done';
/** How an item of an employee's inbox ended. */
export type EmployeeInboxOutcome = 'Answered' | 'Failed' | 'Cancelled' | 'Interrupted' | 'Skipped' | 'Acknowledged' | 'Forwarded' | 'Expired';
/** Urgency of an inbox item or a message: an urgent one is handed over first, and an urgent message wakes its recipient. */
export type InboxUrgency = 'Normal' | 'Urgent';

/** One item filed for an employee. */
export interface EmployeeInboxItem {
  id: string;
  tenantId: string;
  employeeId: string | null;
  kind: EmployeeInboxKind;
  state: EmployeeInboxState;
  outcome: EmployeeInboxOutcome | null;
  conversationId: string | null;
  messageId: string | null;
  senderUserId: string | null;
  senderEmployeeId: string | null;
  lineageId: string | null;
  trackedWorkId: string | null;
  urgency: InboxUrgency;
  /** When a stale-able item (a note, notice or consult ticket) expires unread. */
  expiresUtc: string | null;
  /** When an item a failed run returned is handed over again. */
  redeliverUtc: string | null;
  subjectId: string | null;
  /** The report it came from, when a manager was handed it after three failed deliveries. */
  forwardedFromEmployeeId: string | null;
  body: string | null;
  showThinking: boolean;
  afterSequence: number | null;
  dedupeKey: string | null;
  deliveryCount: number;
  turnId: string | null;
  createdUtc: string;
  deliveredUtc: string | null;
  doneUtc: string | null;
  lastUpdateUtc: string;
}

/** Filters of an employee's inbox. */
export interface EmployeeInboxQuery extends PageParams {
  state?: EmployeeInboxState;
  kind?: EmployeeInboxKind;
  urgency?: InboxUrgency;
}

/** Health of a report or a desk. */
export type ReportHealth = 'Healthy' | 'AtRisk' | 'Unhealthy' | 'Unknown';
/** What a report is. */
export type ReportKind = 'Status' | 'Incident' | 'Decision' | 'Handoff' | 'Brief';
/** Who reads a report. */
export type ReportAudience = 'Manager' | 'Chain' | 'Owner';

/** One line of a desk. */
export interface DeskEntry {
  id: string;
  text: string;
  state: string | null;
  by: string | null;
  utc: string | null;
}

/** A direct report on a desk. */
export interface DeskMember {
  employeeId: string;
  name: string;
  duties: string;
  status: string;
  doing: string[];
  incoming: number;
}

/** The stored, bounded summary of an executive's or manager's area, rebuilt from records. */
export interface Desk {
  employeeId: string;
  tenantId: string;
  name: string;
  title: string | null;
  health: ReportHealth;
  healthReasons: string[];
  objectives: DeskEntry[];
  team: DeskMember[];
  work: DeskEntry[];
  proposals: DeskEntry[];
  escalations: DeskEntry[];
  freezes: DeskEntry[];
  wakes: DeskEntry[];
  reports: DeskEntry[];
  lastBrief: DeskEntry | null;
  /** Lists that held more than 25 entries. */
  truncated: string[];
  builtUtc: string;
}

/** A figure of a report. Counted is true only for figures Armada counted itself. */
export interface ReportMetric {
  name: string;
  label: string;
  value: number;
  unit: string | null;
  source: string | null;
  counted: boolean;
}

/** A report or brief an employee filed. It never changes. */
export interface Report {
  id: string;
  tenantId: string;
  employeeId: string;
  employeeName: string | null;
  kind: ReportKind;
  health: ReportHealth;
  audience: ReportAudience;
  title: string;
  body: string | null;
  metrics: ReportMetric[];
  issues: string[];
  decisions: string[];
  locale: string | null;
  lineageId: string | null;
  turnId: string | null;
  wakeId: string | null;
  periodStartUtc: string | null;
  createdUtc: string;
}

/** Filters of the reports. */
export interface ReportQuery extends PageParams {
  employeeId?: string;
  belowEmployeeId?: string;
  kind?: ReportKind;
  health?: ReportHealth;
  createdAfter?: string;
  createdBefore?: string;
}

/** Severity of a notification event. */
export type NotificationEventSeverity = 'Info' | 'Warning' | 'Critical';
/** Where a notification delivery stands. */
export type NotificationDeliveryState = 'Pending' | 'Delivered' | 'Failed' | 'Suppressed';

/** An event an endpoint subscribes to. */
export interface NotificationEventDefinition {
  name: string;
  severity: NotificationEventSeverity;
  description: string;
}

/** An address Armada posts signed JSON events to. No read carries a secret. */
export interface NotificationEndpoint {
  id: string;
  tenantId: string;
  name: string;
  url: string;
  events: string[];
  minSeverity: NotificationEventSeverity;
  signingSecretId: string | null;
  credentialSecretId: string | null;
  cooldownSeconds: number;
  active: boolean;
  createdByUserId: string | null;
  createdUtc: string;
  lastUpdateUtc: string;
}

/** Body of creating or changing a notification endpoint. On a change, a field left out is kept. */
export interface NotificationEndpointRequest {
  name?: string;
  url?: string;
  events?: string[];
  minSeverity?: NotificationEventSeverity;
  /** A vault secret (id or name) sent as a bearer token; an empty string removes it. */
  credentialSecret?: string;
  cooldownSeconds?: number;
  active?: boolean;
  rotateSecret?: boolean;
}

/** An endpoint as written, with its signing secret when it was made or rotated (shown once). */
export interface NotificationEndpointWriteResult {
  endpoint: NotificationEndpoint;
  signingSecret: string | null;
}

/** One event sent, or to be sent, to an endpoint. */
export interface NotificationDelivery {
  id: string;
  tenantId: string;
  endpointId: string;
  eventName: string;
  severity: NotificationEventSeverity;
  subjectType: string | null;
  subjectId: string | null;
  dedupeKey: string;
  payload: string;
  state: NotificationDeliveryState;
  attempts: number;
  nextAttemptUtc: string | null;
  statusCode: number | null;
  error: string | null;
  isTest: boolean;
  createdUtc: string;
  deliveredUtc: string | null;
  lastUpdateUtc: string;
}

/** Filters of an endpoint's delivery log; status is the state. */
export interface NotificationDeliveryQuery extends PageParams {
  status?: NotificationDeliveryState;
  eventName?: string;
}

/** What a test of an endpoint did. */
export interface NotificationTestResult {
  delivery: NotificationDelivery;
}

/** How a Needs You item reaches a person. */
export type DeliveryMode = 'PushNow' | 'HeldForBrief' | 'InAppOnly';
/** Needs You tier. */
export type InboxTier = 'Decision' | 'Problem' | 'Notice';

/** How one tier reaches the person. */
export interface DeliveryTierPreference {
  tier: InboxTier;
  mode: DeliveryMode;
  isDefault?: boolean;
}

/** How one kind reaches the person, over its tier. */
export interface DeliveryKindPreference {
  kind: string;
  mode: DeliveryMode;
}

/** Hours in which nothing is pushed, in a time zone; FirstTierBreaks lets Decision items through. */
export interface QuietHours {
  timeZone: string;
  start: string;
  end: string;
  firstTierBreaks: boolean;
}

/** A person's delivery preferences. */
export interface DeliveryPreferences {
  userId?: string;
  tiers: DeliveryTierPreference[];
  kinds: DeliveryKindPreference[];
  quietHours: QuietHours | null;
}

// ==================== Insights (2.0.0) ====================
export type InsightView = 'Attention' | 'Organization' | 'People' | 'Feedback' | 'Escalations' | 'Guards' | 'Wakes' | 'A2a' | 'Publishing' | 'Capacity' | 'Cost';
export type InsightBucket = 'Day' | 'Week' | 'Month';
export type InsightUnit = 'Count' | 'Rate' | 'Ratio' | 'Milliseconds' | 'Tokens' | 'Usd';
export type InsightKind = 'Proportion' | 'Ratio' | 'Share' | 'Mean' | 'Count' | 'Median';
export type InsightDimension = 'Executive' | 'Employee' | 'Duty' | 'Captain' | 'Login' | 'Vessel' | 'Revision';
/** `NotCompared` is a value with no interval, or one that is neither better nor worse. */
export type InsightVerdict = 'NoMeasurableChange' | 'Better' | 'Worse' | 'NotEnoughData' | 'NotCompared' | 'Unavailable';
export type LineageOutcome = 'Finished' | 'Landed' | 'Failed' | 'Talked' | 'Stopped';
export type LineageTimelineKind = 'Turn' | 'Mission' | 'Finding' | 'Escalation' | 'Guard' | 'HumanAct';

/** Range and filters. `from` and `to` (yyyy-MM-dd, in the tenant's time zone) win over `range` (7d, 12w). */
export interface InsightsQuery {
  range?: string | null;
  from?: string | null;
  to?: string | null;
  bucket?: InsightBucket | null;
  /** A root executive, or `direct` for the work with none. */
  executiveId?: string | null;
  subtreeId?: string | null;
  employeeId?: string | null;
  duty?: Duty | null;
  captainId?: string | null;
  loginId?: string | null;
  vesselId?: string | null;
  /** Only this table of the view. */
  table?: string | null;
  /** IANA time zone of the attention heatmap. */
  viewerTimeZone?: string | null;
  /** Rows per table, 1 to 500 (default 50). */
  limit?: number | null;
}

/** What a value means. `docs/INSIGHTS.md` has the same words. */
export interface InsightDefinition {
  id: string;
  name: string;
  text: string;
  kind: InsightKind;
  unit: InsightUnit;
  numerator: string | null;
  denominator: string | null;
  /** Null when more is neither better nor worse. */
  higherIsBetter: boolean | null;
  /** A rate over fewer than this is withheld. */
  smallestDenominator: number;
  countedFrom: string;
  filters: InsightDimension[];
}

/**
 * One number. `value` is null when it is withheld (too few) or unavailable: draw neither as zero. A rate is 0 to 1, a time is
 * in milliseconds, and a cost is in US dollars with `numerator` in millionths.
 */
export interface InsightValue {
  definitionId: string;
  value: number | null;
  numerator: number | null;
  denominator: number | null;
  /** The 95% interval, for a proportion and a ratio. */
  lower: number | null;
  upper: number | null;
  /** The 90th percentile, for a median. */
  p90: number | null;
  unit: InsightUnit;
  withheld: boolean;
  estimated: boolean;
  unavailable: boolean;
  unavailableReason: string | null;
  /** The value in English words, with its counts. */
  text: string;
}

/** One row of a table. `values` has one entry per column, by definition id. */
export interface InsightRow {
  key: string;
  name: string | null;
  /** The part of a stacked column, the manager of an employee, or the window of a login. */
  group: string | null;
  /** First day of the point of time, for a trend. */
  bucket: string | null;
  values: Record<string, InsightValue>;
}

export interface InsightTable {
  id: string;
  title: string;
  /** Definition ids. */
  columns: string[];
  rows: InsightRow[];
  totalRows: number;
  /** Rows that `limit` left out. */
  dropped: number;
  /** What to know when reading it, or why it is empty. */
  note: string | null;
}

export interface InsightPeriod {
  from: string;
  to: string;
  fromUtc: string;
  toUtc: string;
}

/** Whose work is counted: the tenant, the executives whose office the caller may talk to, or an employee's subtree. */
export interface InsightScope {
  kind: 'Tenant' | 'Offices' | 'Subtree';
  employeeIds: string[];
  includesDirect: boolean;
}

/** A value against another range or revision. Only `Better` and `Worse` say that something changed. */
export interface InsightComparison {
  key: string;
  definitionId: string;
  before: InsightValue;
  after: InsightValue;
  verdict: InsightVerdict;
  text: string;
}

export interface InsightsReport {
  view: InsightView;
  period: InsightPeriod;
  /** The range of the same length before it. */
  previous: InsightPeriod;
  bucket: InsightBucket;
  timeZone: string;
  scope: InsightScope;
  generatedUtc: string;
  /** When the newest day in it was counted, or null when none was. */
  rolledUtc: string | null;
  firstRolledDay: string | null;
  values: Record<string, InsightValue>;
  comparisons: InsightComparison[];
  tables: InsightTable[];
  notes: string[];
}

/** An employee's work under a revision against its work under an earlier one. */
export interface RevisionEffect {
  employeeId: string;
  employeeName: string;
  number: number;
  revisionId: string;
  origin: EmployeeRevisionOrigin;
  appliedUtc: string;
  previousNumber: number | null;
  previousRevisionId: string | null;
  timeZone: string;
  measures: InsightComparison[];
  trials: RetuneTrial[];
  summary: string;
}

export interface InsightsRollupTable {
  table: string;
  rolledUtc: string | null;
  lagSeconds: number | null;
}

export interface InsightsRollupStatus {
  lastPassUtc: string | null;
  lastPassMs: number | null;
  tables: InsightsRollupTable[];
  timeZone: string;
  healthy: boolean;
  problem: string | null;
}

export interface InsightsRollupResult {
  days: number;
  from: string;
  to: string;
  timeZone: string;
}

/** One lineage in numbers. The summary of a root counts everything that was opened under it. */
export interface LineageSummary {
  id: string;
  tenantId: string;
  lineageId: string;
  rootLineageId: string;
  isRoot: boolean;
  rootKind: LineageRootKind;
  executiveId: string | null;
  rootEmployeeId: string | null;
  outcome: LineageOutcome;
  employees: number;
  highestHop: number;
  greatestDepth: number;
  turns: number;
  missions: number;
  missionsFailed: number;
  reworkRounds: number;
  findings: number;
  guardTrips: number;
  humanActs: number;
  actsBeyondRelease: number;
  landed: number;
  tokens: number;
  coordinationTokens: number;
  /** Millionths of a US dollar. Read it with `unpricedTokens`, which it leaves out. */
  costMicros: number;
  unpricedTokens: number;
  openedUtc: string;
  closedUtc: string;
  rolledUtc: string;
  durationMs: number;
}

/** Something that happened in a lineage. `endUtc` is null for a point in time and for work that still runs. */
export interface LineageTimelineEntry {
  kind: LineageTimelineKind;
  id: string;
  lineageId: string;
  employeeId: string | null;
  employeeName: string | null;
  label: string;
  state: string;
  hop: number | null;
  depth: number | null;
  startUtc: string;
  endUtc: string | null;
}
