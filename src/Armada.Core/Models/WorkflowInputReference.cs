namespace Armada.Core.Models
{
    using System;
    using Armada.Core.Enums;

    /// <summary>
    /// Something a workflow profile's checks need from the host that runs them, or from the vault. A path is checked and nothing
    /// more. A reference to a secret is resolved and handed to the check when the profile, or the employee whose stage runs the
    /// check, holds a grant of that secret.
    /// </summary>
    public class WorkflowInputReference
    {
        #region Public-Members

        /// <summary>
        /// Input provider type.
        /// </summary>
        public WorkflowInputReferenceProviderEnum Provider { get; set; } = WorkflowInputReferenceProviderEnum.EnvironmentVariable;

        /// <summary>
        /// Provider-specific key or path: the name of a variable, a path, the name of a secret in the vault, or an id at an
        /// outside provider.
        /// </summary>
        public string Key
        {
            get => _Key;
            set
            {
                if (String.IsNullOrWhiteSpace(value)) throw new ArgumentNullException(nameof(Key));
                _Key = value.Trim();
            }
        }

        /// <summary>
        /// Optional environment scope for this input reference.
        /// </summary>
        public string? EnvironmentName
        {
            get => _EnvironmentName;
            set => _EnvironmentName = NormalizeEmpty(value);
        }

        /// <summary>
        /// Optional operator-facing description.
        /// </summary>
        public string? Description
        {
            get => _Description;
            set => _Description = NormalizeEmpty(value);
        }

        #endregion

        #region Private-Members

        private string _Key = String.Empty;
        private string? _EnvironmentName = null;
        private string? _Description = null;

        #endregion

        #region Private-Methods

        private static string? NormalizeEmpty(string? value)
        {
            return String.IsNullOrWhiteSpace(value) ? null : value.Trim();
        }

        #endregion
    }
}
