namespace Armada.Core.Models
{
    using System.Text.Json.Serialization;
    using Armada.Core.Enums;
    using Armada.Core.Services;
    using Armada.Core.Services.Releases;

    /// <summary>
    /// Data of a refusal by a freeze, a guard, the rule that only a person may act, a remote employee that takes no work, or a release condition that does not hold.
    /// </summary>
    public class HoldErrorDetail
    {
        /// <summary>
        /// Frozen, GuardTripped, PersonOnly, RemoteUnavailable, ReleaseBlocked or another code of a refusal.
        /// </summary>
        public string Code { get; set; } = FrozenException.ErrorCode;

        /// <summary>
        /// The freeze, with Frozen.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? FreezeId { get; set; } = null;

        /// <summary>
        /// The guard, with GuardTripped.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public GuardEnum? Guard { get; set; } = null;

        /// <summary>
        /// The limit in force, with GuardTripped.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public long? Limit { get; set; } = null;

        /// <summary>
        /// How much is used, with GuardTripped.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public long? Used { get; set; } = null;

        /// <summary>
        /// The condition that does not hold, with ReleaseBlocked.
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public ReleaseConditionEnum? Condition { get; set; } = null;

        /// <summary>
        /// The detail of an exception, or null when it is none of the three refusals.
        /// </summary>
        /// <param name="ex">Exception.</param>
        /// <returns>The detail, or null.</returns>
        public static HoldErrorDetail? For(System.Exception? ex)
        {
            if (ex is FrozenException frozen) return new HoldErrorDetail { FreezeId = frozen.Hold.FreezeId };
            if (ex is OrganizationRefusedException refused) return new HoldErrorDetail { Code = refused.Code, Condition = (ex as ReleaseBlockedException)?.Condition };
            if (ex is GuardTrippedException guard) return new HoldErrorDetail { Code = GuardTrippedException.ErrorCode, Guard = guard.Guard, Limit = guard.Limit, Used = guard.Used };
            if (ex is StandingOrderRefusedException order) return new HoldErrorDetail { Code = order.Code };
            return ex is PersonOnlyException person ? new HoldErrorDetail { Code = person.Code } : null;
        }
    }
}
