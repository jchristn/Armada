namespace Test.Shared.Infrastructure
{
    using System;
    using System.Collections.Generic;
    using Armada.Core.Authorization;
    using Armada.Core.Enums;

    /// <summary>
    /// Every combination of the facts the authority decision table reads.
    /// </summary>
    public static class AuthorityFactsWalk
    {
        private const int _Flags = 12;

        /// <summary>
        /// The combinations.
        /// </summary>
        /// <returns>Facts, one instance for each.</returns>
        public static IEnumerable<AuthorityFacts> All()
        {
            foreach (AuthorityCallerEnum caller in Enum.GetValues<AuthorityCallerEnum>())
            foreach (ToolAudienceEnum audience in Enum.GetValues<ToolAudienceEnum>())
            foreach (AuthorityTargetEnum target in Enum.GetValues<AuthorityTargetEnum>())
            foreach (AuthorityCoverageEnum coverage in Enum.GetValues<AuthorityCoverageEnum>())
            {
                // Only an employee has a place in the tree and items, so the other callers need one of each.
                if (caller != AuthorityCallerEnum.Employee && (target != AuthorityTargetEnum.None || coverage != AuthorityCoverageEnum.NoKind)) continue;
                for (int flags = 0; flags < 1 << _Flags; flags++)
                {
                    yield return new AuthorityFacts
                    {
                        Caller = caller,
                        Audience = audience,
                        Target = target,
                        Coverage = coverage,
                        IsDeclared = (flags & 1) != 0,
                        IsRead = (flags & 2) != 0,
                        IsPersonOnly = (flags & 4) != 0,
                        NeedsElevation = (flags & 8) != 0,
                        IsFrozen = caller == AuthorityCallerEnum.Employee && (flags & 8) != 0,
                        IsElevated = (flags & 16) != 0,
                        IsFreeze = caller == AuthorityCallerEnum.Employee && (flags & 16) != 0,
                        IsLent = (flags & 32) != 0,
                        HasRole = (flags & 64) != 0,
                        IsDutyTool = (flags & 128) != 0,
                        PersonBehindCan = (flags & 256) != 0,
                        Directs = (flags & 512) != 0,
                        AllowsProvisioning = (flags & 32) != 0,
                        OnForeignHarbor = (flags & 1024) != 0,
                        IsServerWide = (flags & 2048) != 0,
                        IsRelayed = caller == AuthorityCallerEnum.Person && (flags & 128) != 0,
                        IsAccountHeld = caller == AuthorityCallerEnum.Person && (flags & 256) != 0
                    };
                }
            }
        }
    }
}
