namespace Armada.Core.Models
{
    using System;
    using Armada.Core.Services;

    /// <summary>
    /// The Data of a 409 for work a hosted Admiral (1.8.0) refuses to run on its own host.
    /// </summary>
    public class HostedModeErrorDetail
    {
        /// <summary>
        /// Always HostedModeRefused.
        /// </summary>
        public string Code { get; set; } = HostedModeRefusedException.ErrorCode;

        /// <summary>
        /// What was refused, in words.
        /// </summary>
        public string Operation { get; set; } = String.Empty;

        /// <summary>
        /// Build from the exception.
        /// </summary>
        /// <param name="ex">Exception.</param>
        /// <returns>Detail.</returns>
        /// <exception cref="ArgumentNullException">The exception is missing.</exception>
        public static HostedModeErrorDetail FromException(HostedModeRefusedException ex)
        {
            if (ex == null) throw new ArgumentNullException(nameof(ex));
            return new HostedModeErrorDetail { Operation = ex.Operation };
        }
    }
}
