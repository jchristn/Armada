namespace Armada.Core.Models
{
    using Armada.Core.Enums;

    /// <summary>
    /// How many runtime logins have one status, for the summary route. Not thread safe.
    /// </summary>
    public class RuntimeLoginStatusCount
    {
        /// <summary>
        /// Login status.
        /// </summary>
        public RuntimeLoginStatusEnum Status { get; set; } = RuntimeLoginStatusEnum.Unverified;

        /// <summary>
        /// Logins with this status, active or not.
        /// </summary>
        public int Count { get; set; } = 0;
    }
}
