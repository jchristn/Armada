/**
 * Request and response types for the onboarding service API (docs/HOSTED_PLATFORM_CONTRACT.md, "Onboarding service
 * API"). JSON property names are PascalCase; timestamps are UTC ISO 8601 strings.
 *
 * Types marked "Portal assumption" fill a gap in the contract; each one is listed in the portal README so the backend
 * can be aligned.
 */

export type SignupMode = 'Closed' | 'CodeRequired' | 'Open';
export type AccountState = 'Active' | 'Suspended' | 'PendingDeletion' | 'Deleted';
export type SubscriptionStatus = 'Active' | 'Trialing' | 'PastDue' | 'Unpaid' | 'Canceled';
export type HarborOs = 'macOS' | 'Windows' | 'Linux';
export type SupportCategory = 'Account' | 'Billing' | 'Harbor' | 'MobileApp' | 'Bug' | 'Other';
export type SupportStatus = 'Open' | 'WaitingOnCustomer' | 'WaitingOnSupport' | 'Closed';
export type ExportStatus = 'Pending' | 'Running' | 'Completed' | 'Failed' | 'Expired';

/** Error body used by both services. */
export interface ApiErrorResponse {
  Error?: string;
  Message?: string;
}

export interface HealthResponse {
  Status: string;
  Version: string;
}

export interface PortalConfig {
  SignupMode: SignupMode;
  BillingEnabled: boolean;
  PaymentPublishableKey: string | null;
  AppStoreUrl: string | null;
  PlayStoreUrl: string | null;
  SupportEmail: string | null;
  DefaultAdmiralUrl: string | null;
  ReleasesUrl: string | null;
  DeletionGraceDays: number;
}

export interface SessionInfo {
  SignedIn: boolean;
  IsStaff: boolean;
  CsrfToken: string;
  Email?: string | null;
  FirstName?: string | null;
  LastName?: string | null;
  UserId?: string | null;
  TenantId?: string | null;
  TenantName?: string | null;
  IsTenantAdmin?: boolean;
  AccountId?: string | null;
  AccountState?: AccountState | null;
  AdmiralUrl?: string | null;
  PlanName?: string | null;
  SubscriptionStatus?: SubscriptionStatus | null;
  /**
   * True when the account is Suspended or PendingDeletion and the person signed in through the fallback password
   * check: only session, profile (read), subscription, plans, payment methods, billing details, invoices, data
   * exports, account deletion and support work; everything else returns 403.
   */
  Restricted?: boolean;
  /** Portal assumption: the reason for a suspension, shown in the banner when the service sends it. */
  StateReason?: string | null;
}

export interface CodeCheckRequest {
  Code: string;
}

export interface CodeCheckResponse {
  Valid: boolean;
  PlanName: string | null;
}

export interface SignupRequest {
  Email: string;
  FirstName: string;
  LastName: string;
  Password: string;
  TenantName: string;
  Code: string | null;
}

export interface MessageResponse {
  Message: string;
}

export interface TokenRequest {
  Token: string;
}

export interface LoginRequest {
  Email: string;
  Password: string;
  TenantId: string | null;
}

export interface TenantChoice {
  Id: string;
  Name: string;
}

/** Body of the 409 from `POST /session/login` when the email belongs to several tenants. */
export interface TenantChoiceResponse {
  Tenants: TenantChoice[];
}

export interface EmailRequest {
  Email: string;
}

export interface PasswordResetRequest {
  Token: string;
  NewPassword: string;
}

export interface ProfileRequest {
  FirstName: string;
  LastName: string;
}

export interface PasswordChangeRequest {
  CurrentPassword: string;
  NewPassword: string;
}

export interface EmailChangeRequest {
  NewEmail: string;
  Password: string;
}

export interface HarborAsset {
  Os: HarborOs;
  Arch: string;
  Name: string;
  Url: string;
  SizeBytes: number;
  /** `dmg`, `installer`, `deb` or `rpm`. */
  Kind: string;
}

export interface HarborDownloads {
  Version: string | null;
  ReleaseUrl: string | null;
  PublishedUtc: string | null;
  Assets: HarborAsset[];
  FetchedUtc: string | null;
  ChecksumsUrl?: string | null;
}

