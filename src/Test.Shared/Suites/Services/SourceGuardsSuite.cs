namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Text.RegularExpressions;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.ApiSurface;
    using Armada.Core.Authorization;
    using Armada.Core.Enums;
    using Armada.Core.Errors;
    using Test.Shared.Infrastructure;
    using Test.Shared.Infrastructure.ApiSurface;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// archive/V1_5_0_RELIABILITY_SIMPLICITY_PLAN.md RS-11.4: source scans that keep the Phase 3 to 5 simplifications in place. Nothing
    /// reads control markers back from a mission description or finds Architect slices by title (RS-3.2 to RS-3.4),
    /// Armada.Core does not decide by matching exception or error message text (RS-5.11), and only the Admiral
    /// dispatcher runs a dispatch pass (RS-4.5), and no type is a partial class (RS-11.1). Direct mission status writes are scanned by
    /// <c>Services.MissionTransitions</c> <c>no_direct_status_writes</c> (RS-3.6). The scans match patterns across whole
    /// projects and allow owners by the class a file declares, so moving code between files does not break them.
    /// </summary>
    public sealed class SourceGuardsSuite : IArmadaTestSuite
    {
        #region Public-Methods

        /// <summary>
        /// Build the descriptor.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>();

            cases.Add(Case("no_control_markers_read_from_description", "No code reads legacy control markers or matches mission description text, and no slice is found by title", () =>
            {
                List<string> offenders = new List<string>();
                foreach (SourceFile file in Sources(_ProductProjects))
                {
                    // The migration 133 backfill is the one reader of the old markers, and the tier-up renderer writes
                    // the prompt note that nothing reads back.
                    bool markerOwner = file.Declares("MissionTypedStateSchema") || file.Declares("TierUpMemoryRenderer");
                    // Prompt composition of the rework section, and Gemini tool descriptions (not missions).
                    bool descriptionOwner = file.Declares("ReworkPromptBuilder") || file.Declares("GeminiBuiltInToolInventoryReader");
                    for (int i = 0; i < file.Code.Length; i++)
                    {
                        string code = file.Code[i];
                        if (!markerOwner && IsLegacyMarker(code)) offenders.Add(file.Location(i));
                        if (!descriptionOwner && IsDescriptionMatch(code) && !IsAllowedDescriptionMatch(code)) offenders.Add(file.Location(i));
                        if (IsTitleLookup(code)) offenders.Add(file.Location(i));
                    }
                }

                AssertEqual(0, offenders.Count, "control state read from description or title text (use the typed mission columns and MissionNotes):\n" + String.Join("\n", offenders));
                AssertTrue(IsLegacyMarker("            if (mission.Description.Contains(\"## Tiered up to \")) return;"), "the scan recognizes the tier-up heading");
                AssertTrue(IsLegacyMarker("            bool done = text.Contains(MissionTypedStateSchema.LegacyFanOutCompleteMarker);"), "the scan recognizes a legacy marker constant");
                AssertTrue(IsDescriptionMatch("            if (worker.Description?.IndexOf(\"<!-- x -->\", StringComparison.Ordinal) >= 0) return;"), "the scan recognizes a description match");
                AssertTrue(IsTitleLookup("            Mission? slice = all.FirstOrDefault(m => m.Title == parsed.Title + \" [Worker]\");"), "the scan recognizes a title lookup");
                AssertFalse(IsDescriptionMatch("            string description = mission.Description ?? String.Empty;"), "reading a description is not a match");
                return Task.CompletedTask;
            }));

            cases.Add(Case("no_exception_message_matching_in_core", "Armada.Core decides by exception type, provider error code or exit status, not by message text", () =>
            {
                List<string> offenders = new List<string>();
                foreach (SourceFile file in Sources(new[] { "Armada.Core" }))
                    for (int i = 0; i < file.Code.Length; i++)
                        if (IsMessageMatch(file.Code[i]) && !IsAllowedMessageMatch(file.Code[i])) offenders.Add(file.Location(i));

                AssertEqual(0, offenders.Count, "message text matching in Armada.Core (use a typed exception, a provider error code or the exit status):\n" + String.Join("\n", offenders));
                AssertTrue(IsMessageMatch("            catch (DbException ex) when (ex.Message.Contains(\"unique\", StringComparison.OrdinalIgnoreCase))"), "the scan recognizes ex.Message.Contains");
                AssertTrue(IsMessageMatch("            if (inner?.Message?.IndexOf(\"identity\") >= 0) return;"), "the scan recognizes a null-conditional IndexOf");
                AssertTrue(IsMessageMatch("            if (Regex.IsMatch(ex.Message, \"timed out\")) return;"), "the scan recognizes a regex over a message");
                AssertFalse(IsMessageMatch("            _Logging.Warn(_Header + ex.Message);"), "logging a message is not a match");
                return Task.CompletedTask;
            }));

            cases.Add(Case("one_dispatcher", "Only the Admiral dispatcher opens a dispatch pass or assigns the Pending queue", () =>
            {
                List<string> offenders = new List<string>();
                foreach (SourceFile file in Sources(_ProductProjects))
                {
                    if (file.Declares("AdmiralService")) continue;
                    bool enumeratesPending = false;
                    bool assigns = false;
                    for (int i = 0; i < file.Code.Length; i++)
                    {
                        string code = file.Code[i];
                        // The MissionService facade forwards IMissionService members to the class that owns them.
                        if (file.Declares("MissionService") && _FacadeForward.IsMatch(code)) continue;
                        if (_BeginDispatchPassCall.IsMatch(code) && !_MethodDeclaration.IsMatch(code)) offenders.Add(file.Location(i) + " (dispatch pass)");
                        if (_DispatchPendingDeclaration.IsMatch(code)) offenders.Add(file.Location(i) + " (second dispatcher)");
                        if (_PendingEnumeration.IsMatch(code)) enumeratesPending = true;
                        if (_TryAssignCall.IsMatch(code) && !_MethodDeclaration.IsMatch(code)) assigns = true;
                    }

                    if (enumeratesPending && assigns) offenders.Add(file.Relative + " enumerates Pending missions and assigns them (a second dispatch loop)");
                }

                AssertEqual(0, offenders.Count, "dispatch outside AdmiralService (raise a dispatch wake instead):\n" + String.Join("\n", offenders));
                AssertTrue(_DispatchPendingDeclaration.IsMatch("        public async Task<bool> DispatchPendingMissionsAsync(CancellationToken token = default)"), "the scan recognizes a dispatch loop declaration");
                AssertTrue(_TryAssignCall.IsMatch("                    await TryAssignAsync(mission, vessel, token).ConfigureAwait(false);"), "the scan recognizes an assignment");
                AssertFalse(_TryAssignCall.IsMatch("                    await _Missions.TryAssignOwnerAsync(mission).ConfigureAwait(false);"), "other methods are not assignments");
                return Task.CompletedTask;
            }));

            cases.Add(Case("id_prefixes_unique", "Every id prefix names one kind of record: no two files declare the same one (AG-0.21)", () =>
            {
                Dictionary<string, SortedSet<string>> declared = IdPrefixDeclarations(Sources(_ProductProjects));
                List<string> offenders = new List<string>();
                foreach (KeyValuePair<string, SortedSet<string>> prefix in declared)
                    if (prefix.Value.Count > 1 && !_SharedIdPrefixes.Contains(prefix.Key)) offenders.Add(prefix.Key + " in " + String.Join(", ", prefix.Value));

                AssertEqual(0, offenders.Count, "id prefixes declared in more than one file (choose another, from the name table in archive/AGENTS_PLAN.md):\n" + String.Join("\n", offenders));
                foreach (string known in new[] { "msn_", "emp_", "csc_", "trn_", "sto_", "art_" })
                    AssertTrue(declared.ContainsKey(known), "the scan finds " + known);
                foreach (string shared in _SharedIdPrefixes)
                    AssertTrue(declared.TryGetValue(shared, out SortedSet<string>? owners) && owners.Count > 1, shared + " is still shared, so its exception is still needed");
                AssertFalse(_IdPrefixDeclaration.IsMatch("            if (id.StartsWith(\"msn_\")) return;"), "reading a prefix does not declare it");
                return Task.CompletedTask;
            }));

            cases.Add(Case("codes_are_registered", "Every code a caller can receive is in ErrorCodeRegistry, and a planned code is not raised yet (AG-0.29)", () =>
            {
                List<string> offenders = new List<string>();
                HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
                foreach (SourceFile file in Sources(_ProductProjects))
                {
                    bool catalog = file.Relative.EndsWith("/VesselImportCodes.cs", StringComparison.Ordinal) || file.Relative.EndsWith("/VesselImportCategorizationCodes.cs", StringComparison.Ordinal);
                    for (int i = 0; i < file.Code.Length; i++)
                    {
                        List<Match> matches = _CodeDeclaration.Matches(file.Code[i]).Concat(_CodeArgument.Matches(file.Code[i])).ToList();
                        if (catalog) matches.AddRange(_CatalogCode.Matches(file.Code[i]));
                        foreach (Match match in matches)
                        {
                            string code = match.Groups["code"].Value;
                            seen.Add(code);
                            if (_CodesWithNoCaller.Contains(code)) continue;
                            ErrorCodeEntry? entry = ErrorCodeRegistry.Find(code);
                            if (entry == null) offenders.Add(code + " at " + file.Location(i));
                            else if (entry.PlannedBy != null) offenders.Add(code + " at " + file.Location(i) + " is raised, so remove " + entry.PlannedBy + " from its row");
                        }
                    }
                }

                AssertEqual(0, offenders.Count, "codes missing from ErrorCodeRegistry:\n" + String.Join("\n", offenders));
                foreach (string known in new[] { "DuplicateEntity", "InvalidJsonValue", "RuntimeLoginBusy", "BatchBusy" })
                    AssertTrue(seen.Contains(known), "the scan finds " + known);
                foreach (string exempt in _CodesWithNoCaller)
                    AssertTrue(seen.Contains(exempt), exempt + " still exists, so its exemption is still needed");
                return Task.CompletedTask;
            }));

            cases.Add(Case("no_partial_classes", "No type is split across partial files, except the Avalonia windows the XAML compiler generates the other half of", () =>
            {
                List<string> offenders = new List<string>();
                foreach (SourceFile file in Sources(_AllCSharpProjects))
                {
                    bool xamlOwner = file.Relative.StartsWith("Armada.Harbor/", StringComparison.Ordinal)
                        && (file.Declares("App") || file.Declares("MainWindow") || file.Declares("AboutWindow"));
                    if (xamlOwner) continue;
                    for (int i = 0; i < file.Code.Length; i++)
                        if (_PartialDeclaration.IsMatch(file.Code[i])) offenders.Add(file.Location(i));
                }

                AssertEqual(0, offenders.Count, "partial type declarations (split the type into collaborating classes, one per file):\n" + String.Join("\n", offenders));
                AssertTrue(_PartialDeclaration.IsMatch("    public sealed partial class ArmadaClient"), "the scan recognizes a partial class");
                AssertTrue(_PartialDeclaration.IsMatch("    internal partial record Foo"), "the scan recognizes a partial record");
                AssertFalse(_PartialDeclaration.IsMatch("            // the partial class as it was"), "a comment is not a declaration");
                return Task.CompletedTask;
            }));

            cases.Add(Case("no_private_reflection_in_tests", "Tests call internal members directly instead of reaching private Armada members through reflection (R17-3.5)", () =>
            {
                List<string> offenders = new List<string>();
                foreach (SourceFile file in Sources(new[] { "Test.Shared" }))
                {
                    if (_PrivateReflectionAllowed.Contains(file.Relative)) continue;
                    if (file.Relative == "Test.Shared/Suites/Services/SourceGuardsSuite.cs") continue;
                    for (int i = 0; i < file.Code.Length; i++)
                        if (_PrivateReflection.IsMatch(file.Code[i])) offenders.Add(file.Location(i));
                }

                AssertEqual(0, offenders.Count, "non-public reflection in tests (make the member internal; Test.Shared sees internals):\n" + String.Join("\n", offenders));
                string flag = "BindingFlags." + "NonPublic";
                AssertTrue(_PrivateReflection.IsMatch("typeof(X).GetMethod(\"Y\", " + flag + " | BindingFlags.Instance)"), "the scan recognizes non-public binding flags");
                AssertTrue(_PrivateReflection.IsMatch("typeof(X).GetField(\"_Y\")"), "the scan recognizes a private field by name");
                AssertTrue(_PrivateReflection.IsMatch("typeof(X).GetNested" + "Type(\"Y\")"), "the scan recognizes a nested type lookup");
                AssertFalse(_PrivateReflection.IsMatch("typeof(X).GetProperty(\"Name\")"), "public property lookup is not flagged");
                foreach (string allowed in _PrivateReflectionAllowed)
                    AssertTrue(File.Exists(Path.Combine(ApiSurfaceFiles.FindRepositoryRoot(), "src", allowed)), "allowlisted file exists: " + allowed);
                return Task.CompletedTask;
            }));

            cases.Add(Case("named_suites_exist", "Every suite the smoke list, a workflow or a script names exists, so removing one cannot break the landing gate or leave a CI step empty (AG-11.13)", () =>
            {
                string root = ApiSurfaceFiles.FindRepositoryRoot();
                HashSet<string> known = new HashSet<string>(StringComparer.Ordinal);
                foreach (string file in Directory.GetFiles(Path.Combine(root, "src", "Test.Shared", "Suites"), "*.cs", SearchOption.AllDirectories))
                    foreach (Match match in _SuiteIdLiteral.Matches(File.ReadAllText(file))) known.Add(match.Groups["id"].Value);

                List<string> unknown = new List<string>();
                int named = 0;
                foreach (Match match in _SmokeListEntry.Matches(File.ReadAllText(Path.Combine(root, "src", "Test.Smoke", "SmokeSuites.cs"))))
                {
                    named++;
                    if (!known.Contains(match.Groups["id"].Value)) unknown.Add("SmokeSuites.cs: " + match.Groups["id"].Value);
                }

                List<string> callers = new List<string>(Directory.GetFiles(Path.Combine(root, ".github", "workflows"), "*.yml"));
                callers.AddRange(Directory.GetFiles(Path.Combine(root, "scripts"), "*.sh", SearchOption.AllDirectories));
                foreach (string file in callers)
                    foreach (Match match in _SuitesArgument.Matches(File.ReadAllText(file)))
                        foreach (string prefix in match.Groups["ids"].Value.Split(',', StringSplitOptions.RemoveEmptyEntries))
                        {
                            named++;
                            if (!known.Any(id => id.StartsWith(prefix, StringComparison.Ordinal))) unknown.Add(Path.GetFileName(file) + ": " + prefix);
                        }

                AssertEqual(0, unknown.Count, "suites that do not exist:\n" + String.Join("\n", unknown));
                AssertTrue(named > 100, "the scan reads the lists: " + named);
                return Task.CompletedTask;
            }));

            cases.Add(Case("no_behavior_keyed_on_employee_name", "No code decides by a built-in employee's name: it asks DutyCatalog for the duty, which only DutyResolver reads from a name (AG-1.3)", () =>
            {
                List<string> offenders = new List<string>();
                foreach (SourceFile file in Sources(_DutyProjects))
                {
                    if (!_EmployeeNameOwners.Contains(file.Relative))
                        foreach (int line in EmployeeNameBehaviorScanner.FindComparisons(file.Code)) offenders.Add(file.Location(line));
                    if (!file.Relative.StartsWith("Armada.Core/Database/", StringComparison.Ordinal) && file.Relative != "Armada.Core/Services/DutyResolver.cs")
                        foreach (int line in EmployeeNameBehaviorScanner.FindResolutions(file.Code)) offenders.Add(file.Location(line));
                }

                AssertEqual(0, offenders.Count, "behavior keyed on an employee's name (compare the duty from DutyResolver, or read its DutyCatalog row):\n" + String.Join("\n", offenders));
                foreach (string keyed in new[]
                {
                    "if (LegacyPersonaDuties.Matches(mission.EmployeeName, LegacyPersonaDuties.Judge)) return;",
                    "if (String.Equals(mission.EmployeeName?.Trim(), \"Test Engineer\", StringComparison.OrdinalIgnoreCase)) return;",
                    "if (String.Equals(name,\n    \"Judge\", StringComparison.Ordinal)) return;",
                    "if (mission.EmployeeName == \"Worker\") return;",
                    "if (LegacyPersonaDuties.Architect != employee) return;",
                    "if (employee is \"Linter\" or \"Judge\") return;",
                    "case LegacyPersonaDuties.Recorder:",
                    "if (employee.Name == BuiltInEmployeeNames.Ceo) return;",
                    "if (mission.EmployeeName == \"Software Engineer\") return;",
                    "    LegacyPersonaDuties.Worker => 1,",
                    "if (employee == DutyCatalog.BuiltInEmployeeName(DutyEnum.Judge)) return;"
                })
                    AssertEqual(1, EmployeeNameBehaviorScanner.FindComparisons(keyed.Split('\n')).Count, "the scan recognizes: " + keyed);
                foreach (string plain in new[]
                {
                    "string employee = mission.EmployeeName ?? LegacyPersonaDuties.Worker;",
                    "if (String.Equals(rule, outcome.EmployeeName ?? LegacyPersonaDuties.Worker, StringComparison.OrdinalIgnoreCase)) return;",
                    "if (LegacyPersonaDuties.Matches(captain.PreferredEmployee, employee.Name)) return;",
                    "if (DutyResolver.Of(mission) == DutyEnum.Judge) return;",
                    "rework.EmployeeName = DutyCatalog.BuiltInEmployeeName(DutyEnum.Build);"
                })
                    AssertEqual(0, EmployeeNameBehaviorScanner.FindComparisons(new[] { plain }).Count, "the scan passes: " + plain);
                AssertEqual(1, EmployeeNameBehaviorScanner.FindResolutions(new[] { "DutyEnum duty = LegacyPersonaDuties.DutyFor(mission.EmployeeName);" }).Count, "the scan recognizes a second name lookup");
                foreach (string owner in _EmployeeNameOwners)
                    AssertTrue(File.Exists(Path.Combine(ApiSurfaceFiles.FindRepositoryRoot(), "src", owner)), "allowlisted file exists: " + owner);
                return Task.CompletedTask;
            }));

            cases.Add(Case("no_removed_names_in_quotes", "No product code but its readers of 1.x data names a removed tool, command, event or setting (AG-11.9)", () =>
            {
                // A plain word, such as restore, means other things too, so only names with a separator are looked for.
                HashSet<string> kept = ApiSurfaceFiles.LoadBaseline().WebSocket.Commands.ToHashSet(StringComparer.Ordinal);
                HashSet<string> names = RetiredSurface.Entries
                    .Where(e => e.Kind is RetiredSurfaceKindEnum.Tool or RetiredSurfaceKindEnum.WebSocketCommand or RetiredSurfaceKindEnum.Event or RetiredSurfaceKindEnum.Setting)
                    .Select(e => e.Name).Where(n => n.IndexOfAny(new[] { '_', '.', '-' }) > 0 && !kept.Contains(n)).ToHashSet(StringComparer.Ordinal);
                AssertTrue(names.Count > 100, "names to look for: " + names.Count);
                string[] readers = new[] { "Armada.Core/ApiSurface/RetiredSurface.cs", "Armada.Core/ApiSurface/ToolSuccessor.cs", "Armada.Core/Settings/SettingsNameMove.cs", "Armada.Core/Settings/SettingsSecretSlot.cs" };
                List<string> offenders = new List<string>();
                foreach (SourceFile file in Sources(_AllProductProjects).Where(f => !readers.Contains(f.Relative) && !f.Relative.StartsWith("Armada.Core/Database/", StringComparison.Ordinal)))
                    for (int i = 0; i < file.Code.Length; i++)
                        foreach (Match quoted in Regex.Matches(file.Code[i], "\"([A-Za-z0-9_.\\-]+)\""))
                            if (names.Contains(quoted.Groups[1].Value)) offenders.Add(file.Location(i) + " (" + quoted.Groups[1].Value + ")");
                AssertEqual(0, offenders.Count, "removed names in product code (use the replacement in RetiredSurface.cs):\n" + String.Join("\n", offenders));
                return Task.CompletedTask;
            }));

            cases.Add(Case("no_removed_names", "No product code holds a name 2.0 removed, and no removed route, tool or command is registered (AG-1.15, AG-1.19)", () =>
            {
                List<string> offenders = new List<string>();
                foreach (SourceFile file in Sources(_AllProductProjects))
                    for (int i = 0; i < file.Code.Length; i++)
                    {
                        string? name = RemovedNameScanner.Find(file.Relative, file.Code[i]);
                        if (name != null) offenders.Add(file.Location(i) + " (" + name + ")");
                    }

                AssertEqual(0, offenders.Count, "removed names in product code (use the replacement in RetiredSurface.cs):\n" + String.Join("\n", offenders));

                HashSet<string> removed = RetiredSurface.Entries.Where(e => e.InEffect).Select(e => e.Kind + " " + e.Name).ToHashSet(StringComparer.Ordinal);
                List<string> registered = RouteAuthorizationRegistry.GetDeclaredRoutes().Select(r => RetiredSurfaceKindEnum.Route + " " + r)
                    .Concat(McpToolAuthorizationRegistry.GetDeclaredTools().Select(t => RetiredSurfaceKindEnum.Tool + " " + t)).Where(removed.Contains).ToList();
                AssertEqual("", String.Join(", ", registered), "removed routes and tools that are registered");

                AssertEqual("PersonaName", RemovedNameScanner.Find("Armada.Core/Models/Mission.cs", "public string PersonaName { get; set; }"));
                AssertEqual("personas", RemovedNameScanner.Find("Armada.Server/Routes/X.cs", "Add(\"GET\", \"/api/v1/personas\");"));
                AssertEqual("maxEscalations", RemovedNameScanner.Find("Armada.Core/X.cs", "string key = \"maxEscalations\";"));
                AssertNull(RemovedNameScanner.Find("Armada.Core/X.cs", "string text = \"a personal token\"; EscalationRule rule = Impersonate();"), "other words pass");
                AssertEqual("PageNumber", RemovedNameScanner.Find("Armada.Server/X.cs", "int page = query.PageNumber;"));
                AssertEqual("\"pageSize\"", RemovedNameScanner.Find("Armada.Server/X.cs", "args.Add(\"pageSize\");"));
                AssertEqual("--page-size", RemovedNameScanner.Find("Armada.Helm/X.cs", "[CommandOption(\"--page-size\")]"));
                AssertNull(RemovedNameScanner.Find("Armada.Core/X.cs", "int limit = CollectionLimits.MaxPageSize;"), "the size bounds keep their name");
                return Task.CompletedTask;
            }));

            cases.Add(Case("settings_paths_exist", "Text that sends a person to Settings names a tab and a section that exist, in the clients, the server and the translations (AG-13.4)", () =>
            {
                string src = Path.Combine(ApiSurfaceFiles.FindRepositoryRoot(), "src");
                SettingsPathScanner scanner = new SettingsPathScanner(File.ReadAllText(Path.Combine(src, "Armada.Dashboard", "src", "lib", "settingsLayout.ts")));
                AssertTrue(scanner.Tabs.TryGetValue("Security", out List<string>? sections) && sections.Contains("Vault"), "the layout is read");

                List<string> offenders = new List<string>();
                int read = 0;
                foreach (string path in ProductTextFiles(src))
                {
                    read++;
                    string[] lines = File.ReadAllLines(path);
                    for (int i = 0; i < lines.Length; i++)
                        if (scanner.IsStale(lines[i])) offenders.Add(Path.GetRelativePath(src, path).Replace('\\', '/') + ":" + (i + 1));
                }

                AssertTrue(read > 1000, "the product's files are read: " + read);
                AssertEqual(0, offenders.Count, "text that names a place in Settings that does not exist (write Settings > Tab > Section, see settingsLayout.ts):\n" + String.Join("\n", offenders));
                foreach (string stale in new[] { "t('in Settings, Vault.')", "\"(Settings, Credentials)\"", "\"Settings > Import\"", "\"Settings > Vault\"", "\"Settings > Access > Vault\"", "<b>Settings &gt; Chat</b>", "\"Settings > Access. Or Settings > Users\"" })
                    AssertTrue(scanner.IsStale(stale), "the scan recognizes: " + stale);
                foreach (string plain in new[] { "\"Settings > Security > Vault.\"", "\"(Settings > Access)\"", "\"Settings > Server > Vessel Import\"", "\"open Settings, Webhooks\"", "\"in Harbor > Settings > Repositories\"", "/// Settings, Vault.", "new Store(rig.Settings, Vault)" })
                    AssertFalse(scanner.IsStale(plain), "the scan passes: " + plain);
                return Task.CompletedTask;
            }));

            cases.Add(Case("runtime_switches_cover_antigravity", "Every switch over AgentRuntimeEnum has an Antigravity arm, so the runtime never falls through to a default by accident", () =>
            {
                List<string> offenders = new List<string>();
                foreach (SourceFile file in Sources(_RuntimeSwitchProjects))
                    foreach (int line in RuntimeSwitchScanner.FindSwitchesMissing(file.Code, "AgentRuntimeEnum.Antigravity"))
                        offenders.Add(file.Location(line));

                AssertEqual(0, offenders.Count, "switches over AgentRuntimeEnum without an AgentRuntimeEnum.Antigravity arm (add one, even if it does what the default does):\n" + String.Join("\n", offenders));
                string[] missing = new[]
                {
                    "        switch (runtime)",
                    "        {",
                    "            case AgentRuntimeEnum.Pi: return \"pi\";",
                    "            default: return null;",
                    "        }"
                };
                AssertEqual(1, RuntimeSwitchScanner.FindSwitchesMissing(missing, "AgentRuntimeEnum.Antigravity").Count, "the scan recognizes a switch statement without the arm");
                string[] expression = new[]
                {
                    "        return runtime switch",
                    "        {",
                    "            AgentRuntimeEnum.Codex => \"{x}\",",
                    "            _ => \"y\"",
                    "        };"
                };
                AssertEqual(1, RuntimeSwitchScanner.FindSwitchesMissing(expression, "AgentRuntimeEnum.Antigravity").Count, "the scan recognizes a switch expression without the arm, ignoring braces in strings");
                string[] covered = new[]
                {
                    "        switch (runtime)",
                    "        {",
                    "            case AgentRuntimeEnum.Pi:",
                    "            case AgentRuntimeEnum.Antigravity: return true;",
                    "            default: return false;",
                    "        }"
                };
                AssertEqual(0, RuntimeSwitchScanner.FindSwitchesMissing(covered, "AgentRuntimeEnum.Antigravity").Count, "a switch with the arm passes");
                string[] other = new[]
                {
                    "        switch (status)",
                    "        {",
                    "            case MissionStatusEnum.Pending: return 1;",
                    "            default: return 0;",
                    "        }"
                };
                AssertEqual(0, RuntimeSwitchScanner.FindSwitchesMissing(other, "AgentRuntimeEnum.Antigravity").Count, "a switch over another enum is ignored");
                return Task.CompletedTask;
            }));

            cases.Add(Case("every_launch_binds_runtime_login", "Every runtime StartAsync call site binds the captain's runtime login first (ML-2.5)", () =>
            {
                List<string> offenders = new List<string>();
                int launchSites = 0;
                foreach (SourceFile file in Sources(_ProductProjects))
                {
                    int lastBind = -1;
                    int lastStart = -1;
                    for (int i = 0; i < file.Code.Length; i++)
                    {
                        string code = file.Code[i];
                        if (_LoginBindCall.IsMatch(code) && !_MethodDeclaration.IsMatch(code)) lastBind = i;
                        if (!_RuntimeStartCall.IsMatch(code) || _MethodDeclaration.IsMatch(code)) continue;
                        launchSites++;
                        if (lastBind <= lastStart) offenders.Add(file.Location(i));
                        lastStart = i;
                    }
                }

                AssertEqual(0, offenders.Count, "runtime launches that skip RuntimeLoginBinding (call RuntimeLoginBinding.BindAsync with the factory's LoginResolver before StartAsync):\n" + String.Join("\n", offenders));
                AssertTrue(launchSites >= 7, "the scan finds the known launch sites (" + launchSites + "; planning and refinement launches left in 2.0.0)");
                AssertTrue(_RuntimeStartCall.IsMatch("                processId = await runtime.StartAsync("), "the scan recognizes a launch");
                AssertTrue(_LoginBindCall.IsMatch("                await Armada.Runtimes.Logins.RuntimeLoginBinding.BindAsync(runtime, captain, resolver, token).ConfigureAwait(false);"), "the scan recognizes a bind");
                AssertFalse(_RuntimeStartCall.IsMatch("                await _FleetActionRunner.StartAsync(token).ConfigureAwait(false);"), "other StartAsync calls are not launches");
                return Task.CompletedTask;
            }));

            cases.Add(Case("test_logins_stay_out_of_home", "No test login directory or managed root is under ~, $HOME, %USERPROFILE% or the real home directory; TestLoginPaths.HostForm is the one text-only exception", () =>
            {
                List<string> offenders = new List<string>();
                string home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
                bool checkHome = !String.IsNullOrWhiteSpace(home) && home.Length > 3;
                foreach (SourceFile file in Sources(new[] { "Test.Shared" }))
                {
                    if (file.Relative.EndsWith("/TestLoginPaths.cs", StringComparison.Ordinal)) continue;
                    if (file.Relative.EndsWith("/SourceGuardsSuite.cs", StringComparison.Ordinal)) continue;
                    for (int i = 0; i < file.Code.Length; i++)
                    {
                        string code = file.Code[i];
                        if (IsHomeLoginPath(code)) offenders.Add(file.Location(i));
                        else if (checkHome && code.Contains("\"" + home, StringComparison.Ordinal)) offenders.Add(file.Location(i));
                    }
                }

                // Host-side login directories in E2E and client contract suites always point at a temp directory.
                foreach (SourceFile file in Sources(new[] { "Test.Shared" }))
                {
                    if (!file.Relative.Contains("/Suites/E2E/", StringComparison.Ordinal) && !file.Relative.Contains("/Suites/Client/", StringComparison.Ordinal)) continue;
                    for (int i = 0; i < file.Code.Length; i++)
                        if (file.Code[i].Contains("TestLoginPaths.HostForm(", StringComparison.Ordinal)) offenders.Add(file.Location(i) + " (HostForm in a live-server suite: use TestLoginPaths.For)");
                }

                AssertEqual(0, offenders.Count, "test logins under the real home (use TestLoginPaths.For, or TestLoginPaths.HostForm for path text only):\n" + String.Join("\n", offenders));
                AssertTrue(IsHomeLoginPath("                login.ConfigDirectory = \"~/.armada/logins/iso-\" + suffix;"), "the scan recognizes a ~ directory");
                AssertTrue(IsHomeLoginPath("                settings.RuntimeLogins.ManagedRoot = \"$HOME/.armada/logins\";"), "the scan recognizes a $HOME root");
                AssertTrue(IsHomeLoginPath("                new { Name = \"x\", ConfigDirectory = \"%USERPROFILE%\\\\logins\" }"), "the scan recognizes %USERPROFILE%");
                AssertTrue(IsHomeLoginPath("            string json = \"{\\\"ConfigDirectory\\\":\\\"~/.armada/logins/work\\\"}\";"), "the scan recognizes a directory inside JSON text");
                AssertTrue(IsHomeLoginPath("                HelmCliRun run = await Run(stub, \"--config-dir\", \"~/.armada/logins/a\");"), "the scan recognizes a CLI argument");
                AssertTrue(IsHomeLoginPath("                login.ConfigDirectory = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), \"x\");"), "the scan recognizes the profile folder");
                AssertFalse(IsHomeLoginPath("                login.ConfigDirectory = TestLoginPaths.For(\"iso-\" + suffix);"), "a temp directory passes");
                return Task.CompletedTask;
            }));

            return new TestSuiteDescriptor(
                suiteId: "Services.SourceGuards",
                displayName: "Source Guards",
                cases: cases);
        }

        #endregion

        #region Private-Members

        // Where text that people read is written, and folders that hold build output or tests.
        private static readonly HashSet<string> _TextExtensions = new HashSet<string>(StringComparer.Ordinal) { ".cs", ".ts", ".tsx", ".axaml", ".json" };
        private static readonly HashSet<string> _SkippedFolders = new HashSet<string>(StringComparer.Ordinal) { "node_modules", "bin", "obj", "dist", "out", "test", "__tests__", "wwwroot" };
        private static readonly string[] _ProductProjects = new[] { "Armada.Core", "Armada.Server", "Armada.Runtimes" };

        private static readonly string[] _AllProductProjects = new[]
        {
            "Armada.Benchmark", "Armada.Client", "Armada.Core", "Armada.DemoSeed", "Armada.Gate", "Armada.Harbor", "Armada.Helm", "Armada.LoadGenerator",
            "Armada.Onboarding", "Armada.PerfSeed", "Armada.Proxy", "Armada.Publisher", "Armada.Runtimes", "Armada.Server", "Armada.Tui"
        };

        private static readonly string[] _RuntimeSwitchProjects = new[]
        {
            "Armada.Client", "Armada.Core", "Armada.Gate", "Armada.Harbor", "Armada.Helm", "Armada.Runtimes", "Armada.Server", "Armada.Tui"
        };

        private static readonly string[] _DutyProjects = new[]
        {
            "Armada.Client", "Armada.Core", "Armada.Gate", "Armada.Harbor", "Armada.Helm", "Armada.Runtimes", "Armada.Server", "Armada.Tui"
        };

        // Files that may compare with a built-in name, with why.
        private static readonly HashSet<string> _EmployeeNameOwners = new HashSet<string>(StringComparer.Ordinal)
        {
            // Turns a 1.x name into its duty, for the upgrade and the resolver.
            "Armada.Core/Database/LegacyPersonaDuties.cs",
            // Renames stored TestEngineer stages of older builds to the current name.
            "Armada.Core/Services/PipelineSeedService.cs"
        };

        private static readonly string[] _AllCSharpProjects = new[]
        {
            "Armada.Benchmark", "Armada.Client", "Armada.Core", "Armada.Gate", "Armada.Harbor", "Armada.Helm", "Armada.LoadGenerator",
            "Armada.PerfSeed", "Armada.Proxy", "Armada.Publisher", "Armada.Runtimes", "Armada.Server", "Armada.Tui",
            "Test.Automated", "Test.Nunit", "Test.Shared", "Test.Smoke", "Test.Xunit"
        };

        // Non-public binding flags, a member looked up by a private-field name, or a nested type looked up by name.
        private static readonly Regex _PrivateReflection = new Regex(@"BindingFlags\.NonPublic|\.Get(Field|Property|Method)\(\s*""_|\.GetNestedType\(", RegexOptions.Compiled);

        // Files whose reflection is the subject of the test, with why.
        private static readonly HashSet<string> _PrivateReflectionAllowed = new HashSet<string>(StringComparer.Ordinal)
        {
            // Scans every field of the tenants screen to prove a generated secret is not kept in any of them.
            "Test.Shared/Suites/Tui/ActivitySystem/TuiAdminSuite.cs"
        };

        /// <summary>
        /// An id prefix where it is declared: an IdPrefix constant, an id generator call, a record's base constructor, or
        /// an inline prefix joined to a new value.
        /// </summary>
        // A code in a constant, for example ErrorCode = "DuplicateEntity".
        private static readonly Regex _CodeDeclaration = new Regex(@"const string \w*Code = ""(?<code>[A-Za-z_-]+)""", RegexOptions.Compiled);

        // A literal code handed to an error, for example McpToolError.Conflict(busy.Message, "RuntimeLoginBusy").
        private static readonly Regex _CodeArgument = new Regex(@"(?:McpToolError(?:\.\w+)?\(.*,\s*|ErrorDetail\()""(?<code>[A-Z][a-z]+(?:[A-Z][a-z]+)+)""", RegexOptions.Compiled);
        private static readonly Regex _CatalogCode = new Regex(@"const string \w+ = ""(?<code>\w+)""", RegexOptions.Compiled);

        // Codes in constants that never reach a caller of the Admiral: what a built-in tool tells the model that called it,
        // a message on the Harbor link, the state of a usage probe, and the detail beside a wait reason.
        private static readonly HashSet<string> _CodesWithNoCaller = new HashSet<string>(StringComparer.Ordinal)
        {
            "line_number_prefix", "invalid_parameter", "runtime-login-unavailable", "GeminiQuotaUnavailable", "UnsupportedOpenCode",
            "ClaudeQuotaUnavailable", "judge_strength", "context_too_small"
        };

        private static readonly Regex _IdPrefixDeclaration = new Regex(
            @"(?:IdPrefix\s*=\s*|Generate\w*\(|\bbase\()""(?<prefix>[a-z]{2,5}_)""|""(?<prefix>[a-z]{2,5}_)""\s*\+\s*(?:Guid|Convert)\b",
            RegexOptions.Compiled | RegexOptions.CultureInvariant);

        /// <summary>
        /// Prefixes written in two files for the same kind of record: runbook steps, account cooldowns and token usage.
        /// </summary>
        private static readonly HashSet<string> _SharedIdPrefixes = new HashSet<string>(StringComparer.Ordinal) { "rbs_", "ucc_", "tku_" };

        private static readonly Regex _SuiteIdLiteral = new Regex(@"""(?<id>[A-Z]\w+(\.\w+)+)""", RegexOptions.Compiled);
        private static readonly Regex _SmokeListEntry = new Regex(@"^\s+""(?<id>[A-Z][\w.]+)"",?\s*$", RegexOptions.Compiled | RegexOptions.Multiline);
        private static readonly Regex _SuitesArgument = new Regex(@"--suites[ =]""?(?<ids>[A-Z][\w.,]+)", RegexOptions.Compiled);
        private static readonly Regex _PartialDeclaration = new Regex(@"^\s*((public|internal|private|protected|sealed|static|abstract|readonly|unsafe|file)\s+)*partial\s+(class|record|struct|interface)\s+\w+", RegexOptions.Compiled);

        private static readonly Regex _LegacyMarker = new Regex(@"## Tiered up to|ARMADA:ARCHITECT-HANDOFF|armada:fanout-complete|\bLegacy(TieredUpHeading|ArchitectHandoffMarker|FanOutCompleteMarker)\b", RegexOptions.Compiled | RegexOptions.IgnoreCase);
        private static readonly Regex _DescriptionMatch = new Regex(@"\b[dD]escription\w*\??\.(Contains|IndexOf|LastIndexOf|StartsWith|EndsWith)\(|Regex\.\w+\([^;]*[dD]escription", RegexOptions.Compiled);
        private static readonly Regex _TitleLookup = new Regex(@"Title\s*==[^;]*\[(Worker|Judge|Architect)\]|\[(Worker|Judge|Architect)\]""\s*==", RegexOptions.Compiled);
        private static readonly Regex _MessageMatch = new Regex(@"Message\??\.(Contains|IndexOf|LastIndexOf|StartsWith|EndsWith)\(|Regex\.\w+\([^;]*\.Message\b", RegexOptions.Compiled);
        private static readonly Regex _FacadeForward = new Regex(@"^\s*=>\s*_Context\.\w+\.\w+\(", RegexOptions.Compiled);
        private static readonly Regex _BeginDispatchPassCall = new Regex(@"\bBeginDispatchPass\s*\(", RegexOptions.Compiled);
        private static readonly Regex _DispatchPendingDeclaration = new Regex(@"\bTask(<[^>]+>)?\s+Dispatch\w*Pending\w*Async\s*\(", RegexOptions.Compiled);
        private static readonly Regex _PendingEnumeration = new Regex(@"EnumerateByStatusAsync\(\s*MissionStatusEnum\.Pending\b", RegexOptions.Compiled);
        private static readonly Regex _TryAssignCall = new Regex(@"\bTryAssignAsync\s*\(", RegexOptions.Compiled);
        private static readonly Regex _RuntimeStartCall = new Regex(@"\b\w*[Rr]untime\w*\.StartAsync\s*\(", RegexOptions.Compiled);
        private static readonly Regex _LoginBindCall = new Regex(@"\bRuntimeLoginBinding\.(BindAsync|Bind|BindHarborRequest)\s*\(", RegexOptions.Compiled);
        private static readonly Regex _LoginPathLine = new Regex(@"ConfigDirectory|ManagedRoot|configDirectory|managedRoot|--config-dir|--managed-root", RegexOptions.Compiled);
        private static readonly Regex _HomeLiteral = new Regex(@"(""|\\"")\s*(~|\$HOME|%USERPROFILE%)", RegexOptions.Compiled);
        private static readonly Regex _MethodDeclaration = new Regex(@"^\s*(public|internal|private|protected)?\s*(static\s+)?(async\s+)?(Task|IDisposable|bool)\S*\s+\w+\s*\(", RegexOptions.Compiled);

        // Description reads that stay: the "Touch only <files>" scope line is the operator's own instruction in the brief,
        // not state Armada wrote, so reading it is not a control marker.
        private static readonly string[] _AllowedDescriptionMatches = new[]
        {
            "_ScopedFilesDirectiveRegex.Matches(description)"
        };

        // Matches that stay, each with the reason no typed signal exists. Keyed by the matched code, not the file, so
        // they survive the code moving between files.
        private static readonly string[] _AllowedMessageMatches = new[]
        {
            // A Harbor error frame carries only the Harbor's text; a typed reason needs a Harbor protocol change.
            "harborFailure.HarborMessage.Contains(\"not installed\"",
            // RuntimeProviderError.Message is the provider's parsed error body, not an exception; some providers report
            // an exhausted quota only there, after ErrorType, the reset time and Retry-After were checked.
            "error.Message.Contains(\"insufficient_quota\""
        };

        #endregion

        #region Private-Methods

        private static bool IsHomeLoginPath(string code)
        {
            if (!_LoginPathLine.IsMatch(code)) return false;
            return _HomeLiteral.IsMatch(code) || code.Contains("SpecialFolder.UserProfile", StringComparison.Ordinal) || code.Contains("SpecialFolder.Personal", StringComparison.Ordinal);
        }

        private static bool IsLegacyMarker(string code)
        {
            return _LegacyMarker.IsMatch(code);
        }

        private static bool IsDescriptionMatch(string code)
        {
            return _DescriptionMatch.IsMatch(code);
        }

        private static bool IsAllowedDescriptionMatch(string code)
        {
            return _AllowedDescriptionMatches.Any(allowed => code.Contains(allowed, StringComparison.Ordinal));
        }

        private static bool IsTitleLookup(string code)
        {
            return _TitleLookup.IsMatch(code);
        }

        private static bool IsMessageMatch(string code)
        {
            return _MessageMatch.IsMatch(code);
        }

        private static bool IsAllowedMessageMatch(string code)
        {
            return _AllowedMessageMatches.Any(allowed => code.Contains(allowed, StringComparison.Ordinal));
        }

        private static Dictionary<string, SortedSet<string>> IdPrefixDeclarations(IEnumerable<SourceFile> files)
        {
            Dictionary<string, SortedSet<string>> declared = new Dictionary<string, SortedSet<string>>(StringComparer.Ordinal);
            foreach (SourceFile file in files)
                foreach (string code in file.Code)
                    foreach (Match match in _IdPrefixDeclaration.Matches(code))
                    {
                        string prefix = match.Groups["prefix"].Value;
                        if (!declared.TryGetValue(prefix, out SortedSet<string>? owners))
                        {
                            owners = new SortedSet<string>(StringComparer.Ordinal);
                            declared[prefix] = owners;
                        }

                        owners.Add(file.Relative);
                    }
            return declared;
        }

        private static List<SourceFile> Sources(IEnumerable<string> projects)
        {
            string src = Path.Combine(ApiSurfaceFiles.FindRepositoryRoot(), "src");
            List<SourceFile> files = new List<SourceFile>();
            foreach (string project in projects)
                foreach (string path in Directory.EnumerateFiles(Path.Combine(src, project), "*.cs", SearchOption.AllDirectories))
                {
                    string relative = Path.GetRelativePath(src, path).Replace('\\', '/');
                    if (relative.Contains("/obj/") || relative.Contains("/bin/")) continue;
                    files.Add(new SourceFile(relative, File.ReadAllLines(path)));
                }
            return files;
        }

        private static IEnumerable<string> ProductTextFiles(string directory)
        {
            foreach (string path in Directory.EnumerateFiles(directory))
            {
                string name = Path.GetFileName(path);
                // The parity lists are notes for developers.
                if (name == "parity.json" || name.Contains(".test.", StringComparison.Ordinal)) continue;
                if (_TextExtensions.Contains(Path.GetExtension(name))) yield return path;
            }

            foreach (string child in Directory.EnumerateDirectories(directory))
            {
                string name = Path.GetFileName(child);
                if (_SkippedFolders.Contains(name) || name.StartsWith("Test.", StringComparison.Ordinal)) continue;
                foreach (string path in ProductTextFiles(child)) yield return path;
            }
        }

        private static TestCaseDescriptor Case(string caseId, string displayName, Func<Task> body)
        {
            return new TestCaseDescriptor(
                suiteId: "Services.SourceGuards",
                caseId: caseId,
                displayName: displayName,
                executeAsync: (CancellationToken ct) => body(),
                tags: new List<string> { TestTags.Positive });
        }

        #endregion
    }
}
