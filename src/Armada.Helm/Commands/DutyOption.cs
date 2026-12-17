namespace Armada.Helm.Commands
{
    using System;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// The <c>--duty</c> option of the commands that create work.
    /// </summary>
    public static class DutyOption
    {
        /// <summary>
        /// What a wrong value is told.
        /// </summary>
        public static string Refusal { get; } = "--duty must be one of " + String.Join(", ", Enum.GetNames<DutyEnum>()) + ".";

        /// <summary>
        /// Read a duty by name, in any case.
        /// </summary>
        /// <param name="value">What was typed.</param>
        /// <param name="duty">The duty, or the default when there is none of that name.</param>
        /// <returns>Whether the name is a duty.</returns>
        public static bool TryParse(string? value, out DutyEnum duty)
        {
            duty = DutyEnum.General;
            if (String.IsNullOrWhiteSpace(value)) return false;
            try
            {
                duty = EmployeeEnumerateRequest.ParseDuty(value.Trim());
                return true;
            }
            catch (ArgumentException)
            {
                return false;
            }
        }
    }
}
