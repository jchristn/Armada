namespace Armada.Core.Models
{
    using System;
    using System.Collections.Generic;
    using Armada.Core.Enums;
    using Armada.Core.Services;

    /// <summary>
    /// How a leased credential is minted and given back (AG-8.2). Holds no secret: a token exchange names the variable or the
    /// file on the host that holds the credential it trades in.
    /// </summary>
    public class SecretLeaseOptions
    {
        #region Public-Members

        /// <summary>
        /// Longest life of a lease, in seconds: one hour.
        /// </summary>
        public const int MaxLifetimeSeconds = 3600;

        /// <summary>
        /// Shortest life that can be asked for, in seconds.
        /// </summary>
        public const int MinLifetimeSeconds = 60;

        /// <summary>
        /// The life asked for, in seconds: 60 to 3,600, default 3,600. A value outside the range is moved to its nearest end.
        /// </summary>
        public int LifetimeSeconds
        {
            get { return _LifetimeSeconds; }
            set { _LifetimeSeconds = Math.Clamp(value, MinLifetimeSeconds, MaxLifetimeSeconds); }
        }

        /// <summary>
        /// Arguments of the command that mints the credential. <see cref="SecretReference.Key"/> is the program. No shell reads them.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxRequestItems)]
        public List<string> Arguments { get; set; } = new List<string>();

        /// <summary>
        /// The program that gives the credential back when the run ends, or null when the issuer offers none. The credential is
        /// written to its standard input.
        /// </summary>
        public string? RevokeCommand { get; set; } = null;

        /// <summary>
        /// Arguments of <see cref="RevokeCommand"/>.
        /// </summary>
        [CollectionBound(CollectionLimits.MaxRequestItems)]
        public List<string> RevokeArguments { get; set; } = new List<string>();

        /// <summary>
        /// Token exchange: where the credential that is traded in lives on the host. <see cref="SecretProviderEnum.EnvironmentVariable"/>
        /// or <see cref="SecretProviderEnum.FilePath"/>.
        /// </summary>
        public SecretProviderEnum SubjectProvider { get; set; } = SecretProviderEnum.EnvironmentVariable;

        /// <summary>
        /// Token exchange: the name of that variable, or the path of that file.
        /// </summary>
        public string? SubjectKey { get; set; } = null;

        /// <summary>
        /// Token exchange: the audience the credential is for, or null.
        /// </summary>
        public string? Audience { get; set; } = null;

        /// <summary>
        /// Token exchange: the scope asked for, or null.
        /// </summary>
        public string? Scope { get; set; } = null;

        /// <summary>
        /// Token exchange: the address that revokes the credential (RFC 7009), or null when the issuer offers none.
        /// </summary>
        public string? RevocationUrl { get; set; } = null;

        #endregion

        #region Private-Members

        private int _LifetimeSeconds = MaxLifetimeSeconds;

        #endregion
    }
}
