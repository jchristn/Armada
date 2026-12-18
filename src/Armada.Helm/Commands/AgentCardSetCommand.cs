namespace Armada.Helm.Commands
{
    using System;
    using System.Collections.Generic;
    using System.ComponentModel;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Spectre.Console;
    using Spectre.Console.Cli;
    using Armada.Core.Models;
    using Armada.Helm.Infrastructure;

    /// <summary>
    /// Write over an employee's Agent Card.
    /// </summary>
    [Description("Write over an employee's Agent Card")]
    public class AgentCardSetCommand : EmployeeCommandBase<AgentCardSetSettings>
    {
        /// <inheritdoc />
        public override async Task<int> ExecuteAsync(CommandContext context, AgentCardSetSettings settings, CancellationToken cancellationToken)
        {
            Employee? employee = await ReadEmployeeAsync(settings.Name).ConfigureAwait(false);
            if (employee == null)
            {
                HelmConsole.Error.MarkupLine("[red]Employee not found.[/]");
                return 1;
            }

            string path = PathOf(employee) + "/agent-card";
            AgentCardDetail? current = await GetAsync<AgentCardDetail>(path).ConfigureAwait(false);
            if (current == null) return 1;
            AgentCardOverrides overrides = settings.Reset ? new AgentCardOverrides() : current.Overrides;
            if (settings.Description != null) overrides.Description = settings.Description.Length == 0 ? null : settings.Description;
            if (settings.DocumentationUrl != null) overrides.DocumentationUrl = settings.DocumentationUrl.Length == 0 ? null : settings.DocumentationUrl;
            if (settings.IconUrl != null) overrides.IconUrl = settings.IconUrl.Length == 0 ? null : settings.IconUrl;
            foreach (string example in settings.Examples ?? Array.Empty<string>())
            {
                int split = example.IndexOf('=');
                if (split < 1 || split == example.Length - 1)
                {
                    HelmConsole.Error.MarkupLine("[red]Write an example as SKILL=TEXT, for example duty-build=\"Add a retry\".[/]");
                    return 1;
                }

                AgentCardSkillOverride skill = SkillOf(overrides, example.Substring(0, split).Trim());
                skill.Examples ??= new List<string>();
                skill.Examples.Add(example.Substring(split + 1).Trim());
            }

            foreach (string hidden in settings.Hide ?? Array.Empty<string>()) SkillOf(overrides, hidden.Trim()).Hidden = true;
            AgentCardDetail? updated = await PutAsync<AgentCardDetail>(path, overrides).ConfigureAwait(false);
            if (IsJsonMode(settings))
            {
                WriteJson(updated);
                return updated == null ? 1 : 0;
            }

            if (updated == null) return 1;
            AgentCardRendering.Write(updated);
            return 0;
        }

        private static AgentCardSkillOverride SkillOf(AgentCardOverrides overrides, string id)
        {
            AgentCardSkillOverride? skill = overrides.Skills.FirstOrDefault(s => String.Equals(s.Id, id, StringComparison.Ordinal));
            if (skill != null) return skill;
            skill = new AgentCardSkillOverride { Id = id };
            overrides.Skills.Add(skill);
            return skill;
        }
    }
}
