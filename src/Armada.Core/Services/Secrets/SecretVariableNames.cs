namespace Armada.Core.Services.Secrets
{
    using System;
    using System.Collections.Generic;
    using System.Linq;

    /// <summary>
    /// Which environment variables a secret grant may set (AG-8.4). A variable that decides which program runs, or that belongs to
    /// Armada or to a runtime login, is refused. Pure.
    /// </summary>
    public static class SecretVariableNames
    {
        private static readonly HashSet<string> _Reserved = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "PATH", "PATHEXT", "HOME", "USERPROFILE", "USER", "LOGNAME", "SHELL", "COMSPEC", "SYSTEMROOT", "WINDIR", "PWD", "TMPDIR", "TEMP", "TMP", "IFS", "ENV", "BASH_ENV", "PROMPT_COMMAND", "ZDOTDIR",
            "NODE_OPTIONS", "NODE_PATH", "PYTHONPATH", "PYTHONSTARTUP", "PYTHONHOME", "PERL5LIB", "PERL5OPT", "RUBYOPT", "RUBYLIB", "JAVA_TOOL_OPTIONS", "DOTNET_STARTUP_HOOKS", "DOTNET_ROOT",
            "EDITOR", "VISUAL", "PAGER", "SSH_ASKPASS", "XDG_CONFIG_HOME", "CLAUDE_CONFIG_DIR", "CODEX_HOME", "GEMINI_CLI_HOME", "MUX_CONFIG_DIR", "PI_CODING_AGENT_DIR", "OPENCODE_CONFIG", "OPENCODE_CONFIG_CONTENT",
            "ANTHROPIC_API_KEY", "ANTHROPIC_AUTH_TOKEN", "ANTHROPIC_BASE_URL", "CLAUDE_CODE_OAUTH_TOKEN", "OPENAI_API_KEY", "OPENAI_BASE_URL", "GEMINI_API_KEY", "GOOGLE_API_KEY", "CURSOR_API_KEY"
        };

        private static readonly string[] _ReservedPrefixes = { LaunchEnvironment.Prefix, "LD_", "DYLD_", "GIT_", "BASH_FUNC_" };

        /// <summary>
        /// Why a name cannot be the variable of a grant.
        /// </summary>
        /// <param name="name">Name.</param>
        /// <returns>The reason, or null when it can.</returns>
        public static string? Refuse(string? name)
        {
            if (String.IsNullOrEmpty(name)) return "VariableName is required: it names the environment variable that holds the value, or the path of the file.";
            if (name.Length > Models.SecretGrant.MaxNameLength || Char.IsAsciiDigit(name[0]) || !name.All(c => Char.IsAsciiLetterOrDigit(c) || c == '_'))
                return "VariableName has at most " + Models.SecretGrant.MaxNameLength + " letters, digits and underscores, and does not start with a digit.";
            if (_Reserved.Contains(name) || _ReservedPrefixes.Any(p => name.StartsWith(p, StringComparison.OrdinalIgnoreCase)))
                return name + " cannot hold a secret: it belongs to Armada, to a runtime login, or decides which program runs.";
            return null;
        }
    }
}
