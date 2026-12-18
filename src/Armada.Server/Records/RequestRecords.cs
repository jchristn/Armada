namespace Armada.Server.Records
{
    using System;
    using System.Net;
    using System.Threading.Tasks;
    using Armada.Core.Authorization;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Server.Routes;
    using SyslogLogging;
    using WatsonWebserver.Core;
    using ArmadaConstants = Armada.Core.Constants;

    /// <summary>
    /// What the Admiral records around every REST request, as middleware: whose work it is, its idempotency key, and the act
    /// of a person it stands for. Commands of the WebSocket run through the same routes and so through this.
    /// </summary>
    internal sealed class RequestRecords
    {
        #region Private-Members

        private const string _Header = "[RequestRecords] ";
        private readonly IdempotencyService _Idempotency;
        private readonly AttentionService _Attention;
        private readonly Func<HttpContextBase, AuthContext?> _CallerOf;
        private readonly Func<HttpContextBase, string?> _TemplateOf;
        private readonly Func<object, string> _Serialize;
        private readonly LoggingModule _Logging;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="idempotency">Idempotency keys.</param>
        /// <param name="attention">Attention ledger.</param>
        /// <param name="callerOf">The caller the central authorization check found, or null.</param>
        /// <param name="templateOf">The template of the route that takes a request, or null.</param>
        /// <param name="serialize">Serializes an answer as the routes do.</param>
        /// <param name="logging">Logging.</param>
        internal RequestRecords(IdempotencyService idempotency, AttentionService attention, Func<HttpContextBase, AuthContext?> callerOf, Func<HttpContextBase, string?> templateOf, Func<object, string> serialize, LoggingModule logging)
        {
            _Idempotency = idempotency ?? throw new ArgumentNullException(nameof(idempotency));
            _Attention = attention ?? throw new ArgumentNullException(nameof(attention));
            _CallerOf = callerOf ?? throw new ArgumentNullException(nameof(callerOf));
            _TemplateOf = templateOf ?? throw new ArgumentNullException(nameof(templateOf));
            _Serialize = serialize ?? throw new ArgumentNullException(nameof(serialize));
            _Logging = logging ?? throw new ArgumentNullException(nameof(logging));
        }

        #endregion

        #region Internal-Methods

        /// <summary>
        /// Rows written while a request runs are attributed to its caller.
        /// </summary>
        internal async Task AttributeAsync(HttpContextBase ctx, Func<Task> next)
        {
            AuthContext? caller = _CallerOf(ctx);
            using (WorkContext.Push(caller == null || !caller.IsAuthenticated ? null : WorkAttribution.Of(caller)))
            {
                await next().ConfigureAwait(false);
            }
        }

        /// <summary>
        /// A request that presents an idempotency key on a route that takes one runs once.
        /// </summary>
        internal async Task RunOnceAsync(HttpContextBase ctx, Func<Task> next)
        {
            string? key = ctx.Request.Headers.Get(ArmadaConstants.IdempotencyKeyHeader);
            AuthContext? caller = key == null ? null : _CallerOf(ctx);
            string? template = caller == null || !caller.IsAuthenticated ? null : _TemplateOf(ctx);
            IdempotencyDeclaration? declaration = template == null ? null : IdempotencyRegistry.FindRoute(ctx.Request.Method.ToString().ToUpperInvariant(), template);
            if (declaration == null || !declaration.TakesKey)
            {
                await next().ConfigureAwait(false);
                return;
            }

            if (!IdempotencyService.IsValidKey(key))
                throw new WebserverException(ApiResultEnum.BadRequest, ArmadaConstants.IdempotencyKeyHeader + " must be 1 to " + IdempotencyService.MaxKeyLength + " printable ASCII characters.");

            string operation = ctx.Request.Method.ToString().ToUpperInvariant() + " " + ctx.Request.Url.RawWithQuery;
            IdempotencyClaim claim = await _Idempotency.ClaimAsync(caller!, key!, operation, ctx.Request.DataAsString, ctx.Token).ConfigureAwait(false);
            bool credential = declaration.Mode == IdempotencyModeEnum.CredentialAnswer;
            switch (claim.Outcome)
            {
                case IdempotencyOutcomeEnum.Run:
                    await RunAndKeepAsync(ctx, next, claim.Record, credential).ConfigureAwait(false);
                    return;
                case IdempotencyOutcomeEnum.Replay:
                    // Not the status of the first answer: this body is not that answer.
                    ctx.Response.StatusCode = claim.Record.Answer == null ? IdempotencyService.NoticeStatusCode : claim.Record.StatusCode ?? 200;
                    ctx.Response.ContentType = "application/json";
                    ctx.Response.Headers[ArmadaConstants.IdempotencyReplayedHeader] = "true";
                    await ctx.Response.Send(claim.Record.Answer ?? _Serialize(IdempotencyService.NoticeOf(claim.Record, credential)), ctx.Token).ConfigureAwait(false);
                    return;
                default:
                    WebserverException refused = new WebserverException(ApiResultEnum.Conflict, IdempotencyService.RefusalOf(claim));
                    if (claim.Outcome == IdempotencyOutcomeEnum.Conflict) refused.Data = new IdempotencyErrorDetail { Operation = claim.Record.Operation };
                    if (claim.Outcome == IdempotencyOutcomeEnum.InProgress) ctx.Response.Headers["Retry-After"] = "2";
                    throw refused;
            }
        }

        /// <summary>
        /// An act of a person is written to the attention ledger once it has succeeded, which is just after its answer is sent.
        /// </summary>
        internal async Task AttendAsync(HttpContextBase ctx, Func<Task> next)
        {
            AuthContext? caller = ctx.Request.Method == WatsonWebserver.Core.HttpMethod.GET ? null : _CallerOf(ctx);
            string? template = caller == null || !AttentionService.IsPerson(caller) ? null : _TemplateOf(ctx);
            AttentionRule? rule = template == null ? null : AttentionRules.FindRoute(ctx.Request.Method.ToString().ToUpperInvariant(), template);
            if (rule == null)
            {
                await next().ConfigureAwait(false);
                return;
            }

            AttentionSignals signals = AttentionSignals.Read(name => QueryValue(ctx, name), ctx.Request.Headers.Get("User-Agent"));
            AttentionEvent? attention = await _Attention.BeginAsync(caller!, rule, rule.ItemOf(ctx.Request.Url.RawWithoutQuery), signals, ctx.Token).ConfigureAwait(false);
            await next().ConfigureAwait(false);
            if (Succeeded(ctx)) await _Attention.CommitAsync(attention).ConfigureAwait(false);
        }

        #endregion

        #region Private-Methods

        private async Task RunAndKeepAsync(HttpContextBase ctx, Func<Task> next, IdempotencyRecord record, bool credential)
        {
            bool finished = false;
            bool safe = !credential;
            try
            {
                using (IdempotentCall.Begin(out IdempotentCall call))
                {
                    await next().ConfigureAwait(false);
                    safe |= call.AnswerCarriesNoCredential;
                }

                finished = Succeeded(ctx);
            }
            finally
            {
                if (!finished) await _Idempotency.ReleaseAsync(record).ConfigureAwait(false);
            }

            if (!finished) return;
            try
            {
                await _Idempotency.CompleteAsync(record, ctx.Response.StatusCode, ctx.Response.DataAsString, safe).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                // The answer is sent. The key stays held, so a repeat is told that it is running and is never run twice.
                _Logging.Warn(_Header + "the answer of " + record.Operation + " was not kept for a repeat: " + ex.Message);
            }
        }

        private static bool Succeeded(HttpContextBase ctx)
        {
            return ctx.Response.StatusCode >= 200 && ctx.Response.StatusCode < 300;
        }

        internal static string? QueryValue(HttpContextBase ctx, string name)
        {
            string? query = ctx.Request.Url.RawWithQuery;
            int start = query == null ? -1 : query.IndexOf('?', StringComparison.Ordinal);
            if (start < 0) return null;
            foreach (string pair in query!.Substring(start + 1).Split('&'))
            {
                int equals = pair.IndexOf('=', StringComparison.Ordinal);
                if (equals > 0 && String.Equals(pair.Substring(0, equals), name, StringComparison.OrdinalIgnoreCase)) return WebUtility.UrlDecode(pair.Substring(equals + 1));
            }

            return null;
        }

        #endregion
    }
}
