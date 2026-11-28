namespace Test.Shared.Infrastructure
{
    /// <summary>
    /// How a <see cref="FakeAgy"/> behaves when Armada's isolation check runs <c>agy --gemini_dir &lt;dir&gt; models</c>.
    /// </summary>
    public enum FakeAgyIsolationEnum
    {
        /// <summary>
        /// Like agy 1.5.18 with the file token store forced: creates <c>&lt;dir&gt;/antigravity-cli</c> and reports signed
        /// out (exit 1). Without <c>AGY_CLI_FORCE_FILE_TOKEN_STORAGE=true</c> it behaves like <see cref="LeaksToKeyring"/>.
        /// </summary>
        Isolates,

        /// <summary>
        /// Creates the directory but lists models (exit 0): it found an account outside the profile.
        /// </summary>
        LeaksToKeyring,

        /// <summary>
        /// Reports signed out but never creates the profile directory.
        /// </summary>
        IgnoresDirectory
    }
}