export interface PortalUser {
  Id: string;
  Email: string;
  FirstName: string | null;
  LastName: string | null;
  IsTenantAdmin: boolean;
  Active: boolean;
  CreatedUtc: string;
}

export interface UserUpdateRequest {
  Active: boolean;
  IsTenantAdmin: boolean;
}

export interface Invitation {
  Id: string;
  Email: string;
  IsTenantAdmin: boolean;
  CreatedUtc: string;
  ExpiresUtc: string;
  AcceptedUtc: string | null;
}

export interface InvitationCreateRequest {
  Email: string;
  FirstName: string;
  LastName: string;
  IsTenantAdmin: boolean;
}

export interface InvitationLookup {
  Email: string;
  TenantName: string;
  ExpiresUtc: string;
}

export interface InvitationAcceptRequest {
  Token: string;
  FirstName: string;
  LastName: string;
  Password: string;
}

export interface Credential {
  Id: string;
  Name: string;
  Active: boolean;
  CreatedUtc: string;
  UserId: string;
  UserEmail: string | null;
}

export interface CredentialCreateRequest {
  Name: string;
}

/** The executives the signed-in person can talk to, for Getting started. */
export interface PortalExecutives {
  BuiltInName: string | null;
  Others: number;
}

export interface CredentialCreateResult {
  Id: string;
  Name: string;
  BearerToken: string;
}

/** Admiral `TenantEntitlements`; a null limit means unlimited. */
export interface TenantEntitlements {
  TenantId?: string | null;
  PlanName?: string | null;
  MaxUsers: number | null;
  MaxCaptains: number | null;
  MaxHarbors: number | null;
  MaxVessels: number | null;
  MaxEmployees: number | null;
  MaxExecutives: number | null;
  MaxConcurrentMissions: number | null;
  RetentionDays: number | null;
  MaxArtifactStorageBytes?: number | null;
  MaxScratchStorageBytes?: number | null;
  MaxToolServers?: number | null;
  MaxSecrets?: number | null;
  MaxRegistries?: number | null;
  MaxStandingOrders?: number | null;
  MaxWakesPerDay?: number | null;
  MaxTriggers?: number | null;
  MaxPeerTasksPerHour?: number | null;
  LastUpdateUtc?: string | null;
}

/** Admiral tenant usage summary. */
export interface TenantUsage {
  TenantId?: string | null;
  FromUtc?: string | null;
  ToUtc?: string | null;
  Users: number;
  Captains: number;
  Harbors: number;
  HarborsConnected: number;
  Vessels: number;
  Employees: number;
  Executives: number;
  Fleets: number;
  MissionsTotal: number;
  MissionsInRange: number;
  VoyagesTotal: number;
  VoyagesInRange: number;
  InputTokensInRange: number;
  OutputTokensInRange: number;
  ArtifactStorageBytes?: number;
  ScratchStorageBytes?: number;
  ToolServers?: number;
  Secrets?: number;
  Registries?: number;
  ReleasesInRange?: number;
  WakesInRange?: number;
  A2ATasksInRange?: number;
}

export interface Plan {
  Name: string;
  DisplayName: string;
  Description: string | null;
  MonthlyPriceCents: number;
  Currency: string;
  Entitlements: TenantEntitlements | null;
  Public: boolean;
}

export interface Subscription {
  PlanName: string;
  Status: SubscriptionStatus;
  CurrentPeriodEndUtc: string | null;
  CancelAtPeriodEnd: boolean;
  Entitlements: TenantEntitlements | null;
  Usage: TenantUsage | null;
}

export interface PlanChangeRequest {
  PlanName: string;
}

export interface PaymentMethod {
  Id: string;
  Brand: string;
  Last4: string;
  ExpMonth: number;
  ExpYear: number;
  IsDefault: boolean;
}

export interface PaymentSetup {
  ClientSecret: string;
  PublishableKey: string;
}

export interface BillingDetails {
  Name: string | null;
  Email: string | null;
  Line1: string | null;
  Line2: string | null;
  City: string | null;
  State: string | null;
  PostalCode: string | null;
  Country: string | null;
  TaxId: string | null;
}

