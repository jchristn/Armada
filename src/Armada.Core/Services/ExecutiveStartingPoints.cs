namespace Armada.Core.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Armada.Core.Authorization;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// Writes a starting point out as the authority it stands for, and fills in the reach and the captains of the request where
    /// an authority needs them and names none.
    /// </summary>
    public static class ExecutiveStartingPoints
    {
        /// <summary>
        /// Most employees below an executive that may hire, when the request names no limit.
        /// </summary>
        public const int DefaultHeadcount = 5;

        /// <summary>
        /// The authority a request asks for.
        /// </summary>
        /// <param name="request">Request.</param>
        /// <returns>One entry for each item to grant, with its scopes. Empty when it asks for none.</returns>
        /// <exception cref="ArgumentNullException">Thrown when the request is null.</exception>
        /// <exception cref="ArgumentException">Thrown when the request cannot be written out, with what to change.</exception>
        public static List<AuthorityGrantRequest> Expand(ExecutiveCreateRequest request)
        {
            ArgumentNullException.ThrowIfNull(request);
            if (request.StartingPoint.HasValue && !Enum.IsDefined(request.StartingPoint.Value)) throw new ArgumentException("StartingPoint must be one of: " + String.Join(", ", Enum.GetNames<ExecutiveStartingPointEnum>()) + ".");
            if (request.Reach.Any(s => s == null || (s.Kind != AuthorityScopeKindEnum.Fleet && s.Kind != AuthorityScopeKindEnum.Vessel))) throw new ArgumentException("Reach takes fleets and vessels.");
            ExecutiveStartingPointEnum point = request.StartingPoint ?? ExecutiveStartingPointEnum.AskFirst;
            if (request.ShipBy.HasValue && point != ExecutiveStartingPointEnum.Ship) throw new ArgumentException("ShipBy goes with the starting point Ship.");
            if (request.HeadcountLimit.HasValue && point < ExecutiveStartingPointEnum.RunATeam) throw new ArgumentException("HeadcountLimit goes with the starting points RunATeam and Ship.");
            if (request.ShipBy.HasValue && request.ShipBy != AuthorityKindEnum.Land && request.ShipBy != AuthorityKindEnum.OpenPullRequest) throw new ArgumentException("ShipBy must be Land or OpenPullRequest.");

            List<AuthorityGrantRequest> items = new List<AuthorityGrantRequest>();
            if (point >= ExecutiveStartingPointEnum.Dispatch)
            {
                items.Add(new AuthorityGrantRequest { Kind = AuthorityKindEnum.Dispatch });
                items.Add(new AuthorityGrantRequest { Kind = AuthorityKindEnum.ChoosePipeline });
                items.Add(new AuthorityGrantRequest { Kind = AuthorityKindEnum.ChooseCaptain });
            }

            if (point >= ExecutiveStartingPointEnum.RunATeam)
            {
                items.Add(new AuthorityGrantRequest { Kind = AuthorityKindEnum.Hire, HeadcountLimit = request.HeadcountLimit ?? DefaultHeadcount });
                items.Add(new AuthorityGrantRequest { Kind = AuthorityKindEnum.Retune });
                items.Add(new AuthorityGrantRequest { Kind = AuthorityKindEnum.Retire });
            }

            if (point == ExecutiveStartingPointEnum.Ship) items.Add(new AuthorityGrantRequest { Kind = request.ShipBy ?? AuthorityKindEnum.OpenPullRequest });
            items.AddRange(request.Authority.Where(a => a != null).Select(Copy));
            foreach (AuthorityGrantRequest item in items) Fill(item, request);
            return items;
        }

        // The caller's own request stays as it was sent.
        private static AuthorityGrantRequest Copy(AuthorityGrantRequest item)
        {
            return new AuthorityGrantRequest
            {
                Kind = item.Kind,
                Scopes = new List<AuthorityScope>(item.Scopes ?? new List<AuthorityScope>()),
                Delegable = item.Delegable,
                ParallelLimit = item.ParallelLimit,
                HeadcountLimit = item.HeadcountLimit,
                DepthLimit = item.DepthLimit,
                RetuneLimit = item.RetuneLimit,
                RetunePeriodHours = item.RetunePeriodHours,
                TrialRequired = item.TrialRequired,
                AfterUntrusted = item.AfterUntrusted,
                RatePerHour = item.RatePerHour,
                ExpiresUtc = item.ExpiresUtc,
                Reason = item.Reason
            };
        }

        private static void Fill(AuthorityGrantRequest item, ExecutiveCreateRequest request)
        {
            item.Reason ??= String.IsNullOrWhiteSpace(request.Reason) ? null : request.Reason;
            if (!item.Kind.HasValue || !Enum.IsDefined(item.Kind.Value)) return;
            IReadOnlyList<AuthorityScopeKindEnum> required = AuthorityKindCatalog.For(item.Kind.Value).RequiredScopes;
            if (required.Count == 0 || item.Scopes.Any(s => s != null && required.Contains(s.Kind))) return;
            switch (item.Kind.Value)
            {
                case AuthorityKindEnum.ChoosePipeline:
                    item.Scopes.Add(new AuthorityScope(AuthorityScopeKindEnum.Pipeline, AuthorityScope.Any));
                    return;
                case AuthorityKindEnum.Hire:
                    item.Scopes.Add(new AuthorityScope(AuthorityScopeKindEnum.Duty, AuthorityScope.Any));
                    return;
                case AuthorityKindEnum.ChooseCaptain:
                    item.Scopes.AddRange(CaptainsOf(request));
                    return;
                default:
                    if (!required.Contains(AuthorityScopeKindEnum.Vessel)) return;
                    if (request.Reach.Count == 0) throw new ArgumentException("Say where it may work: name fleets or vessels in Reach, or send the value * for any.");
                    item.Scopes.AddRange(request.Reach.Select(s => new AuthorityScope(s.Kind, s.Value)));
                    return;
            }
        }

        private static List<AuthorityScope> CaptainsOf(ExecutiveCreateRequest request)
        {
            if (request.CaptainPriorities.Count == 0) return new List<AuthorityScope> { new AuthorityScope(AuthorityScopeKindEnum.Captain, AuthorityScope.Any) };
            List<AuthorityScope> scopes = new List<AuthorityScope>();
            foreach (EmployeeCaptainPriority priority in request.CaptainPriorities)
            {
                bool narrow = priority == null || priority.Model != null || priority.Endpoint != null || priority.MinimumTier != null;
                int named = priority == null ? 0 : (priority.CaptainId != null ? 1 : 0) + (priority.LoginId != null ? 1 : 0) + (priority.Runtime != null ? 1 : 0);
                if (narrow || named != 1) throw new ArgumentException("An entry of CaptainPriorities that is not one captain, one login or one runtime cannot stand for authority. Name the captains it may choose in the scopes of ChooseCaptain.");
                if (priority!.CaptainId != null) scopes.Add(new AuthorityScope(AuthorityScopeKindEnum.Captain, priority.CaptainId));
                else if (priority.LoginId != null) scopes.Add(new AuthorityScope(AuthorityScopeKindEnum.Login, priority.LoginId));
                else scopes.Add(new AuthorityScope(AuthorityScopeKindEnum.Runtime, priority.Runtime!.Value.ToString()));
            }

            return scopes;
        }
    }
}
