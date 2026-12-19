namespace Armada.Core.Services.Containment
{
    using System.Collections.Generic;
    using Armada.Core.Enums;

    /// <summary>
    /// One containment line of <c>armada doctor</c>.
    /// </summary>
    public sealed class ContainmentFinding
    {
        /// <summary>
        /// Name of the check that states the level.
        /// </summary>
        public const string LevelCheck = "Containment";

        /// <summary>
        /// Name of the check that looks for authority that should wait for the Separate account level.
        /// </summary>
        public const string RecommendationCheck = "Containment Recommendation";

        /// <summary>
        /// Name of the check that looks for wide authority on a Harbor other employees' captains use.
        /// </summary>
        public const string SharedHarborCheck = "Shared Harbor";

        /// <summary>
        /// Name of the line about granted secrets on a host that other captains share.
        /// </summary>
        public const string SecretHostCheck = "Secret Host";

        /// <summary>
        /// Name of the check.
        /// </summary>
        public string Name { get; set; } = "";

        /// <summary>
        /// Result.
        /// </summary>
        public DoctorCheckStatusEnum Status { get; set; } = DoctorCheckStatusEnum.Pass;

        /// <summary>
        /// What was found and what to do.
        /// </summary>
        public string Message { get; set; } = "";

        /// <summary>
        /// Pick the containment lines out of all lines of the doctor.
        /// </summary>
        /// <param name="lines">Lines, or null.</param>
        /// <returns>The containment lines, in their order.</returns>
        public static List<ContainmentFinding> Select(List<ContainmentFinding>? lines)
        {
            List<ContainmentFinding> picked = new List<ContainmentFinding>();
            foreach (ContainmentFinding line in lines ?? new List<ContainmentFinding>())
                if (line.Name == LevelCheck || line.Name == RecommendationCheck || line.Name == SharedHarborCheck || line.Name == SecretHostCheck) picked.Add(line);
            return picked;
        }

        /// <summary>
        /// Instantiate.
        /// </summary>
        public ContainmentFinding()
        {
        }

        internal ContainmentFinding(string name, DoctorCheckStatusEnum status, string message)
        {
            Name = name;
            Status = status;
            Message = message;
        }
    }
}
