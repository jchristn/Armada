import type {
  Account,
  AccountState,
  ApiErrorResponse,
  AuditEntry,
  BillingDetails,
  CodeCheckResponse,
  Credential,
  CredentialCreateResult,
  DeletionStatus,
  HarborDownloads,
  HealthResponse,
  Invitation,
  InvitationCreateRequest,
  InvitationLookup,
  Invoice,
  MessageResponse,
  PagedResult,
  PaymentMethod,
  PaymentSetup,
  Plan,
  PortalConfig,
  PortalExecutives,
  PortalUser,
  SessionInfo,
  SignupCode,
  SignupCodeCreateRequest,
  SignupRequest,
  StaffCaseUpdateRequest,
  Subscription,
  SupportAttachment,
  SupportAttachmentUpload,
  SupportCase,
  SupportCaseCreateRequest,
  SupportMessage,
  SupportStatus,
  TenantChoice,
  TenantExport,
} from './types';

/** Base path of the onboarding service API. */
export const API_BASE = '/api/v1';

/** An error response from the onboarding service, carrying the server's message. */
export class ApiError extends Error {
  readonly status: number;
  readonly error: string | null;
  readonly body: unknown;

  constructor(status: number, message: string, error: string | null, body: unknown) {
    super(message);
    this.name = 'ApiError';
    this.status = status;
    this.error = error;
    this.body = body;
  }
}

/** Thrown by `login` when the email belongs to several tenants and no tenant was chosen. */
export class TenantChoiceRequiredError extends ApiError {
  readonly tenants: TenantChoice[];

  constructor(tenants: TenantChoice[], body: unknown) {
    super(409, 'Choose the account to sign in to.', 'Conflict', body);
    this.name = 'TenantChoiceRequiredError';
    this.tenants = tenants;
  }
}

let csrfToken = '';
let unauthorizedHandler: (() => void) | null = null;

/** The CSRF token sent as `X-CSRF-Token` on POST, PUT and DELETE. */
export function getCsrfToken(): string {
  return csrfToken;
}

export function setCsrfToken(token: string | null | undefined): void {
  csrfToken = token ?? '';
}

/** Called when a signed-in request returns 401; the app sends the person to sign-in. */
export function setUnauthorizedHandler(handler: (() => void) | null): void {
  unauthorizedHandler = handler;
}

interface RequestOptions {
  body?: unknown;
  /** When false, a 401 is reported to the caller only (sign-in forms, public pages). Default true. */
  redirectOn401?: boolean;
}

function statusText(status: number): string {
  switch (status) {
    case 400: return 'The request was not valid.';
    case 401: return 'Please sign in.';
    case 402: return 'A payment method is required.';
    case 403: return 'You do not have permission to do that.';
    case 404: return 'Not found.';
    case 409: return 'That conflicts with the current state.';
    case 413: return 'That is too large.';
    case 429: return 'Too many requests. Wait a moment and try again.';
    default: return status >= 500 ? 'The service had a problem. Try again later.' : `Request failed (${status}).`;
  }
}

async function readBody(response: Response): Promise<unknown> {
  const text = await response.text();
  if (!text) return undefined;
  try {
    return JSON.parse(text);
  } catch {
    return text;
  }
}

function errorFrom(status: number, body: unknown): ApiError {
  let message = statusText(status);
  let error: string | null = null;
  if (body && typeof body === 'object') {
    const err = body as ApiErrorResponse;
    if (typeof err.Message === 'string' && err.Message.trim()) message = err.Message;
    if (typeof err.Error === 'string') error = err.Error;
  } else if (typeof body === 'string' && body.trim() && body.length < 300) {
    message = body;
  }
  return new ApiError(status, message, error, body);
}

async function request<T>(method: string, path: string, options: RequestOptions = {}): Promise<T> {
  const headers: Record<string, string> = { Accept: 'application/json' };
  if (options.body !== undefined) headers['Content-Type'] = 'application/json';
  if (method !== 'GET' && method !== 'HEAD' && csrfToken) headers['X-CSRF-Token'] = csrfToken;

  const response = await fetch(API_BASE + path, {
    method,
    headers,
    credentials: 'same-origin',
    body: options.body !== undefined ? JSON.stringify(options.body) : undefined,
  });

  const body = await readBody(response);
  if (!response.ok) {
    if (response.status === 401 && options.redirectOn401 !== false && unauthorizedHandler) unauthorizedHandler();
    throw errorFrom(response.status, body);
  }
  return body as T;
}

function rememberSession(session: SessionInfo): SessionInfo {
  if (session && typeof session.CsrfToken === 'string') setCsrfToken(session.CsrfToken);
  return session;
}

function query(params: Record<string, string | number | null | undefined>): string {
  const search = new URLSearchParams();
  for (const [key, value] of Object.entries(params)) {
    if (value !== null && value !== undefined && value !== '') search.set(key, String(value));
  }
  const text = search.toString();
  return text ? `?${text}` : '';
}

const id = encodeURIComponent;

// ---- Public: health, config, sign-up ----

