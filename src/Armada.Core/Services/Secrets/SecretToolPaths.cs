namespace Armada.Core.Services.Secrets
{
    /// <summary>
    /// The programs that read outside secret managers on a host (AG-8.2). Each is found on the PATH by its usual name; a host
    /// that keeps one elsewhere sets its full path.
    /// </summary>
    public class SecretToolPaths
    {
        /// <summary>
        /// AWS command line.
        /// </summary>
        public string Aws { get; set; } = "aws";

        /// <summary>
        /// Azure command line.
        /// </summary>
        public string Azure { get; set; } = "az";

        /// <summary>
        /// HashiCorp Vault command line.
        /// </summary>
        public string HashiCorpVault { get; set; } = "vault";

        /// <summary>
        /// 1Password command line.
        /// </summary>
        public string OnePassword { get; set; } = "op";

        /// <summary>
        /// How long one read may take, in milliseconds.
        /// </summary>
        public int TimeoutMs { get; set; } = 30000;
    }
}
