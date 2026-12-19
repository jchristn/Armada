namespace Armada.Core.Services.Remote
{
    using System.Collections.Generic;
    using System.Linq;
    using Armada.Core.Enums;

    /// <summary>
    /// The duties a remote employee may take (AG-4.13): it returns reports and data, so a duty whose work is proven by a
    /// repository is refused, and it manages no one.
    /// </summary>
    public static class RemoteDuties
    {
        /// <summary>
        /// Whether a remote employee may take a duty.
        /// </summary>
        /// <param name="duty">Duty.</param>
        /// <returns>True when it may.</returns>
        public static bool Allows(DutyEnum duty)
        {
            if (duty == DutyEnum.Manage || duty == DutyEnum.Converse) return false;
            return !DutyCatalog.For(duty).ProvenByRepository;
        }

        /// <summary>
        /// The duties of a list a remote employee may not take.
        /// </summary>
        /// <param name="duties">Duties.</param>
        /// <returns>Those refused.</returns>
        public static List<DutyEnum> Refused(IEnumerable<DutyEnum> duties)
        {
            return duties.Where(d => !Allows(d)).Distinct().ToList();
        }
    }
}
