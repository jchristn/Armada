namespace Armada.Core.Services.Routing
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// Cheapest first (AG-6.4): a slice that names no tier and no captain goes to the lowest tier whose envelope fits its
    /// estimate, among the employees the work could go to. The ladder tiers it up from there when it fails. A tier that is too
    /// small is never chosen: when no tier is known to fit, the slice goes above the highest one known to be too small.
    /// </summary>
    public static class CheapestTierChooser
    {
        private static readonly CaptainTierEnum[] _Tiers = new[] { CaptainTierEnum.Economy, CaptainTierEnum.Standard, CaptainTierEnum.Premium };

        /// <summary>
        /// Choose the employee and the tier of a slice.
        /// </summary>
        /// <param name="estimate">Estimate of the slice, or null.</param>
        /// <param name="duty">Duty of the slice.</param>
        /// <param name="employees">Employees it could go to, the preferred one first.</param>
        /// <param name="envelopes">Envelopes by employee id.</param>
        /// <returns>The choice; its employee is the preferred one when the envelopes decide nothing.</returns>
        /// <exception cref="ArgumentNullException">Thrown when employees or envelopes is null.</exception>
        public static CheapestTierChoice Choose(SliceEstimate? estimate, DutyEnum duty, IReadOnlyList<Employee> employees, IReadOnlyDictionary<string, List<EmployeeEnvelope>> envelopes)
        {
            if (employees == null) throw new ArgumentNullException(nameof(employees));
            if (envelopes == null) throw new ArgumentNullException(nameof(envelopes));
            CheapestTierChoice preferred = new CheapestTierChoice { Employee = employees.FirstOrDefault() };
            if (estimate == null || employees.Count == 0) return preferred;

            foreach (CaptainTierEnum tier in _Tiers)
            {
                foreach (Employee employee in employees)
                {
                    EmployeeEnvelope? envelope = EnvelopeOf(employee, duty, tier, envelopes);
                    if (Check(estimate, envelope) == SliceFitResultEnum.Fits) return new CheapestTierChoice { Employee = employee, Tier = tier, Envelope = envelope };
                }
            }

            // Nothing is known to fit. The first employee with a tier that is not known to be too small takes it there.
            CheapestTierChoice? tooLarge = null;
            foreach (Employee employee in employees)
            {
                int tooSmall = Array.FindLastIndex(_Tiers, tier => Check(estimate, EnvelopeOf(employee, duty, tier, envelopes)) == SliceFitResultEnum.TooLarge);
                if (tooSmall < 0) return new CheapestTierChoice { Employee = employee, Envelope = EnvelopeOf(employee, duty, null, envelopes) };
                if (tooSmall < _Tiers.Length - 1) return new CheapestTierChoice { Employee = employee, Tier = _Tiers[tooSmall + 1], Envelope = EnvelopeOf(employee, duty, _Tiers[tooSmall + 1], envelopes) };
                tooLarge ??= new CheapestTierChoice { Employee = employee, Envelope = EnvelopeOf(employee, duty, _Tiers[tooSmall], envelopes) };
            }

            return tooLarge ?? preferred;
        }

        private static EmployeeEnvelope? EnvelopeOf(Employee employee, DutyEnum duty, CaptainTierEnum? tier, IReadOnlyDictionary<string, List<EmployeeEnvelope>> envelopes)
        {
            return envelopes.TryGetValue(employee.Id, out List<EmployeeEnvelope>? held) ? EnvelopeScopes.Choose(held, duty, tier, null) : null;
        }

        private static SliceFitResultEnum Check(SliceEstimate estimate, EmployeeEnvelope? envelope)
        {
            if (envelope == null) return SliceFitResultEnum.Unknown;
            SliceFit fit = new SliceFit();
            SliceFitChecker.Check(new SliceFitInput { Estimate = estimate, EmployeeEnvelope = envelope }, fit);
            return fit.Result;
        }
    }
}
