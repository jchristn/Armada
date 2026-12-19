namespace Armada.Helm.Commands
{
    using System.ComponentModel;
    using Spectre.Console.Cli;

    /// <summary>
    /// What can be set of a channel link, when it is added and later.
    /// </summary>
    public class ChatLinkFieldSettings : OutputSettings
    {
        /// <summary>
        /// Employee: the executive of an Office, or the head of the team of a TeamFeed
        /// </summary>
        [Description("Employee: the executive of an Office, or the head of the team of a TeamFeed")]
        [CommandOption("--employee <EMPLOYEE>")]
        public string? Employee { get; set; } = null;

        /// <summary>
        /// Lineage to follow (lin_ prefix)
        /// </summary>
        [Description("Lineage to follow (lin_ prefix)")]
        [CommandOption("--lineage <ID>")]
        public string? Lineage { get; set; } = null;

        /// <summary>
        /// Mentions (only messages that mention the app, the default) or Everything
        /// </summary>
        [Description("Mentions (only messages that mention the app, the default) or Everything (what else is written wakes it, a few messages at a time)")]
        [CommandOption("--listen <WHICH>")]
        public string? Listen { get; set; } = null;

        /// <summary>
        /// Summaries (the first lines, the default) or Full
        /// </summary>
        [Description("Summaries (the first lines, the default) or Full")]
        [CommandOption("--show <HOW>")]
        public string? Show { get; set; } = null;

        /// <summary>
        /// Only this person may write there: an email or user ID; repeat for more. 'everybody' lets everyone who linked an account write
        /// </summary>
        [Description("Only this person may write there: an email or user ID; repeat for more. 'everybody' lets everyone who linked an account write")]
        [CommandOption("--person <PERSON>")]
        public string[]? People { get; set; } = null;

        /// <summary>
        /// Whether people from outside the organization read the channel (true or false)
        /// </summary>
        [Description("Whether people from outside the organization read the channel (true or false)")]
        [CommandOption("--outside-people <BOOL>")]
        public bool? OutsidePeople { get; set; } = null;

        /// <summary>
        /// Whether messages of people who have not linked an account wake the executive (true or false). It reads them as information, never as an order
        /// </summary>
        [Description("Whether messages of people who have not linked an account wake the executive (true or false). It reads them as information, never as an order")]
        [CommandOption("--outsiders-may-wake <BOOL>")]
        public bool? OutsidersMayWake { get; set; } = null;

        /// <summary>
        /// NeedsYou: a kind of Needs You that can be answered in chat; repeat for more. 'none' lets nobody answer from chat
        /// </summary>
        [Description("NeedsYou: a kind of Needs You that can be answered in chat (review, deployment_approval, proposal, cli_permission: Deny; landing_failed: Retry landing, Cancel the work; failed: Restart; wake_attention: Resume, Pause); repeat for more. 'none' lets nobody answer from chat. Every approval stays in Armada")]
        [CommandOption("--answer-kind <KIND>")]
        public string[]? AnswerKinds { get; set; } = null;
    }
}