export interface Invoice {
  Id: string;
  Number: string | null;
  Status: string;
  AmountDueCents: number;
  AmountPaidCents: number;
  Currency: string;
  CreatedUtc: string;
  PeriodStartUtc: string | null;
  PeriodEndUtc: string | null;
  PdfUrl: string | null;
  HostedUrl: string | null;
}

export interface TenantExport {
  Id: string;
  TenantId: string;
  Status: ExportStatus;
  CreatedUtc: string;
  CompletedUtc: string | null;
  ExpiresUtc: string | null;
  SizeBytes: number | null;
  Error: string | null;
}

export interface DeletionStatus {
  Requested: boolean;
  RequestedUtc: string | null;
  PurgeAfterUtc: string | null;
  Cancelled: boolean;
  Completed: boolean;
}

export interface DeletionRequest {
  ConfirmTenantName: string;
  Password: string;
}

export interface SupportMessage {
  Id: string;
  Author: string;
  FromStaff: boolean;
  Body: string;
  CreatedUtc: string;
  /** Portal assumption: set on staff internal notes, which only staff receive. */
  Internal?: boolean;
}

export interface SupportAttachment {
  Id: string;
  FileName: string;
  ContentType: string;
  SizeBytes: number;
  /** Portal assumption: optional upload time. */
  CreatedUtc?: string | null;
}

export interface SupportCase {
  Id: string;
  AccountId: string | null;
  TenantId: string | null;
  UserId: string | null;
  UserEmail: string | null;
  Category: SupportCategory;
  Subject: string;
  Status: SupportStatus;
  AssignedTo: string | null;
  CreatedUtc: string;
  LastUpdateUtc: string;
  /** Portal assumption: the first message carries the description; the detail may also return it here. */
  Description?: string | null;
  Messages?: SupportMessage[];
  Attachments?: SupportAttachment[];
}

export interface SupportCaseCreateRequest {
  Category: SupportCategory;
  Subject: string;
  Description: string;
  IncludeDiagnostics: boolean;
}

export interface SupportMessageRequest {
  Body: string;
}

export interface SupportAttachmentUpload {
  FileName: string;
  ContentType: string;
  DataBase64: string;
}

export interface StaffLoginRequest {
  Email: string;
  Password: string;
}

export interface SignupCode {
  Id: string;
  Label: string;
  PlanName: string | null;
  MaxUses: number | null;
  Uses: number;
  ExpiresUtc: string | null;
  Active: boolean;
  CreatedUtc: string;
  CreatedBy: string | null;
  /** Present only in the response that creates the code. */
  Code?: string;
}

export interface SignupCodeCreateRequest {
  Label: string;
  PlanName: string | null;
  MaxUses: number | null;
  ExpiresUtc: string | null;
}

/** Portal assumption: fields of an audit entry (the contract names the type only). */
export interface AuditEntry {
  Id: string;
  AccountId: string | null;
  Actor: string | null;
  Action: string;
  Detail: string | null;
  CreatedUtc: string;
}

export interface Account {
  Id: string;
  TenantId: string;
  TenantName: string;
  AdmiralId: string | null;
  OwnerEmail: string | null;
  PlanName: string | null;
  State: AccountState;
  SubscriptionStatus: SubscriptionStatus | null;
  CreatedUtc: string;
  /** In `GET /staff/accounts/{id}` only. */
  Subscription?: Subscription | null;
  Usage?: TenantUsage | null;
  AuditEntries?: AuditEntry[];
}

export interface AccountStateRequest {
  State: AccountState;
  Reason: string;
}

export interface StaffCaseUpdateRequest {
  Status: SupportStatus;
  AssignedTo: string | null;
}

export interface StaffMessageRequest {
  Body: string;
  Internal: boolean;
}

/** Portal assumption: paged lists use the Admiral's enumeration shape in PascalCase. */
export interface PagedResult<T> {
  Success?: boolean;
  PageNumber: number;
  PageSize: number;
  TotalPages: number;
  TotalRecords: number;
  Objects: T[];
}
