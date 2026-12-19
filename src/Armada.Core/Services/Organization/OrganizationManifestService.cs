namespace Armada.Core.Services.Organization
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Security.Cryptography;
    using System.Text;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Authorization;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services.Authority;

    /// <summary>
    /// Organization manifests (AG-3.12): writes an organization to YAML, previews what applying one would do, applies it with
    /// a record that a revert reads, and reverts it. A person's apply writes revisions of origin Manifest and grants only the
    /// authority that person may grant, and only when asked to. A run of an employee does what its own authority covers and
    /// files the rest as one request in Needs You through <see cref="Requests"/>. Thread safe.
    /// </summary>
    public sealed class OrganizationManifestService
    {
        #region Public-Members

        /// <summary>
        /// Files the steps a run of an employee may not do itself, or null to leave them on the checklist.
        /// </summary>
        public IManifestRequests? Requests { get; set; } = null;

        /// <summary>
        /// Hires for a run of an employee, with the authority, the guards and the record of any other hire. Null when nothing hires.
        /// </summary>
        public Armada.Core.Services.Hiring.HiringService? Hiring
        {
            get => _Applier.Hiring;
            set => _Applier.Hiring = value;
        }

        /// <summary>
        /// Sets the standing orders of a manifest, or null when this Admiral runs none; their steps fail then.
        /// </summary>
        public StandingOrderService? StandingOrders
        {
            get => _Directory.Orders;
            set => _Directory.Orders = value;
        }

        #endregion

        #region Private-Members

        private readonly DatabaseDriver _Database;
        private readonly ManifestExporter _Exporter;
        private readonly ManifestPlanner _Planner;
        private readonly ManifestApplier _Applier;
        private readonly ManifestReverter _Reverter;
        private readonly ManifestDirectoryServices _Directory;

        #endregion

        #region Constructors-and-Factories

        /// <summary>
        /// Instantiate.
        /// </summary>
        /// <param name="database">Database driver.</param>
        /// <param name="employees">Employee service, which writes every change to an employee.</param>
        /// <param name="grants">Authority grant service.</param>
        /// <param name="authority">Authority service, which decides what a run may do.</param>
        /// <param name="tree">Tree operations, which retire and restore employees; null builds one over the database.</param>
        /// <param name="cards">Agent Card service, which writes the card overrides; null builds one over the database.</param>
        /// <exception cref="ArgumentNullException">Thrown when database, employees, grants or authority is null.</exception>
        public OrganizationManifestService(DatabaseDriver database, EmployeeService employees, AuthorityGrantService grants, AuthorityService authority, TreeOperationService? tree = null, AgentCardService? cards = null)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            ArgumentNullException.ThrowIfNull(employees);
            ArgumentNullException.ThrowIfNull(grants);
            ArgumentNullException.ThrowIfNull(authority);
            tree ??= new TreeOperationService(database, employees);
            ManifestDirectoryServices directory = new ManifestDirectoryServices(new EmployeeSkillService(database), cards ?? new AgentCardService(database), new TeamConnectionService(database), new EmployeeEnvelopeService(database));
            _Directory = directory;
            _Exporter = new ManifestExporter(database, directory);
            _Planner = new ManifestPlanner(database, authority);
            _Applier = new ManifestApplier(database, employees, grants, tree, directory);
            _Reverter = new ManifestReverter(database, employees, grants, tree, directory);
        }

        #endregion

        #region Public-Methods

        /// <summary>
        /// Write the employees the caller may see, or one subtree, as a manifest.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="request">What to write, or null for everything.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The manifest text with what it leaves out.</returns>
        /// <exception cref="ArgumentNullException">Thrown when caller is null.</exception>
        /// <exception cref="KeyNotFoundException">Thrown when the root employee is not found.</exception>
        public Task<ManifestExport> ExportAsync(AuthContext caller, ManifestExportRequest? request, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(caller);
            return _Exporter.ExportAsync(caller, request ?? new ManifestExportRequest(), token);
        }

        /// <summary>
        /// Say what applying a manifest would do, or why it does not validate. Writes nothing.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="request">The manifest and how to apply it.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The plan. Valid is false when the manifest does not validate, with each error and its line.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public async Task<ManifestPlan> PreviewAsync(AuthContext caller, ManifestApplyRequest request, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(caller);
            ArgumentNullException.ThrowIfNull(request);
            ManifestChecklistBuilder checklist = new ManifestChecklistBuilder();
            ManifestDocument document = ManifestYamlReader.Read(request.Manifest);
            List<ManifestPlannedStep> steps = new List<ManifestPlannedStep>();
            if (document.Valid)
            {
                ManifestContext context = await ManifestContext.ReadAsync(_Database, caller, token).ConfigureAwait(false);
                steps = await _Planner.PlanAsync(caller, document, request, context, checklist, token).ConfigureAwait(false);
            }

            AddRequested(checklist, steps, null);
            return new ManifestPlan
            {
                Valid = document.Valid,
                ApiVersion = document.Manifest?.ApiVersion,
                Name = document.Manifest?.Name,
                Errors = document.Errors,
                Steps = document.Valid ? steps.Select(s => s.Step).ToList() : new List<ManifestStep>(),
                Checklist = document.Valid ? checklist.Build() : new List<ManifestChecklistItem>(),
                WidensAuthority = steps.Any(s => s.Step.Kind == ManifestStepKindEnum.GrantAuthority && s.Step.Outcome == ManifestStepOutcomeEnum.Planned)
            };
        }

        /// <summary>
        /// Apply a manifest and record the apply, with how each step is undone.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="request">The manifest and how to apply it.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The record of the apply, with the setup checklist.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        /// <exception cref="ManifestInvalidException">Thrown when the manifest does not validate, with each error and its line.</exception>
        /// <exception cref="PersonOnlyException">Thrown when the apply grants authority or creates an executive and the person has no elevation, or when it grants
        /// authority and the caller is not a signed-in person.</exception>
        public async Task<ManifestApply> ApplyAsync(AuthContext caller, ManifestApplyRequest request, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(caller);
            ArgumentNullException.ThrowIfNull(request);
            if (!String.IsNullOrEmpty(caller.MissionId)) throw new UnauthorizedAccessException("A mission cannot apply a manifest.");
            ManifestDocument document = ManifestYamlReader.Read(request.Manifest);
            ManifestChecklistBuilder checklist = new ManifestChecklistBuilder();
            ManifestContext? context = null;
            List<ManifestPlannedStep> steps = new List<ManifestPlannedStep>();
            if (document.Valid)
            {
                context = await ManifestContext.ReadAsync(_Database, caller, token).ConfigureAwait(false);
                steps = await _Planner.PlanAsync(caller, document, request, context, checklist, token).ConfigureAwait(false);
            }

            if (!document.Valid) throw new ManifestInvalidException(document.Errors);
            if (request.GrantAuthority && steps.Any(s => s.Step.Kind == ManifestStepKindEnum.GrantAuthority && s.Step.Outcome == ManifestStepOutcomeEnum.Planned))
                PersonProof.Require(caller, "grant authority from a manifest");

            // A person is asked before anything is written, so that no file is left applied in part for want of a password.
            if (CallerKinds.IsPerson(caller) && steps.Any(s => s.Step.Kind == ManifestStepKindEnum.Create && s.Step.Outcome == ManifestStepOutcomeEnum.Planned && s.Draft?.HasOffice == true))
                PersonProof.Require(caller, "create an executive");

            ManifestApply apply = new ManifestApply
            {
                TenantId = context!.TenantId,
                UserId = caller.UserId,
                EmployeeId = CallerKinds.IsRun(caller) ? caller.EmployeeId : null,
                LineageId = caller.LineageId,
                ManifestName = document.Manifest!.Name,
                ApiVersion = document.Manifest.ApiVersion,
                ManifestHash = Hash(request.Manifest!),
                Reason = String.IsNullOrWhiteSpace(request.Reason) ? null : request.Reason.Trim()
            };
            await _Applier.RunAsync(caller, apply, steps, context, token).ConfigureAwait(false);

            List<string> waiting = steps.Where(s => s.Step.Outcome == ManifestStepOutcomeEnum.Requested).Select(s => s.Entry.Name).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
            if (waiting.Count > 0 && Requests != null)
            {
                ManifestApplyRequest asked = new ManifestApplyRequest { Manifest = request.Manifest, Reason = request.Reason, GrantAuthority = request.GrantAuthority, Only = waiting };
                string summary = "Apply manifest " + (apply.ManifestName ?? apply.Id) + " for " + String.Join(", ", waiting) + ": " + steps.Count(s => s.Step.Outcome == ManifestStepOutcomeEnum.Requested) + " step(s) outside the authority of the employee that applied it.";
                apply.ProposalId = await Requests.FileAsync(caller, asked, summary, token).ConfigureAwait(false);
            }

            AddRequested(checklist, steps, apply.ProposalId);
            apply.Steps = steps.Select(s => s.Step).ToList();
            apply.Checklist = checklist.Build();
            apply.Status = apply.Steps.All(s => s.Outcome == ManifestStepOutcomeEnum.Applied) ? ManifestApplyStatusEnum.Applied : ManifestApplyStatusEnum.PartlyApplied;
            await _Database.ManifestApplies.CreateAsync(apply, token).ConfigureAwait(false);
            return apply;
        }

        /// <summary>
        /// Undo the steps of an apply that ran, last first. A step whose employee or template changed again since is left as
        /// it is, with the reason.
        /// </summary>
        /// <param name="caller">A signed-in person.</param>
        /// <param name="id">Apply id.</param>
        /// <param name="request">Why, or null.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The apply, with what the revert did to each step.</returns>
        /// <exception cref="ArgumentNullException">Thrown when caller is null.</exception>
        /// <exception cref="KeyNotFoundException">Thrown when the apply is not found.</exception>
        /// <exception cref="PersonOnlyException">Thrown when the caller is not a signed-in person.</exception>
        /// <exception cref="InvalidOperationException">Thrown when the apply was reverted already.</exception>
        public async Task<ManifestApply> RevertAsync(AuthContext caller, string id, ManifestRevertRequest? request, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(caller);
            ManifestApply apply = await ReadAsync(caller, id, token).ConfigureAwait(false) ?? throw new KeyNotFoundException("Manifest apply not found: " + id + ".");
            PersonProof.Require(caller, "revert a manifest apply");
            if (apply.RevertedUtc != null) throw new InvalidOperationException("Manifest apply " + apply.Id + " was reverted on " + apply.RevertedUtc.Value.ToString("u") + ".");
            await _Reverter.RunAsync(caller, apply, request?.Reason, token).ConfigureAwait(false);
            await _Database.ManifestApplies.UpdateAsync(apply, token).ConfigureAwait(false);
            return apply;
        }

        /// <summary>
        /// Read an apply of the caller's tenant.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="id">Apply id.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The apply, or null.</returns>
        /// <exception cref="ArgumentNullException">Thrown when caller is null.</exception>
        public Task<ManifestApply?> ReadAsync(AuthContext caller, string id, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(caller);
            return _Database.ManifestApplies.ReadAsync(ManifestContext.TenantOf(caller), id, token);
        }

        /// <summary>
        /// One page of the applies of the caller's tenant, newest first by default.
        /// </summary>
        /// <param name="caller">Caller.</param>
        /// <param name="query">Paging, order and created-time filters.</param>
        /// <param name="token">Cancellation token.</param>
        /// <returns>The page.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public Task<EnumerationResult<ManifestApply>> EnumerateAsync(AuthContext caller, EnumerationQuery query, CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(caller);
            ArgumentNullException.ThrowIfNull(query);
            return _Database.ManifestApplies.EnumeratePageAsync(query, ManifestContext.TenantOf(caller), token);
        }

        #endregion

        #region Private-Methods

        private static void AddRequested(ManifestChecklistBuilder checklist, List<ManifestPlannedStep> steps, string? proposalId)
        {
            List<string> waiting = steps.Where(s => s.Step.Outcome == ManifestStepOutcomeEnum.Requested).Select(s => s.Entry.Name).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
            if (waiting.Count == 0) return;
            checklist.Add(ManifestChecklistKindEnum.Approval, proposalId != null
                ? "Answer request " + proposalId + " in Needs You: it applies the steps outside the authority of the employee that applied the manifest."
                : "A signed-in person applies the manifest for the steps outside the authority of the employee.", waiting, proposalId != null ? "armada inbox" : null);
        }

        private static string Hash(string text)
        {
            return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text))).ToLowerInvariant();
        }

        #endregion
    }
}
