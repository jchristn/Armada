namespace Armada.Core.Services.Authority
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Authorization;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// Decides whether an authority item applies now. An item rests on the right of the person who granted it, and an item
    /// that was passed down rests on the item it came from as well, so both are read every time and nothing is cached.
    /// </summary>
    internal sealed class AuthorityItemResolver
    {
        #region Private-Members

        private const int _MaxChain = 64;
        private readonly DatabaseDriver _Database;

        #endregion

        #region Constructors-and-Factories

        internal AuthorityItemResolver(DatabaseDriver database)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
        }

        #endregion

        #region Internal-Methods

        internal async Task<AuthorityItemStateEnum> ResolveAsync(AuthorityItem item, DateTime nowUtc, CancellationToken token)
        {
            AuthorityItem? current = item;
            for (int depth = 0; current != null && depth < _MaxChain; depth++)
            {
                if (current.RevokedUtc.HasValue) return depth == 0 ? AuthorityItemStateEnum.Revoked : AuthorityItemStateEnum.Stopped;
                if (current.ExpiresUtc.HasValue && current.ExpiresUtc.Value <= nowUtc) return AuthorityItemStateEnum.Expired;
                if (!await GrantorCanAsync(current, token).ConfigureAwait(false)) return AuthorityItemStateEnum.Stopped;
                if (String.IsNullOrEmpty(current.SourceItemId)) return AuthorityItemStateEnum.Active;
                current = await _Database.AuthorityItems.ReadAsync(item.TenantId!, current.SourceItemId, token).ConfigureAwait(false);
            }

            return AuthorityItemStateEnum.Stopped;
        }

        internal async Task<bool> PersonCanAsync(string? userId, string tenantId, PermissionLevel level, CancellationToken token)
        {
            if (String.IsNullOrEmpty(userId)) return false;

            UserMaster? user = await _Database.Users.ReadByIdAsync(userId, token).ConfigureAwait(false);
            if (user == null || !user.Active) return false;
            if (!String.Equals(user.TenantId, tenantId, StringComparison.Ordinal) && !user.IsAdmin) return false;
            TenantMetadata? tenant = await _Database.Tenants.ReadAsync(user.TenantId, token).ConfigureAwait(false);
            return tenant != null && tenant.AllowsAccess && AuthorityKindCatalog.Holds(level, user.IsAdmin, user.IsTenantAdmin);
        }

        #endregion

        #region Private-Methods

        private async Task<bool> GrantorCanAsync(AuthorityItem item, CancellationToken token)
        {
            AuthorityKindDefinition kind = AuthorityKindCatalog.For(item.Kind);
            if (!await PersonCanAsync(item.GrantedByUserId, item.TenantId!, kind.GrantorLevel, token).ConfigureAwait(false)) return false;
            if (kind.GrantorLevel != PermissionLevel.Authenticated || !String.IsNullOrEmpty(item.SourceItemId)) return true;

            // Where the role alone does not settle it, the person must still be able to change the employee.
            Employee? employee = await _Database.Employees.ReadAsync(item.TenantId!, item.EmployeeId, token).ConfigureAwait(false);
            if (employee == null) return false;
            if (String.Equals(item.GrantedByUserId, Constants.SystemUserId, StringComparison.Ordinal)) return true;
            UserMaster? user = await _Database.Users.ReadByIdAsync(item.GrantedByUserId!, token).ConfigureAwait(false);
            return user != null && ScopedVisibility.CanEdit(AuthContext.Authenticated(user.TenantId, user.Id, user.IsAdmin, user.IsTenantAdmin, "Authority"), employee.Scope, employee.TenantId, employee.UserId);
        }

        #endregion
    }
}
