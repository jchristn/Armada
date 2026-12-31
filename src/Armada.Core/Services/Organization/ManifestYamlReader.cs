namespace Armada.Core.Services.Organization
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using System.IO;
    using System.Linq;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using YamlDotNet.Core;
    using YamlDotNet.RepresentationModel;

    /// <summary>
    /// Reads an organization manifest from YAML (JSON is YAML too) into an <see cref="OrganizationManifest"/>, naming the line
    /// of every error. It checks the shape of the file and what can be checked without the organization: the version, unknown
    /// fields, values, names, managers inside the file and cycles. <see cref="OrganizationManifestService"/> checks the rest
    /// against the organization.
    /// </summary>
    public static class ManifestYamlReader
    {
        #region Public-Members

        /// <summary>
        /// Longest manifest, in characters.
        /// </summary>
        public const int MaxLength = 2 * 1024 * 1024;

        /// <summary>
        /// Most employees in one manifest.
        /// </summary>
        public const int MaxEmployees = 1000;

        #endregion

        #region Public-Methods

        /// <summary>
        /// Read a manifest.
        /// </summary>
        /// <param name="text">The text.</param>
        /// <returns>The document, with its errors. Manifest is null when the text is no manifest at all.</returns>
        public static ManifestDocument Read(string? text)
        {
            ManifestDocument document = new ManifestDocument();
            if (String.IsNullOrWhiteSpace(text))
            {
                document.Error("", "The manifest is empty. Start it with apiVersion: " + OrganizationManifest.CurrentApiVersion + " and kind: Organization.");
                return document;
            }

            if (text.Length > MaxLength)
            {
                document.Error("", "The manifest is longer than " + MaxLength + " characters. Split the organization into several files.");
                return document;
            }

            YamlStream stream = new YamlStream();
            try
            {
                stream.Load(new StringReader(text));
            }
            catch (YamlException ex)
            {
                document.Errors.Add(new ManifestValidationError { Line = (int)ex.Start.Line, Column = (int)ex.Start.Column, Message = "The file is not valid YAML: " + Plain(ex) });
                return document;
            }

            if (stream.Documents.Count != 1)
            {
                document.Error("", stream.Documents.Count == 0 ? "The manifest is empty." : "The file holds " + stream.Documents.Count + " documents. A manifest is one document.");
                return document;
            }

            if (!(stream.Documents[0].RootNode is YamlMappingNode root))
            {
                YamlNode node = stream.Documents[0].RootNode;
                document.Errors.Add(new ManifestValidationError { Line = (int)node.Start.Line, Column = (int)node.Start.Column, Message = "A manifest is a mapping that starts with apiVersion and kind." });
                return document;
            }

            OrganizationManifest manifest = new OrganizationManifest { ApiVersion = "", Kind = "" };
            document.Manifest = manifest;
            Dictionary<string, YamlNode> fields = Fields(document, root, "", ManifestFields.Document);
            manifest.ApiVersion = Text(document, fields, "", "apiVersion") ?? "";
            manifest.Kind = Text(document, fields, "", "kind") ?? "";
            manifest.Name = Text(document, fields, "", "name");
            manifest.Description = Text(document, fields, "", "description");
            if (!CheckVersion(document, manifest, root)) return document;

            if (fields.TryGetValue("employees", out YamlNode? employees))
            {
                List<YamlMappingNode> entries = Items(document, employees, "employees");
                if (entries.Count > MaxEmployees) document.Error("employees", "A manifest holds at most " + MaxEmployees + " employees.");
                for (int index = 0; index < entries.Count && index < MaxEmployees; index++)
                    manifest.Employees.Add(ReadEmployee(document, entries[index], "employees[" + index + "]"));
            }
            else
            {
                document.Error("", "employees is missing. List at least one employee under employees.");
            }

            if (fields.TryGetValue("teamConnections", out YamlNode? connections))
            {
                List<YamlMappingNode> entries = Items(document, connections, "teamConnections");
                for (int index = 0; index < entries.Count; index++)
                    manifest.TeamConnections.Add(ReadConnection(document, entries[index], "teamConnections[" + index + "]"));
            }

            CheckNames(document, manifest);
            return document;
        }

        #endregion

        #region Private-Methods

        private static bool CheckVersion(ManifestDocument document, OrganizationManifest manifest, YamlMappingNode root)
        {
            if (String.IsNullOrWhiteSpace(manifest.ApiVersion))
            {
                document.Errors.Add(new ManifestValidationError { Line = (int)root.Start.Line, Column = (int)root.Start.Column, Path = "apiVersion",
                    Message = "apiVersion is missing. Add apiVersion: " + OrganizationManifest.CurrentApiVersion + " as the first line." });
                return false;
            }

            if (!String.Equals(manifest.ApiVersion, OrganizationManifest.CurrentApiVersion, StringComparison.Ordinal))
            {
                string prefix = OrganizationManifest.CurrentApiVersion.Substring(0, OrganizationManifest.CurrentApiVersion.LastIndexOf('/') + 1);
                string message = manifest.ApiVersion.StartsWith(prefix, StringComparison.Ordinal)
                    ? "apiVersion " + manifest.ApiVersion + " was written by another release of Armada. This Admiral reads " + OrganizationManifest.CurrentApiVersion
                        + ". Export the organization again from an Admiral that writes " + OrganizationManifest.CurrentApiVersion + ", or upgrade this one."
                    : "apiVersion " + manifest.ApiVersion + " is not an organization manifest. Use apiVersion: " + OrganizationManifest.CurrentApiVersion + ".";
                document.Error("apiVersion", message);
                return false;
            }

            if (!String.Equals(manifest.Kind, OrganizationManifest.ManifestKind, StringComparison.Ordinal))
            {
                document.Error(manifest.Kind.Length == 0 ? "" : "kind", manifest.Kind.Length == 0 ? "kind is missing. Add kind: Organization." : "kind must be Organization, not " + manifest.Kind + ".");
                return false;
            }

            return true;
        }

        private static ManifestEmployee ReadEmployee(ManifestDocument document, YamlMappingNode node, string path)
        {
            ManifestEmployee employee = new ManifestEmployee();
            Dictionary<string, YamlNode> fields = Fields(document, node, path, ManifestFields.Employee);
            employee.Name = (Text(document, fields, path, "name") ?? "").Trim();
            if (employee.Name.Length == 0) document.Error(path, "The employee has no name. Every employee needs name.");
            employee.Handle = Text(document, fields, path, "handle");
            employee.Template = Text(document, fields, path, "template")?.Trim();
            employee.Title = Text(document, fields, path, "title");
            employee.Description = Text(document, fields, path, "description");
            employee.Executive = Bool(document, fields, path, "executive") ?? false;
            employee.Manager = Text(document, fields, path, "manager")?.Trim();
            employee.Shared = Bool(document, fields, path, "shared") ?? false;
            employee.Retired = Bool(document, fields, path, "retired") ?? false;
            employee.PromptTemplate = Text(document, fields, path, "promptTemplate");
            employee.Instructions = Text(document, fields, path, "instructions");
            if (fields.TryGetValue("duties", out YamlNode? duties))
            {
                List<YamlScalarNode> values = Scalars(document, duties, path + ".duties");
                for (int index = 0; index < values.Count; index++)
                {
                    DutyEnum? duty = EnumOf<DutyEnum>(document, values[index], path + ".duties[" + index + "]", "duty");
                    if (duty.HasValue && !employee.Duties.Contains(duty.Value)) employee.Duties.Add(duty.Value);
                }
            }

            if (fields.TryGetValue("skills", out YamlNode? skills))
                employee.Skills = Scalars(document, skills, path + ".skills").Select(s => s.Value ?? "").Where(s => s.Length > 0).ToList();
            if (fields.TryGetValue("card", out YamlNode? card))
            {
                if (card is YamlMappingNode map)
                {
                    foreach (KeyValuePair<YamlNode, YamlNode> pair in map.Children)
                    {
                        string key = (pair.Key as YamlScalarNode)?.Value ?? "";
                        if (pair.Value is YamlScalarNode value && key.Length > 0) employee.Card[key] = value.Value ?? "";
                        else Error(document, pair.Value, path + ".card." + key, "Each Agent Card override is a field name and a text.");
                    }
                }
                else
                {
                    Error(document, card, path + ".card", "card is a mapping of Agent Card fields to their text.");
                }
            }

            if (fields.TryGetValue("routing", out YamlNode? routing)) employee.Routing = ReadRouting(document, routing, path + ".routing");
            if (fields.TryGetValue("authority", out YamlNode? authority))
            {
                List<YamlMappingNode> entries = Items(document, authority, path + ".authority");
                for (int index = 0; index < entries.Count; index++)
                    employee.Authority.Add(ReadAuthority(document, entries[index], path + ".authority[" + index + "]"));
            }

            if (fields.TryGetValue("standingOrders", out YamlNode? orders))
            {
                List<YamlMappingNode> entries = Items(document, orders, path + ".standingOrders");
                for (int index = 0; index < entries.Count; index++)
                    employee.StandingOrders.Add(ReadStandingOrder(document, entries[index], path + ".standingOrders[" + index + "]"));
            }

            if (fields.TryGetValue("envelope", out YamlNode? envelopes))
            {
                List<YamlMappingNode> entries = Items(document, envelopes, path + ".envelope");
                for (int index = 0; index < entries.Count; index++)
                    employee.Envelopes.Add(ReadEnvelope(document, entries[index], path + ".envelope[" + index + "]"));
            }

            if (employee.Executive && !String.IsNullOrEmpty(employee.Manager))
                document.Error(path + ".manager", "An executive answers to a person, not to a manager. Remove manager, or executive.");
            return employee;
        }

        private static ManifestStandingOrder ReadStandingOrder(ManifestDocument document, YamlMappingNode node, string path)
        {
            Dictionary<string, YamlNode> fields = Fields(document, node, path, ManifestFields.StandingOrder);
            ManifestStandingOrder order = new ManifestStandingOrder
            {
                Title = (Text(document, fields, path, "title") ?? "").Trim(),
                Objective = Text(document, fields, path, "objective"),
                Healthy = Text(document, fields, path, "healthy"),
                MayDo = Text(document, fields, path, "mayDo"),
                EscalateTo = Text(document, fields, path, "escalateTo"),
                Schedule = FieldEnum<StandingOrderScheduleEnum>(document, fields, path, "schedule"),
                MinIntervalMinutes = Int(document, fields, path, "minIntervalMinutes"),
                MaxIntervalMinutes = Int(document, fields, path, "maxIntervalMinutes"),
                CronExpression = Text(document, fields, path, "cronExpression"),
                TimeZone = Text(document, fields, path, "timeZone"),
                Action = FieldEnum<StandingOrderActionEnum>(document, fields, path, "action"),
                Vessel = Text(document, fields, path, "vessel"),
                Pipeline = Text(document, fields, path, "pipeline"),
                WorkEmployee = Text(document, fields, path, "workEmployee"),
                WorkDuty = FieldEnum<DutyEnum>(document, fields, path, "workDuty"),
                Instructions = Text(document, fields, path, "instructions"),
                CatchUp = FieldEnum<WakeCatchUpEnum>(document, fields, path, "catchUp"),
                State = FieldEnum<StandingOrderStateEnum>(document, fields, path, "state")
            };
            if (order.Title.Length == 0) document.Error(path, "The standing order has no title. An apply matches orders by title.");
            if (String.IsNullOrWhiteSpace(order.Objective)) document.Error(path, "The standing order has no objective: what the employee looks after.");
            if (order.State.HasValue && order.State != StandingOrderStateEnum.Draft && order.State != StandingOrderStateEnum.Active) document.Error(path + ".state", "state is Draft or Active.");
            return order;
        }

        private static ManifestEnvelope ReadEnvelope(ManifestDocument document, YamlMappingNode node, string path)
        {
            Dictionary<string, YamlNode> fields = Fields(document, node, path, ManifestFields.Envelope);
            ManifestEnvelope envelope = new ManifestEnvelope
            {
                Duty = FieldEnum<DutyEnum>(document, fields, path, "duty"),
                Tier = FieldEnum<CaptainTierEnum>(document, fields, path, "tier"),
                MaxFiles = Int(document, fields, path, "maxFiles"),
                MaxSteps = Int(document, fields, path, "maxSteps"),
                MaxContextTokens = Int(document, fields, path, "maxContextTokens"),
                Reason = Text(document, fields, path, "reason")
            };
            if (fields.TryGetValue("capabilities", out YamlNode? capabilities))
                envelope.Capabilities = Scalars(document, capabilities, path + ".capabilities").Select(c => (c.Value ?? "").Trim().ToLowerInvariant()).Where(c => c.Length > 0).ToList();
            if (envelope.MaxFiles == null && envelope.MaxSteps == null && envelope.MaxContextTokens == null && envelope.Capabilities.Count == 0)
                document.Error(path, "The envelope sets no limit. Give it maxFiles, maxSteps, maxContextTokens or capabilities.");
            Range(document, envelope.MaxFiles, WorkerEnvelopeRules.MaxCount, path, "maxFiles");
            Range(document, envelope.MaxSteps, WorkerEnvelopeRules.MaxCount, path, "maxSteps");
            Range(document, envelope.MaxContextTokens, WorkerEnvelopeRules.MaxContextTokens, path, "maxContextTokens");
            foreach (string capability in envelope.Capabilities.Where(c => !WorkerEnvelopeRules.KnownTools.Contains(c)))
                document.Error(path + ".capabilities", "Unknown capability " + capability + ". Use " + String.Join(" or ", WorkerEnvelopeRules.KnownTools) + ".");
            return envelope;
        }

        private static void Range(ManifestDocument document, int? value, int max, string path, string name)
        {
            if (value.HasValue && (value.Value < 1 || value.Value > max)) document.Error(path + "." + name, name + " is between 1 and " + max + ".");
        }

        private static ManifestRouting? ReadRouting(ManifestDocument document, YamlNode node, string path)
        {
            if (!(node is YamlMappingNode map))
            {
                Error(document, node, path, "routing is a mapping with fields such as defaultCaptain and captainPriorities.");
                return null;
            }

            Mark(document, map, path);
            Dictionary<string, YamlNode> fields = Fields(document, map, path, ManifestFields.Routing);
            ManifestRouting routing = new ManifestRouting
            {
                DefaultCaptain = Text(document, fields, path, "defaultCaptain"),
                SelectionStrategy = FieldEnum<CaptainSelectionStrategyEnum>(document, fields, path, "selectionStrategy"),
                PriorityAvailability = FieldEnum<EmployeePriorityAvailabilityEnum>(document, fields, path, "priorityAvailability"),
                PriorityExhaustion = FieldEnum<EmployeePriorityExhaustionEnum>(document, fields, path, "priorityExhaustion"),
                FirstResponseTimeoutMs = Int(document, fields, path, "firstResponseTimeoutMs"),
                StageBudgetMinutes = Int(document, fields, path, "stageBudgetMinutes"),
                OverrunAction = FieldEnum<StageOverrunActionEnum>(document, fields, path, "overrunAction")
            };
            routing.CaptainPriorities = Matchers(document, fields, path, "captainPriorities");
            routing.Ladder = Matchers(document, fields, path, "ladder");
            return routing;
        }

        private static List<ManifestCaptainMatcher> Matchers(ManifestDocument document, Dictionary<string, YamlNode> fields, string path, string name)
        {
            List<ManifestCaptainMatcher> matchers = new List<ManifestCaptainMatcher>();
            if (!fields.TryGetValue(name, out YamlNode? node)) return matchers;
            List<YamlMappingNode> entries = Items(document, node, path + "." + name);
            for (int index = 0; index < entries.Count; index++)
            {
                string at = path + "." + name + "[" + index + "]";
                Dictionary<string, YamlNode> row = Fields(document, entries[index], at, ManifestFields.Matcher);
                ManifestCaptainMatcher matcher = new ManifestCaptainMatcher
                {
                    Captain = Text(document, row, at, "captain"),
                    Login = Text(document, row, at, "login"),
                    Runtime = FieldEnum<AgentRuntimeEnum>(document, row, at, "runtime"),
                    Model = Text(document, row, at, "model"),
                    Endpoint = Text(document, row, at, "endpoint"),
                    MinimumTier = FieldEnum<CaptainTierEnum>(document, row, at, "minimumTier")
                };
                if (matcher.Captain == null && matcher.Login == null && matcher.Runtime == null && matcher.Model == null && matcher.Endpoint == null && matcher.MinimumTier == null)
                    document.Error(at, "The row matches every captain. Give it at least one of " + String.Join(", ", ManifestFields.Matcher) + ".");
                matchers.Add(matcher);
            }

            return matchers;
        }

        private static ManifestAuthorityRequest ReadAuthority(ManifestDocument document, YamlMappingNode node, string path)
        {
            Dictionary<string, YamlNode> fields = Fields(document, node, path, ManifestFields.Authority);
            ManifestAuthorityRequest request = new ManifestAuthorityRequest
            {
                Kind = FieldEnum<AuthorityKindEnum>(document, fields, path, "kind"),
                Delegable = Bool(document, fields, path, "delegable") ?? false,
                ParallelLimit = Int(document, fields, path, "parallelLimit"),
                HeadcountLimit = Int(document, fields, path, "headcountLimit"),
                DepthLimit = Int(document, fields, path, "depthLimit"),
                RetuneLimit = Int(document, fields, path, "retuneLimit"),
                RetunePeriodHours = Int(document, fields, path, "retunePeriodHours"),
                TrialRequired = Bool(document, fields, path, "trialRequired") ?? false,
                AfterUntrusted = Bool(document, fields, path, "afterUntrusted") ?? false,
                RatePerHour = Int(document, fields, path, "ratePerHour"),
                Reason = Text(document, fields, path, "reason")
            };
            if (!fields.ContainsKey("kind")) document.Error(path, "The authority request has no kind. Use one of " + String.Join(", ", Enum.GetNames<AuthorityKindEnum>()) + ".");
            if (fields.TryGetValue("scopes", out YamlNode? scopes))
            {
                List<YamlMappingNode> entries = Items(document, scopes, path + ".scopes");
                for (int index = 0; index < entries.Count; index++)
                {
                    string at = path + ".scopes[" + index + "]";
                    Dictionary<string, YamlNode> scope = Fields(document, entries[index], at, ManifestFields.Scope);
                    AuthorityScopeKindEnum? kind = FieldEnum<AuthorityScopeKindEnum>(document, scope, at, "kind");
                    string? value = Text(document, scope, at, "value");
                    if (!kind.HasValue || String.IsNullOrWhiteSpace(value)) document.Error(at, "A scope needs kind and value. value " + AuthorityScope.Any + " reaches everything of the kind.");
                    else request.Scopes.Add(new AuthorityScope(kind.Value, value.Trim()));
                }
            }

            return request;
        }

        private static ManifestTeamConnection ReadConnection(ManifestDocument document, YamlMappingNode node, string path)
        {
            Dictionary<string, YamlNode> fields = Fields(document, node, path, ManifestFields.TeamConnection);
            ManifestTeamConnection connection = new ManifestTeamConnection { Reason = Text(document, fields, path, "reason") };
            if (fields.TryGetValue("between", out YamlNode? between))
                connection.Between = Scalars(document, between, path + ".between").Select(s => (s.Value ?? "").Trim()).ToList();
            if (connection.Between.Count != 2 || connection.Between.Any(n => n.Length == 0))
                document.Error(path + ".between", "between names the two employees at the top of the subtrees it joins.");
            return connection;
        }

        private static void CheckNames(ManifestDocument document, OrganizationManifest manifest)
        {
            Dictionary<string, int> seen = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            for (int index = 0; index < manifest.Employees.Count; index++)
            {
                ManifestEmployee employee = manifest.Employees[index];
                if (employee.Name.Length == 0) continue;
                if (seen.TryGetValue(employee.Name, out int first))
                    document.Error("employees[" + index + "].name", "The name " + employee.Name + " is used twice; the first is on line " + document.LineOf("employees[" + first + "]") + ". Names are unique.");
                else seen[employee.Name] = index;
                if (String.Equals(employee.Manager, employee.Name, StringComparison.OrdinalIgnoreCase))
                    document.Error("employees[" + index + "].manager", employee.Name + " cannot be its own manager.");
            }

            // A cycle among the managers the file names never reaches a top.
            for (int index = 0; index < manifest.Employees.Count; index++)
            {
                HashSet<string> chain = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                ManifestEmployee? current = manifest.Employees[index];
                while (current != null && !String.IsNullOrEmpty(current.Manager))
                {
                    if (!chain.Add(current.Name))
                    {
                        document.Error("employees[" + index + "].manager", "The managers of " + manifest.Employees[index].Name + " go round in a circle: " + String.Join(" -> ", chain) + ". One of them needs another manager.");
                        break;
                    }

                    current = seen.TryGetValue(current.Manager!, out int manager) ? manifest.Employees[manager] : null;
                }
            }
        }

        private static Dictionary<string, YamlNode> Fields(ManifestDocument document, YamlMappingNode node, string path, IReadOnlyList<string> known)
        {
            Mark(document, node, path);
            Dictionary<string, YamlNode> fields = new Dictionary<string, YamlNode>(StringComparer.Ordinal);
            foreach (KeyValuePair<YamlNode, YamlNode> pair in node.Children)
            {
                string key = (pair.Key as YamlScalarNode)?.Value ?? "";
                string at = path.Length == 0 ? key : path + "." + key;
                Mark(document, pair.Key, at);
                if (known.Contains(key, StringComparer.Ordinal))
                {
                    fields[key] = pair.Value;
                    continue;
                }

                string? near = known.FirstOrDefault(k => String.Equals(k, key, StringComparison.OrdinalIgnoreCase))
                    ?? known.Where(k => Distance(k.ToLowerInvariant(), key.ToLowerInvariant()) <= (key.Length < 5 ? 1 : 2)).OrderBy(k => Distance(k.ToLowerInvariant(), key.ToLowerInvariant())).FirstOrDefault();
                document.Error(at, "Unknown field " + key + "." + (near != null ? " Did you mean " + near + "?" : " Known fields here: " + String.Join(", ", known) + "."));
            }

            return fields;
        }

        private static List<YamlMappingNode> Items(ManifestDocument document, YamlNode node, string path)
        {
            List<YamlMappingNode> items = new List<YamlMappingNode>();
            if (!(node is YamlSequenceNode sequence))
            {
                if (!IsNull(node)) Error(document, node, path, path.Substring(path.LastIndexOf('.') + 1) + " is a list. Start each entry with a dash.");
                return items;
            }

            Mark(document, sequence, path);
            for (int index = 0; index < sequence.Children.Count; index++)
            {
                YamlNode child = sequence.Children[index];
                if (child is YamlMappingNode map) items.Add(map);
                else Error(document, child, path + "[" + index + "]", "Each entry of " + path.Substring(path.LastIndexOf('.') + 1) + " is a mapping of fields.");
            }

            return items;
        }

        private static List<YamlScalarNode> Scalars(ManifestDocument document, YamlNode node, string path)
        {
            List<YamlScalarNode> items = new List<YamlScalarNode>();
            if (node is YamlScalarNode single && !IsNull(single))
            {
                Error(document, node, path, path.Substring(path.LastIndexOf('.') + 1) + " is a list. Write it as [a, b] or one entry per line starting with a dash.");
                return items;
            }

            if (!(node is YamlSequenceNode sequence)) return items;
            Mark(document, sequence, path);
            for (int index = 0; index < sequence.Children.Count; index++)
            {
                if (sequence.Children[index] is YamlScalarNode scalar && !IsNull(scalar)) items.Add(scalar);
                else Error(document, sequence.Children[index], path + "[" + index + "]", "Each entry of " + path.Substring(path.LastIndexOf('.') + 1) + " is a single value.");
            }

            return items;
        }

        private static string? Text(ManifestDocument document, Dictionary<string, YamlNode> fields, string path, string name)
        {
            if (!fields.TryGetValue(name, out YamlNode? node) || IsNull(node)) return null;
            if (node is YamlScalarNode scalar) return scalar.Value;
            Error(document, node, Join(path, name), name + " is a single value, not a list or a mapping.");
            return null;
        }

        private static bool? Bool(ManifestDocument document, Dictionary<string, YamlNode> fields, string path, string name)
        {
            string? text = Text(document, fields, path, name);
            if (text == null) return null;
            if (String.Equals(text, "true", StringComparison.OrdinalIgnoreCase)) return true;
            if (String.Equals(text, "false", StringComparison.OrdinalIgnoreCase)) return false;
            Error(document, fields[name], Join(path, name), name + " is true or false, not " + text + ".");
            return null;
        }

        private static int? Int(ManifestDocument document, Dictionary<string, YamlNode> fields, string path, string name)
        {
            string? text = Text(document, fields, path, name);
            if (text == null) return null;
            if (Int32.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out int value)) return value;
            Error(document, fields[name], Join(path, name), name + " is a whole number, not " + text + ".");
            return null;
        }

        private static T? FieldEnum<T>(ManifestDocument document, Dictionary<string, YamlNode> fields, string path, string name) where T : struct, Enum
        {
            if (!fields.TryGetValue(name, out YamlNode? node) || IsNull(node)) return null;
            if (node is YamlScalarNode scalar) return EnumOf<T>(document, scalar, Join(path, name), name);
            Error(document, node, Join(path, name), name + " is a single value.");
            return null;
        }

        private static T? EnumOf<T>(ManifestDocument document, YamlScalarNode node, string path, string name) where T : struct, Enum
        {
            string text = (node.Value ?? "").Trim();
            if (EnumNames.TryParse(text, true, out T value)) return value;
            Error(document, node, path, text + " is not a " + name + ". Use one of " + String.Join(", ", Enum.GetNames<T>()) + ".");
            return null;
        }

        private static bool IsNull(YamlNode node)
        {
            if (!(node is YamlScalarNode scalar)) return false;
            if (scalar.Style != ScalarStyle.Plain) return false;
            string value = scalar.Value ?? "";
            return value.Length == 0 || value == "~" || String.Equals(value, "null", StringComparison.OrdinalIgnoreCase);
        }

        private static void Mark(ManifestDocument document, YamlNode node, string path)
        {
            document.Mark(path, (int)node.Start.Line, (int)node.Start.Column);
        }

        private static void Error(ManifestDocument document, YamlNode node, string path, string message)
        {
            Mark(document, node, path);
            document.Error(path, message);
        }

        private static string Join(string path, string name)
        {
            return path.Length == 0 ? name : path + "." + name;
        }

        private static string Plain(YamlException ex)
        {
            string message = ex.InnerException?.Message ?? ex.Message;
            int close = message.IndexOf("): ", StringComparison.Ordinal);
            return close > 0 && message.StartsWith("(", StringComparison.Ordinal) ? message.Substring(close + 3) : message;
        }

        // Edits between two words, a swap of neighbours counting as one.
        private static int Distance(string a, string b)
        {
            int[,] d = new int[a.Length + 1, b.Length + 1];
            for (int i = 0; i <= a.Length; i++) d[i, 0] = i;
            for (int j = 0; j <= b.Length; j++) d[0, j] = j;
            for (int i = 1; i <= a.Length; i++)
            {
                for (int j = 1; j <= b.Length; j++)
                {
                    int cost = a[i - 1] == b[j - 1] ? 0 : 1;
                    d[i, j] = Math.Min(Math.Min(d[i - 1, j] + 1, d[i, j - 1] + 1), d[i - 1, j - 1] + cost);
                    if (i > 1 && j > 1 && a[i - 1] == b[j - 2] && a[i - 2] == b[j - 1]) d[i, j] = Math.Min(d[i, j], d[i - 2, j - 2] + 1);
                }
            }

            return d[a.Length, b.Length];
        }

        #endregion
    }
}
