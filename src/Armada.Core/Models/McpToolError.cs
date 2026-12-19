namespace Armada.Core.Models
{
    using System;
    using System.Collections.Generic;
    using System.Text.Json.Serialization;
    using Armada.Core.ApiSurface;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Services;

    /// <summary>
    /// The error object an MCP tool returns. <see cref="ErrorCode"/> is the machine-readable category; <see cref="Error"/>
    /// is the English message for people and models. <see cref="Code"/> and <see cref="StatusCode"/> carry the
    /// feature-specific detail some tools already returned (for example vessel import codes).
    /// </summary>
    public class McpToolError
    {
        #region Public-Members

        /// <summary>
        /// English message.
        /// </summary>
        public string Error
        {
            get { return _Error; }
            set { _Error = value ?? String.Empty; }
        }

        /// <summary>
        /// Machine-readable category.
        /// </summary>
        public McpToolErrorCodeEnum ErrorCode { get; set; } = McpToolErrorCodeEnum.Failed;

        /// <summary>
        /// Feature-specific detail code (for example a <see cref="VesselImportCodes"/> value), or null.
        /// </summary>
        public string? Code { get; set; } = null;

        /// <summary>
        /// HTTP-equivalent status some tools reported before <see cref="ErrorCode"/> existed, or null.
        /// </summary>
        public int? StatusCode { get; set; } = null;

        /// <summary>
        /// What a removed name was replaced by, set only with <see cref="Code"/> "Removed". Left out of the JSON otherwise.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public RemovedNotice? Data { get; set; } = null;

        /// <summary>
        /// The freeze that holds the work, set only with <see cref="Code"/> "Frozen". Left out of the JSON otherwise.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? FreezeId { get; set; } = null;

        /// <summary>
        /// The guard that refused the act, set only with <see cref="Code"/> "GuardTripped". Left out of the JSON otherwise.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public GuardEnum? Guard { get; set; } = null;

        /// <summary>
        /// The limit of the guard. Left out of the JSON without a guard.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public long? Limit { get; set; } = null;

        /// <summary>
        /// How much of the limit is used. Left out of the JSON without a guard.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public long? Used { get; set; } = null;

        /// <summary>
        /// The release condition that does not hold, set only with <see cref="Code"/> "ReleaseBlocked". Left out of the JSON otherwise.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public ReleaseConditionEnum? Condition { get; set; } = null;

        /// <summary>
        /// Why the authority rules refused the call, what is missing and who can approve it. Left out of the JSON otherwise.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public AuthorityErrorDetail? Authority { get; set; } = null;

        #endregion

        #region Private-Members

        private string _Error = String.Empty;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        public McpToolError()
        {
        }

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="errorCode">Category.</param>
        /// <param name="error">English message.</param>
        /// <param name="code">Feature-specific detail code, or null.</param>
        public McpToolError(McpToolErrorCodeEnum errorCode, string error, string? code = null)
        {
            ErrorCode = errorCode;
            Error = error;
            Code = code;
        }

        /// <summary>
        /// The referenced entity does not exist or is not visible to the caller.
        /// </summary>
        /// <param name="error">English message.</param>
        /// <param name="code">Feature-specific detail code, or null.</param>
        /// <returns>Error.</returns>
        public static McpToolError NotFound(string error, string? code = null)
        {
            return new McpToolError(McpToolErrorCodeEnum.NotFound, error, code);
        }

        /// <summary>
        /// An argument is missing, malformed, or out of range.
        /// </summary>
        /// <param name="error">English message.</param>
        /// <param name="code">Feature-specific detail code, or null.</param>
        /// <returns>Error.</returns>
        public static McpToolError InvalidArgument(string error, string? code = null)
        {
            return new McpToolError(McpToolErrorCodeEnum.InvalidArgument, error, code);
        }

        /// <summary>
        /// The call uses a name that a release removed. The message and <see cref="Data"/> name the replacement.
        /// </summary>
        /// <param name="notice">Removal notice.</param>
        /// <returns>Error.</returns>
        /// <exception cref="ArgumentNullException">notice is null.</exception>
        public static McpToolError Removed(RemovedNotice notice)
        {
            if (notice == null) throw new ArgumentNullException(nameof(notice));
            return new McpToolError(McpToolErrorCodeEnum.InvalidArgument, notice.ToMessage(), RemovedNotice.RemovedCode) { Data = notice };
        }

        /// <summary>
        /// The entity's state does not allow the operation, or it already exists. For a value that must be unique and
        /// is taken, pass <see cref="DuplicateEntityException.ErrorCode"/> as the code (or use
        /// <see cref="FromException(Exception, string?)"/> with the <see cref="DuplicateEntityException"/>).
        /// </summary>
        /// <param name="error">English message.</param>
        /// <param name="code">Feature-specific detail code, or null.</param>
        /// <returns>Error.</returns>
        public static McpToolError Conflict(string error, string? code = null)
        {
            return new McpToolError(McpToolErrorCodeEnum.Conflict, error, code);
        }

        /// <summary>
        /// The caller lacks the permission the operation needs.
        /// </summary>
        /// <param name="error">English message.</param>
        /// <param name="code">Feature-specific detail code, or null.</param>
        /// <returns>Error.</returns>
        public static McpToolError Forbidden(string error, string? code = null)
        {
            return new McpToolError(McpToolErrorCodeEnum.Forbidden, error, code);
        }

        /// <summary>
        /// A service the operation needs is not configured or not available.
        /// </summary>
        /// <param name="error">English message.</param>
        /// <param name="code">Feature-specific detail code, or null.</param>
        /// <returns>Error.</returns>
        public static McpToolError Unavailable(string error, string? code = null)
        {
            return new McpToolError(McpToolErrorCodeEnum.Unavailable, error, code);
        }

        /// <summary>
        /// The operation failed for another reason.
        /// </summary>
        /// <param name="error">English message.</param>
        /// <param name="code">Feature-specific detail code, or null.</param>
        /// <returns>Error.</returns>
        public static McpToolError Failed(string error, string? code = null)
        {
            return new McpToolError(McpToolErrorCodeEnum.Failed, error, code);
        }

        /// <summary>
        /// Map an exception to an error by its type (never by its message): <see cref="KeyNotFoundException"/> is
        /// NotFound, <see cref="ArgumentException"/> InvalidArgument, <see cref="InvalidOperationException"/> Conflict,
        /// <see cref="UnauthorizedAccessException"/> Forbidden, <see cref="NotSupportedException"/> Unavailable, and
        /// anything else Failed. A <see cref="DuplicateEntityException"/>, or a provider unique-constraint violation
        /// (translated by <see cref="UniqueConstraintViolation"/> so its text is never returned), is Conflict with
        /// <see cref="Code"/> <see cref="DuplicateEntityException.ErrorCode"/> unless a code is given. A
        /// <see cref="VesselCheckoutUnavailableException"/> is Unavailable with <see cref="Code"/>
        /// "VesselCheckoutUnavailable.&lt;reason&gt;" (for example VesselCheckoutUnavailable.NoHarborCheckout) and the message
        /// that says what to set. A <see cref="HostedModeRefusedException"/> is Conflict with Code HostedModeRefused, and an
        /// <see cref="OutboundUrlRefusedException"/> InvalidArgument with Code OutboundUrlRefused. A
        /// <see cref="PagingException"/> is InvalidArgument with its own Code. A <see cref="FrozenException"/>, a
        /// <see cref="GuardTrippedException"/> and a <see cref="PersonOnlyException"/> carry their code and what it is about, and so
        /// does a refused trigger write (Forbidden for 403, InvalidArgument for 400).
        /// </summary>
        /// <param name="ex">Exception.</param>
        /// <param name="code">Feature-specific detail code, or null.</param>
        /// <returns>Error.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="ex"/> is null.</exception>
        public static McpToolError FromException(Exception ex, string? code = null)
        {
            if (ex == null) throw new ArgumentNullException(nameof(ex));
            DuplicateEntityException? duplicate = UniqueConstraintViolation.Translate(ex);
            if (duplicate != null) return new McpToolError(McpToolErrorCodeEnum.Conflict, duplicate.Message, code ?? DuplicateEntityException.ErrorCode);
            if (ex is VesselCheckoutUnavailableException checkout)
                return new McpToolError(McpToolErrorCodeEnum.Unavailable, checkout.Message, code ?? (VesselCheckoutUnavailableException.ErrorCode + "." + checkout.Code));
            if (ex is CollectionLimitExceededException limit)
                return new McpToolError(McpToolErrorCodeEnum.InvalidArgument, limit.Message, code ?? CollectionLimitExceededException.ErrorCode);
            if (ex is PagingException paging)
                return new McpToolError(McpToolErrorCodeEnum.InvalidArgument, paging.Message, code ?? paging.Code);
            if (ex is HostedModeRefusedException hosted)
                return new McpToolError(McpToolErrorCodeEnum.Conflict, hosted.Message, code ?? HostedModeRefusedException.ErrorCode);
            if (ex is OutboundUrlRefusedException outbound)
                return new McpToolError(McpToolErrorCodeEnum.InvalidArgument, outbound.Message, code ?? OutboundUrlRefusedException.ErrorCode);
            if (ex is StorageLimitExceededException storage)
                return new McpToolError(McpToolErrorCodeEnum.Conflict, storage.Message, code ?? StorageLimitExceededException.ErrorCode);
            if (ex is SecretContentRefusedException secret)
                return new McpToolError(McpToolErrorCodeEnum.InvalidArgument, secret.Message, code ?? SecretContentRefusedException.ErrorCode);
            if (ex is NoEmployeeForDutyException nobody)
                return new McpToolError(McpToolErrorCodeEnum.InvalidArgument, nobody.Message, code ?? NoEmployeeForDutyException.ErrorCode);
            if (ex is StandingOrderRefusedException refused)
                return new McpToolError(refused.IsConflict ? McpToolErrorCodeEnum.Conflict : McpToolErrorCodeEnum.InvalidArgument, refused.Message, code ?? refused.Code);
            if (ex is Armada.Core.Services.Triggers.TriggerRefusedException trigger)
            {
                McpToolErrorCodeEnum kind = trigger.StatusCode == 403 ? McpToolErrorCodeEnum.Forbidden : trigger.StatusCode == 400 ? McpToolErrorCodeEnum.InvalidArgument : McpToolErrorCodeEnum.Conflict;
                return new McpToolError(kind, trigger.Message, code ?? trigger.Code) { StatusCode = trigger.StatusCode };
            }

            McpToolErrorCodeEnum category = McpToolErrorCodeEnum.Failed;
            if (ex is KeyNotFoundException) category = McpToolErrorCodeEnum.NotFound;
            else if (ex is ArgumentException) category = McpToolErrorCodeEnum.InvalidArgument;
            else if (ex is UnauthorizedAccessException) category = McpToolErrorCodeEnum.Forbidden;
            else if (ex is NotSupportedException) category = McpToolErrorCodeEnum.Unavailable;
            else if (ex is InvalidOperationException) category = McpToolErrorCodeEnum.Conflict;
            HoldErrorDetail? hold = HoldErrorDetail.For(ex);
            return new McpToolError(category, UserFacingExceptionMessage.For(ex), code ?? hold?.Code) { FreezeId = hold?.FreezeId, Guard = hold?.Guard, Limit = hold?.Limit, Used = hold?.Used };
        }

        #endregion
    }
}
