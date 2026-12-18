namespace Armada.Core.Services.Authority
{
    using System.Collections.Generic;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// What one call of a tool needs from an employee.
    /// </summary>
    internal sealed class AuthorityNeeds
    {
        // Every demand must be covered. None means that no authority kind covers the call.
        internal List<AuthorityDemand> Demands { get; } = new List<AuthorityDemand>();

        internal AuthorityTargetEnum Target { get; set; } = AuthorityTargetEnum.None;
    }
}
