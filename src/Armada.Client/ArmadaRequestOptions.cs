namespace Armada.Client
{
    using System;
    using System.Collections.Generic;

    /// <summary>
    /// Per-call overrides for an <see cref="ArmadaClient"/> request.
    /// </summary>
    public class ArmadaRequestOptions
    {
        #region Public-Members

        /// <summary>
        /// Timeout for this call in milliseconds, or null to use <see cref="ArmadaClientOptions.TimeoutMs"/>.
        /// Clamped to 1000..3600000 when set.
        /// </summary>
        public int? TimeoutMs
        {
            get { return _TimeoutMs; }
            set { _TimeoutMs = value.HasValue ? Math.Clamp(value.Value, 1000, 3600000) : null; }
        }

        /// <summary>
        /// Non-success statuses whose JSON body is returned like a success instead of throwing (for example 409 from a
        /// vessel health evaluation that is already running). Never null.
        /// </summary>
        public List<int> AcceptStatuses
        {
            get { return _AcceptStatuses; }
            set { _AcceptStatuses = value ?? new List<int>(); }
        }

        /// <summary>
        /// Extra request headers for this call (for example <c>Idempotency-Key</c>). Never null.
        /// </summary>
        public Dictionary<string, string> Headers
        {
            get { return _Headers; }
            set { _Headers = value ?? new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase); }
        }

        /// <summary>
        /// Key that names a creating call, 1 to 128 printable ASCII characters, or null. With one, a repeat of the same
        /// call returns the first answer and does nothing twice. The client makes a key for its own retry after a lost
        /// connection. Set one to retry a call yourself, and send the same key each time.
        /// </summary>
        public string? IdempotencyKey { get; set; } = null;

        #endregion

        #region Private-Members

        private int? _TimeoutMs = null;
        private List<int> _AcceptStatuses = new List<int>();
        private Dictionary<string, string> _Headers = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate with no overrides.
        /// </summary>
        public ArmadaRequestOptions()
        {
        }

        /// <summary>
        /// Options with a timeout override.
        /// </summary>
        /// <param name="timeoutMs">Timeout in milliseconds.</param>
        /// <returns>Options.</returns>
        public static ArmadaRequestOptions WithTimeout(int timeoutMs)
        {
            ArmadaRequestOptions options = new ArmadaRequestOptions();
            options.TimeoutMs = timeoutMs;
            return options;
        }

        #endregion
    }
}
