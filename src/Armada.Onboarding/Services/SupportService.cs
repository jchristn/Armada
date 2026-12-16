namespace Armada.Onboarding.Services
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Onboarding.Admiral;
    using Armada.Onboarding.Enums;
    using Armada.Onboarding.Models;

    /// <summary>
    /// Support cases. A user sees their own cases, a tenant admin sees the tenant's, staff see every case. Internal
    /// notes are only ever returned to staff. Attachments are stored in the database so every replica can serve them.
    /// </summary>
    public class SupportService
    {
        #region Private-Members

        private readonly string _Header = "[SupportService] ";
        private readonly OnboardingContext _Context;
        private readonly SessionService _Sessions;
        private const int _MaxBody = 20000;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="context">Context.</param>
        /// <param name="sessions">Sessions.</param>
        /// <exception cref="ArgumentNullException">An argument is null.</exception>
        public SupportService(OnboardingContext context, SessionService sessions)
        {
            _Context = context ?? throw new ArgumentNullException(nameof(context));
            _Sessions = sessions ?? throw new ArgumentNullException(nameof(sessions));
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Open a case.
        /// </summary>
        /// <param name="session">User session (restricted allowed).</param>
        /// <param name="request">Case.</param>
        /// <param name="actor">Actor.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The case.</returns>
        /// <exception cref="OnboardingException">400 for missing fields, 429 over the rate limit.</exception>
        public async Task<SupportCase> CreateAsync(PortalSession session, SupportCaseCreateRequest request, RequestActor actor, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(session);
            ArgumentNullException.ThrowIfNull(request);
            string subject = InputRules.Required(request.Subject, "Subject", 200);
            string description = InputRules.Required(request.Description, "Description", _MaxBody);
            _Context.RateLimiter.Hit(_Context.Settings.RateLimits.SupportCase, "case:user:" + session.TenantId + ":" + session.UserId, "case:ip:" + actor?.IpAddress);

            DateTime now = _Context.Now;
            SupportCase supportCase = new SupportCase
            {
                Id = OnboardingIds.New(OnboardingIds.SupportCase),
                AccountId = session.AccountId,
                TenantId = session.TenantId,
                UserId = session.UserId,
                UserEmail = session.Email ?? "",
                Category = request.Category,
                Subject = subject,
                Description = description,
                Status = SupportCaseStatusEnum.Open,
                Diagnostics = request.IncludeDiagnostics ? await CollectDiagnosticsAsync(session, token).ConfigureAwait(false) : null,
                CreatedUtc = now,
                LastUpdateUtc = now
            };
            await _Context.Database.SupportCases.CreateAsync(supportCase, token).ConfigureAwait(false);
            await _Context.Audit.WriteAsync(session.AccountId, actor ?? RequestActor.System, "support.create", supportCase.Id + " " + request.Category, token).ConfigureAwait(false);
            await _Context.SendEmailAsync(_Context.Templates.SupportOpened(supportCase.UserEmail, supportCase.Id, subject), token).ConfigureAwait(false);
            if (!String.IsNullOrWhiteSpace(_Context.Settings.SupportEmail))
            {
                await _Context.SendEmailAsync(_Context.Templates.SupportNotifyStaff(_Context.Settings.SupportEmail!, supportCase.Id, subject, supportCase.UserEmail, description), token).ConfigureAwait(false);
            }

            return supportCase;
        }

        /// <summary>
        /// Cases the session can see, newest first.
        /// </summary>
        /// <param name="session">Session.</param>
        /// <param name="status">Status filter, or null.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Cases without messages.</returns>
        public Task<List<SupportCase>> ListAsync(PortalSession session, SupportCaseStatusEnum? status, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(session);
            if (session.Kind == SessionKindEnum.Staff) return _Context.Database.SupportCases.ListAsync(null, null, status, token);
            if (session.IsTenantAdmin) return _Context.Database.SupportCases.ListAsync(session.TenantId ?? "-", null, status, token);
            return _Context.Database.SupportCases.ListAsync(session.TenantId ?? "-", session.UserId ?? "-", status, token);
        }

        /// <summary>
        /// A case with its messages and attachments (internal notes only for staff).
        /// </summary>
        /// <param name="session">Session.</param>
        /// <param name="caseId">Case id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The case.</returns>
        /// <exception cref="OnboardingException">404 when not found or not visible.</exception>
        public async Task<SupportCase> GetAsync(PortalSession session, string caseId, CancellationToken token = default)
        {
            SupportCase supportCase = await ReadVisibleAsync(session, caseId, token).ConfigureAwait(false);
            bool staff = session.Kind == SessionKindEnum.Staff;
            supportCase.Messages = await _Context.Database.SupportMessages.ListByCaseAsync(caseId, staff, token).ConfigureAwait(false);
            supportCase.Attachments = await _Context.Database.SupportAttachments.ListByCaseAsync(caseId, token).ConfigureAwait(false);
            if (!staff) supportCase.Messages = supportCase.Messages.Where(m => !m.Internal).ToList();
            return supportCase;
        }

        /// <summary>
        /// Add a message. A customer reply to a closed case reopens it; a staff reply that is not internal emails the
        /// customer.
        /// </summary>
        /// <param name="session">Session.</param>
        /// <param name="caseId">Case id.</param>
        /// <param name="request">Message.</param>
        /// <param name="actor">Actor.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The message.</returns>
        /// <exception cref="OnboardingException">400 for an empty body, 404 when not visible.</exception>
        public async Task<SupportMessage> AddMessageAsync(PortalSession session, string caseId, SupportMessageRequest request, RequestActor actor, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            SupportCase supportCase = await ReadVisibleAsync(session, caseId, token).ConfigureAwait(false);
            bool staff = session.Kind == SessionKindEnum.Staff;
            string body = InputRules.Required(request.Body, "Body", _MaxBody);
            SupportMessage message = new SupportMessage
            {
                Id = OnboardingIds.New(OnboardingIds.SupportMessage),
                CaseId = caseId,
                Author = session.Email ?? "",
                FromStaff = staff,
                Internal = staff && request.Internal,
                Body = body,
                CreatedUtc = _Context.Now
            };
            await _Context.Database.SupportMessages.CreateAsync(message, token).ConfigureAwait(false);

            if (!message.Internal)
            {
                supportCase.Status = staff ? SupportCaseStatusEnum.WaitingOnCustomer : SupportCaseStatusEnum.WaitingOnSupport;
            }

            supportCase.LastUpdateUtc = _Context.Now;
            await _Context.Database.SupportCases.UpdateAsync(supportCase, token).ConfigureAwait(false);
            await _Context.Audit.WriteAsync(supportCase.AccountId, actor, message.Internal ? "support.note" : "support.message", caseId, token).ConfigureAwait(false);

            if (staff && !message.Internal)
            {
                await _Context.SendEmailAsync(_Context.Templates.SupportReplied(supportCase.UserEmail, supportCase.Id, supportCase.Subject), token).ConfigureAwait(false);
            }
            else if (!staff && !String.IsNullOrWhiteSpace(_Context.Settings.SupportEmail))
            {
                await _Context.SendEmailAsync(_Context.Templates.SupportNotifyStaff(_Context.Settings.SupportEmail!, supportCase.Id, supportCase.Subject, message.Author, body), token).ConfigureAwait(false);
            }

            return message;
        }

        /// <summary>
        /// Attach a file (base64 in JSON, up to the configured size).
        /// </summary>
        /// <param name="session">Session.</param>
        /// <param name="caseId">Case id.</param>
        /// <param name="request">File.</param>
        /// <param name="actor">Actor.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Attachment without data.</returns>
        /// <exception cref="OnboardingException">400 for bad base64, an empty file or one over the limit.</exception>
        public async Task<SupportAttachment> AttachAsync(PortalSession session, string caseId, AttachmentUploadRequest request, RequestActor actor, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            SupportCase supportCase = await ReadVisibleAsync(session, caseId, token).ConfigureAwait(false);
            string fileName = CleanFileName(request.FileName);
            if (String.IsNullOrWhiteSpace(request.DataBase64)) throw OnboardingException.BadRequest("DataBase64 is required.");
            long limit = _Context.Settings.AttachmentMaxBytes;
            if ((long)request.DataBase64.Length * 3 / 4 > limit + 3) throw OnboardingException.BadRequest("Attachments are limited to " + (limit / 1024 / 1024) + " MB.");
            byte[] data;
            try
            {
                data = Convert.FromBase64String(request.DataBase64);
            }
            catch (FormatException)
            {
                throw OnboardingException.BadRequest("DataBase64 is not valid base64.");
            }

            if (data.Length == 0) throw OnboardingException.BadRequest("The file is empty.");
            if (data.Length > limit) throw OnboardingException.BadRequest("Attachments are limited to " + (limit / 1024 / 1024) + " MB.");
            string contentType = String.IsNullOrWhiteSpace(request.ContentType) || request.ContentType.Length > 100 ? "application/octet-stream" : request.ContentType.Trim();

            SupportAttachment attachment = new SupportAttachment
            {
                Id = OnboardingIds.New(OnboardingIds.SupportAttachment),
                CaseId = caseId,
                FileName = fileName,
                ContentType = contentType,
                SizeBytes = data.Length,
                UploadedBy = session.Email,
                CreatedUtc = _Context.Now,
                Data = data
            };
            await _Context.Database.SupportAttachments.CreateAsync(attachment, token).ConfigureAwait(false);
            supportCase.LastUpdateUtc = _Context.Now;
            await _Context.Database.SupportCases.UpdateAsync(supportCase, token).ConfigureAwait(false);
            await _Context.Audit.WriteAsync(supportCase.AccountId, actor, "support.attachment", caseId + " " + fileName + " " + data.Length + " bytes", token).ConfigureAwait(false);
            attachment.Data = null;
            return attachment;
        }

        /// <summary>
        /// Read an attachment with its data.
        /// </summary>
        /// <param name="session">Session.</param>
        /// <param name="caseId">Case id.</param>
        /// <param name="attachmentId">Attachment id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>Attachment.</returns>
        /// <exception cref="OnboardingException">404 when not visible.</exception>
        public async Task<SupportAttachment> ReadAttachmentAsync(PortalSession session, string caseId, string attachmentId, CancellationToken token = default)
        {
            await ReadVisibleAsync(session, caseId, token).ConfigureAwait(false);
            SupportAttachment? attachment = await _Context.Database.SupportAttachments.ReadAsync(caseId, attachmentId, token).ConfigureAwait(false);
            if (attachment == null || attachment.Data == null) throw OnboardingException.NotFound("No such attachment.");
            return attachment;
        }

        /// <summary>
        /// Close a case (the customer or staff).
        /// </summary>
        /// <param name="session">Session.</param>
        /// <param name="caseId">Case id.</param>
        /// <param name="actor">Actor.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The case.</returns>
        /// <exception cref="OnboardingException">404 when not visible.</exception>
        public async Task<SupportCase> CloseAsync(PortalSession session, string caseId, RequestActor actor, CancellationToken token = default)
        {
            SupportCase supportCase = await ReadVisibleAsync(session, caseId, token).ConfigureAwait(false);
            supportCase.Status = SupportCaseStatusEnum.Closed;
            supportCase.LastUpdateUtc = _Context.Now;
            await _Context.Database.SupportCases.UpdateAsync(supportCase, token).ConfigureAwait(false);
            await _Context.Audit.WriteAsync(supportCase.AccountId, actor, "support.close", caseId, token).ConfigureAwait(false);
            return supportCase;
        }

        /// <summary>
        /// Staff: change status or assignment.
        /// </summary>
        /// <param name="session">Staff session.</param>
        /// <param name="caseId">Case id.</param>
        /// <param name="request">Changes.</param>
        /// <param name="actor">Actor.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The case.</returns>
        /// <exception cref="OnboardingException">403 for non-staff, 404 when not found.</exception>
        public async Task<SupportCase> StaffUpdateAsync(PortalSession session, string caseId, StaffCaseUpdateRequest request, RequestActor actor, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            if (session.Kind != SessionKindEnum.Staff) throw OnboardingException.Forbidden("Staff only.");
            SupportCase supportCase = await ReadVisibleAsync(session, caseId, token).ConfigureAwait(false);
            if (request.Status.HasValue) supportCase.Status = request.Status.Value;
            if (request.AssignedTo != null) supportCase.AssignedTo = request.AssignedTo.Trim().Length == 0 ? null : InputRules.Optional(request.AssignedTo, "AssignedTo", 200);
            supportCase.LastUpdateUtc = _Context.Now;
            await _Context.Database.SupportCases.UpdateAsync(supportCase, token).ConfigureAwait(false);
            await _Context.Audit.WriteAsync(supportCase.AccountId, actor, "support.update", caseId + " " + supportCase.Status + " " + (supportCase.AssignedTo ?? "unassigned"), token).ConfigureAwait(false);
            return supportCase;
        }

        #endregion

        #region Private-Methods

        private async Task<SupportCase> ReadVisibleAsync(PortalSession session, string caseId, CancellationToken token)
        {
            ArgumentNullException.ThrowIfNull(session);
            SupportCase? supportCase = await _Context.Database.SupportCases.ReadAsync(caseId, token).ConfigureAwait(false);
            if (supportCase == null || !CanSee(session, supportCase)) throw OnboardingException.NotFound("No such support case.");
            return supportCase;
        }

        private static bool CanSee(PortalSession session, SupportCase supportCase)
        {
            if (session.Kind == SessionKindEnum.Staff) return true;
            if (supportCase.TenantId == null || !String.Equals(supportCase.TenantId, session.TenantId, StringComparison.Ordinal)) return false;
            return session.IsTenantAdmin || String.Equals(supportCase.UserId, session.UserId, StringComparison.Ordinal);
        }

        private static string CleanFileName(string? name)
        {
            string value = Path.GetFileName((name ?? "").Replace('\\', '/'));
            char[] invalid = Path.GetInvalidFileNameChars();
            value = new string(value.Where(c => !invalid.Contains(c) && !Char.IsControl(c) && c != '"').ToArray()).Trim();
            if (value.Length == 0) value = "attachment";
            if (value.Length > 200) value = value.Substring(value.Length - 200);
            return value;
        }

        private async Task<string?> CollectDiagnosticsAsync(PortalSession session, CancellationToken token)
        {
            IAdmiralGateway gateway = _Context.GatewayFor(session);
            SupportDiagnostics diagnostics = new SupportDiagnostics { CollectedUtc = _Context.Now };
            string? userToken = _Sessions.AdmiralToken(session);
            try
            {
                diagnostics.AdmiralVersion = await gateway.GetVersionAsync(token).ConfigureAwait(false);
                if (session.TenantId != null) diagnostics.Usage = await gateway.GetUsageAsync(session.TenantId, userToken, token).ConfigureAwait(false);
                if (userToken != null) diagnostics.RecentFailedMissionIds = await gateway.ListRecentFailedMissionIdsAsync(userToken, 10, token).ConfigureAwait(false);
            }
            catch (AdmiralGatewayException e)
            {
                _Context.Logging.Debug(_Header + "diagnostics incomplete: " + e.Message);
            }

            return OnboardingJson.Serialize(diagnostics);
        }

        #endregion
    }
}
