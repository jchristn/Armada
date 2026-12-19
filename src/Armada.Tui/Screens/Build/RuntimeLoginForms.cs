namespace Armada.Tui.Screens.Build
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Armada.Client.Localization;
    using Armada.Client.Models;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Tui.Modals;
    using Armada.Tui.Screens.Entities;
    using Armada.Tui.Services;
    using Armada.Tui.Widgets;

    /// <summary>
    /// Runtime login dialogs (ML-8.4): the create and edit form (name, harness, host, mode, config directory, a masked
    /// API key field that is sent once and never shown again, concurrency cap, notes, active), the sign-in commands
    /// viewer (one row per shell, <c>y</c> copies the command under the cursor), and the verify, drain, and set-key
    /// actions. Use on the UI loop.
    /// </summary>
    public static class RuntimeLoginForms
    {
        #region Public-Methods

        /// <summary>
        /// Open the create or edit form. After a create that needs a sign-in, the sign-in commands open.
        /// </summary>
        /// <param name="context">Context.</param>
        /// <param name="existing">Login to edit, or null to create.</param>
        /// <param name="harbors">Harbors that can host the login.</param>
        /// <param name="onSaved">Runs on the UI loop with the saved login.</param>
        /// <returns>The dialog.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="context"/> is null.</exception>
        public static FormDialog Open(TuiContext context, RuntimeLogin? existing, IReadOnlyList<Harbor>? harbors, Action<RuntimeLogin> onSaved)
        {
            if (context == null) throw new ArgumentNullException(nameof(context));
            EntityForm form = new EntityForm(context);
            InputField name = form.Text("Name", existing?.Name ?? "", "e.g., personal", true, "A short name you recognize, unique per host and harness.",
                v => v.Trim().Length > RuntimeLogin.MaxNameLength ? context.Loc.T("Use at most 64 characters.") : null);
            SelectField<string> runtime = form.Select("Harness", RuntimeLoginText.Harnesses.Select(r => new SelectOption<string>(r.ToString(), CaptainForm.RuntimeLabel(r))),
                (existing?.Runtime ?? AgentRuntimeEnum.ClaudeCode).ToString(), null, true);
            List<SelectOption<string>> hosts = (harbors ?? new List<Harbor>()).Select(h => new SelectOption<string>(h.Id, h.Name)).ToList();
            if (existing?.HarborId != null && !hosts.Any(h => h.Value == existing.HarborId)) hosts.Add(new SelectOption<string>(existing.HarborId, existing.HarborId));
            SelectField<string> host = form.Select("Host", hosts, existing?.HarborId ?? "", "Admiral host", false, "The machine where the harness runs and the account is signed in.");
            SelectField<string> mode = form.Select("Mode", new List<SelectOption<string>>
            {
                new SelectOption<string>(RuntimeLoginModeEnum.ConfigDirectory.ToString(), context.Loc.T("Sign in to an account in its own directory")),
                new SelectOption<string>(RuntimeLoginModeEnum.HostDefault.ToString(), context.Loc.T("Use the host default login")),
                new SelectOption<string>(RuntimeLoginModeEnum.ApiKey.ToString(), context.Loc.T("API key"))
            }, (existing?.Mode ?? RuntimeLoginModeEnum.ConfigDirectory).ToString(), null, true);
            InputField directory = form.Text("Config Directory", existing?.ConfigDirectory ?? "", "Blank: managed, under the host's Armada data directory", false,
                "The CLI config directory on the host, in the host's form.");
            InputField apiKey = form.Text("API Key", "", existing?.HasApiKey == true ? context.Loc.T("Stored (...{{preview}}); type to replace", LocalizationArgs.Of("preview", existing.ApiKeyPreview ?? "")) : "Paste the key", false,
                "Sent once to the login's host; Armada keeps only the last four characters.");
            apiKey.Masked = true;
            InputField max = form.Number("Max Concurrent Missions", existing?.MaxConcurrentMissions, 0, 64, false, "Across every captain on this login. Blank or 0 is unlimited.");
            InputField notes = form.Text("Notes", existing?.Notes ?? "", "Optional");
            CheckField active = form.Check("Active (accepts new missions)", existing?.Active ?? true);

            Action applyMode = () =>
            {
                string m = mode.Value ?? "";
                directory.Visible = m == RuntimeLoginModeEnum.ConfigDirectory.ToString();
                apiKey.Visible = m == RuntimeLoginModeEnum.ApiKey.ToString();
            };
            mode.ValueChanged += (s, e) => applyMode();
            applyMode();
            form.MarkClean();

            RuntimeLogin? saved = null;
            return EntityUi.ShowForm(context, existing != null ? "Edit Login" : "Add Login", form, existing != null ? "Save Changes" : "Add Login", async ct =>
            {
                RuntimeLoginRequest request = new RuntimeLoginRequest();
                request.Name = name.Value.Trim();
                RuntimeLoginModeEnum chosenMode = EntityForm.EnumValue(mode, RuntimeLoginModeEnum.ConfigDirectory);
                AgentRuntimeEnum chosenRuntime = EntityForm.EnumValue(runtime, AgentRuntimeEnum.ClaudeCode);
                string chosenHost = host.Value ?? "";
                if (existing == null || existing.Runtime != chosenRuntime) request.Runtime = chosenRuntime;
                if (existing == null) request.HarborId = chosenHost.Length == 0 ? null : chosenHost;
                else if ((existing.HarborId ?? "") != chosenHost) request.HarborId = chosenHost;
                request.Mode = chosenMode;
                string dir = directory.Value.Trim();
                if (chosenMode == RuntimeLoginModeEnum.ConfigDirectory)
                {
                    if (existing == null) request.ConfigDirectory = dir.Length == 0 ? null : dir;
                    else if ((existing.ConfigDirectory ?? "") != dir) request.ConfigDirectory = dir;
                }

                if (chosenMode == RuntimeLoginModeEnum.ApiKey && apiKey.Value.Length > 0) request.ApiKey = apiKey.Value;
                int? cap = EntityForm.IntValue(max);
                if (cap.HasValue) request.MaxConcurrentMissions = cap.Value;
                else if (existing?.MaxConcurrentMissions != null) request.MaxConcurrentMissions = 0;
                request.Notes = existing != null ? notes.Value.Trim() : EntityUi.Blank(notes.Value.Trim());
                request.Active = active.Value;
                saved = existing != null
                    ? await context.Client.RuntimeLogins.UpdateAsync(existing.Id, request, ct).ConfigureAwait(false)
                    : await context.Client.RuntimeLogins.CreateAsync(request, ct).ConfigureAwait(false);
                return null;
            }, () =>
            {
                if (saved == null) return;
                string text = existing != null
                    ? EntityUi.T(context, "Login \"{{name}}\" saved.", "name", saved.Name)
                    : EntityUi.T(context, "Login \"{{name}}\" added. Sign it in on its host, then verify it.", "name", saved.Name);
                EntityUi.Toast(context, NotificationSeverityEnum.Success, text);
                onSaved?.Invoke(saved);
                if (existing == null && saved.Mode == RuntimeLoginModeEnum.ConfigDirectory) ShowSignIn(context, saved);
            });
        }

        /// <summary>
        /// Load and show the sign-in commands for a login. <c>y</c> copies the command under the cursor.
        /// </summary>
        /// <param name="context">Context.</param>
        /// <param name="login">Login.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public static void ShowSignIn(TuiContext context, RuntimeLogin login)
        {
            if (context == null) throw new ArgumentNullException(nameof(context));
            if (login == null) throw new ArgumentNullException(nameof(login));
            EntityUi.Run<RuntimeLoginSignIn?>(context, ct => context.Client.RuntimeLogins.GetSignInAsync(login.Id, ct), signIn =>
            {
                if (signIn == null) return;
                ShowSignIn(context, login, signIn);
            }, "Sign-in commands unavailable");
        }

        /// <summary>
        /// Show loaded sign-in commands.
        /// </summary>
        /// <param name="context">Context.</param>
        /// <param name="login">Login.</param>
        /// <param name="signIn">Sign-in commands.</param>
        /// <returns>The modal.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public static ViewerModal ShowSignIn(TuiContext context, RuntimeLogin login, RuntimeLoginSignIn signIn)
        {
            if (context == null) throw new ArgumentNullException(nameof(context));
            if (login == null) throw new ArgumentNullException(nameof(login));
            if (signIn == null) throw new ArgumentNullException(nameof(signIn));
            LinkDetailView view = SignInView(context, login, signIn);
            ViewerModal modal = new ViewerModal(context.Loc.T("Sign in") + ": " + login.Name, view, context.Loc, context.Theme.Current);
            modal.HeightRatio = 0.6;
            modal.CopyRequested += (s, e) =>
            {
                RuntimeLoginShellCommand? first = signIn.Commands.FirstOrDefault();
                if (first != null) context.Clipboard.Copy(first.Command, "Command");
            };
            context.Modals.Show(modal);
            return modal;
        }

        /// <summary>
        /// The sign-in commands as a detail view (one row per shell, the host's preferred shell first).
        /// </summary>
        /// <param name="context">Context.</param>
        /// <param name="login">Login.</param>
        /// <param name="signIn">Sign-in commands.</param>
        /// <returns>View.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public static LinkDetailView SignInView(TuiContext context, RuntimeLogin login, RuntimeLoginSignIn signIn)
        {
            if (context == null) throw new ArgumentNullException(nameof(context));
            if (login == null) throw new ArgumentNullException(nameof(login));
            if (signIn == null) throw new ArgumentNullException(nameof(signIn));
            LinkDetailView view = new LinkDetailView();
            view.CopyRequested += (s, v) => context.Clipboard.Copy(v, "Command");
            AppendSignIn(context, view, signIn);
            return view;
        }

        /// <summary>
        /// Append the sign-in commands to a detail view.
        /// </summary>
        /// <param name="context">Context.</param>
        /// <param name="view">View.</param>
        /// <param name="signIn">Sign-in commands.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public static void AppendSignIn(TuiContext context, LinkDetailView view, RuntimeLoginSignIn signIn)
        {
            if (context == null) throw new ArgumentNullException(nameof(context));
            if (view == null) throw new ArgumentNullException(nameof(view));
            if (signIn == null) throw new ArgumentNullException(nameof(signIn));
            view.Section("Sign-in commands");
            view.Row("How", context.Loc.T("Run one command on the login's host, sign in in the browser, then press v to verify. Armada never runs it. y copies the command under the cursor."), t => t.Muted);
            if (signIn.Commands.Count == 0) view.Row("Commands", context.Loc.T("This login needs no sign-in command."));
            foreach (RuntimeLoginShellCommand command in signIn.Commands) view.Row(RuntimeLoginText.Shell(command.Shell), command.Command, t => t.Code);
            if (!String.IsNullOrEmpty(signIn.ConfigDirectory)) view.Row("Directory", signIn.ConfigDirectory, t => t.Code);
            // Notes with a template are translated by it (the host's platform and the harness are parameters); a note
            // from an older host has only English text.
            if (signIn.NoteDetails != null && signIn.NoteDetails.Count > 0)
            {
                foreach (RuntimeLoginSignInNote note in signIn.NoteDetails) view.Row("Note", NoteText(context, note));
            }
            else
            {
                foreach (string note in signIn.Notes ?? new List<string>()) view.Row("Note", note);
            }
            if (signIn.CanOpenTerminal) view.Row("Terminal", context.Loc.T("The host can open a terminal with this command ready: press t on the login's page."), t => t.Muted);
        }

        /// <summary>
        /// Verify a login on its host now.
        /// </summary>
        /// <param name="context">Context.</param>
        /// <param name="login">Login.</param>
        /// <param name="onDone">Runs with the verified login.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public static void Verify(TuiContext context, RuntimeLogin login, Action<RuntimeLogin?>? onDone)
        {
            if (context == null) throw new ArgumentNullException(nameof(context));
            if (login == null) throw new ArgumentNullException(nameof(login));
            EntityUi.Toast(context, NotificationSeverityEnum.Info, EntityUi.T(context, "Verifying \"{{name}}\" on its host...", "name", login.Name));
            EntityUi.Run<RuntimeLogin?>(context, ct => context.Client.RuntimeLogins.VerifyAsync(login.Id, ct), verified =>
            {
                RuntimeLogin shown = verified ?? login;
                NotificationSeverityEnum severity = shown.Status == RuntimeLoginStatusEnum.SignedIn ? NotificationSeverityEnum.Success : NotificationSeverityEnum.Warning;
                string who = String.IsNullOrEmpty(shown.AccountEmail) ? "" : " (" + shown.AccountEmail + ")";
                EntityUi.Toast(context, severity, EntityUi.T(context, "\"{{name}}\": {{status}}", "name", shown.Name, "status", context.Loc.T(RuntimeLoginText.StatusWords(shown.Status)) + who));
                onDone?.Invoke(verified);
            }, "Verify failed");
        }

        /// <summary>
        /// Drain a login (no new missions) and report what still runs.
        /// </summary>
        /// <param name="context">Context.</param>
        /// <param name="login">Login.</param>
        /// <param name="onDone">Runs after the drain.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public static void Drain(TuiContext context, RuntimeLogin login, Action? onDone)
        {
            if (context == null) throw new ArgumentNullException(nameof(context));
            if (login == null) throw new ArgumentNullException(nameof(login));
            context.Confirm("Drain Login", EntityUi.T(context, "Stop new missions on \"{{name}}\"? Running missions finish. Reactivate it with Edit.", "name", login.Name), () =>
            {
                EntityUi.Run<RuntimeLoginDrainResult?>(context, ct => context.Client.RuntimeLogins.DrainAsync(login.Id, ct), result =>
                {
                    bool idle = result?.Idle ?? true;
                    int running = result == null ? 0 : Math.Max(result.RunningMissionCount, result.RunningMissionIds?.Count ?? 0);
                    EntityUi.Toast(context, NotificationSeverityEnum.Warning, idle
                        ? EntityUi.T(context, "\"{{name}}\" drained and idle.", "name", login.Name)
                        : EntityUi.T(context, "\"{{name}}\" drained; {{count}} mission(s) still running.", "name", login.Name, "count", running));
                    onDone?.Invoke();
                }, "Drain failed");
            }, "Drain");
        }

        /// <summary>
        /// Ask the login's host to open a terminal in the login's directory with the sign-in command typed (only offered
        /// when the sign-in read says <see cref="RuntimeLoginSignIn.CanOpenTerminal"/>); reports what happened.
        /// </summary>
        /// <param name="context">Context.</param>
        /// <param name="login">Login.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public static void OpenTerminal(TuiContext context, RuntimeLogin login)
        {
            if (context == null) throw new ArgumentNullException(nameof(context));
            if (login == null) throw new ArgumentNullException(nameof(login));
            EntityUi.Run<RuntimeLoginTerminalResult?>(context, ct => context.Client.RuntimeLogins.OpenTerminalAsync(login.Id, ct), result =>
            {
                if (result != null && result.Opened)
                {
                    EntityUi.Toast(context, NotificationSeverityEnum.Success, EntityUi.T(context, "A terminal opened on the host of \"{{name}}\". Finish the sign-in there, then press v to verify.", "name", login.Name));
                    return;
                }

                string reason = !String.IsNullOrEmpty(result?.Message) ? result!.Message! : context.Loc.T("The host could not open a terminal.");
                EntityUi.Toast(context, NotificationSeverityEnum.Warning, reason + " " + context.Loc.T("Copy the sign-in command and run it on the host instead."));
            }, "Open terminal failed");
        }

        /// <summary>
        /// Discover logins on a host that Armada does not track yet (pick the Admiral host or a Harbor first), then adopt
        /// the chosen one under a name and verify it.
        /// </summary>
        /// <param name="context">Context.</param>
        /// <param name="harbors">Known Harbors.</param>
        /// <param name="onAdopted">Runs with the adopted login.</param>
        /// <exception cref="ArgumentNullException">Thrown when context is null.</exception>
        public static void Discover(TuiContext context, IReadOnlyList<Harbor>? harbors, Action<RuntimeLogin>? onAdopted)
        {
            if (context == null) throw new ArgumentNullException(nameof(context));
            List<SelectOption<string>> hosts = new List<SelectOption<string>> { new SelectOption<string>("", context.Loc.T("Admiral host")) };
            foreach (Harbor h in harbors ?? new List<Harbor>()) hosts.Add(new SelectOption<string>(h.Id, h.Name, h.Id));
            if (hosts.Count == 1)
            {
                DiscoverOn(context, null, onAdopted);
                return;
            }

            PickerModal<string> picker = new PickerModal<string>("Discover logins on", hosts, context.Loc, context.Theme.Current);
            context.Modals.Show(picker, result =>
            {
                if (result is SelectOption<string> chosen) DiscoverOn(context, chosen.Value.Length == 0 ? null : chosen.Value, onAdopted);
            });
        }

        /// <summary>
        /// Picker text of a discovered candidate: harness, account (or the location), and the probed status.
        /// </summary>
        /// <param name="candidate">Candidate.</param>
        /// <param name="translate">Translator.</param>
        /// <returns>Label.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public static string CandidateLabel(RuntimeLoginCandidate candidate, Func<string, string> translate)
        {
            if (candidate == null) throw new ArgumentNullException(nameof(candidate));
            if (translate == null) throw new ArgumentNullException(nameof(translate));
            string where = candidate.Mode == RuntimeLoginModeEnum.HostDefault ? translate("Host default login") : (candidate.ConfigDirectory ?? "-");
            string who = String.IsNullOrEmpty(candidate.AccountEmail) ? where : candidate.AccountEmail + "  " + where;
            return CaptainForm.RuntimeLabel(candidate.Runtime) + ": " + who;
        }

        /// <summary>
        /// Set or rotate an API-key login's key from a masked field. The key is sent once and never shown.
        /// </summary>
        /// <param name="context">Context.</param>
        /// <param name="login">Login.</param>
        /// <param name="onDone">Runs after the key is stored.</param>
        /// <returns>The dialog.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public static FormDialog SetApiKey(TuiContext context, RuntimeLogin login, Action? onDone)
        {
            if (context == null) throw new ArgumentNullException(nameof(context));
            if (login == null) throw new ArgumentNullException(nameof(login));
            EntityForm form = new EntityForm(context);
            InputField key = form.Text("API Key", "", "Paste the key", true, "Written on the login's host with owner-only access; takes effect at the next launch.");
            key.Masked = true;
            form.MarkClean();
            RuntimeLoginApiKeyResult? stored = null;
            return EntityUi.ShowForm(context, "Set API Key", form, "Save Key", async ct =>
            {
                stored = await context.Client.RuntimeLogins.SetApiKeyAsync(login.Id, key.Value, ct).ConfigureAwait(false);
                return null;
            }, () =>
            {
                EntityUi.Toast(context, NotificationSeverityEnum.Success, EntityUi.T(context, "API key stored (...{{preview}}).", "preview", stored?.ApiKeyPreview ?? ""));
                onDone?.Invoke();
            });
        }

        #endregion

        #region Private-Methods

        private static string NoteText(TuiContext context, RuntimeLoginSignInNote note)
        {
            if (String.IsNullOrEmpty(note.Template)) return note.Text;
            Dictionary<string, object?> args = new Dictionary<string, object?>(StringComparer.Ordinal);
            foreach (KeyValuePair<string, string> p in note.Parameters ?? new Dictionary<string, string>()) args[p.Key] = p.Value;
            return context.Loc.T(note.Template!, args);
        }

        private static void DiscoverOn(TuiContext context, string? harborId, Action<RuntimeLogin>? onAdopted)
        {
            EntityUi.Toast(context, NotificationSeverityEnum.Info, context.Loc.T("Looking for logins on the host..."));
            EntityUi.Run<RuntimeLoginDiscoveryResult?>(context, ct => context.Client.RuntimeLogins.DiscoverAsync(harborId, ct), result =>
            {
                List<RuntimeLoginCandidate> candidates = result?.Candidates ?? new List<RuntimeLoginCandidate>();
                if (candidates.Count == 0)
                {
                    EntityUi.Toast(context, NotificationSeverityEnum.Info, context.Loc.T("No untracked logins found on that host. Every login there is already listed, or none is signed in."));
                    return;
                }

                List<SelectOption<int>> options = new List<SelectOption<int>>();
                for (int i = 0; i < candidates.Count; i++)
                    options.Add(new SelectOption<int>(i, CandidateLabel(candidates[i], context.Loc.T), context.Loc.T(RuntimeLoginText.StatusWords(candidates[i].Status))));
                PickerModal<int> picker = new PickerModal<int>("Adopt a login", options, context.Loc, context.Theme.Current);
                context.Modals.Show(picker, chosen =>
                {
                    if (chosen is SelectOption<int> option) Adopt(context, candidates[option.Value], onAdopted);
                });
            }, "Discover failed");
        }

        private static void Adopt(TuiContext context, RuntimeLoginCandidate candidate, Action<RuntimeLogin>? onAdopted)
        {
            EntityForm form = new EntityForm(context);
            string suggested = !String.IsNullOrEmpty(candidate.AccountEmail) ? candidate.AccountEmail!.Split('@')[0] : (candidate.Mode == RuntimeLoginModeEnum.HostDefault ? "host-default" : "adopted");
            InputField name = form.Text("Name", suggested, "e.g., personal", true, "A short name you recognize, unique per host and harness.",
                v => v.Trim().Length > RuntimeLogin.MaxNameLength ? context.Loc.T("Use at most 64 characters.") : null);
            form.MarkClean();
            RuntimeLogin? adopted = null;
            EntityUi.ShowForm(context, "Adopt Login", form, "Adopt", async ct =>
            {
                RuntimeLoginAdoptRequest request = new RuntimeLoginAdoptRequest();
                request.Name = name.Value.Trim();
                request.Runtime = candidate.Runtime;
                request.HarborId = candidate.HarborId;
                request.Mode = candidate.Mode;
                request.ConfigDirectory = candidate.ConfigDirectory;
                adopted = await context.Client.RuntimeLogins.AdoptAsync(request, ct).ConfigureAwait(false);
                return null;
            }, () =>
            {
                if (adopted == null) return;
                string who = String.IsNullOrEmpty(adopted.AccountEmail) ? "" : " (" + adopted.AccountEmail + ")";
                EntityUi.Toast(context, NotificationSeverityEnum.Success, EntityUi.T(context, "Login \"{{name}}\" adopted: {{status}}", "name", adopted.Name, "status", context.Loc.T(RuntimeLoginText.StatusWords(adopted.Status)) + who));
                onAdopted?.Invoke(adopted);
            });
        }

        #endregion
    }
}
