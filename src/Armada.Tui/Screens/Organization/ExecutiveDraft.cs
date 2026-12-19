namespace Armada.Tui.Screens.Organization
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using System.Linq;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// The answers of the New executive form and the request they make (dashboard <c>lib/executives.ts</c>). Not thread-safe.
    /// </summary>
    public class ExecutiveDraft
    {
        #region Public-Members

        /// <summary>
        /// Template id, or empty for a blank one.
        /// </summary>
        public string Template { get; set; } = "";

        /// <summary>
        /// Name.
        /// </summary>
        public string Name { get; set; } = "";

        /// <summary>
        /// Job title, or empty.
        /// </summary>
        public string Title { get; set; } = "";

        /// <summary>
        /// Description, or empty.
        /// </summary>
        public string Description { get; set; } = "";

        /// <summary>
        /// Owner, or empty for the person who creates it.
        /// </summary>
        public string OwnerUserId { get; set; } = "";

        /// <summary>
        /// What it may do without asking. Never null.
        /// </summary>
        public List<AuthorityKindEnum> Permissions { get; set; } = new List<AuthorityKindEnum>();

        /// <summary>
        /// How many employees it may have, as typed.
        /// </summary>
        public string Headcount { get; set; } = "5";

        /// <summary>
        /// True for every vessel, the ones added later included.
        /// </summary>
        public bool AnyPlace { get; set; } = false;

        /// <summary>
        /// Fleets it may work on. Never null.
        /// </summary>
        public List<string> FleetIds { get; set; } = new List<string>();

        /// <summary>
        /// Vessels it may work on. Never null.
        /// </summary>
        public List<string> VesselIds { get; set; } = new List<string>();

        /// <summary>
        /// True for any captain.
        /// </summary>
        public bool AnyCaptain { get; set; } = true;

        /// <summary>
        /// Captains it may use. Never null.
        /// </summary>
        public List<string> CaptainIds { get; set; } = new List<string>();

        /// <summary>
        /// Time zone of the standing order of the template, or empty when it has no set times.
        /// </summary>
        public string OrderTimeZone { get; set; } = "";

        /// <summary>
        /// True to start the standing order of the template at once; otherwise it is kept as a draft.
        /// </summary>
        public bool StartOrder { get; set; } = false;

        #endregion

        #region Private-Members

        private static readonly AuthorityKindEnum[] _PlaceKinds = new AuthorityKindEnum[] { AuthorityKindEnum.Dispatch, AuthorityKindEnum.Land, AuthorityKindEnum.OpenPullRequest };

        #endregion

        #region Public-Methods

        /// <summary>
        /// The permissions of a starting point.
        /// </summary>
        /// <param name="point">Starting point.</param>
        /// <param name="shipBy">How finished work gets out; only <see cref="ExecutiveStartingPointEnum.Ship"/> uses it.</param>
        /// <returns>Permissions.</returns>
        public static List<AuthorityKindEnum> PermissionsOf(ExecutiveStartingPointEnum point, AuthorityKindEnum shipBy = AuthorityKindEnum.OpenPullRequest)
        {
            List<AuthorityKindEnum> kinds = new List<AuthorityKindEnum>();
            if (point == ExecutiveStartingPointEnum.AskFirst) return kinds;
            kinds.AddRange(new AuthorityKindEnum[] { AuthorityKindEnum.Dispatch, AuthorityKindEnum.ChoosePipeline, AuthorityKindEnum.ChooseCaptain });
            if (point == ExecutiveStartingPointEnum.Dispatch) return kinds;
            kinds.AddRange(new AuthorityKindEnum[] { AuthorityKindEnum.Hire, AuthorityKindEnum.Retune, AuthorityKindEnum.Retire });
            if (point == ExecutiveStartingPointEnum.Ship) kinds.Add(shipBy);
            return kinds;
        }

        /// <summary>
        /// How finished work gets out.
        /// </summary>
        /// <returns>Pull request or merge.</returns>
        public AuthorityKindEnum ShipBy()
        {
            return Permissions.Contains(AuthorityKindEnum.Land) ? AuthorityKindEnum.Land : AuthorityKindEnum.OpenPullRequest;
        }

        /// <summary>
        /// The starting point that stands for exactly the chosen permissions.
        /// </summary>
        /// <returns>Starting point, or null when somebody chose their own mix.</returns>
        public ExecutiveStartingPointEnum? StartingPoint()
        {
            HashSet<AuthorityKindEnum> chosen = new HashSet<AuthorityKindEnum>(Permissions);
            foreach (ExecutiveStartingPointEnum point in Enum.GetValues<ExecutiveStartingPointEnum>())
                if (chosen.SetEquals(PermissionsOf(point, ShipBy()))) return point;
            return null;
        }

        /// <summary>
        /// True when a chosen permission works on vessels, so that the form asks where.
        /// </summary>
        /// <returns>True when a place is needed.</returns>
        public bool NeedsPlace()
        {
            return Permissions.Any(k => _PlaceKinds.Contains(k));
        }

        /// <summary>
        /// What is missing before the choices mean something.
        /// </summary>
        /// <returns>English sentence, or null.</returns>
        public string? ChoiceProblem()
        {
            if (NeedsPlace() && !AnyPlace && FleetIds.Count + VesselIds.Count == 0) return "Choose where it may work: a fleet, a vessel, or all of them.";
            if (!AnyCaptain && CaptainIds.Count == 0) return "Choose at least one captain, or let it use any captain.";
            if (Permissions.Contains(AuthorityKindEnum.Hire) && HeadcountValue() < 1) return "Enter how many employees it may have, as a number of 1 or more.";
            return null;
        }

        /// <summary>
        /// What is missing before it can be created.
        /// </summary>
        /// <returns>English sentence, or null.</returns>
        public string? Problem()
        {
            return String.IsNullOrWhiteSpace(Name) ? "Give the executive a name." : ChoiceProblem();
        }

        /// <summary>
        /// The request, for the preview and for creating.
        /// </summary>
        /// <returns>Request.</returns>
        public ExecutiveCreateRequest ToRequest()
        {
            ExecutiveStartingPointEnum? point = StartingPoint();
            ExecutiveCreateRequest request = new ExecutiveCreateRequest
            {
                Name = Blank(Name),
                Title = Blank(Title),
                Description = Blank(Description),
                OwnerUserId = Blank(OwnerUserId),
                Template = Blank(Template),
                StartStandingOrder = StartOrder && Blank(Template) != null,
                StartingPoint = point ?? ExecutiveStartingPointEnum.AskFirst,
                ShipBy = point == ExecutiveStartingPointEnum.Ship ? ShipBy() : null,
                HeadcountLimit = point == ExecutiveStartingPointEnum.RunATeam || point == ExecutiveStartingPointEnum.Ship ? HeadcountValue() : null,
                Reach = NeedsPlace() ? Places(AnyPlace, FleetIds, VesselIds) : new List<AuthorityScope>()
            };
            if (OrderTimeZone.Length > 0 && request.Template != null) request.StandingOrder = new StandingOrderRequest { TimeZone = OrderTimeZone };
            if (!AnyCaptain) request.CaptainPriorities = CaptainIds.Select(id => new EmployeeCaptainPriority { CaptainId = id }).ToList();
            if (point == null) request.Authority = Permissions.Select(k => Grant(k, HeadcountValue())).ToList();
            return request;
        }

        /// <summary>
        /// The scopes of a choice of places.
        /// </summary>
        /// <param name="any">Every vessel.</param>
        /// <param name="fleetIds">Fleets.</param>
        /// <param name="vesselIds">Vessels.</param>
        /// <returns>Scopes.</returns>
        /// <exception cref="ArgumentNullException">Thrown when a list is null.</exception>
        public static List<AuthorityScope> Places(bool any, IEnumerable<string> fleetIds, IEnumerable<string> vesselIds)
        {
            ArgumentNullException.ThrowIfNull(fleetIds);
            ArgumentNullException.ThrowIfNull(vesselIds);
            if (any) return new List<AuthorityScope> { new AuthorityScope { Kind = AuthorityScopeKindEnum.Vessel, Value = AuthorityScope.Any } };
            return fleetIds.Select(id => new AuthorityScope { Kind = AuthorityScopeKindEnum.Fleet, Value = id })
                .Concat(vesselIds.Select(id => new AuthorityScope { Kind = AuthorityScopeKindEnum.Vessel, Value = id })).ToList();
        }

        /// <summary>
        /// A grant of a kind with the scope it needs when no place was chosen for it.
        /// </summary>
        /// <param name="kind">Kind.</param>
        /// <param name="headcount">How many employees, used for hiring.</param>
        /// <returns>Grant.</returns>
        public static AuthorityGrantRequest Grant(AuthorityKindEnum kind, int headcount)
        {
            AuthorityGrantRequest grant = new AuthorityGrantRequest { Kind = kind };
            if (kind == AuthorityKindEnum.Hire) grant.HeadcountLimit = headcount;
            if (kind == AuthorityKindEnum.CreateVessel) grant.Scopes.Add(new AuthorityScope { Kind = AuthorityScopeKindEnum.Account, Value = AuthorityScope.Any });
            if (kind == AuthorityKindEnum.ReadAcross) grant.Scopes.Add(new AuthorityScope { Kind = AuthorityScopeKindEnum.Subtree, Value = AuthorityScope.Any });
            return grant;
        }

        /// <summary>
        /// Whether a kind works on vessels.
        /// </summary>
        /// <param name="kind">Kind.</param>
        /// <returns>True when a grant of it names a place.</returns>
        public static bool HasPlace(AuthorityKindEnum kind)
        {
            return _PlaceKinds.Contains(kind);
        }

        #endregion

        #region Private-Methods

        private int HeadcountValue()
        {
            return Int32.TryParse(Headcount.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out int value) ? value : 0;
        }

        private static string? Blank(string value)
        {
            return String.IsNullOrWhiteSpace(value) ? null : value.Trim();
        }

        #endregion
    }
}
