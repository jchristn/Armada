namespace Armada.Core.Services.Organization
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using System.Linq;
    using System.Text;
    using System.Text.Json;
    using Armada.Core.Models;

    /// <summary>
    /// Writes an organization manifest as YAML that <see cref="ManifestYamlReader"/> reads back to the same manifest. Fields
    /// that are empty or at their default are left out. Multi-line text is written as a literal block.
    /// </summary>
    public static class ManifestYamlWriter
    {
        #region Public-Members

        /// <summary>
        /// Where the JSON Schema of the format is published, for editors that complete fields.
        /// </summary>
        public const string SchemaUrl = "https://raw.githubusercontent.com/jchristn/Armada/main/docs/schemas/organization-manifest.v1.schema.json";

        #endregion

        #region Public-Methods

        /// <summary>
        /// Write a manifest.
        /// </summary>
        /// <param name="manifest">Manifest.</param>
        /// <returns>The YAML text.</returns>
        /// <exception cref="ArgumentNullException">Thrown when manifest is null.</exception>
        public static string Write(OrganizationManifest manifest)
        {
            ArgumentNullException.ThrowIfNull(manifest);
            StringBuilder sb = new StringBuilder();
            sb.Append("# yaml-language-server: $schema=").Append(SchemaUrl).Append('\n');
            Scalar(sb, 0, "apiVersion", manifest.ApiVersion);
            Scalar(sb, 0, "kind", manifest.Kind);
            Scalar(sb, 0, "name", manifest.Name);
            Scalar(sb, 0, "description", manifest.Description);
            sb.Append("employees:");
            if (manifest.Employees.Count == 0) sb.Append(" []");
            sb.Append('\n');
            foreach (ManifestEmployee employee in manifest.Employees) WriteEmployee(sb, employee);
            if (manifest.TeamConnections.Count > 0)
            {
                sb.Append("teamConnections:\n");
                foreach (ManifestTeamConnection connection in manifest.TeamConnections)
                {
                    sb.Append("  - between: ").Append(Flow(connection.Between)).Append('\n');
                    Scalar(sb, 4, "reason", connection.Reason);
                }
            }

            return sb.ToString();
        }

        #endregion

        #region Private-Methods

        private static void WriteEmployee(StringBuilder sb, ManifestEmployee employee)
        {
            sb.Append("  - name: ").Append(Quote(employee.Name)).Append('\n');
            const int indent = 4;
            Scalar(sb, indent, "handle", employee.Handle);
            Scalar(sb, indent, "title", employee.Title);
            Scalar(sb, indent, "description", employee.Description);
            if (employee.Executive) Scalar(sb, indent, "executive", "true", false);
            Scalar(sb, indent, "manager", employee.Manager);
            if (employee.Shared) Scalar(sb, indent, "shared", "true", false);
            if (employee.Retired) Scalar(sb, indent, "retired", "true", false);
            if (employee.Duties.Count > 0) Line(sb, indent, "duties: " + Flow(employee.Duties.Select(d => d.ToString())));
            Scalar(sb, indent, "promptTemplate", employee.PromptTemplate);
            Scalar(sb, indent, "instructions", employee.Instructions);
            if (employee.Skills.Count > 0) Line(sb, indent, "skills: " + Flow(employee.Skills));
            if (employee.Routing != null) WriteRouting(sb, indent, employee.Routing);
            if (employee.Card.Count > 0)
            {
                Line(sb, indent, "card:");
                foreach (KeyValuePair<string, string> field in employee.Card.OrderBy(f => f.Key, StringComparer.Ordinal)) Scalar(sb, indent + 2, field.Key, field.Value);
            }

            if (employee.Authority.Count > 0)
            {
                Line(sb, indent, "authority:");
                foreach (ManifestAuthorityRequest request in employee.Authority)
                {
                    Line(sb, indent + 2, "- kind: " + request.Kind);
                    int inner = indent + 4;
                    if (request.Scopes.Count > 0)
                    {
                        Line(sb, inner, "scopes:");
                        foreach (AuthorityScope scope in request.Scopes)
                            Line(sb, inner + 2, "- { kind: " + scope.Kind + ", value: " + Quote(scope.Value) + " }");
                    }

                    if (request.Delegable) Scalar(sb, inner, "delegable", "true", false);
                    Number(sb, inner, "parallelLimit", request.ParallelLimit);
                    Number(sb, inner, "headcountLimit", request.HeadcountLimit);
                    Number(sb, inner, "depthLimit", request.DepthLimit);
                    Number(sb, inner, "retuneLimit", request.RetuneLimit);
                    Number(sb, inner, "retunePeriodHours", request.RetunePeriodHours);
                    if (request.TrialRequired) Scalar(sb, inner, "trialRequired", "true", false);
                    if (request.AfterUntrusted) Scalar(sb, inner, "afterUntrusted", "true", false);
                    Number(sb, inner, "ratePerHour", request.RatePerHour);
                    Scalar(sb, inner, "reason", request.Reason);
                }
            }

            if (employee.StandingOrders.Count > 0)
            {
                Line(sb, indent, "standingOrders:");
                foreach (ManifestStandingOrder order in employee.StandingOrders) WriteStandingOrder(sb, indent + 2, order);
            }

            if (employee.Envelopes.Count > 0)
            {
                Line(sb, indent, "envelope:");
                foreach (ManifestEnvelope envelope in employee.Envelopes) WriteEnvelope(sb, indent + 2, envelope);
            }
        }

        private static void WriteStandingOrder(StringBuilder sb, int indent, ManifestStandingOrder order)
        {
            Line(sb, indent, "- title: " + Quote(order.Title));
            int inner = indent + 2;
            Scalar(sb, inner, "objective", order.Objective);
            Scalar(sb, inner, "healthy", order.Healthy);
            Scalar(sb, inner, "mayDo", order.MayDo);
            Scalar(sb, inner, "escalateTo", order.EscalateTo);
            Scalar(sb, inner, "schedule", order.Schedule?.ToString(), false);
            Number(sb, inner, "minIntervalMinutes", order.MinIntervalMinutes);
            Number(sb, inner, "maxIntervalMinutes", order.MaxIntervalMinutes);
            Scalar(sb, inner, "cronExpression", order.CronExpression);
            Scalar(sb, inner, "timeZone", order.TimeZone);
            Scalar(sb, inner, "action", order.Action?.ToString(), false);
            Scalar(sb, inner, "vessel", order.Vessel);
            Scalar(sb, inner, "pipeline", order.Pipeline);
            Scalar(sb, inner, "workEmployee", order.WorkEmployee);
            Scalar(sb, inner, "workDuty", order.WorkDuty?.ToString(), false);
            Scalar(sb, inner, "instructions", order.Instructions);
            Scalar(sb, inner, "catchUp", order.CatchUp?.ToString(), false);
            Scalar(sb, inner, "state", order.State?.ToString(), false);
        }

        private static void WriteEnvelope(StringBuilder sb, int indent, ManifestEnvelope envelope)
        {
            int start = sb.Length;
            int inner = indent + 2;
            Scalar(sb, inner, "duty", envelope.Duty?.ToString(), false);
            Scalar(sb, inner, "tier", envelope.Tier?.ToString(), false);
            Number(sb, inner, "maxFiles", envelope.MaxFiles);
            Number(sb, inner, "maxSteps", envelope.MaxSteps);
            Number(sb, inner, "maxContextTokens", envelope.MaxContextTokens);
            if (envelope.Capabilities.Count > 0) Line(sb, inner, "capabilities: " + Flow(envelope.Capabilities));
            Scalar(sb, inner, "reason", envelope.Reason);
            // The dash of the entry goes before its first field.
            if (sb.Length > start) sb[start + indent] = '-';
        }

        private static void WriteRouting(StringBuilder sb, int indent, ManifestRouting routing)
        {
            Line(sb, indent, "routing:");
            int inner = indent + 2;
            int before = sb.Length;
            Scalar(sb, inner, "defaultCaptain", routing.DefaultCaptain);
            Scalar(sb, inner, "selectionStrategy", routing.SelectionStrategy?.ToString(), false);
            Scalar(sb, inner, "priorityAvailability", routing.PriorityAvailability?.ToString(), false);
            Scalar(sb, inner, "priorityExhaustion", routing.PriorityExhaustion?.ToString(), false);
            Matchers(sb, inner, "captainPriorities", routing.CaptainPriorities);
            Matchers(sb, inner, "ladder", routing.Ladder);
            Number(sb, inner, "firstResponseTimeoutMs", routing.FirstResponseTimeoutMs);
            Number(sb, inner, "stageBudgetMinutes", routing.StageBudgetMinutes);
            Scalar(sb, inner, "overrunAction", routing.OverrunAction?.ToString(), false);
            if (sb.Length == before) sb.Insert(before - 1, " {}");
        }

        private static void Matchers(StringBuilder sb, int indent, string name, List<ManifestCaptainMatcher> matchers)
        {
            if (matchers.Count == 0) return;
            Line(sb, indent, name + ":");
            foreach (ManifestCaptainMatcher matcher in matchers)
            {
                List<string> parts = new List<string>();
                if (matcher.Captain != null) parts.Add("captain: " + Quote(matcher.Captain));
                if (matcher.Login != null) parts.Add("login: " + Quote(matcher.Login));
                if (matcher.Runtime.HasValue) parts.Add("runtime: " + matcher.Runtime.Value);
                if (matcher.Model != null) parts.Add("model: " + Quote(matcher.Model));
                if (matcher.Endpoint != null) parts.Add("endpoint: " + Quote(matcher.Endpoint));
                if (matcher.MinimumTier.HasValue) parts.Add("minimumTier: " + matcher.MinimumTier.Value);
                Line(sb, indent + 2, "- { " + String.Join(", ", parts) + " }");
            }
        }

        private static void Number(StringBuilder sb, int indent, string name, int? value)
        {
            if (value.HasValue) Line(sb, indent, name + ": " + value.Value.ToString(CultureInfo.InvariantCulture));
        }

        private static void Scalar(StringBuilder sb, int indent, string name, string? value, bool quote = true)
        {
            if (value == null) return;
            if (quote && IsBlock(value))
            {
                string chomp = value.EndsWith("\n\n", StringComparison.Ordinal) ? "+" : value.EndsWith("\n", StringComparison.Ordinal) ? "" : "-";
                Line(sb, indent, name + ": |" + chomp);
                string body = chomp == "" ? value.Substring(0, value.Length - 1) : chomp == "+" ? value.Substring(0, value.Length - 1) : value;
                foreach (string line in body.Split('\n'))
                {
                    if (line.Length == 0) sb.Append('\n');
                    else sb.Append(' ', indent + 2).Append(line).Append('\n');
                }

                return;
            }

            Line(sb, indent, name + ": " + (quote ? Quote(value) : value));
        }

        private static void Line(StringBuilder sb, int indent, string text)
        {
            sb.Append(' ', indent).Append(text).Append('\n');
        }

        private static string Flow(IEnumerable<string> values)
        {
            return "[" + String.Join(", ", values.Select(Quote)) + "]";
        }

        // Multi-line text reads best as a literal block, which keeps every character but carriage returns, tabs at the start
        // and a first line that starts with a space. Those are written quoted.
        private static bool IsBlock(string value)
        {
            if (value.IndexOf('\n') < 0) return false;
            if (value.StartsWith(" ", StringComparison.Ordinal) || value.StartsWith("\n", StringComparison.Ordinal)) return false;
            foreach (char c in value)
            {
                if (c == '\n') continue;
                if (c == '\t') continue;
                if (Char.IsControl(c) || c == '\uFEFF') return false;
            }

            foreach (string line in value.Split('\n'))
            {
                if (line.Length > 0 && line.Trim().Length == 0) return false;
                if (line.StartsWith("\t", StringComparison.Ordinal)) return false;
            }

            return true;
        }

        // A plain scalar when YAML reads it back as the same text, else a double-quoted one, which is a JSON string.
        private static string Quote(string value)
        {
            if (IsPlain(value)) return value;
            return JsonSerializer.Serialize(value, new JsonSerializerOptions { Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping });
        }

        private static bool IsPlain(string value)
        {
            if (value.Length == 0 || value.Trim() != value) return false;
            string lower = value.ToLowerInvariant();
            if (lower == "null" || lower == "~" || lower == "true" || lower == "false" || lower == "yes" || lower == "no" || lower == "on" || lower == "off") return false;
            if (Double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out _)) return false;
            if ("-?:,[]{}#&*!|>'\"%@`".IndexOf(value[0]) >= 0) return false;
            foreach (char c in value)
            {
                if (Char.IsControl(c) || c > '\u007e') return false;
            }

            return value.IndexOf(": ", StringComparison.Ordinal) < 0 && value.IndexOf(" #", StringComparison.Ordinal) < 0 && !value.EndsWith(":", StringComparison.Ordinal)
                && value.IndexOf(',') < 0 && value.IndexOf('[') < 0 && value.IndexOf(']') < 0 && value.IndexOf('{') < 0 && value.IndexOf('}') < 0;
        }

        #endregion
    }
}
