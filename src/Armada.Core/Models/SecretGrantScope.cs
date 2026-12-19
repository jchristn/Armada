namespace Armada.Core.Models
{
    using System;
    using System.Collections.Generic;
    using System.Text.Json.Serialization;
    using Armada.Core.Enums;
    using Armada.Core.Services;

    /// <summary>
    /// One limit of a secret grant (AG-8.4).
    /// </summary>
    public class SecretGrantScope
    {
        #region Public-Members

        /// <summary>
        /// Every vessel of the tenant, and work without one.
        /// </summary>
        public const string Any = "*";

        /// <summary>
        /// What it limits.
        /// </summary>
        public SecretGrantScopeKindEnum Kind { get; set; } = SecretGrantScopeKindEnum.Vessel;

        /// <summary>
        /// A vessel id, a registry id or a duty name. <see cref="Any"/> stands for every vessel.
        /// </summary>
        public string Value { get; set; } = "";

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        public SecretGrantScope()
        {
        }

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="kind">What it limits.</param>
        /// <param name="value">Value.</param>
        public SecretGrantScope(SecretGrantScopeKindEnum kind, string value)
        {
            Kind = kind;
            Value = value;
        }

        #endregion
    }
}
