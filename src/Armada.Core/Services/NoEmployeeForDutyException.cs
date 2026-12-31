namespace Armada.Core.Services
{
    using System;
    using Armada.Core.Enums;

    /// <summary>
    /// Thrown when work asks for Research or Triage and no employee that could be chosen for it has the duty, the built-in
    /// one included: a person took the duty away, or the tenant has not adopted the company structure. REST answers 400 with <see cref="ErrorCode"/> and the duty in Data; MCP answers
    /// InvalidArgument with the code.
    /// </summary>
    public class NoEmployeeForDutyException : ArgumentException
    {
        /// <summary>
        /// Stable machine-readable code.
        /// </summary>
        public const string ErrorCode = "NoEmployeeForDuty";

        /// <summary>
        /// The duty nobody has.
        /// </summary>
        public DutyEnum Duty { get; }

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="duty">The duty nobody has.</param>
        public NoEmployeeForDutyException(DutyEnum duty)
            : base("No employee was found for the duty " + duty + ", and the built-in employee for it is not there or no longer has it. Name an employee that has the duty, share one that has it, or hire one.")
        {
            Duty = duty;
        }
    }
}
