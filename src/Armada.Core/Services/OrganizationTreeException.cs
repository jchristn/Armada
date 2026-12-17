namespace Armada.Core.Services
{
    using System;
    using Armada.Core.Enums;

    /// <summary>
    /// Thrown when a write would break the organization tree. Nothing was written.
    /// </summary>
    public class OrganizationTreeException : Exception
    {
        /// <summary>
        /// Why the write was refused.
        /// </summary>
        public OrganizationTreeRefusalEnum Refusal { get; }

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="refusal">Why the write was refused.</param>
        /// <param name="message">Message for a person.</param>
        public OrganizationTreeException(OrganizationTreeRefusalEnum refusal, string message) : base(message)
        {
            Refusal = refusal;
        }
    }
}
