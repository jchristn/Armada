namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Security.Cryptography;
    using System.Text;
    using System.Text.Json;
    using System.Text.Json.Nodes;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services.Secrets;

    /// <summary>
    /// Makes a repeated call do nothing twice. A caller names its call with a key; the first use runs and its answer is kept,
    /// a repeat of the same request gets that answer, and the same key with another request is refused. REST and MCP share it.
    /// </summary>
    public sealed class IdempotencyService
    {
        #region Public-Members

        /// <summary>
        /// Most characters of a key.
        /// </summary>
        public const int MaxKeyLength = 128;

        /// <summary>
        /// REST status of a repeat whose first answer is not kept (208 Already Reported, with <see cref="IdempotentReplayNotice"/>).
        /// </summary>
        public const int NoticeStatusCode = 208;

        /// <summary>
        /// Most characters of an answer that is kept. A longer one is repeated as its identifier alone.
        /// </summary>
        public const int MaxAnswerLength = 262144;

        /// <summary>
        /// How long a key is remembered.
        /// </summary>
        public static readonly TimeSpan Lifetime = TimeSpan.FromHours(24);

        #endregion

        #region Private-Members

        private static readonly TimeSpan _Poll = TimeSpan.FromMilliseconds(100);
        private readonly DatabaseDriver _Database;
        private readonly Func<DateTime> _Clock;
        private readonly TimeSpan _Wait;
        private readonly string _Process = Guid.NewGuid().ToString("N");

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database.</param>
        /// <param name="clock">Clock, or null for the system's.</param>
        /// <param name="wait">How long a repeat waits for a first call that is still running, or null for 10 seconds.</param>
        /// <exception cref="ArgumentNullException"><paramref name="database"/> is null.</exception>
        public IdempotencyService(DatabaseDriver database, Func<DateTime>? clock = null, TimeSpan? wait = null)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Clock = clock ?? (() => DateTime.UtcNow);
            _Wait = wait ?? TimeSpan.FromSeconds(10);
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Whether a key has a length and characters that are taken: 1 to 128 printable ASCII characters.
        /// </summary>
        /// <param name="key">Key.</param>
        /// <returns>True when it may be used.</returns>
        public static bool IsValidKey(string? key)
        {
            return !String.IsNullOrWhiteSpace(key) && key.Length <= MaxKeyLength && key.All(c => c >= ' ' && c <= '~');
        }

        /// <summary>
        /// Who a key belongs to.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <returns>The employee, or the person.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="caller"/> is null.</exception>
        public static string CallerOf(AuthContext caller)
        {
            ArgumentNullException.ThrowIfNull(caller);
            string tenant = caller.TenantId ?? String.Empty;
            return String.IsNullOrEmpty(caller.EmployeeId) ? tenant + "/" + caller.UserId : tenant + "/" + caller.EmployeeId;
        }

        /// <summary>
        /// Hash of a request. Two requests that differ only in the order or the spacing of their JSON have the same hash.
        /// </summary>
        /// <param name="operation">Operation: a method with its path and query, or a tool.</param>
        /// <param name="body">Body or arguments, or null.</param>
        /// <returns>SHA-256 in lower case hexadecimal.</returns>
        public static string HashOf(string operation, string? body)
        {
            string canonical = body ?? String.Empty;
            try
            {
                JsonNode? node = String.IsNullOrWhiteSpace(body) ? null : JsonNode.Parse(body);
                canonical = Sorted(node)?.ToJsonString() ?? String.Empty;
            }
            catch (Exception ex) when (ex is JsonException || ex is ArgumentException)
            {
                // Not JSON, or an object that names a member twice: the text itself is the request.
            }

            return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(operation + "\n" + canonical))).ToLowerInvariant();
        }

        /// <summary>
        /// Present a key. When the first call with it is still running, this waits for it to end.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="key">Key.</param>
        /// <param name="operation">Operation: a method with its path and query, or a tool.</param>
        /// <param name="body">Body or arguments, or null.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>What to do. After Run, call <see cref="CompleteAsync"/> or <see cref="ReleaseAsync"/>.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="caller"/> or <paramref name="operation"/> is null or empty.</exception>
        /// <exception cref="ArgumentException">The key is not one that is taken.</exception>
        public async Task<IdempotencyClaim> ClaimAsync(AuthContext caller, string key, string operation, string? body, CancellationToken token = default)
        {
            if (String.IsNullOrEmpty(operation)) throw new ArgumentNullException(nameof(operation));
            if (!IsValidKey(key)) throw new ArgumentException("An idempotency key is 1 to " + MaxKeyLength + " printable ASCII characters.", nameof(key));
            string owner = CallerOf(caller);
            string hash = HashOf(operation, body);
            long started = Environment.TickCount64;
            while (true)
            {
                DateTime now = _Clock();
                IdempotencyRecord mine = new IdempotencyRecord
                {
                    TenantId = caller.TenantId,
                    Caller = owner,
                    Key = key,
                    Operation = operation.Length > 512 ? operation.Substring(0, 512) : operation,
                    RequestHash = hash,
                    ClaimedBy = _Process,
                    CreatedUtc = now,
                    ExpiresUtc = now.Add(Lifetime)
                };

                IdempotencyRecord stored = await _Database.IdempotencyKeys.ClaimAsync(mine, now, token).ConfigureAwait(false);
                if (ReferenceEquals(stored, mine)) return new IdempotencyClaim(IdempotencyOutcomeEnum.Run, mine);
                if (!String.Equals(stored.RequestHash, hash, StringComparison.Ordinal)) return new IdempotencyClaim(IdempotencyOutcomeEnum.Conflict, stored);
                if (stored.CompletedUtc.HasValue) return new IdempotencyClaim(IdempotencyOutcomeEnum.Replay, stored);
                if (!String.Equals(stored.ClaimedBy, _Process, StringComparison.Ordinal)) return new IdempotencyClaim(IdempotencyOutcomeEnum.OutcomeUnknown, stored);

                IdempotencyRecord? first = stored;
                while (first != null && !first.CompletedUtc.HasValue)
                {
                    if (Environment.TickCount64 - started >= _Wait.TotalMilliseconds) return new IdempotencyClaim(IdempotencyOutcomeEnum.InProgress, first);
                    await Task.Delay(_Poll, token).ConfigureAwait(false);
                    first = await _Database.IdempotencyKeys.ReadAsync(owner, key, token).ConfigureAwait(false);
                }

                // Ended: the next claim reads its answer, or takes the key when the first call did nothing.
            }
        }

        /// <summary>
        /// Keep the answer of a call that did its work.
        /// </summary>
        /// <param name="record">Record of the claim.</param>
        /// <param name="statusCode">Status code of the answer, or null.</param>
        /// <param name="answer">The answer.</param>
        /// <param name="mayStore">False when the answer carries a credential: only its identifier is kept.</param>
        /// <exception cref="ArgumentNullException"><paramref name="record"/> is null.</exception>
        public async Task CompleteAsync(IdempotencyRecord record, int? statusCode, string? answer, bool mayStore)
        {
            ArgumentNullException.ThrowIfNull(record);
            record.StatusCode = statusCode;
            record.SubjectId = RecordIdReader.FromAnswer(answer);
            record.Answer = mayStore && (answer?.Length ?? 0) <= MaxAnswerLength ? WithoutSecrets(answer ?? String.Empty) : null;
            record.CompletedUtc = _Clock();
            // The work is done, so this is stored even when the caller has gone.
            await _Database.IdempotencyKeys.CompleteAsync(record, CancellationToken.None).ConfigureAwait(false);
        }

        /// <summary>
        /// Free the key of a call that was refused or failed, so that the caller may send it again.
        /// </summary>
        /// <param name="record">Record of the claim.</param>
        /// <exception cref="ArgumentNullException"><paramref name="record"/> is null.</exception>
        public async Task ReleaseAsync(IdempotencyRecord record)
        {
            ArgumentNullException.ThrowIfNull(record);
            await _Database.IdempotencyKeys.ReleaseAsync(record, CancellationToken.None).ConfigureAwait(false);
        }

        /// <summary>
        /// Answer to a repeat whose first answer was not kept.
        /// </summary>
        /// <param name="record">Record of the first call.</param>
        /// <param name="credential">Whether the answer was left out because it carried a credential.</param>
        /// <returns>The notice.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="record"/> is null.</exception>
        public static IdempotentReplayNotice NoticeOf(IdempotencyRecord record, bool credential)
        {
            ArgumentNullException.ThrowIfNull(record);
            IdempotentReplayNotice notice = new IdempotentReplayNotice { Id = record.SubjectId };
            if (credential) return notice;
            notice.ValueShownOnce = false;
            notice.Message = "The first call with this idempotency key already did this. Its answer was too large to keep. Read the record instead.";
            return notice;
        }

        /// <summary>
        /// What to tell a caller whose call is neither run nor replayed.
        /// </summary>
        /// <param name="claim">The claim.</param>
        /// <returns>The sentence.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="claim"/> is null.</exception>
        public static string RefusalOf(IdempotencyClaim claim)
        {
            ArgumentNullException.ThrowIfNull(claim);
            switch (claim.Outcome)
            {
                case IdempotencyOutcomeEnum.Conflict: return "The idempotency key was already used with a different request. Send a new key.";
                case IdempotencyOutcomeEnum.InProgress: return "The first call with this idempotency key is still running. Repeat the call shortly.";
                case IdempotencyOutcomeEnum.OutcomeUnknown: return "The Admiral stopped during the first call with this idempotency key, so it is not known whether it took effect. Look for what it would have made before you send a new key.";
                default: throw new ArgumentException("The claim is not refused.", nameof(claim));
            }
        }

        /// <summary>
        /// Forget the keys that have expired.
        /// </summary>
        /// <param name="token">Cancellation token.</param>
        /// <returns>How many.</returns>
        public async Task<int> PruneAsync(CancellationToken token = default)
        {
            return await _Database.IdempotencyKeys.DeleteExpiredAsync(_Clock(), token).ConfigureAwait(false);
        }

        #endregion

        #region Private-Methods

        // An answer repeats what the caller sent, and what is stored never holds a value that was handed to a run. An answer
        // without one is kept as it was written.
        private static string WithoutSecrets(string answer)
        {
            string clean = SecretJsonRedactor.Redact(answer);
            try
            {
                return JsonNode.Parse(answer)?.ToJsonString() == clean ? answer : clean;
            }
            catch (JsonException)
            {
                return clean;
            }
        }

        private static JsonNode? Sorted(JsonNode? node)
        {
            if (node is JsonObject members)
            {
                JsonObject sorted = new JsonObject();
                foreach (KeyValuePair<string, JsonNode?> member in members.OrderBy(m => m.Key, StringComparer.Ordinal)) sorted[member.Key] = Sorted(member.Value);
                return sorted;
            }

            if (node is JsonArray items)
            {
                JsonArray copy = new JsonArray();
                foreach (JsonNode? item in items) copy.Add(Sorted(item));
                return copy;
            }

            return node?.DeepClone();
        }

        #endregion
    }
}
