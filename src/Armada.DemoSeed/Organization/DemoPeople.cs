namespace Armada.DemoSeed.Organization
{
    using System;
    using Armada.Core;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// The people of the seeded organization: the administrator, and a member who is none.
    /// </summary>
    public sealed class DemoPeople
    {
        /// <summary>
        /// Id of the administrator.
        /// </summary>
        public string AdministratorId { get; }

        /// <summary>
        /// Id of the member.
        /// </summary>
        public string MemberId { get; }

        /// <summary>
        /// Whose conversations, missions and decisions the history shows.
        /// </summary>
        public string OwnerId { get; }

        /// <summary>
        /// Create the pair.
        /// </summary>
        /// <param name="administratorId">Id of the administrator.</param>
        /// <param name="memberId">Id of the member.</param>
        /// <param name="ownerIsMember">Whether the history belongs to the member. A store reviewer signs in as the member.</param>
        /// <exception cref="ArgumentNullException">Thrown when an id is null.</exception>
        public DemoPeople(string administratorId, string memberId, bool ownerIsMember)
        {
            AdministratorId = administratorId ?? throw new ArgumentNullException(nameof(administratorId));
            MemberId = memberId ?? throw new ArgumentNullException(nameof(memberId));
            OwnerId = ownerIsMember ? memberId : administratorId;
        }

        /// <summary>
        /// The administrator, signed in to the dashboard and confirmed a moment ago, for the services that ask who does something.
        /// </summary>
        /// <returns>The context.</returns>
        public AuthContext Administrator()
        {
            return new AuthContext
            {
                IsAuthenticated = true, IsAdmin = true, IsTenantAdmin = true, TenantId = Constants.DefaultTenantId, UserId = AdministratorId, AuthMethod = "Session", CredentialKind = CredentialKindEnum.Session, CredentialClient = CredentialClientEnum.Dashboard,
                ElevatedUntilUtc = DateTime.UtcNow.AddMinutes(5)
            };
        }
    }
}