export const getHealth = () => request<HealthResponse>('GET', '/health', { redirectOn401: false });
export const getConfig = () => request<PortalConfig>('GET', '/config', { redirectOn401: false });
export const checkCode = (code: string) =>
  request<CodeCheckResponse>('POST', '/codes/check', { body: { Code: code }, redirectOn401: false });
export const signup = (req: SignupRequest) =>
  request<MessageResponse | undefined>('POST', '/signup', { body: req, redirectOn401: false });
export const resendSignup = (email: string) =>
  request<void>('POST', '/signup/resend', { body: { Email: email }, redirectOn401: false });
export const verifySignup = async (token: string) =>
  rememberSession(await request<SessionInfo>('POST', '/signup/verify', { body: { Token: token }, redirectOn401: false }));

// ---- Sessions ----

export const getSession = async () =>
  rememberSession(await request<SessionInfo>('GET', '/session', { redirectOn401: false }));

/** Signs in. Throws `TenantChoiceRequiredError` when the email is in several tenants and `tenantId` is null. */
export async function login(email: string, password: string, tenantId: string | null = null): Promise<SessionInfo> {
  try {
    return rememberSession(await request<SessionInfo>('POST', '/session/login', {
      body: { Email: email, Password: password, TenantId: tenantId },
      redirectOn401: false,
    }));
  } catch (err) {
    if (err instanceof ApiError && err.status === 409) {
      const tenants = (err.body as { Tenants?: TenantChoice[] } | undefined)?.Tenants;
      if (Array.isArray(tenants) && tenants.length > 0) throw new TenantChoiceRequiredError(tenants, err.body);
    }
    throw err;
  }
}

export const logout = () => request<void>('POST', '/session/logout', { redirectOn401: false });
export const logoutAll = () => request<void>('POST', '/session/logout-all');
export const forgotPassword = (email: string) =>
  request<void>('POST', '/password/forgot', { body: { Email: email }, redirectOn401: false });
export const resetPassword = (token: string, newPassword: string) =>
  request<void>('POST', '/password/reset', { body: { Token: token, NewPassword: newPassword }, redirectOn401: false });

// ---- Account ----

export const updateProfile = async (firstName: string, lastName: string) =>
  rememberSession(await request<SessionInfo>('PUT', '/account/profile', { body: { FirstName: firstName, LastName: lastName } }));
export const changePassword = (currentPassword: string, newPassword: string) =>
  request<void>('PUT', '/account/password', { body: { CurrentPassword: currentPassword, NewPassword: newPassword } });
export const changeEmail = (newEmail: string, password: string) =>
  request<void>('POST', '/account/email', { body: { NewEmail: newEmail, Password: password } });
export const verifyEmailChange = (token: string) =>
  request<void>('POST', '/account/email/verify', { body: { Token: token }, redirectOn401: false });

// ---- Harbor downloads ----

export const getHarborDownloads = () => request<HarborDownloads>('GET', '/harbor/downloads', { redirectOn401: false });

// ---- Users and invitations ----

export const listUsers = () => request<PortalUser[]>('GET', '/users');
export const updateUser = (userId: string, active: boolean, isTenantAdmin: boolean) =>
  request<PortalUser>('PUT', `/users/${id(userId)}`, { body: { Active: active, IsTenantAdmin: isTenantAdmin } });
export const listInvitations = () => request<Invitation[]>('GET', '/invitations');
export const createInvitation = (req: InvitationCreateRequest) => request<Invitation>('POST', '/invitations', { body: req });
export const revokeInvitation = (invitationId: string) => request<void>('DELETE', `/invitations/${id(invitationId)}`);
export const lookupInvitation = (token: string) =>
  request<InvitationLookup>('GET', `/invitations/lookup${query({ token })}`, { redirectOn401: false });
export const acceptInvitation = async (token: string, firstName: string, lastName: string, password: string) =>
  rememberSession(await request<SessionInfo>('POST', '/invitations/accept', {
    body: { Token: token, FirstName: firstName, LastName: lastName, Password: password },
    redirectOn401: false,
  }));

// ---- Credentials ----

export const getExecutives = () => request<PortalExecutives>('GET', '/executives');
export const listCredentials = () => request<Credential[]>('GET', '/credentials');
export const createCredential = (name: string) => request<CredentialCreateResult>('POST', '/credentials', { body: { Name: name } });
export const revokeCredential = (credentialId: string) => request<void>('DELETE', `/credentials/${id(credentialId)}`);

// ---- Plans and subscription ----

export const listPlans = () => request<Plan[]>('GET', '/plans', { redirectOn401: false });
export const getSubscription = () => request<Subscription>('GET', '/subscription');
export const changePlan = (planName: string) => request<Subscription>('POST', '/subscription/change', { body: { PlanName: planName } });
export const cancelSubscription = () => request<Subscription>('POST', '/subscription/cancel');
export const resumeSubscription = () => request<Subscription>('POST', '/subscription/resume');

// ---- Billing ----

