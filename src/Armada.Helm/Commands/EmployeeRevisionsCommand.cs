namespace Armada.Helm.Commands
{
    using System.Linq;
    using System;
    using System.ComponentModel;
    using System.Globalization;
    using System.Threading;
    using System.Threading.Tasks;
    using Spectre.Console;
    using Spectre.Console.Cli;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Helm.Infrastructure;
    using Armada.Helm.Rendering;

    /// <summary>
    /// List the revisions of an employee's definition, or read one.
    /// </summary>
    [Description("List an employee's revisions, or read one")]
    public class EmployeeRevisionsCommand : EmployeeCommandBase<EmployeeRevisionsSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, EmployeeRevisionsSettings settings, CancellationToken cancellationToken)
        {
            if (settings.Number.HasValue && settings.Number.Value < 1)
            {
                HelmConsole.Error.MarkupLine("[red]--number must be 1 or more.[/]");
                return 1;
            }

            Employee? employee = await ReadEmployeeAsync(settings.Name).ConfigureAwait(false);
            if (employee == null)
            {
                HelmConsole.Error.MarkupLine("[red]Employee not found.[/]");
                return 1;
            }

            string root = PathOf(employee) + "/revisions/";
            if (settings.Effect) return await EffectAsync(root, settings).ConfigureAwait(false);
            if (settings.Diff) return await DiffAsync(employee, root, settings).ConfigureAwait(false);
            if (settings.Number.HasValue)
            {
                EmployeeRevision? revision = await GetAsync<EmployeeRevision>(root + settings.Number.Value.ToString(CultureInfo.InvariantCulture)).ConfigureAwait(false);
                if (IsJsonMode(settings)) WriteJson(revision);
                else if (revision != null) EmployeeRevisionRendering.Write(employee, revision, await ReadNamesAsync(new[] { revision.AuthorEmployeeId, revision.AuthorUserId, revision.DirectedByUserId }).ConfigureAwait(false));
                return 0;
            }

            EnumerationResult<EmployeeRevision>? page = await PostAsync<EnumerationResult<EmployeeRevision>>(root + "enumerate",
                settings.ApplyPaging(new EnumerationQuery(), 100)).ConfigureAwait(false);
            if (IsJsonMode(settings))
            {
                WriteJson(page);
                return 0;
            }

            if (page == null || page.Objects.Count == 0)
            {
                AnsiConsole.MarkupLine("[gold1]No revisions found.[/]");
                return 0;
            }

            EmployeeRevisionRendering.WriteList(employee, page, await ReadNamesAsync(page.Objects.SelectMany(r => new[] { r.AuthorEmployeeId, r.AuthorUserId, r.DirectedByUserId })).ConfigureAwait(false));
            return 0;
        }

        // Compares the work under a revision with the work under an earlier one.
        private async Task<int> EffectAsync(string root, EmployeeRevisionsSettings settings)
        {
            int number = settings.Number ?? (await PostAsync<EnumerationResult<EmployeeRevision>>(root + "enumerate", new EnumerationQuery { MaxResults = 1 }).ConfigureAwait(false))?.Objects.FirstOrDefault()?.Number ?? 1;
            RevisionEffect? effect = await GetAsync<RevisionEffect>(root + number.ToString(CultureInfo.InvariantCulture) + "/effect" + (settings.Against.HasValue ? "?against=" + settings.Against.Value.ToString(CultureInfo.InvariantCulture) : "")).ConfigureAwait(false);
            if (IsJsonMode(settings))
            {
                WriteJson(effect);
                return 0;
            }

            if (effect == null) return 1;
            AnsiConsole.MarkupLine("[bold]" + Markup.Escape(effect.EmployeeName) + "[/] revision " + effect.Number + (effect.PreviousNumber.HasValue ? " against revision " + effect.PreviousNumber : ", with no earlier revision to compare with"));
            foreach (InsightComparison measure in effect.Measures)
                AnsiConsole.MarkupLine("  " + (measure.Verdict == InsightVerdictEnum.Better ? "[green]" : measure.Verdict == InsightVerdictEnum.Worse ? "[red]" : "[default]") + Markup.Escape(measure.Text) + "[/]");
            return 0;
        }

        // Compares a revision with the one before it, field by field.
        private async Task<int> DiffAsync(Employee employee, string root, EmployeeRevisionsSettings settings)
        {
            int number;
            if (settings.Number.HasValue) number = settings.Number.Value;
            else
            {
                EnumerationResult<EmployeeRevision>? newest = await PostAsync<EnumerationResult<EmployeeRevision>>(root + "enumerate", new EnumerationQuery { MaxResults = 1 }).ConfigureAwait(false);
                if (newest == null || newest.Objects.Count == 0)
                {
                    AnsiConsole.MarkupLine("[gold1]No revisions found.[/]");
                    return 0;
                }

                number = newest.Objects[0].Number;
            }

            if (number < 2)
            {
                HelmConsole.Error.MarkupLine("[red]Revision 1 is the first, so there is nothing to compare it with.[/]");
                return 1;
            }

            EmployeeRevision? after = await GetAsync<EmployeeRevision>(root + number.ToString(CultureInfo.InvariantCulture)).ConfigureAwait(false);
            EmployeeRevision? before = await GetAsync<EmployeeRevision>(root + (number - 1).ToString(CultureInfo.InvariantCulture)).ConfigureAwait(false);
            if (after == null || before == null) return 1;
            EmployeeRevisionDiff diff = new EmployeeRevisionDiff
            {
                EmployeeId = employee.Id,
                FromNumber = before.Number,
                ToNumber = after.Number,
                Reason = after.Reason,
                Changes = DefinitionDiff.Compare(before.Definition, after.Definition)
            };
            if (IsJsonMode(settings)) WriteJson(diff);
            else EmployeeRevisionRendering.WriteDiff(employee, diff, OrganizationWords.ChangedBy(after, await ReadNamesAsync(new[] { after.AuthorEmployeeId, after.AuthorUserId, after.DirectedByUserId }).ConfigureAwait(false)) + " on " + OrganizationWords.Time(after.CreatedUtc) + " UTC");
            return 0;
        }
    }
}
