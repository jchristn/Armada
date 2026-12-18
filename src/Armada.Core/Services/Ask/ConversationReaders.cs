namespace Armada.Core.Services.Ask
{
    using System.Collections.Generic;

    /// <summary>
    /// The people beside its starter who hear about a shared conversation. Immutable.
    /// </summary>
    internal sealed class ConversationReaders
    {
        internal string? EmployeeId { get; }

        internal List<string> UserIds { get; }

        internal ConversationReaders(string? employeeId, List<string> userIds)
        {
            EmployeeId = employeeId;
            UserIds = userIds;
        }
    }
}