export const listPaymentMethods = () => request<PaymentMethod[]>('GET', '/payment-methods');
export const setupPaymentMethod = () => request<PaymentSetup>('POST', '/payment-methods/setup');
export const setDefaultPaymentMethod = (methodId: string) => request<void>('POST', `/payment-methods/${id(methodId)}/default`);
export const removePaymentMethod = (methodId: string) => request<void>('DELETE', `/payment-methods/${id(methodId)}`);
export const getBillingDetails = () => request<BillingDetails>('GET', '/billing/details');
export const updateBillingDetails = (details: BillingDetails) => request<BillingDetails>('PUT', '/billing/details', { body: details });
export const listInvoices = () => request<Invoice[]>('GET', '/invoices');

// ---- Data ----

export const listExports = () => request<TenantExport[]>('GET', '/data/exports');
export const requestExport = () => request<TenantExport>('POST', '/data/exports');
/** URL of an export's zip; a plain link works because the session cookie authenticates GET requests. */
export const exportDownloadUrl = (exportId: string) => `${API_BASE}/data/exports/${id(exportId)}/download`;
export const getDeletion = () => request<DeletionStatus>('GET', '/data/deletion');
export const requestDeletion = (confirmTenantName: string, password: string) =>
  request<DeletionStatus>('POST', '/data/deletion', { body: { ConfirmTenantName: confirmTenantName, Password: password } });
export const cancelDeletion = () => request<void>('DELETE', '/data/deletion');

// ---- Support ----

export const listSupportCases = () => request<SupportCase[]>('GET', '/support/cases');
export const createSupportCase = (req: SupportCaseCreateRequest) => request<SupportCase>('POST', '/support/cases', { body: req });
export const getSupportCase = (caseId: string) => request<SupportCase>('GET', `/support/cases/${id(caseId)}`);
export const replySupportCase = (caseId: string, body: string) =>
  request<SupportMessage>('POST', `/support/cases/${id(caseId)}/messages`, { body: { Body: body } });
export const uploadSupportAttachment = (caseId: string, upload: SupportAttachmentUpload) =>
  request<SupportAttachment>('POST', `/support/cases/${id(caseId)}/attachments`, { body: upload });
export const supportAttachmentUrl = (caseId: string, attachmentId: string) =>
  `${API_BASE}/support/cases/${id(caseId)}/attachments/${id(attachmentId)}`;
export const closeSupportCase = (caseId: string) => request<SupportCase>('POST', `/support/cases/${id(caseId)}/close`);

// ---- Staff ----

export const staffLogin = async (email: string, password: string) =>
  rememberSession(await request<SessionInfo>('POST', '/staff/session/login', {
    body: { Email: email, Password: password },
    redirectOn401: false,
  }));
export const listCodes = () => request<SignupCode[]>('GET', '/staff/codes');
export const createCode = (req: SignupCodeCreateRequest) => request<SignupCode>('POST', '/staff/codes', { body: req });
export const deactivateCode = (codeId: string) => request<void>('DELETE', `/staff/codes/${id(codeId)}`);
export const listAccounts = (search: string, pageNumber: number, pageSize: number) =>
  request<PagedResult<Account>>('GET', `/staff/accounts${query({ search, pageNumber, pageSize })}`);
export const getAccount = (accountId: string) => request<Account>('GET', `/staff/accounts/${id(accountId)}`);
export const setAccountState = (accountId: string, state: AccountState, reason: string) =>
  request<Account>('PUT', `/staff/accounts/${id(accountId)}/state`, { body: { State: state, Reason: reason } });
export const setAccountPlan = (accountId: string, planName: string) =>
  request<Account>('PUT', `/staff/accounts/${id(accountId)}/plan`, { body: { PlanName: planName } });
export const listStaffCases = (status: SupportStatus | '' = '') =>
  request<SupportCase[]>('GET', `/staff/support/cases${query({ status })}`);
/** Portal assumption: staff read one case, with internal notes, at `GET /staff/support/cases/{id}`. */
export const getStaffCase = (caseId: string) => request<SupportCase>('GET', `/staff/support/cases/${id(caseId)}`);
export const updateStaffCase = (caseId: string, req: StaffCaseUpdateRequest) =>
  request<SupportCase>('PUT', `/staff/support/cases/${id(caseId)}`, { body: req });
export const replyStaffCase = (caseId: string, body: string, internal: boolean) =>
  request<SupportMessage>('POST', `/staff/support/cases/${id(caseId)}/messages`, { body: { Body: body, Internal: internal } });
/** Portal assumption: staff download attachments at `GET /staff/support/cases/{id}/attachments/{attachmentId}`. */
export const staffAttachmentUrl = (caseId: string, attachmentId: string) =>
  `${API_BASE}/staff/support/cases/${id(caseId)}/attachments/${id(attachmentId)}`;
export const listAudit = (accountId: string, pageNumber: number, pageSize: number) =>
  request<PagedResult<AuditEntry>>('GET', `/staff/audit${query({ accountId, pageNumber, pageSize })}`);

