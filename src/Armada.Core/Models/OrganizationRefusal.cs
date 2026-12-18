namespace Armada.Core.Models
{
    using System;

    /// <summary>
    /// One reason an operation on an employee or the tree would be refused, with its code from the error code registry.
    /// </summary>
    public class OrganizationRefusal
    {
        /// <summary>
        /// Code, for example Locked, Cycle or GuardTripped.
        /// </summary>
        public string Code { get; set; } = "";

        /// <summary>
        /// What is wrong and what to do about it.
        /// </summary>
        public string Message { get; set; } = "";
    }
}
