namespace Armada.Core.Services.Scaffolding
{
    using System;

    /// <summary>
    /// A repository a host created.
    /// </summary>
    public class RepositoryHostRepository
    {
        /// <summary>
        /// Remote to push to and clone from.
        /// </summary>
        public string RemoteUrl { get; set; } = String.Empty;

        /// <summary>
        /// Its page, or null.
        /// </summary>
        public string? WebUrl { get; set; } = null;
    }
}
