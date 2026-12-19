namespace Armada.Core.Database
{
    using System.Collections.Generic;

    /// <summary>
    /// One Deny rule on a removed Armada tool and the patterns that forbid the same act in 2.0. Not thread safe.
    /// </summary>
    internal sealed class CommandRuleCarry
    {
        /// <summary>Id of the stored rule. It takes the first pattern; each further pattern gets a copy of the rule.</summary>
        internal string RuleId { get; set; } = "";

        /// <summary>Patterns, one for each tool.</summary>
        internal List<string> Patterns { get; set; } = new List<string>();
    }
}
