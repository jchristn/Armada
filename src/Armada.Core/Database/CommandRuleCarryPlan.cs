namespace Armada.Core.Database
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.ApiSurface;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Core.Services.Ask;

    /// <summary>
    /// What happens to the command rules that name an Armada tool 2.0 does not have (AG-11.9): a Deny rule moves to the tools
    /// that do the same act, and any other rule waits for a person. Read by the upgrade check and by
    /// <see cref="CommandRuleCarryStep"/>, so both say the same. Not thread safe.
    /// </summary>
    internal sealed class CommandRuleCarryPlan
    {
        /// <summary>Deny rules to carry.</summary>
        internal List<CommandRuleCarry> Carried { get; } = new List<CommandRuleCarry>();

        /// <summary>One line for each rule, carried or not.</summary>
        internal List<UpgradeFinding> Findings { get; } = new List<UpgradeFinding>();

        private CommandRuleCarryPlan()
        {
        }

        /// <summary>
        /// Read the rules. Nothing is changed.
        /// </summary>
        /// <param name="context">Connection and provider.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The plan, empty when the table is not there.</returns>
        /// <exception cref="ArgumentNullException">The context is null.</exception>
        internal static async Task<CommandRuleCarryPlan> ReadAsync(SchemaStepContext context, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(context);
            CommandRuleCarryPlan plan = new CommandRuleCarryPlan();
            if (!await context.ColumnExistsAsync("cli_permission_rules", "pattern", token).ConfigureAwait(false)) return plan;
            await context.QueryAsync("SELECT id, pattern, action FROM cli_permission_rules ORDER BY pattern, id", reader =>
            {
                plan.Add(reader.GetString(0), reader.GetString(1), reader.GetString(2));
                return true;
            }, token).ConfigureAwait(false);
            return plan;
        }

        private void Add(string id, string text, string action)
        {
            if (!CliPermissionRuleParser.TryParse(text, out CliPermissionRulePattern? pattern) || pattern == null) return;
            if (!pattern.ToolName.StartsWith(AskToolPolicy.ClaudeToolPrefix, StringComparison.Ordinal)) return;
            string tool = pattern.ToolName.Substring(AskToolPolicy.ClaudeToolPrefix.Length);
            RetiredSurfaceEntry? retired = RetiredSurface.Find(RetiredSurfaceKindEnum.Tool, tool);
            if (retired == null) return;

            ToolSuccessor? successor = String.Equals(action, CliPermissionRuleActionEnum.Deny.ToString(), StringComparison.OrdinalIgnoreCase) ? ToolSuccessor.Find(tool) : null;
            if (successor == null)
            {
                Findings.Add(Finding(UpgradeFindingSeverityEnum.Warning, text, "The rule (" + action + ") names the Armada tool " + tool + ", which 2.0 does not have, so it matches nothing any more. Use instead: "
                    + retired.Replacement + ". Write the rule again for that if you still need it, and delete this one."));
                return;
            }

            bool whole = pattern.Specifier == null || !successor.KeepsArguments;
            CommandRuleCarry carry = new CommandRuleCarry { RuleId = id };
            carry.Patterns.AddRange(successor.Tools.Select(name => AskToolPolicy.ClaudeToolPrefix + name + (whole ? "" : "(" + pattern.Specifier + ")")));
            Carried.Add(carry);

            string message = "The rule (Deny) names the Armada tool " + tool + ", which 2.0 replaces. The upgrade carries it to " + String.Join(" and ", carry.Patterns) + ", so what it forbade stays forbidden.";
            if (pattern.Specifier != null && whole) message += " The arguments have other names there, so every call is denied, not only (" + pattern.Specifier + ").";
            if (successor.Tools.Contains("enumerate") || successor.Tools.Contains("answer_inbox_item"))
                message += " That tool does other things too, and they are denied with it. Change the rule if that is too much.";
            Findings.Add(Finding(UpgradeFindingSeverityEnum.Info, text, message));
        }

        private static UpgradeFinding Finding(UpgradeFindingSeverityEnum severity, string pattern, string message)
        {
            return new UpgradeFinding(UpgradeFindingKindEnum.AutoApprove, severity, "command rule " + pattern, message);
        }
    }
}
