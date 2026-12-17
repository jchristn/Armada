namespace Armada.Tui.Screens.Build
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Client;
    using Armada.Client.Models;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Armada.Tui.Screens.Kit;
    using Armada.Tui.Screens.Operations;
    using Armada.Tui.Screens.Organization;
    using Armada.Tui.Services;
    using Armada.Tui.Widgets;

    /// <summary>
    /// The dashboard's Create Captain / Edit Captain dialog: name, runtime, model, inference endpoint (API Endpoint
    /// captains), reasoning effort, capability tier, the auto-approve switch (CLI runtimes), the CLI tool permission policy
    /// (Inherit, Refuse, Approve in Armada, Bypass; admins only, Bypass after the strong warning, saved through its own
    /// endpoint on edit), the Mux fields (config
    /// directory, endpoint with discovery and refresh, base URL, adapter type, temperature, max tokens, system prompt
    /// path, approval policy), the runtime login picker (ML-8.5: "Host default login" first, then the logins of the
    /// chosen harness on the captain's host, which is its credential Harbor or the Admiral), and system instructions;
    /// the captain page adds the allowed duties. Runtime options are written the way <c>lib/mux.ts</c> and <c>lib/captainApproval.ts</c>
    /// write them. Edits send the full record so fields the form does not show are kept.
    /// </summary>
    public static class CaptainForm
    {
        #region Public-Members

        /// <summary>
        /// The picker's label for the host default login.
        /// </summary>
        public const string HostDefaultLabel = "Host default login";

        /// <summary>
        /// Default hint of the runtime login picker.
        /// </summary>
        public const string LoginHint = "The vendor account this captain runs as. Host default login uses whatever the host is signed into, as before 1.6.0.";

        /// <summary>
        /// Runtimes offered by the create and list edit form, in the dashboard's order.
        /// </summary>
        public static readonly AgentRuntimeEnum[] Runtimes = new AgentRuntimeEnum[] { AgentRuntimeEnum.ClaudeCode, AgentRuntimeEnum.Codex, AgentRuntimeEnum.Gemini, AgentRuntimeEnum.Cursor, AgentRuntimeEnum.Mux, AgentRuntimeEnum.OpenCode, AgentRuntimeEnum.Pi, AgentRuntimeEnum.Antigravity, AgentRuntimeEnum.ApiEndpoint };

        #endregion

        #region Public-Methods

        /// <summary>
        /// True for runtimes launched as a CLI with an auto-approve flag (<c>supportsAutoApproveSwitch</c>).
        /// </summary>
        /// <param name="runtime">Runtime, or null.</param>
        /// <returns>True when supported.</returns>
        public static bool SupportsAutoApprove(AgentRuntimeEnum? runtime)
        {
            switch (runtime)
            {
                case AgentRuntimeEnum.ClaudeCode:
                case AgentRuntimeEnum.Codex:
                case AgentRuntimeEnum.Gemini:
                case AgentRuntimeEnum.Cursor:
                case AgentRuntimeEnum.Mux:
                case AgentRuntimeEnum.OpenCode:
                case AgentRuntimeEnum.Pi:
                case AgentRuntimeEnum.Antigravity:
                    return true;
                default:
                    return false;
            }
        }

        /// <summary>
        /// The dashboard's runtime option label.
        /// </summary>
        /// <param name="runtime">Runtime.</param>
        /// <returns>Label.</returns>
        public static string RuntimeLabel(AgentRuntimeEnum runtime)
        {
            if (runtime == AgentRuntimeEnum.ClaudeCode) return "Claude Code";
            if (runtime == AgentRuntimeEnum.ApiEndpoint) return "API Endpoint";
            if (runtime == AgentRuntimeEnum.Pi) return "pi";
            return runtime.ToString();
        }

        /// <summary>
        /// Build runtime options JSON from the Mux fields and the auto-approve switch (<c>buildMuxRuntimeOptionsJson</c>
        /// then <c>applyAutoApprove</c>).
        /// </summary>
        /// <param name="runtime">Runtime, or null.</param>
        /// <param name="mux">Mux options (used only for the Mux runtime).</param>
        /// <param name="autoApprove">Auto-approve switch.</param>
        /// <returns>JSON or null.</returns>
        public static string? RuntimeOptionsJson(AgentRuntimeEnum? runtime, MuxCaptainOptions mux, bool autoApprove)
        {
            string? json = runtime == AgentRuntimeEnum.Mux ? CaptainRuntimeOptions.Serialize(mux) : null;
            bool effective = autoApprove || !SupportsAutoApprove(runtime);
            return CaptainRuntimeOptions.WithAutoApprove(json, effective ? (bool?)null : false);
        }

        /// <summary>
        /// The dashboard's duplicate payload for a captain.
        /// </summary>
        /// <param name="captain">Captain.</param>
        /// <returns>New captain body.</returns>
        public static Captain DuplicatePayload(Captain captain)
        {
            if (captain == null) throw new ArgumentNullException(nameof(captain));
            Captain copy = new Captain(BuildText.DuplicateName(captain.Name), captain.Runtime);
            copy.SystemInstructions = captain.SystemInstructions;
            copy.Model = captain.Model;
            copy.MaxConcurrency = captain.MaxConcurrency;
            copy.FirstResponseTimeoutMs = captain.FirstResponseTimeoutMs;
            copy.StageBudgetMinutes = captain.StageBudgetMinutes;
            copy.OverrunAction = captain.OverrunAction;
            copy.AllowedDuties = captain.AllowedDuties;
            copy.RuntimeOptionsJson = captain.RuntimeOptionsJson;
            return copy;
        }

        /// <summary>
        /// Open the dialog.
        /// </summary>
        /// <param name="screen">Owning screen.</param>
        /// <param name="editing">Captain to edit, or null to create.</param>
        /// <param name="detail">True for the captain page's form (adds allowed duties and Custom).</param>
        /// <param name="saved">Called on the loop with the saved captain.</param>
        /// <returns>The dialog.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="screen"/> is null.</exception>
        public static OpsFormDialog Open(OpsScreen screen, Captain? editing, bool detail, Action<Captain?> saved)
        {
            if (screen == null) throw new ArgumentNullException(nameof(screen));
            LocalizationService loc = screen.Context.Loc;
            OpsFormDialog dialog = screen.NewForm(editing != null ? "Edit Captain" : "Create Captain", "Save");
            dialog.WidthRatio = 0.8;

            InputField name = new InputField();
            name.Value = editing?.Name ?? "";
            name.Validator = v => String.IsNullOrWhiteSpace(v) ? "Name is required." : null;

            List<AgentRuntimeEnum> runtimes = Runtimes.ToList();
            if (detail) runtimes.Add(AgentRuntimeEnum.Custom);
            AgentRuntimeEnum? currentRuntime = editing?.Runtime;
            if (currentRuntime != null && !runtimes.Contains(currentRuntime.Value)) runtimes.Add(currentRuntime.Value);
            SelectField<AgentRuntimeEnum?> runtime = screen.NewSelect("Runtime", runtimes.Select(r => new SelectOption<AgentRuntimeEnum?>(r, RuntimeLabel(r))).ToList(), "Select runtime...");
            runtime.Required = true;
            if (currentRuntime != null) runtime.SetValue(currentRuntime);

            SelectField<string> usageEnabled = screen.NewSelect("Capture account usage", new List<SelectOption<string>> { new SelectOption<string>("inherit", loc.T("Inherit (enabled)")), new SelectOption<string>("true", loc.T("Enabled")), new SelectOption<string>("false", loc.T("Disabled")) });
            usageEnabled.SetValue(editing?.UsageCaptureEnabled?.ToString().ToLowerInvariant() ?? "inherit");
            SelectField<string> usageMode = screen.NewSelect("Capture mode", new List<SelectOption<string>> { new SelectOption<string>("Auto", loc.T("Auto")), new SelectOption<string>("Disabled", loc.T("Disabled")), new SelectOption<string>("Custom", loc.T("Custom executable")) });
            usageMode.SetValue(editing?.UsageCaptureMode.ToString() ?? "Auto");
            InputField usageInterval = new InputField { Value = (editing?.UsageCaptureIntervalSeconds ?? 300).ToString(CultureInfo.InvariantCulture) };
            usageInterval.Validator = text => Int32.TryParse(text, out int seconds) && seconds >= 60 && seconds <= 86400 ? null : loc.T("Interval must be a whole number of seconds from 60 to 86400.");
            SelectField<string> usageHarbor = screen.NewSelect("Credential Harbor", new List<SelectOption<string>> { new SelectOption<string>("", loc.T("Automatic (current dock or standalone Admiral)")) });
            if (editing?.UsageCaptureHarborId != null)
                usageHarbor.Options.Add(new SelectOption<string>(editing.UsageCaptureHarborId, editing.UsageCaptureHarborId));
            usageHarbor.SetValue(editing?.LaunchHarborId ?? "");
            InputField usageCommand = new InputField { Value = editing?.UsageCaptureCommand ?? "" };

            SelectField<string> login = screen.NewSelect("Runtime login", new List<SelectOption<string>> { new SelectOption<string>("", loc.T(HostDefaultLabel)) });
            login.SetValue(editing?.LoginId ?? "");
            List<RuntimeLogin> logins = new List<RuntimeLogin>();
            bool loginsLoaded = false;
            bool applyingLogins = false;
            string currentLogin = editing?.LoginId ?? "";

            InputField model = new InputField();
            model.Value = editing?.Model ?? "";
            model.Placeholder = "e.g., gpt-5.4-mini";

            SelectField<string> endpoint = screen.NewSelect("Inference Endpoint", new List<SelectOption<string>>(), "Select an inference endpoint...");
            List<ModelEndpoint> inference = new List<ModelEndpoint>();

            SelectField<string> effort = screen.NewSelect("Reasoning effort", new List<SelectOption<string>>
            {
                new SelectOption<string>("", loc.T("Runtime default")),
                new SelectOption<string>("Off", loc.T("Off")),
                new SelectOption<string>("Minimal", loc.T("Minimal")),
                new SelectOption<string>("Low", loc.T("Low")),
                new SelectOption<string>("Medium", loc.T("Medium")),
                new SelectOption<string>("High", loc.T("High")),
            });
            effort.SetValue(editing?.ReasoningEffort?.ToString() ?? "");

            SelectField<string> tier = screen.NewSelect("Capability tier", new List<SelectOption<string>>
            {
                new SelectOption<string>("", loc.T("Auto (classify from model)")),
                new SelectOption<string>("Economy", loc.T("Economy")),
                new SelectOption<string>("Standard", loc.T("Standard")),
                new SelectOption<string>("Premium", loc.T("Premium")),
            });
            tier.SetValue(editing?.Tier?.ToString() ?? "");

            bool canManagePolicy = screen.Context.Session.IsGlobalAdmin || screen.Context.Session.IsTenantAdmin;
            CliPermissionPolicyEnum? storedPolicy = editing?.CliPermissionPolicy;
            SelectField<string> cliPolicy = screen.NewSelect("CLI tool permissions", Armada.Tui.Approvals.CliPermissionPolicyChoice.Options(loc, true, null, canManagePolicy, storedPolicy));
            cliPolicy.SetValue(Armada.Tui.Approvals.CliPermissionPolicyChoice.ValueOf(storedPolicy));
            cliPolicy.CanFocus = canManagePolicy;
            Armada.Tui.Approvals.CliPermissionPolicyChoice.GuardBypass(screen.Context, cliPolicy, () => canManagePolicy);

            InputField concurrency = new InputField { Value = editing?.MaxConcurrency.ToString(CultureInfo.InvariantCulture) ?? "" };
            concurrency.Validator = value => String.IsNullOrWhiteSpace(value) || (Int32.TryParse(value, out int n) && n >= 1 && n <= 256) ? null : "Enter 1 to 256, or leave blank for the default.";
            StageTimeInputs stageTime = new StageTimeInputs(screen.Context, editing?.FirstResponseTimeoutMs, editing?.StageBudgetMinutes, editing?.OverrunAction);
            OpsCheckField active = new OpsCheckField("Active", editing?.Active ?? true);
            OpsCheckField autoApprove = new OpsCheckField("Auto-approve agent tool use (runs the CLI with its permission-bypass flag)", editing == null || CaptainRuntimeOptions.GetAutoApprove(editing));

            MuxCaptainOptions mux = (editing != null && editing.Runtime == AgentRuntimeEnum.Mux ? SafeMux(editing) : null) ?? new MuxCaptainOptions();
            InputField muxEndpoint = new InputField();
            muxEndpoint.Value = mux.Endpoint ?? "";
            muxEndpoint.Placeholder = "Required endpoint name";
            List<MuxEndpointInfo> discovered = new List<MuxEndpointInfo>();
            Button muxPick = new Button("Choose discovered endpoint", null);
            Button muxRefresh = new Button("Refresh Mux Endpoints", null);
            InputField muxBase = new InputField();
            muxBase.Value = mux.BaseUrl ?? "";
            muxBase.Placeholder = "Optional override";
            InputField muxAdapter = new InputField();
            muxAdapter.Value = mux.AdapterType ?? "";
            muxAdapter.Placeholder = "Optional override";
            InputField muxTemperature = new InputField();
            muxTemperature.Value = mux.Temperature.HasValue ? mux.Temperature.Value.ToString(CultureInfo.InvariantCulture) : "";
            muxTemperature.Placeholder = "Optional number";
            InputField muxMaxTokens = new InputField();
            muxMaxTokens.Value = mux.MaxTokens.HasValue ? mux.MaxTokens.Value.ToString(CultureInfo.InvariantCulture) : "";
            muxMaxTokens.Placeholder = "Optional integer";
            InputField muxPrompt = new InputField();
            muxPrompt.Value = mux.SystemPromptPath ?? "";
            muxPrompt.Placeholder = "Optional path";
            SelectField<string> muxPolicy = screen.NewSelect("Mux Approval Policy", new List<SelectOption<string>>
            {
                new SelectOption<string>("", loc.T("Default (auto)")),
                new SelectOption<string>("auto", "auto"),
                new SelectOption<string>("autoapprove", "autoapprove"),
                new SelectOption<string>("deny", "deny"),
                new SelectOption<string>("ask", "ask"),
            });
            muxPolicy.SetValue(mux.ApprovalPolicy ?? "");

            OpsTextArea instructions = new OpsTextArea();
            instructions.Text = editing?.SystemInstructions ?? "";
            instructions.Placeholder = "e.g., You are a testing specialist. Always run tests before committing...";
            instructions.ExternalEditor = (text, done) => screen.EditExternally(text, done);

            MultiSelectField<string> allowed = new MultiSelectField<string>();
            allowed.Options = Enum.GetValues<DutyEnum>().Select(duty => new SelectOption<string>(duty.ToString(), DutyText.Name(duty, loc.T))).ToList();
            allowed.Placeholder = loc.T("Any (no restriction)");
            allowed.PickerTitle = loc.T("Allowed duties");
            allowed.ModalHost = screen.Context.Modals;
            allowed.SetValues(editing?.AllowedDuties.Select(duty => duty.ToString()), false);

            dialog.AddField("Name", name);
            dialog.AddField("Runtime", runtime);
            dialog.AddField("Credential Harbor", usageHarbor, "The machine where this runtime is signed in: the Runtime login list below shows that host's logins, and usage is captured there even while idle.");
            // The hint wraps instead of ending in an ellipsis at 80 columns (UX2-T22).
            dialog.Form.Rows[dialog.Form.Rows.Count - 1].HintRows = 4;
            dialog.AddField("Runtime login", login, LoginHint);
            dialog.AddField("Model", model);
            dialog.AddField("Inference Endpoint", endpoint);
            dialog.AddField("Reasoning effort", effort);
            dialog.AddField("Capability tier", tier, detail ? "Missions requiring a tier route to captains at or above it. Leave on Auto to classify from the model name." : null);
            dialog.AddField("Maximum Concurrent Missions", concurrency, "CLI defaults to 1; ApiEndpoint and Mux to 4. Lowering capacity leaves running missions alone.");
            dialog.AddField(StageTimeInputs.FirstResponseLabel, stageTime.FirstResponse, StageTimeInputs.FirstResponseHint);
            dialog.AddField(StageTimeInputs.BudgetLabel, stageTime.Budget, StageTimeInputs.BudgetHint);
            dialog.AddField(StageTimeInputs.ActionLabel, stageTime.Action, StageTimeInputs.ActionHint);
            dialog.AddField("Active", active);
            dialog.AddField("Auto-approve", autoApprove);
            dialog.AddField("CLI tool permissions", cliPolicy, "How this captain handles shell commands, file edits, and fetches that need permission. Inherit: missions follow the auto-approve option when it is set, then the server default; Ask conversations use the server default (Settings > CLI Tool Permissions). A conversation can override it." + (canManagePolicy ? "" : " Only admins can change this."));
            dialog.AddField("Capture account usage", usageEnabled);
            dialog.AddField("Capture mode", usageMode);
            dialog.AddField("Requested interval", usageInterval);
            dialog.AddField("Custom command JSON", usageCommand);
            dialog.AddField("Mux Endpoint", muxEndpoint);
            dialog.AddField("", muxPick);
            dialog.AddField(" ", muxRefresh);
            dialog.AddField("Mux Base URL", muxBase);
            dialog.AddField("Mux Adapter Type", muxAdapter);
            dialog.AddField("Mux Temperature", muxTemperature);
            dialog.AddField("Mux Max Tokens", muxMaxTokens);
            dialog.AddField("Mux System Prompt Path", muxPrompt);
            dialog.AddField("Mux Approval Policy", muxPolicy);
            dialog.AddField("System Instructions", instructions, null, 5);
            if (detail)
            {
                dialog.AddField("Allowed duties", allowed, "The duties this captain may work on. A duty is the kind of work a stage asks for. With none chosen it takes any work.");
                dialog.Form.Rows[dialog.Form.Rows.Count - 1].HintRows = 3;
            }

            FormRow endpointRow = dialog.Form.Rows.First(r => ReferenceEquals(r.Field, endpoint));
            FormRow muxRow = dialog.Form.Rows.First(r => ReferenceEquals(r.Field, muxRefresh));
            FormRow modelRow = dialog.Form.Rows.First(r => ReferenceEquals(r.Field, model));
            FormRow muxEndpointRow = dialog.Form.Rows.First(r => ReferenceEquals(r.Field, muxEndpoint));
            FormRow loginRow = dialog.Form.Rows.First(r => ReferenceEquals(r.Field, login));
            Action applyLogins = () =>
            {
                string selected = currentLogin;
                List<RuntimeLogin> matching = LoginsFor(logins, runtime.Value, usageHarbor.Value);
                List<SelectOption<string>> options = new List<SelectOption<string>> { new SelectOption<string>("", loc.T(HostDefaultLabel)) };
                options.AddRange(matching.Select(l => new SelectOption<string>(l.Id, LoginLabel(l), loc.T(RuntimeLoginText.StatusWords(l.Status)))));
                if (selected.Length > 0 && !matching.Any(l => l.Id == selected))
                {
                    RuntimeLogin? other = logins.FirstOrDefault(l => l.Id == selected);
                    options.Add(new SelectOption<string>(selected, (other != null ? LoginLabel(other) : selected) + " " + loc.T("(another harness or host)")));
                }

                applyingLogins = true;
                login.Options = options;
                login.SetValue(selected);
                applyingLogins = false;
                login.Visible = runtime.Value == null || RuntimeLoginText.Harnesses.Contains(runtime.Value.Value);
                RuntimeLogin? chosen = matching.FirstOrDefault(l => l.Id == selected);
                if (!loginsLoaded) loginRow.Hint = loc.T("Loading logins...");
                else if (selected.Length > 0 && chosen == null) loginRow.Hint = loc.T("This login is for another harness or host; the server will refuse it. Pick a login on the captain's host, or change the credential Harbor.");
                else if (chosen != null) loginRow.Hint = RuntimeLoginText.Status(chosen, loc.T) + "  " + loc.T("on {{host}}", LocalizationArgs.Of("host", RuntimeLoginText.HostOf(chosen, null)));
                else if (matching.Count == 0) loginRow.Hint = loc.T("No logins for this harness on this host. Add one under Captains > Logins.");
                else loginRow.Hint = loc.T(LoginHint);
            };
            string muxHint = "";
            bool muxLoading = false;

            Action applyRuntime = () =>
            {
                AgentRuntimeEnum? r = runtime.Value;
                bool isMux = r == AgentRuntimeEnum.Mux;
                bool isApi = r == AgentRuntimeEnum.ApiEndpoint;
                model.Placeholder = isMux ? "Optional; overrides the mux endpoint model" : isApi ? "Optional; overrides the endpoint model" : "e.g., gpt-5.4-mini";
                // Mux and API endpoint captains name their endpoint in a separate field; Model only overrides its model.
                modelRow.Hint = isMux
                    ? "Optional model name passed to mux as --model, overriding the model saved on the mux endpoint (for example gpt-oss:20b). This is not the mux endpoint name: choose the endpoint in the Mux Endpoint field. Leave blank to use the endpoint's own model."
                    : isApi ? "Optional model name that overrides the model configured on the selected inference endpoint. Choose the endpoint itself in the Inference Endpoint field. Leave blank to use the endpoint's model." : null;
                muxEndpointRow.Hint = isMux ? "Name of a saved mux endpoint (as listed by mux endpoint list), passed to mux as --endpoint. The endpoint name goes here, not in Model; Model only overrides the model this endpoint serves." : null;
                endpoint.Visible = isApi;
                endpointRow.Hint = isApi && inference.Count == 0 ? "No inference endpoints configured. Add one under Configuration > Endpoints first." : null;
                autoApprove.Visible = SupportsAutoApprove(r);
                muxEndpoint.Visible = isMux;
                muxPick.Visible = isMux && discovered.Count > 0;
                muxRefresh.Visible = isMux;
                muxRow.Hint = isMux && muxHint.Length > 0 ? muxHint : null;
                muxBase.Visible = isMux;
                muxAdapter.Visible = isMux;
                muxTemperature.Visible = isMux;
                muxMaxTokens.Visible = isMux;
                muxPrompt.Visible = isMux;
                muxPolicy.Visible = isMux;
            };

            Func<string?> loginDirectory = () => logins.FirstOrDefault(l => l.Id == currentLogin)?.ConfigDirectory;
            Action loadMux = () => { };
            loadMux = () =>
            {
                if (runtime.Value != AgentRuntimeEnum.Mux || muxLoading) return;
                muxLoading = true;
                muxRefresh.Label = loc.T("Refreshing...");
                muxHint = loc.T("Loading saved Mux endpoints...");
                applyRuntime();
                // The endpoints are the ones the chosen login sees; without one, the host's own Mux configuration.
                string? dir = loginDirectory();
                screen.Call((c, t) => c.MuxEndpoints.ListAsync(String.IsNullOrEmpty(dir) ? null : dir, t), result =>
                {
                    muxLoading = false;
                    muxRefresh.Label = loc.T("Refresh Mux Endpoints");
                    if (result == null || !result.Success)
                    {
                        discovered.Clear();
                        string? message = result?.ErrorMessage;
                        if (String.IsNullOrEmpty(message)) message = result?.ErrorCode;
                        muxHint = String.IsNullOrEmpty(message) ? loc.T("Mux endpoint discovery failed.") : message!;
                    }
                    else
                    {
                        discovered.Clear();
                        discovered.AddRange(result.Objects ?? new List<MuxEndpointInfo>());
                        muxHint = discovered.Count == 0
                            ? loc.T("No saved Mux endpoints were found for this login.")
                            : loc.T("{{count}} saved Mux endpoint(s) available.", LocalizationArgs.Of("count", discovered.Count));
                    }

                    applyRuntime();
                    if (dir != loginDirectory()) loadMux();
                }, null, ex =>
                {
                    muxLoading = false;
                    muxRefresh.Label = loc.T("Refresh Mux Endpoints");
                    discovered.Clear();
                    muxHint = String.IsNullOrEmpty(ex.Message) ? loc.T("Mux endpoint discovery failed.") : ex.Message;
                    applyRuntime();
                });
            };

            muxRefresh.Pressed += (s, e) => loadMux();
            muxPick.Pressed += (s, e) =>
            {
                List<SelectOption<string>> options = discovered.Select(d => new SelectOption<string>(d.Name, d.Name, d.AdapterType + (String.IsNullOrEmpty(d.Model) ? "" : " (" + d.Model + ")"))).ToList();
                SelectField<string> picker = screen.NewSelect("Mux Endpoint", options);
                picker.ValueChanged += (s2, e2) =>
                {
                    if (!String.IsNullOrEmpty(picker.Value)) muxEndpoint.Value = picker.Value!;
                };
                picker.Open();
            };
            usageHarbor.ValueChanged += (s, e) => applyLogins();
            login.ValueChanged += (s, e) =>
            {
                if (applyingLogins) return;
                currentLogin = login.Value ?? "";
                applyLogins();
                loadMux();
            };
            runtime.ValueChanged += (s, e) =>
            {
                applyRuntime();
                applyLogins();
                if (runtime.Value == AgentRuntimeEnum.Mux && discovered.Count == 0) loadMux();
            };

            screen.Call((c, t) => c.Harbors.ListAsync(t), list =>
            {
                string selected = usageHarbor.Value ?? "";
                usageHarbor.Options = new List<SelectOption<string>> { new SelectOption<string>("", loc.T("Automatic (current dock or standalone Admiral)")) };
                foreach (Harbor host in list ?? new List<Harbor>())
                    if (host.TenantId == (editing?.TenantId ?? screen.Context.Session.Identity?.Tenant?.Id))
                        usageHarbor.Options.Add(new SelectOption<string>(host.Id, host.Name));
                if (selected.Length > 0 && !(list ?? new List<Harbor>()).Any(host => host.Id == selected))
                    usageHarbor.Options.Add(new SelectOption<string>(selected, selected));
                usageHarbor.SetValue(selected);
            }, null, ex =>
            {
                dialog.Form.Rows.First(row => ReferenceEquals(row.Field, usageHarbor)).Hint = loc.T("Credential Harbors could not be loaded.");
            });

            screen.Call((c, t) => c.ModelEndpoints.ListAsync(t), list =>
            {
                inference.Clear();
                inference.AddRange((list ?? new List<ModelEndpoint>()).Where(e => e.Kind == ModelEndpointKindEnum.Inference));
                endpoint.Options = inference.Select(e => new SelectOption<string>(e.Id, e.Name + " (" + e.Provider + (String.IsNullOrEmpty(e.Model) ? "" : " / " + e.Model) + ")")).ToList();
                endpoint.SetValue(editing?.ModelEndpointId ?? "");
                applyRuntime();
            }, null, ex =>
            {
                inference.Clear();
                applyRuntime();
            });

            screen.Call((c, t) => c.RuntimeLogins.ListAsync(new RuntimeLoginQuery { MaxResults = 1000 }, t), result =>
            {
                logins.Clear();
                logins.AddRange(result?.Objects ?? new List<RuntimeLogin>());
                loginsLoaded = true;
                applyLogins();
                if (currentLogin.Length > 0) loadMux();
            }, null, ex =>
            {
                loginsLoaded = true;
                applyLogins();
                loginRow.Hint = loc.T("Runtime logins could not be loaded; the captain keeps its current login.");
            });

            applyRuntime();
            applyLogins();
            if (runtime.Value == AgentRuntimeEnum.Mux) loadMux();

            dialog.Validate = () =>
            {
                AgentRuntimeEnum? r = runtime.Value;
                if (r == null) return loc.T("Select a runtime.");
                if (r == AgentRuntimeEnum.Mux && String.IsNullOrWhiteSpace(muxEndpoint.Value)) return loc.T("Mux captains require a named Mux endpoint.");
                if (r == AgentRuntimeEnum.ApiEndpoint && String.IsNullOrEmpty(endpoint.Value)) return loc.T("API-endpoint captains require an inference endpoint. Select one, or add it under Configuration > Endpoints.");
                return null;
            };

            dialog.Submit = d =>
            {
                AgentRuntimeEnum r = runtime.Value ?? AgentRuntimeEnum.ClaudeCode;
                Captain body = editing != null ? CopyOf(editing) : new Captain(name.Value.Trim());
                body.UsageCaptureHarborId = usageHarbor.Value;
                body.UsageCaptureEnabled = usageEnabled.Value == "inherit" ? null : usageEnabled.Value == "true";
                body.UsageCaptureIntervalSeconds = Int32.Parse(usageInterval.Value, CultureInfo.InvariantCulture);
                body.UsageCaptureMode = Enum.Parse<UsageCaptureModeEnum>(usageMode.Value!);
                body.UsageCaptureCommand = body.UsageCaptureMode == UsageCaptureModeEnum.Custom ? usageCommand.Value : null;
                body.Name = name.Value.Trim();
                body.Runtime = r;
                if (Int32.TryParse(concurrency.Value, out int maxConcurrency)) body.MaxConcurrency = maxConcurrency;
                body.FirstResponseTimeoutMs = stageTime.FirstResponseTimeoutMs;
                body.StageBudgetMinutes = stageTime.StageBudgetMinutes;
                body.OverrunAction = stageTime.OverrunAction;
                body.SystemInstructions = String.IsNullOrEmpty(instructions.Text) ? null : instructions.Text;
                body.Model = String.IsNullOrWhiteSpace(model.Value) ? null : model.Value.Trim();
                body.ModelEndpointId = r == AgentRuntimeEnum.ApiEndpoint && !String.IsNullOrEmpty(endpoint.Value) ? endpoint.Value : null;
                body.ReasoningEffort = Enum.TryParse<ReasoningEffortEnum>(effort.Value ?? "", out ReasoningEffortEnum re) ? re : (ReasoningEffortEnum?)null;
                body.Tier = Enum.TryParse<CaptainTierEnum>(tier.Value ?? "", out CaptainTierEnum ct) ? ct : (CaptainTierEnum?)null;
                bool loginApplies = RuntimeLoginText.Harnesses.Contains(r);
                body.LoginId = loginApplies && !String.IsNullOrEmpty(login.Value) ? login.Value : null;
                // A null LoginId is omitted from the body and the server keeps the stored login, so returning a bound
                // captain to the host default login takes a second, partial update that carries an empty LoginId.
                bool clearLogin = editing != null && editing.LoginId != null && body.LoginId == null;
                if (detail)
                {
                    body.AllowedDuties = allowed.Values.Select(duty => Enum.Parse<DutyEnum>(duty)).ToList();
                }

                MuxCaptainOptions options = new MuxCaptainOptions();
                options.SchemaVersion = 1;
                options.Endpoint = muxEndpoint.Value;
                options.BaseUrl = muxBase.Value;
                options.AdapterType = muxAdapter.Value;
                options.Temperature = Double.TryParse(muxTemperature.Value.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out double temp) ? temp : (double?)null;
                options.MaxTokens = Int32.TryParse(muxMaxTokens.Value.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out int max) ? max : (int?)null;
                options.SystemPromptPath = muxPrompt.Value;
                options.ApprovalPolicy = muxPolicy.Value;
                body.Active = active.Checked;
                body.RuntimeOptionsJson = RuntimeOptionsJson(r, options, autoApprove.Checked);
                CliPermissionPolicyEnum? chosenPolicy = Armada.Tui.Approvals.CliPermissionPolicyChoice.Parse(cliPolicy.Value);
                string label = body.Name;
                if (editing != null)
                {
                    // A captain update keeps the stored CLI tool permission policy; it changes through its own (admin)
                    // endpoint, after the update.
                    body.CliPermissionPolicy = storedPolicy;
                    Action<Captain?> finish = result =>
                    {
                        d.Complete();
                        screen.Toast(NotificationSeverityEnum.Success, screen.Tr("Captain \"{{name}}\" saved.", LocalizationArgs.Of("name", label)));
                        saved?.Invoke(result);
                    };
                    Action<Exception> fail = ex => d.Fail(ex, screen.Tr("Save failed."));
                    screen.Call((c, t) => UpdateAsync(c, editing.Id, body, clearLogin, t), result =>
                    {
                        if (!canManagePolicy || chosenPolicy == storedPolicy)
                        {
                            finish(result);
                            return;
                        }

                        screen.Call((c, t) => c.CliPermissions.SetCaptainPolicyAsync(editing.Id, chosenPolicy, t), updated => finish(updated ?? result), null, fail);
                    }, null, fail);
                }
                else
                {
                    body.CliPermissionPolicy = canManagePolicy ? chosenPolicy : null;
                    screen.Call((c, t) => c.Captains.CreateAsync(body, t), result =>
                    {
                        d.Complete();
                        screen.Toast(NotificationSeverityEnum.Success, screen.Tr("Captain \"{{name}}\" created.", LocalizationArgs.Of("name", label)));
                        saved?.Invoke(result);
                    }, null, ex => d.Fail(ex, screen.Tr("Save failed.")));
                }

                return false;
            };

            screen.Context.Modals.Show(dialog);
            return dialog;
        }

        /// <summary>
        /// Logins a captain of <paramref name="runtime"/> launching on <paramref name="harborId"/> (null or empty for the
        /// Admiral host) may bind: the same harness on the same host, active first, then by name.
        /// </summary>
        /// <param name="logins">Every login read.</param>
        /// <param name="runtime">Captain runtime, or null.</param>
        /// <param name="harborId">Captain's credential Harbor, or null for the Admiral host.</param>
        /// <returns>Matching logins.</returns>
        public static List<RuntimeLogin> LoginsFor(IEnumerable<RuntimeLogin>? logins, AgentRuntimeEnum? runtime, string? harborId)
        {
            if (logins == null || runtime == null) return new List<RuntimeLogin>();
            string host = harborId ?? "";
            return logins.Where(l => l.Runtime == runtime.Value && (l.HarborId ?? "") == host)
                .OrderByDescending(l => l.Active).ThenBy(l => l.Name, StringComparer.OrdinalIgnoreCase).ToList();
        }

        /// <summary>
        /// "name (account)" for a login.
        /// </summary>
        /// <param name="login">Login.</param>
        /// <returns>Label.</returns>
        public static string LoginLabel(RuntimeLogin login)
        {
            if (login == null) return "";
            if (String.IsNullOrEmpty(login.AccountEmail) || String.IsNullOrEmpty(RuntimeLoginText.SecondaryName(login))) return RuntimeLoginText.Identity(login);
            return login.Name + " (" + login.AccountEmail + ")";
        }

        #endregion

        #region Private-Methods

        private static async Task<Captain?> UpdateAsync(ArmadaClient client, string id, Captain body, bool clearLogin, CancellationToken token)
        {
            Captain? result = await client.Captains.UpdateAsync(id, body, token).ConfigureAwait(false);
            if (!clearLogin) return result;
            Captain? cleared = await client.Captains.ClearLoginAsync(id, token).ConfigureAwait(false);
            return cleared ?? result;
        }

        private static MuxCaptainOptions? SafeMux(Captain captain)
        {
            try { return CaptainRuntimeOptions.GetMuxOptions(captain); }
            catch (Exception) { return null; }
        }

        private static Captain CopyOf(Captain source)
        {
            return ArmadaJson.Deserialize<Captain>(ArmadaJson.Serialize(source)) ?? new Captain(source.Name, source.Runtime);
        }

        #endregion
    }
}
