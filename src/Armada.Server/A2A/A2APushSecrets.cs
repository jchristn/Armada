namespace Armada.Server.A2A
{
    /// <summary>
    /// The token and authentication of a webhook, kept encrypted with its configuration.
    /// </summary>
    internal sealed class A2APushSecrets
    {
        public string? Token { get; set; } = null;

        public string? Scheme { get; set; } = null;

        public string? Credentials { get; set; } = null;
    }
}
