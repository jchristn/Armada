namespace Test.Shared.Infrastructure
{
    using System;
    using Armada.Core;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// Callers for tests of services that tell a signed-in person from a token.
    /// </summary>
    public static class TestPeople
    {
        /// <summary>
        /// A signed-in tenant admin who has just entered their password.
        /// </summary>
        /// <param name="userId">User, or null for the default one.</param>
        /// <returns>The caller.</returns>
        public static AuthContext Elevated(string? userId = null)
        {
            AuthContext person = SignedIn(userId);
            person.ElevatedUntilUtc = DateTime.UtcNow.AddMinutes(10);
            return person;
        }

        /// <summary>
        /// A signed-in tenant admin without an elevation.
        /// </summary>
        /// <param name="userId">User, or null for the default one.</param>
        /// <returns>The caller.</returns>
        public static AuthContext SignedIn(string? userId = null)
        {
            return new AuthContext
            {
                IsAuthenticated = true, TenantId = Constants.DefaultTenantId, UserId = userId ?? Constants.DefaultUserId, IsTenantAdmin = true,
                AuthMethod = "Session", CredentialKind = CredentialKindEnum.Session, CredentialClient = CredentialClientEnum.Dashboard
            };
        }

        /// <summary>
        /// A personal token of a tenant admin.
        /// </summary>
        /// <returns>The caller.</returns>
        public static AuthContext Token()
        {
            return new AuthContext
            {
                IsAuthenticated = true, TenantId = Constants.DefaultTenantId, UserId = Constants.DefaultUserId, IsTenantAdmin = true,
                AuthMethod = "Bearer", CredentialKind = CredentialKindEnum.Personal
            };
        }
    }
}
