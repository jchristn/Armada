namespace Armada.Core.Services
{
    using System;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// Puts a checked slice's choices on the missions that run it (AG-6.2): the employee and duty, the captain target
    /// (a mission target, so CaptainTargetResolver's precedence does not change), the tier, and the verifier on each
    /// verifying stage whose duty it holds. A slice that chose nothing changes nothing.
    /// </summary>
    internal sealed class SliceAssigner
    {
        private readonly DatabaseDriver _Database;
        private readonly StageEmployeeResolver _Employees;

        internal SliceAssigner(DatabaseDriver database)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Employees = new StageEmployeeResolver(database);
        }

        /// <summary>
        /// Put the choices of a slice on the mission that builds it. True when the mission changed.
        /// </summary>
        internal async Task<bool> ApplyAsync(Mission mission, SliceFit fit, CancellationToken token)
        {
            if (mission == null) throw new ArgumentNullException(nameof(mission));
            if (fit == null) throw new ArgumentNullException(nameof(fit));
            bool changed = false;
            string? before = mission.EmployeeName;
            if (fit.EmployeeNamed || fit.EmployeeFromEnvelope)
            {
                await _Employees.AssignRequestedAsync(mission, fit.EmployeeId ?? fit.EmployeeName, fit.Duty, token).ConfigureAwait(false);
                changed = true;
            }
            else if (fit.Duty != DutyResolver.Of(mission))
            {
                if (fit.EmployeeId != null) await _Employees.AssignRequestedAsync(mission, fit.EmployeeId, fit.Duty, token).ConfigureAwait(false);
                else await _Employees.AssignDutyAsync(mission, fit.Duty, token).ConfigureAwait(false);
                changed = true;
            }

            Retitle(mission, before);
            if (fit.CaptainTarget != null)
            {
                mission.CaptainTarget = fit.CaptainTarget.Copy();
                mission.CaptainTargetSource = CaptainTargetSourceEnum.Mission;
                CaptainTargetResolver.Normalize(mission);
                changed = true;
            }

            if (fit.Tier.HasValue)
            {
                mission.Tier = fit.Tier;
                changed = true;
            }

            return changed;
        }

        /// <summary>
        /// Give a verifying stage to the slice's verifier, when the stage's duty is one it holds. True when the mission
        /// changed.
        /// </summary>
        internal async Task<bool> ApplyVerifierAsync(Mission stage, SliceFit fit, CancellationToken token)
        {
            if (stage == null) throw new ArgumentNullException(nameof(stage));
            if (fit == null) throw new ArgumentNullException(nameof(fit));
            if (String.IsNullOrEmpty(fit.Verifier)) return false;
            DutyEnum duty = DutyResolver.Of(stage);
            if (!DutyCatalog.For(duty).Verifies) return false;
            Employee? verifier = await new EmployeeReferenceReader(_Database).ReadAsync(stage.TenantId ?? Constants.DefaultTenantId, fit.Verifier, token).ConfigureAwait(false);
            if (verifier == null ? DutyResolver.OfName(fit.Verifier) != duty : !verifier.Duties.Contains(duty)) return false;
            string? before = stage.EmployeeName;
            await _Employees.AssignRequestedAsync(stage, verifier?.Id ?? fit.Verifier, duty, token).ConfigureAwait(false);
            Retitle(stage, before);
            return true;
        }

        // The title of a slice ends with who does it, so it follows when somebody else gets it.
        private static void Retitle(Mission mission, string? before)
        {
            string ending = " [" + (before ?? LegacyPersonaDuties.Worker) + "]";
            if (mission.EmployeeName != null && mission.EmployeeName != before && mission.Title.EndsWith(ending, StringComparison.Ordinal))
                mission.Title = mission.Title.Substring(0, mission.Title.Length - ending.Length) + " [" + mission.EmployeeName + "]";
        }
    }
}
