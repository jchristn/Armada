namespace Armada.Helm.Commands
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Spectre.Console;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// How the guard commands write limits.
    /// </summary>
    internal static class GuardText
    {
        internal static string Query(params KeyValuePair<string, string?>[] values)
        {
            string query = String.Join("&", values.Where(v => !String.IsNullOrWhiteSpace(v.Value)).Select(v => v.Key + "=" + Uri.EscapeDataString(v.Value!.Trim())));
            return query.Length == 0 ? "" : "?" + query;
        }

        internal static string Limit(GuardLimitInForce limit)
        {
            return limit.Enabled ? limit.Limit + " [dim]" + Markup.Escape(limit.Unit) + "[/]" : "[yellow]off[/]";
        }

        internal static string Source(GuardLimitInForce limit)
        {
            switch (limit.Source)
            {
                case GuardLimitScopeEnum.Tenant: return "tenant";
                case GuardLimitScopeEnum.Subtree: return "team of " + Markup.Escape(limit.SourceId ?? "");
                case GuardLimitScopeEnum.Lineage: return "this lineage";
                default: return "[dim]server[/]";
            }
        }
    }
}
