namespace Armada.Core.Models
{
    using System;
    using Armada.Core.Enums;

    /// <summary>
    /// Reference to an external input required by a workflow profile.
    /// </summary>
    public class WorkflowInputReference
    {
        /// <summary>
        /// Input provider type.
        /// </summary>
        public WorkflowInputReferenceProviderEnum Provider { get; set; } = WorkflowInputReferenceProviderEnum.EnvironmentVariable;

        /// <summary>
        /// Provider-specific key or path.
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

        private string _Key = String.Empty;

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

        private string? _EnvironmentName = null;
        private string? _Description = null;

        private static string? NormalizeEmpty(string? value)
        {
            return String.IsNullOrWhiteSpace(value) ? null : value.Trim();
        }
    }
}
