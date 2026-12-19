namespace Armada.Core.Services.Chat.Teams
{
    /// <summary>
    /// What the check of a call found.
    /// </summary>
    internal sealed class TeamsCallResult
    {
        /// <summary>
        /// 200 when the call is from Microsoft for this bot and tenant, else the status to answer.
        /// </summary>
        internal int Status { get; }

        /// <summary>
        /// The activity of a call that passed, else null.
        /// </summary>
        internal TeamsActivity? Activity { get; }

        internal TeamsCallResult(int status, TeamsActivity? activity = null)
        {
            Status = status;
            Activity = activity;
        }
    }
}
