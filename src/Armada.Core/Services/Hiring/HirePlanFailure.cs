namespace Armada.Core.Services.Hiring
{
    using Armada.Core.Enums;

    /// <summary>
    /// Why a hire cannot be made at all.
    /// </summary>
    internal sealed class HirePlanFailure
    {
        internal EmployeeWriteStatusEnum Status { get; set; } = EmployeeWriteStatusEnum.Invalid;

        internal string Message { get; set; } = "";

        internal string? Code { get; set; } = null;
    }
}
