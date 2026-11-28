namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;
    using System.Collections.ObjectModel;
    using System.Linq;
    using Armada.Core.Models;

    /// <summary>
    /// The fixed operator notes of runtime login sign-in guidance (UX1-27): stable keys and their English templates.
    /// Each template is also a phrase key of the shared i18n catalog (<c>src/Armada.Server/wwwroot/i18n/armada.json</c>),
    /// translated in every locale, so clients localize a note by its template and fill in its parameters. Thread safe.
    /// </summary>
    public static class RuntimeLoginSignInNotes
    {
        #region Public-Members

        /// <summary>API-key logins need no sign-in.</summary>
        public const string ApiKeyNoSignIn = "runtimeLogins.signIn.apiKeyNoSignIn";

        /// <summary>Mux has no account sign-in.</summary>
        public const string MuxNoSignIn = "runtimeLogins.signIn.muxNoSignIn";

        /// <summary>The harness has no sign-in command Armada can show. Parameter: runtime.</summary>
        public const string NoSignInCommand = "runtimeLogins.signIn.noSignInCommand";

        /// <summary>The cmd command was left out because the directory holds a character cmd expands.</summary>
        public const string CmdOmitted = "runtimeLogins.signIn.cmdOmitted";

        /// <summary>Armada does not run the command; run it on the login's host (platform unknown).</summary>
        public const string RunOnHost = "runtimeLogins.signIn.runOnHost";

        /// <summary>Armada does not run the command; run it on the login's host. Parameter: platform.</summary>
        public const string RunOnPlatformHost = "runtimeLogins.signIn.runOnPlatformHost";

        /// <summary>Signing in a host default login changes the account of every captain without a login.</summary>
        public const string HostDefault = "runtimeLogins.signIn.hostDefault";

        /// <summary>Claude Code's --email only fills in the sign-in page. Parameter: email.</summary>
        public const string ClaudeEmailHint = "runtimeLogins.signIn.claudeEmailHint";

        /// <summary>Codex device authorization over SSH or without a browser.</summary>
        public const string CodexDeviceAuth = "runtimeLogins.signIn.codexDeviceAuth";

        /// <summary>Gemini: choose Sign in with Google.</summary>
        public const string GeminiGoogle = "runtimeLogins.signIn.geminiGoogle";

        /// <summary>Antigravity: paste the browser's code into the terminal running agy.</summary>
        public const string AntigravityCode = "runtimeLogins.signIn.antigravityCode";

        /// <summary>The Cursor sign-in command is not verified with this version.</summary>
        public const string CursorUnverified = "runtimeLogins.signIn.cursorUnverified";

        /// <summary>Pi: type /login inside pi.</summary>
        public const string PiLogin = "runtimeLogins.signIn.piLogin";

        /// <summary>Confirm the account in the browser before approving.</summary>
        public const string ConfirmAccount = "runtimeLogins.signIn.confirmAccount";

        /// <summary>
        /// English template of every key, with <c>{{name}}</c> placeholders.
        /// </summary>
        public static IReadOnlyDictionary<string, string> Templates { get; } = new ReadOnlyDictionary<string, string>(new Dictionary<string, string>(StringComparer.Ordinal)
        {
            [ApiKeyNoSignIn] = "API-key logins need no sign-in. Set or rotate the key on the login, then choose Verify.",
            [MuxNoSignIn] = "Mux has no account sign-in. Import an endpoints.json into this login instead.",
            [NoSignInCommand] = "{{runtime}} has no sign-in command Armada can show.",
            [CmdOmitted] = "No cmd command is shown because the login directory contains a character cmd expands (% or !). Use PowerShell.",
            [RunOnHost] = "Armada does not run this command. Run it in a terminal on the login's host, finish the sign-in, then choose Verify.",
            [RunOnPlatformHost] = "Armada does not run this command. Run it in a terminal on the login's {{platform}} host, finish the sign-in, then choose Verify.",
            [HostDefault] = "This is the host default login: signing in here changes the account every captain without its own login uses.",
            [ClaudeEmailHint] = "--email only fills in {{email}} on the sign-in page; it does not choose the account.",
            [CodexDeviceAuth] = "Over SSH or on a host without a browser, add --device-auth after login to sign in with a code on another device.",
            [GeminiGoogle] = "Choose Sign in with Google when gemini starts, then exit gemini.",
            [AntigravityCode] = "agy prints a sign-in link. After you approve it in the browser, the browser shows a code: paste that code into the terminal running agy, not into Armada.",
            [CursorUnverified] = "The Cursor sign-in command has not been verified with this Armada version.",
            [PiLogin] = "Type /login inside pi, sign in, then exit pi.",
            [ConfirmAccount] = "Confirm the account in the browser before you approve: the browser may already be signed in to another account, and Armada cannot keep browser sign-ins apart."
        });

        #endregion

        #region Public-Methods

        /// <summary>
        /// Build a note from its key and placeholder values.
        /// </summary>
        /// <param name="key">One of the keys of <see cref="Templates"/>.</param>
        /// <param name="parameters">Placeholder values as name and value pairs, or none.</param>
        /// <returns>The note with its English text filled in.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="key"/> is null.</exception>
        /// <exception cref="ArgumentException">Thrown when the key is not a known note key or a parameter pair is incomplete.</exception>
        public static RuntimeLoginSignInNote Create(string key, params string[] parameters)
        {
            ArgumentNullException.ThrowIfNull(key);
            if (!Templates.TryGetValue(key, out string? template)) throw new ArgumentException("Unknown sign-in note key " + key + ".", nameof(key));
            if (parameters != null && parameters.Length % 2 != 0) throw new ArgumentException("Parameters are name and value pairs.", nameof(parameters));
            RuntimeLoginSignInNote note = new RuntimeLoginSignInNote { Key = key, Template = template };
            if (parameters != null)
                for (int i = 0; i < parameters.Length; i += 2) note.Parameters[parameters[i]] = parameters[i + 1] ?? "";
            note.Text = Fill(template, note.Parameters);
            return note;
        }

        /// <summary>
        /// Recognize a note that arrived as English text only (from a host that predates note keys). Templates without
        /// placeholders are matched exactly; anything else keeps its text with no key.
        /// </summary>
        /// <param name="text">The note text.</param>
        /// <returns>The note.</returns>
        public static RuntimeLoginSignInNote FromText(string? text)
        {
            string value = text ?? "";
            KeyValuePair<string, string> match = Templates.FirstOrDefault(t => !t.Value.Contains("{{", StringComparison.Ordinal) && String.Equals(t.Value, value, StringComparison.Ordinal));
            if (match.Key != null) return Create(match.Key);
            return new RuntimeLoginSignInNote { Text = value };
        }

        /// <summary>
        /// Fill a template's <c>{{name}}</c> placeholders.
        /// </summary>
        /// <param name="template">Template.</param>
        /// <param name="parameters">Values by name.</param>
        /// <returns>The filled text.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public static string Fill(string template, IReadOnlyDictionary<string, string> parameters)
        {
            ArgumentNullException.ThrowIfNull(template);
            ArgumentNullException.ThrowIfNull(parameters);
            string text = template;
            foreach (KeyValuePair<string, string> parameter in parameters) text = text.Replace("{{" + parameter.Key + "}}", parameter.Value, StringComparison.Ordinal);
            return text;
        }

        #endregion
    }
}
