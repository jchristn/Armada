namespace Armada.Core.Services.Localization
{
    using System;
    using Armada.Core.ApiSurface;
    using Armada.Core.Settings;

    /// <summary>
    /// The sentences of the upgrade report, which What Changed shows to a person in their language. Each is a phrase key of
    /// the shared catalog and one of <see cref="ServerMessages.Templates"/>. Thread safe.
    /// </summary>
    public static class UpgradeMessages
    {
        #region Public-Members

        /// <summary>Subject: the captains that preferred one employee.</summary>
        public const string SubjectCaptainsOf = "captains of {{employee}}";

        /// <summary>Subject: an employee.</summary>
        public const string SubjectEmployee = "employee {{name}}";

        /// <summary>Subject: employees that Armada brings.</summary>
        public const string SubjectBuiltInEmployees = "built-in employees";

        /// <summary>Subject: a captain.</summary>
        public const string SubjectCaptain = "captain {{name}}";

        /// <summary>Subject: a vessel.</summary>
        public const string SubjectVessel = "vessel {{name}}";

        /// <summary>Subject: a fleet.</summary>
        public const string SubjectFleet = "fleet {{name}}";

        /// <summary>Subject: a pipeline.</summary>
        public const string SubjectPipeline = "pipeline {{name}}";

        /// <summary>Subject: a prompt template.</summary>
        public const string SubjectPromptTemplate = "prompt template {{name}}";

        /// <summary>Subject: a playbook.</summary>
        public const string SubjectPlaybook = "playbook {{name}}";

        /// <summary>Subject: a runtime login.</summary>
        public const string SubjectRuntimeLogin = "runtime login {{name}}";

        /// <summary>Subject: a conversation.</summary>
        public const string SubjectConversation = "conversation {{name}}";

        /// <summary>Subject: a rule for commands.</summary>
        public const string SubjectCommandRule = "command rule {{pattern}}";

        /// <summary>Subject: the programs that talk to the Admiral.</summary>
        public const string SubjectClients = "clients";

        /// <summary>Subject: one token.</summary>
        public const string SubjectToken = "token \"{{token}}\"";

        /// <summary>Subject: the tokens.</summary>
        public const string SubjectCredentials = "credentials";

        /// <summary>Subject: the keys that moved into the vault.</summary>
        public const string SubjectEntityKeys = "endpoint keys and vessel tokens";

        /// <summary>Subject: the template settings.json is written from.</summary>
        public const string SubjectSettingsTemplate = "settings template";

        /// <summary>Planning sessions nobody can own.</summary>
        public const string PlanningOrphaned = "Sessions with no tenant, or whose tenant has no user left, cannot be private to anyone and are not carried over. The backup holds them.";

        /// <summary>A captain whose allowed personas were an empty list.</summary>
        public const string DutiesEmptyList = "Its allowed personas were an empty list, so it took no stage. It may now take the duty General only. Set its allowed duties, or deactivate it.";

        /// <summary>A captain whose allowed personas could not be read.</summary>
        public const string DutiesUnreadable = "Its allowed personas could not be read, so it took no stage. It may now take the duty General only. Set its allowed duties, or deactivate it.";

        /// <summary>A captain that may now run more than before.</summary>
        public const string DutiesWider = "It was allowed {{allowed}}. By duty it may now also run {{added}}. Name it in the captain priorities of the employees it should serve, or change its allowed duties.";

        /// <summary>A captain that was allowed a persona nobody has.</summary>
        public const string DutiesUnknown = "It was allowed {{unknown}}, which no persona is called. It is allowed the duty General instead.";

        /// <summary>A captain that may now run more than before, and was allowed a persona nobody has.</summary>
        public const string DutiesWiderAndUnknown = "It was allowed {{allowed}}. By duty it may now also run {{added}}. Name it in the captain priorities of the employees it should serve, or change its allowed duties. It was allowed {{unknown}}, which no persona is called. It is allowed the duty General instead.";

        /// <summary>Persona overrides of a project profile that could not be read.</summary>
        public const string OverridesUnreadable = "Its persona overrides could not be read and are unchanged. Enter them again.";

        /// <summary>Persona overrides of a project profile that name nobody.</summary>
        public const string OverridesUnresolved = "It overrides {{names}}, which no persona of its tenant answers to. The override is kept with its name and no employee.";

        /// <summary>A rule for commands that names a removed tool.</summary>
        public const string RuleReplaced = "The rule ({{action}}) names the Armada tool {{tool}}, which 2.0 does not have, so it matches nothing any more. Use instead: {{replacement}}. Write the rule again for that if you still need it, and delete this one.";

        /// <summary>A denying rule carried to the tools that replace the one it names.</summary>
        public const string RuleCarried = "The rule (Deny) names the Armada tool {{tool}}, which 2.0 replaces. The upgrade carries it to {{patterns}}, so what it forbade stays forbidden.";

        /// <summary>A carried rule whose arguments have other names, so every call is denied.</summary>
        public const string RuleCarriedWhole = "The rule (Deny) names the Armada tool {{tool}}, which 2.0 replaces. The upgrade carries it to {{patterns}}, so what it forbade stays forbidden. The arguments have other names there, so every call is denied, not only ({{specifier}}).";

        /// <summary>A carried rule whose new tool does other things too.</summary>
        public const string RuleCarriedWide = "The rule (Deny) names the Armada tool {{tool}}, which 2.0 replaces. The upgrade carries it to {{patterns}}, so what it forbade stays forbidden. That tool does other things too, and they are denied with it. Change the rule if that is too much.";

        /// <summary>A carried rule that denies every call of a tool that does other things too.</summary>
        public const string RuleCarriedWholeAndWide = "The rule (Deny) names the Armada tool {{tool}}, which 2.0 replaces. The upgrade carries it to {{patterns}}, so what it forbade stays forbidden. The arguments have other names there, so every call is denied, not only ({{specifier}}). That tool does other things too, and they are denied with it. Change the rule if that is too much.";

        /// <summary>The backup holds tokens that still work.</summary>
        public const string TokensInBackup = "The backup taken before the upgrade holds these tokens in the clear, and they still work. Replace them with: armada token rotate --issued-before-upgrade";

        /// <summary>The backup holds keys that still work.</summary>
        public const string KeysInBackup = "The backup taken before the upgrade holds these keys in the clear, and they still work. Delete the backup when you no longer need it, or replace the keys where they were issued.";

        /// <summary>The default token no longer works.</summary>
        public const string DefaultTokenRetired = "The bearer token \"{{token}}\" no longer works. Create a personal token for each script that used it: armada token create";

        /// <summary>The default password no longer works.</summary>
        public const string DefaultPasswordRetired = "The default password no longer works. When it started, the Admiral wrote a one-time sign-in code to first-sign-in.txt in its data directory. Sign in with that code (armada login --code), then choose a password.";

        /// <summary>A record of the 1.x API key that got another name.</summary>
        public const string NameTaken = "What the 1.x API key called {{name}} is now {{renamed}} in the tenant default, which has one of that name already. Rename or remove the one you do not need.";

        /// <summary>A Mux directory that could not become a login.</summary>
        public const string MuxDirectoryTooLong = "Its Mux config directory is longer than {{limit}} characters, so it could not become a runtime login. The captain does not run until you move the directory and bind it to a login.";

        /// <summary>A Mux directory that became a login.</summary>
        public const string MuxDirectoryBound = "It was bound to the host default login {{login}} but ran in the Mux directory {{directory}}. It is now bound to a runtime login of that directory.";

        /// <summary>A Mux directory that gave way to the login.</summary>
        public const string MuxDirectoryDropped = "It is bound to the login {{login}} and its options named another Mux directory, {{directory}}. The login is kept and the option is gone.";

        /// <summary>A captain that ran every command unasked.</summary>
        public const string CaptainApproved = "Auto-approve was on. Its command policy is now Bypass, so its missions run every command unasked.";

        /// <summary>A captain that ran no command that needs approval.</summary>
        public const string CaptainRefused = "Auto-approve was off. Its command policy is now Refuse, which also holds for its turns in a conversation.";

        /// <summary>A vessel where nobody was asked.</summary>
        public const string VesselApproved = "Auto-approve was on. A rule that allows every command on this vessel replaces it, so nobody is asked there. It no longer lifts a policy of Refuse. Delete the rule to be asked again.";

        /// <summary>A vessel where commands that need approval were refused.</summary>
        public const string VesselRefused = "Auto-approve was off. A rule that denies every command on this vessel replaces it: a captain that bypassed runs as Refuse there, as before, and one that asked is now denied without asking. Delete the rule to be asked instead.";

        /// <summary>A conversation that acted without asking.</summary>
        public const string ConversationApproved = "Auto-approve was on. It is gone, so the executive now asks before it acts. To let it act without asking again, grant it an authority: Dispatch on any vessel reaches what dispatching under auto-approve did, and a narrower grant is safer.";

        /// <summary>Unused copies of built-in employees.</summary>
        public const string CopiesRemoved = "The 1.x API key worked with copies of built-in employees that nothing uses: {{names}}. The tenant default has its own, so 2.0 does not keep the copies.";

        /// <summary>A used copy of a built-in employee that got another name.</summary>
        public const string CopyRenamed = "The employee {{name}} of the 1.x API key is now {{renamed}} in the tenant default. It is a copy of a built-in employee that work of the 1.x API key used, so it keeps that work and is no longer built in. Rename or retire it if you do not need it.";

        /// <summary>An employee of the 1.x API key that got another name.</summary>
        public const string EmployeeRenamed = "The employee {{name}} of the 1.x API key is now {{renamed}} in the tenant default. The tenant default has an employee of that name. Rename or retire it if you do not need it.";

        /// <summary>Users whose email the tenant default has already.</summary>
        public const string UsersStay = "{{count}} user(s) of {{tenant}} stay there, because the tenant default has a user with the same email. They cannot sign in to 2.0: give each person one account in default.";

        /// <summary>Rows whose key the tenant default has already.</summary>
        public const string RowsStay = "{{count}} row(s) of {{table}} stay in {{tenant}}, because the tenant default has rows with the same key. Nothing was merged.";

        /// <summary>A persona that belonged to no tenant.</summary>
        public const string PersonaWithoutTenant = "Persona {{persona}} had no tenant. Its employee belongs to the default tenant.";

        /// <summary>A persona whose name the default tenant has already.</summary>
        public const string PersonaRenamed = "The default tenant has a persona called {{persona}} of its own, so this one became the employee {{employee}}. Retire it if it is not used.";

        /// <summary>One row names a persona that more than one answers to.</summary>
        public const string OneNameAmbiguous = "1 row names {{persona}}, and more than one persona answers to it. They keep the name and have no employee.";

        /// <summary>Rows name a persona that more than one answers to.</summary>
        public const string NamesAmbiguous = "{{count}} rows name {{persona}}, and more than one persona answers to it. They keep the name and have no employee.";

        /// <summary>One row names a persona nobody has.</summary>
        public const string OneNameUnknown = "1 row names {{persona}}, which no persona of the tenant is called. They keep the name and have no employee.";

        /// <summary>Rows name a persona nobody has.</summary>
        public const string NamesUnknown = "{{count}} rows name {{persona}}, which no persona of the tenant is called. They keep the name and have no employee.";

        /// <summary>Captains that preferred the work of one employee.</summary>
        public const string PreferenceLost = "These captains preferred the work of {{employee}}: {{captains}}. 2.0 does not carry that over: the employee names the captains it prefers. To keep it, add them to the captain priorities of {{employee}}.";

        /// <summary>The programs to update with the Admiral.</summary>
        public const string UpdateClients = "Update the CLI with its TUI, the VS Code extension, the mobile app, programs on the .NET SDK and scripts that name personas to 2.0.0. See docs/UPGRADING.md.";

        /// <summary>The Harbors to update.</summary>
        public const string UpdateHarbors = "Install the 2.0.0 Harbor on {{harbors}}. The Admiral refuses an older one, so they take no work until then.";

        /// <summary>Settings that only got another name.</summary>
        public const string SettingsRenamed = "The first start gives the settings that have a new name in 2.0 that name, with the value they have, and keeps a copy of the old file beside it.";

        /// <summary>A secret of settings.json that moves into the vault.</summary>
        public const string SettingToVault = "The first start moves {{setting}} into the vault and takes it out of settings.json. It becomes the secret {{secret}} in the vault, named by {{reference}}.";

        /// <summary>A setting with another one in its place.</summary>
        public const string SettingIgnored = "2.0 ignores the setting {{setting}}. Use instead: {{replacement}}.";

        /// <summary>A removed setting that did nothing.</summary>
        public const string SettingNoEffect = "2.0 ignores the setting {{setting}}. Nothing replaces it: it had no effect.";

        /// <summary>A removed setting about shutting down.</summary>
        public const string SettingShutdown = "2.0 ignores the setting {{setting}}. Nothing replaces it: shutting down always needs a global admin.";

        /// <summary>A removed setting about proposals.</summary>
        public const string SettingProposals = "2.0 ignores the setting {{setting}}. Nothing replaces it: a proposal waits until a person answers it.";

        /// <summary>A removed setting about prompts nobody answered.</summary>
        public const string SettingPrompts = "2.0 ignores the setting {{setting}}. Nothing replaces it: an unanswered prompt is parked.";

        /// <summary>A removed setting about sessions.</summary>
        public const string SettingSessions = "2.0 ignores the setting {{setting}}. Nothing replaces it: sessions are stored rows.";

        /// <summary>A removed setting about default credentials.</summary>
        public const string SettingDefaultCredentials = "2.0 ignores the setting {{setting}}. Nothing replaces it: no default credential exists.";

        /// <summary>A removed setting about isolated launches.</summary>
        public const string SettingIsolation = "2.0 ignores the setting {{setting}}. Nothing replaces it: every captain launch is isolated.";

        /// <summary>A removed setting about the tokens of runs.</summary>
        public const string SettingRunTokens = "2.0 ignores the setting {{setting}}. Nothing replaces it: every employee run has its own token.";

        /// <summary>A setting the retention of conversations replaces.</summary>
        public const string SettingConversations = "2.0 ignores the setting {{setting}}. Use instead: the retention of conversations.";

        /// <summary>The API key of 1.x.</summary>
        public const string SettingApiKey = "2.0 ignores the setting {{setting}}. Use instead: a credential from armada login or armada token create.";

        /// <summary>The open loopback of 1.x.</summary>
        public const string SettingHarnessToken = "2.0 ignores the setting {{setting}}. Use instead: the harness token armada mcp install writes.";

        /// <summary>The escalation rules of 1.x.</summary>
        public const string SettingNotifications = "2.0 ignores the setting {{setting}}. Use instead: a notification endpoint (POST /api/v1/notification-endpoints).";

        /// <summary>The command switch of Ask.</summary>
        public const string SettingTurnPolicy = "2.0 ignores the setting {{setting}}. Use instead: permissions.turnDefaultPolicy, or the command policy of the employee.";

        /// <summary>Settings to take out of the template.</summary>
        public const string SettingsFromTemplate = "settings.json is written from a template at every start (the armada-admiral-settings ConfigMap in k8s/), so change it there. Remove: {{settings}}.";

        /// <summary>Settings to take out of the template, secrets among them.</summary>
        public const string SettingsFromTemplateWithSecrets = "settings.json is written from a template at every start (the armada-admiral-settings ConfigMap in k8s/), so change it there. Remove: {{settings}}. The secrets among them are in the vault after the first start; until they are out of the template, each start reads them from it again.";

        #endregion

        #region Public-Methods

        /// <summary>
        /// What to say about a setting that 2.0 does not read.
        /// </summary>
        /// <param name="entry">Entry of the removal list.</param>
        /// <returns>The sentence.</returns>
        /// <exception cref="ArgumentNullException">The entry is missing.</exception>
        public static ServerMessage Ignored(RetiredSurfaceEntry entry)
        {
            ArgumentNullException.ThrowIfNull(entry);
            const string nothing = "nothing: ";
            string own = "2.0 ignores the setting {{setting}}. " + (entry.Replacement.StartsWith(nothing, StringComparison.Ordinal)
                ? "Nothing replaces it: " + entry.Replacement.Substring(nothing.Length) : "Use instead: " + entry.Replacement) + ".";
            return ServerMessages.Templates.ContainsKey(own)
                ? new ServerMessage(own, "setting", entry.Name)
                : new ServerMessage(SettingIgnored, "setting", entry.Name, "replacement", entry.Replacement);
        }

        /// <summary>
        /// What to say about a secret that moves into the vault.
        /// </summary>
        /// <param name="slot">The setting that held it.</param>
        /// <returns>The sentence.</returns>
        /// <exception cref="ArgumentNullException">The slot is missing.</exception>
        public static ServerMessage ToVault(SettingsSecretSlot slot)
        {
            ArgumentNullException.ThrowIfNull(slot);
            return new ServerMessage(SettingToVault, "setting", slot.Path, "secret", slot.SecretName, "reference", slot.ReferencePath);
        }

        #endregion
    }
}
