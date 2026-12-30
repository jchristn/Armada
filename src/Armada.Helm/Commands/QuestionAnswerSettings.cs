namespace Armada.Helm.Commands
{
    using System;
    using System.ComponentModel;
    using Spectre.Console.Cli;

    /// <summary>Arguments for answering or dismissing a conversation question set.</summary>
    public class QuestionAnswerSettings : OutputSettings
    {
        /// <summary>Question set ID.</summary>
        [CommandArgument(0, "<id>")]
        [Description("Question set ID (cqs_ prefix)")]
        public string Id { get; set; } = "";

        /// <summary>Explicit conversation, otherwise resolved from Needs You.</summary>
        [CommandOption("--conversation <ID>")]
        [Description("Conversation ID; otherwise found in Needs You")]
        public string? Conversation { get; set; }

        /// <summary>Repeated question:option,option selections; a bare option means question 1.</summary>
        [CommandOption("--option <CHOICES>")]
        [Description("Repeat question:option,option, such as --option 1:2 --option 2:1,3. A bare number answers question 1")]
        public string[] Options { get; set; } = Array.Empty<string>();

        /// <summary>Repeated question:text answers; bare text means question 1.</summary>
        [CommandOption("--text <TEXT>")]
        [Description("Repeat question:text for Other, such as --text '2:Linux first'")]
        public string[] Text { get; set; } = Array.Empty<string>();
    }
}
