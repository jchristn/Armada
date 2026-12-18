namespace Armada.Helm.Commands
{
    using System;
    using System.ComponentModel;
    using System.Threading;
    using System.Threading.Tasks;
    using Spectre.Console;
    using Spectre.Console.Cli;
    using Armada.Core.Models;

    /// <summary>
    /// Answer an escalation.
    /// </summary>
    [Description("Answer a question an employee could not settle")]
    public class EscalationAnswerCommand : BaseCommand<EscalationAnswerSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, EscalationAnswerSettings settings, CancellationToken cancellationToken)
        {
            if (settings.Option == null && String.IsNullOrWhiteSpace(settings.Answer)) throw new ArgumentException("Give an answer, or choose an option with --option.");
            Escalation? answered = await PostAsync<Escalation>("/api/v1/escalations/" + Uri.EscapeDataString(settings.Id.Trim()) + "/answer",
                new EscalationAnswerRequest { Option = settings.Option, Answer = settings.Answer }).ConfigureAwait(false);
            if (answered == null) return 1;
            if (IsJsonMode(settings)) WriteResponseJson(answered);
            else AnsiConsole.MarkupLine("[green]Answered.[/]" + (answered.Blocking && answered.MissionId != null ? " Mission " + Markup.Escape(answered.MissionId) + " starts again with it." : ""));
            return 0;
        }
    }
}
