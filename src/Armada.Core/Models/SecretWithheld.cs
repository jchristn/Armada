namespace Armada.Core.Models
{
    using System;
    using System.Collections.Generic;
    using System.Text.Json.Serialization;
    using Armada.Core.Enums;
    using Armada.Core.Services;

    /// <summary>
    /// A granted secret a run is not handed, and why (AG-8.5).
    /// </summary>
    public class SecretWithheld
    {
        #region Public-Members

        /// <summary>
        /// The grant (sgr_).
        /// </summary>
        public string GrantId { get; set; } = "";

        /// <summary>
        /// The secret (sec_).
        /// </summary>
        public string SecretId { get; set; } = "";

        /// <summary>
        /// The secret's name.
        /// </summary>
        public string SecretName { get; set; } = "";

        /// <summary>
        /// Why.
        /// </summary>
        public SecretWithheldEnum Reason { get; set; } = SecretWithheldEnum.GrantEnded;

        /// <summary>
        /// Why, in words.
        /// </summary>
        public string Message { get; set; } = "";

        #endregion
    }
}
