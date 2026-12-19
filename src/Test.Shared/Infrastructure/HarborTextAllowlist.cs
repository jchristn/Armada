namespace Test.Shared.Infrastructure
{
    using System;
    using System.Collections.Generic;

    /// <summary>
    /// Text in the Harbor app's sources (<c>src/Armada.Harbor</c>) that may stay out of the translation catalog, each with
    /// the reason. Add an entry only for something that is not prose for a person: a name, a command, a log line, or text
    /// for another program.
    /// </summary>
    public static class HarborTextAllowlist
    {
        #region Public-Members

        /// <summary>
        /// Whole files, relative to <c>src/Armada.Harbor</c>.
        /// </summary>
        public static readonly IReadOnlyDictionary<string, string> Files = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            { "HarborDiagnostics.cs", "Copy Diagnostics text for a bug report, kept in English" },
            { "HarborSecretCommand.cs", "the --set-secret command line, which writes to a terminal; the CLI has no translations" },
            { "HarborUiRecovery.cs", "log lines and a shell script" },
            { "Program.cs", "console output and errors written before the window exists, and command-line usage" }
        };

        /// <summary>
        /// Members, as <c>file#member</c>.
        /// </summary>
        public static readonly IReadOnlyDictionary<string, string> Members = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            { "HarborText.cs#VerbatimProperty", "name of an attached property" }
        };

        /// <summary>
        /// Exact texts (surrounding blanks and punctuation left out).
        /// </summary>
        public static readonly IReadOnlyDictionary<string, string> Texts = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            { "Armada Harbor", "product name" },
            { "Cascadia Code, SF Mono, Menlo, Consolas, monospace", "font names" },
            { "Menlo, Consolas, monospace", "font names" },
            { "Wed 00:00", "sample that measures the width of a time label" },
            { "msn_... or cpt_...", "example value (ID prefixes)" }
        };

        /// <summary>
        /// Calls whose text a person never reads. A name that starts with <c>*</c> matches the end of the call.
        /// </summary>
        public static readonly IReadOnlyDictionary<string, string> Calls = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            { "*Exception", "a programming error, which the log keeps in English" },
            { "AppendInfo", "the Activity log, kept in English like other logs" },
            { "DesktopUnavailableReason", "name of the host passed to a check, not shown" },
            { "Info", "a log line, kept in English" },
            { "LogInfo", "the Harbor log file, kept in English" },
            { "OpenTerminal", "name of the host passed to the terminal launcher" },
            { "ReportActivity", "the Activity log, a log kept in English" },
            { "Warn", "a log line, kept in English" },
            { "new ColumnDefinitions", "grid column sizes" },
            { "{StorageLocation", "storage category names the Admiral reads" }
        };

        #endregion
    }
}
