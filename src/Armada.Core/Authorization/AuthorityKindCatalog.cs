namespace Armada.Core.Authorization
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// One row for each authority kind: what it allows, who may grant it, and what an item of it carries.
    /// </summary>
    public static class AuthorityKindCatalog
    {
        #region Public-Members

        /// <summary>
        /// The rows, in the order of <see cref="AuthorityKindEnum"/>.
        /// </summary>
        public static IReadOnlyList<AuthorityKindDefinition> Rows
        {
            get { return _Rows; }
        }

        #endregion

        #region Private-Members

        private static readonly AuthorityScopeKindEnum[] _Places = { AuthorityScopeKindEnum.Fleet, AuthorityScopeKindEnum.Vessel };
        private static readonly AuthorityScopeKindEnum[] _Captains =
        {
            AuthorityScopeKindEnum.Captain, AuthorityScopeKindEnum.Login, AuthorityScopeKindEnum.Runtime, AuthorityScopeKindEnum.Model, AuthorityScopeKindEnum.Tier
        };

        private static readonly IReadOnlyList<AuthorityKindDefinition> _Rows = Build();

        #endregion

        #region Public-Methods

        /// <summary>
        /// The row of a kind.
        /// </summary>
        /// <param name="kind">Authority kind.</param>
        /// <returns>The row.</returns>
        public static AuthorityKindDefinition For(AuthorityKindEnum kind)
        {
            return _Rows.First(r => r.Kind == kind);
        }

        /// <summary>
        /// Whether an item's scope reaches what an act concerns. Rows that name a place (a fleet or a vessel), or a captain
        /// (a captain, a login or a runtime), widen each other; every other kind of row narrows on its own. A kind the demand
        /// lists in <see cref="AuthorityDemand.Named"/> must have a row.
        /// </summary>
        /// <param name="scopes">Scope rows of the item.</param>
        /// <param name="demand">What the act concerns.</param>
        /// <returns>True when the scope reaches it.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public static bool Reaches(IReadOnlyCollection<AuthorityScope> scopes, AuthorityDemand demand)
        {
            if (scopes == null) throw new ArgumentNullException(nameof(scopes));
            if (demand == null) throw new ArgumentNullException(nameof(demand));
            if (demand.Named.Any(kind => !scopes.Any(scope => scope.Kind == kind))) return false;
            return scopes.GroupBy(s => GroupOf(s.Kind)).All(group => group.Any(scope => Names(scope, demand)));
        }

        /// <summary>
        /// Whether a person with these roles holds a permission level.
        /// </summary>
        /// <param name="level">Permission level.</param>
        /// <param name="isAdmin">Whether the person is a global administrator.</param>
        /// <param name="isTenantAdmin">Whether the person is a tenant administrator.</param>
        /// <returns>True when the roles cover it.</returns>
        public static bool Holds(PermissionLevel level, bool isAdmin, bool isTenantAdmin)
        {
            switch (level)
            {
                case PermissionLevel.AdminOnly: return isAdmin;
                case PermissionLevel.TenantAdmin: return isAdmin || isTenantAdmin;
                default: return true;
            }
        }

        #endregion

        #region Private-Methods

        private static bool Names(AuthorityScope scope, AuthorityDemand demand)
        {
            if (String.Equals(scope.Value, AuthorityScope.Any, StringComparison.Ordinal)) return true;
            return demand.Subjects.TryGetValue(scope.Kind, out List<string>? names) && names.Contains(scope.Value, StringComparer.OrdinalIgnoreCase);
        }

        internal static AuthorityScopeKindEnum GroupOf(AuthorityScopeKindEnum kind)
        {
            switch (kind)
            {
                case AuthorityScopeKindEnum.Fleet: return AuthorityScopeKindEnum.Vessel;
                case AuthorityScopeKindEnum.Login:
                case AuthorityScopeKindEnum.Runtime: return AuthorityScopeKindEnum.Captain;
                default: return kind;
            }
        }

        private static AuthorityKindDefinition Row(AuthorityKindEnum kind, string text, AuthorityScopeKindEnum[] required, params AuthorityScopeKindEnum[] more)
        {
            return new AuthorityKindDefinition { Kind = kind, Text = text, RequiredScopes = required, Scopes = required.Concat(more).ToArray() };
        }

        private static AuthorityKindDefinition Later(AuthorityKindEnum kind, string text, string arrivesWith, params AuthorityScopeKindEnum[] scopes)
        {
            return new AuthorityKindDefinition { Kind = kind, Text = text, RequiredScopes = scopes, Scopes = scopes, ArrivesWith = arrivesWith };
        }

        private static IReadOnlyList<AuthorityKindDefinition> Build()
        {
            AuthorityScopeKindEnum[] none = Array.Empty<AuthorityScopeKindEnum>();
            return new List<AuthorityKindDefinition>
            {
                new AuthorityKindDefinition
                {
                    Kind = AuthorityKindEnum.Dispatch, Text = "start, change, restart and cancel voyages and missions", RequiredScopes = _Places,
                    Scopes = _Places.Append(AuthorityScopeKindEnum.WorkspaceKind).ToArray(), HasParallelLimit = true
                },
                Row(AuthorityKindEnum.ChoosePipeline, "pick the pipeline of a voyage", new[] { AuthorityScopeKindEnum.Pipeline }),
                Row(AuthorityKindEnum.ChooseCaptain, "pick the captain, login, runtime, model or tier of a mission", _Captains),
                new AuthorityKindDefinition
                {
                    Kind = AuthorityKindEnum.Hire, Text = "create direct reports", GrantorLevel = PermissionLevel.Authenticated,
                    RequiredScopes = new[] { AuthorityScopeKindEnum.Duty }, Scopes = new[] { AuthorityScopeKindEnum.Duty, AuthorityScopeKindEnum.Captain }, HasTreeLimits = true
                },
                new AuthorityKindDefinition
                {
                    Kind = AuthorityKindEnum.Retune, Text = "change the definition of an employee below it", GrantorLevel = PermissionLevel.Authenticated,
                    Scopes = new[] { AuthorityScopeKindEnum.Subtree, AuthorityScopeKindEnum.RetuneClass }
                },
                new AuthorityKindDefinition
                {
                    Kind = AuthorityKindEnum.Retire, Text = "retire an employee below it", GrantorLevel = PermissionLevel.Authenticated, Scopes = new[] { AuthorityScopeKindEnum.Subtree }
                },
                Row(AuthorityKindEnum.Land, "merge finished work", _Places, AuthorityScopeKindEnum.LandingMode),
                Row(AuthorityKindEnum.OpenPullRequest, "open and update pull requests", _Places),
                // Publishing cannot be undone, so a grant names its registries. The vessel narrows it further.
                new AuthorityKindDefinition
                {
                    Kind = AuthorityKindEnum.Publish, Text = "publish a release with a granted secret", RequiredScopes = new[] { AuthorityScopeKindEnum.Registry },
                    Scopes = new[] { AuthorityScopeKindEnum.Registry, AuthorityScopeKindEnum.Vessel }
                },
                new AuthorityKindDefinition
                {
                    Kind = AuthorityKindEnum.PostOutward, Text = "post where outsiders read", HasOutwardLimits = true,
                    RequiredScopes = new[] { AuthorityScopeKindEnum.Channel }, Scopes = new[] { AuthorityScopeKindEnum.Channel }
                },
                Row(AuthorityKindEnum.CreateVessel, "register a repository as a vessel", new[] { AuthorityScopeKindEnum.Account }, AuthorityScopeKindEnum.Visibility),
                new AuthorityKindDefinition
                {
                    Kind = AuthorityKindEnum.UseToolServer, Text = "call a registered tool server", HeldThrough = "a tool grant (/api/v1/employees/{id}/tool-grants)",
                    RequiredScopes = new[] { AuthorityScopeKindEnum.ToolServer, AuthorityScopeKindEnum.Tool }, Scopes = new[] { AuthorityScopeKindEnum.ToolServer, AuthorityScopeKindEnum.Tool }
                },
                Row(AuthorityKindEnum.ConsultOutside, "send work and questions to remote employees", new[] { AuthorityScopeKindEnum.RemoteEmployee }),
                new AuthorityKindDefinition
                {
                    Kind = AuthorityKindEnum.ActForTeam, Text = "take on requests from employees below it, under authority it may pass down",
                    GrantorLevel = PermissionLevel.Authenticated, Scopes = new[] { AuthorityScopeKindEnum.Subtree }
                },
                Row(AuthorityKindEnum.ReadAcross, "read about employees outside its own team", new[] { AuthorityScopeKindEnum.Subtree }),
                Row(AuthorityKindEnum.SetStandingOrders, "create and change its own standing orders", none),
                new AuthorityKindDefinition
                {
                    Kind = AuthorityKindEnum.UseChat, Text = "write first in a linked channel of Slack or Teams", HasPostRate = true,
                    RequiredScopes = new[] { AuthorityScopeKindEnum.Channel }, Scopes = new[] { AuthorityScopeKindEnum.Channel }
                }
            }.AsReadOnly();
        }

        #endregion
    }
}
