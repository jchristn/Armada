namespace Armada.Core.Models
{
    using System;
    using Armada.Core.Enums;
    using Armada.Core.Services;

    /// <summary>
    /// Data of the answer to work whose duty no employee could be found for.
    /// </summary>
    public class NoEmployeeForDutyErrorDetail
    {
        /// <summary>
        /// Stable machine-readable code.
        /// </summary>
        public string Code { get; set; } = NoEmployeeForDutyException.ErrorCode;

        /// <summary>
        /// The duty nobody has.
        /// </summary>
        public DutyEnum Duty { get; set; } = DutyEnum.General;

        /// <summary>
        /// Build the detail for an exception.
        /// </summary>
        /// <param name="ex">Exception.</param>
        /// <returns>Detail.</returns>
        /// <exception cref="ArgumentNullException">The exception is missing.</exception>
        public static NoEmployeeForDutyErrorDetail FromException(NoEmployeeForDutyException ex)
        {
            if (ex == null) throw new ArgumentNullException(nameof(ex));
            return new NoEmployeeForDutyErrorDetail { Duty = ex.Duty };
        }
    }
}
