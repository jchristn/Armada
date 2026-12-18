namespace Armada.Core.Services.Authority
{
    using System.Collections.Generic;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// What an employee's items say about everything one call needs.
    /// </summary>
    internal sealed class AuthorityCoverage
    {
        internal AuthorityCoverageEnum State { get; set; } = AuthorityCoverageEnum.NoKind;

        // The items that cover the call, when every demand is covered.
        internal List<string> ItemIds { get; } = new List<string>();

        // The first demand that nothing covers.
        internal AuthorityDemand? Missing { get; set; } = null;
    }
}
