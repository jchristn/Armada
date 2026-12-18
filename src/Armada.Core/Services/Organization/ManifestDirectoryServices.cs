namespace Armada.Core.Services.Organization
{
    using System;

    /// <summary>
    /// The directory's services a manifest applies its skills, cards and team connections through, so that each write is
    /// checked as the same write from any other surface.
    /// </summary>
    internal sealed class ManifestDirectoryServices
    {
        internal EmployeeSkillService Skills { get; }

        internal AgentCardService Cards { get; }

        internal TeamConnectionService Connections { get; }

        internal ManifestDirectoryServices(EmployeeSkillService skills, AgentCardService cards, TeamConnectionService connections)
        {
            Skills = skills ?? throw new ArgumentNullException(nameof(skills));
            Cards = cards ?? throw new ArgumentNullException(nameof(cards));
            Connections = connections ?? throw new ArgumentNullException(nameof(connections));
        }
    }
}
