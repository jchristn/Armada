namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// Turns a refused employee write into the exception the surfaces map: 404, 403, 400 or 409 with the code.
    /// </summary>
    internal static class OrganizationWriteResults
    {
        internal static Employee Require(EmployeeWriteResult result)
        {
            if (result == null) throw new ArgumentNullException(nameof(result));
            switch (result.Status)
            {
                case EmployeeWriteStatusEnum.Ok: return result.Employee!;
                case EmployeeWriteStatusEnum.NotFound: throw new KeyNotFoundException(result.Message);
                case EmployeeWriteStatusEnum.Forbidden: throw new UnauthorizedAccessException(result.Message);
                case EmployeeWriteStatusEnum.Conflict: throw new InvalidOperationException(result.Message);
                case EmployeeWriteStatusEnum.TreeRefused:
                    if (result.TreeRefusal == OrganizationTreeRefusalEnum.ManagerNotFound) throw new ArgumentException(result.Message);
                    throw new OrganizationRefusedException(result.TreeRefusal?.ToString() ?? "TreeRefused", result.Message);
                default: throw new ArgumentException(result.Message);
            }
        }

        // Refusals that are all of one plain kind answer as that kind (400 or 403), like the other employee writes; the rest
        // answer 409 with the first code.
        internal static Exception Refused(IReadOnlyList<OrganizationRefusal> refusals)
        {
            if (refusals == null) throw new ArgumentNullException(nameof(refusals));
            string message = String.Join(" ", refusals.Select(r => r.Message));
            if (refusals.Count > 0 && refusals.All(r => r.Code == "InvalidRequest")) return new ArgumentException(message);
            if (refusals.Count > 0 && refusals.All(r => r.Code == "Forbidden")) return new UnauthorizedAccessException(message);
            return new OrganizationRefusedException(refusals);
        }

        internal static OrganizationRefusal Refusal(string code, string message)
        {
            return new OrganizationRefusal { Code = code, Message = message };
        }
    }
}
