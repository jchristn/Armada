namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using Spectre.Console.Cli;

    /// <summary>
    /// Settings for <c>armada inbox answer</c>.
    /// </summary>
    public class InboxAnswerSettings : OutputSettings
    {
        /// <summary>
        /// The item.
        /// </summary>
        [Description("Item ID, as armada inbox lists it. Several IDs separated by commas take the same answer")]
        [CommandArgument(0, "<id>")]
        public string Id { get; set; } = string.Empty;

        /// <summary>
        /// The answer.
        /// </summary>
        [Description("One of the options the item lists, for example approve, deny or approve_and_allow")]
        [CommandArgument(1, "<option>")]
        public string Option { get; set; } = string.Empty;

        /// <summary>
        /// Why.
        /// </summary>
        [Description("Why. The employee that asked reads it")]
        [CommandOption("--reason <TEXT>")]
        public string? Reason { get; set; }

        /// <summary>
        /// What to choose, for an option that needs one.
        /// </summary>
        [Description("What to choose, for an option that needs one (the action of a model alert, or the new limit of a frozen lineage)")]
        [CommandOption("--choice <VALUE>")]
        public string? Choice { get; set; }

        /// <summary>
        /// When the question that was read was asked.
        /// </summary>
        [Description("The waitingSinceUtc of the item as you read it (armada inbox --json). A review asked anew since is refused. Without it, the item must read as armada inbox last listed it on this machine")]
        [CommandOption("--seen <UTC>")]
        public DateTime? Seen { get; set; }

        /// <summary>
        /// Whether to answer the item as it reads now, without comparing it with the last list.
        /// </summary>
        [Description("Answer the item as it reads now, even if it changed since armada inbox listed it or was never listed here (for scripts that read it elsewhere)")]
        [CommandOption("--current")]
        public bool Current { get; set; } = false;

        /// <summary>
        /// Days a standing permission holds.
        /// </summary>
        [Description("With approve_and_allow: days the standing permission holds (default: until it is taken back)")]
        [CommandOption("--days <DAYS>")]
        public int? Days { get; set; }

        /// <summary>
        /// Whether to skip the question before something standing is granted.
        /// </summary>
        [Description("With approve_and_allow: you have read what it grants. Without it armada shows that and asks")]
        [CommandOption("--yes|-y")]
        public bool Yes { get; set; } = false;
    }
}
