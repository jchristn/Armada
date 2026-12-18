namespace Armada.Core.Models
{
    /// <summary>
    /// An environment variable or header of a tool server whose value is a secret in the vault (AG-6.10). The server stores
    /// the reference only.
    /// </summary>
    public class ToolServerSecretReference
    {
        /// <summary>
        /// The variable or header name.
        /// </summary>
        public string Name { get; set; } = "";

        /// <summary>
        /// The secret, by id (sec_) or name.
        /// </summary>
        public string Secret { get; set; } = "";
    }
}
