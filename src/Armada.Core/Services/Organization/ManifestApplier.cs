namespace Armada.Core.Services.Organization
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Authorization;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services.Authority;

    /// <summary>
    /// Runs the planned steps of a manifest apply in order, each through the service that owns it, and records on each step
    /// what became of it and how a revert undoes it. A step that fails leaves the others to run.
    /// </summary>
    internal sealed class ManifestApplier
    {
        #region Internal-Members

        // Hires for a run of an employee.
        internal Armada.Core.Services.Hiring.HiringService? Hiring { get; set; } = null;

        #endregion

        #region Private-Members

        private readonly DatabaseDriver _Database;
        private readonly EmployeeService _Employees;
        private readonly AuthorityGrantService _Grants;
        private readonly TreeOperationService _Tree;
        private readonly ManifestDirectoryServices _Directory;

        #endregion

        #region Constructors-and-Factories

        internal ManifestApplier(DatabaseDriver database, EmployeeService employees, AuthorityGrantService grants, TreeOperationService tree, ManifestDirectoryServices directory)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Employees = employees ?? throw new ArgumentNullException(nameof(employees));
            _Grants = grants ?? throw new ArgumentNullException(nameof(grants));
            _Tree = tree ?? throw new ArgumentNullException(nameof(tree));
            _Directory = directory ?? throw new ArgumentNullException(nameof(directory));
        }

        #endregion

        #region Internal-Methods

        internal async Task RunAsync(AuthContext caller, ManifestApply apply, List<ManifestPlannedStep> steps, ManifestContext context, CancellationToken token)
        {
            foreach (ManifestPlannedStep planned in steps)
            {
                ManifestStep step = planned.Step;
                if (step.Outcome != ManifestStepOutcomeEnum.Planned) continue;
                EmployeeChangeNote note = new EmployeeChangeNote
                {
                    Reason = (String.IsNullOrWhiteSpace(apply.Reason) ? "Applied from manifest" : apply.Reason!.Trim()) + " (" + apply.Id + ").",
                    Evidence = new List<string> { apply.Id },
                    FromManifest = true
                };
                try
                {
                    string? failure = step.Kind switch
                    {
                        ManifestStepKindEnum.CreateTemplate => await CreateTemplateAsync(caller, planned, context, token).ConfigureAwait(false),
                        ManifestStepKindEnum.ChangeTemplate => await ChangeTemplateAsync(caller, planned, token).ConfigureAwait(false),
                        ManifestStepKindEnum.Create => await CreateAsync(caller, planned, note, context, token).ConfigureAwait(false),
                        ManifestStepKindEnum.Change => await ChangeAsync(caller, planned, note, token).ConfigureAwait(false),
                        ManifestStepKindEnum.Move => await MoveAsync(caller, planned, note, context, token).ConfigureAwait(false),
                        ManifestStepKindEnum.Retire => await RetireAsync(caller, planned, apply, token).ConfigureAwait(false),
                        ManifestStepKindEnum.SetSkills => await SetSkillsAsync(caller, planned, context, token).ConfigureAwait(false),
                        ManifestStepKindEnum.SetCard => await SetCardAsync(caller, planned, context, token).ConfigureAwait(false),
                        ManifestStepKindEnum.ConnectTeams => await ConnectAsync(caller, planned, context, token).ConfigureAwait(false),
                        ManifestStepKindEnum.SetStandingOrder => await SetStandingOrderAsync(caller, planned, note, context, token).ConfigureAwait(false),
                        ManifestStepKindEnum.SetEnvelope => await SetEnvelopeAsync(caller, planned, context, token).ConfigureAwait(false),
                        _ => await GrantAsync(caller, planned, context, token).ConfigureAwait(false)
                    };
                    step.Outcome = failure == null ? ManifestStepOutcomeEnum.Applied : ManifestStepOutcomeEnum.Failed;
                    step.Message = failure;
                }
                catch (Exception ex) when (!(ex is OperationCanceledException))
                {
                    step.Outcome = ManifestStepOutcomeEnum.Failed;
                    step.Message = ex.Message;
                }
            }
        }

        #endregion

        #region Private-Methods

        private async Task<string?> CreateTemplateAsync(AuthContext caller, ManifestPlannedStep planned, ManifestContext context, CancellationToken token)
        {
            if (await _Database.PromptTemplates.ReadByNameAsync(planned.TemplateName!, token).ConfigureAwait(false) != null)
                return "Prompt template " + planned.TemplateName + " was created by someone else in the meantime. Preview the manifest again.";
            bool admin = caller.IsAdmin || caller.IsTenantAdmin;
            PromptTemplate template = new PromptTemplate(planned.TemplateName!, planned.TemplateContent!)
            {
                TenantId = context.TenantId,
                UserId = caller.UserId,
                Scope = admin ? ScopeEnum.TenantWide : ScopeEnum.UserSpecific,
                Category = "employee",
                Description = "Instructions of " + planned.Entry.Name + ", from an organization manifest."
            };
            await _Database.PromptTemplates.CreateAsync(template, token).ConfigureAwait(false);
            planned.Step.Inverse = new ManifestInverse { Kind = ManifestInverseKindEnum.None, TemplateName = template.Name };
            return null;
        }

        private async Task<string?> ChangeTemplateAsync(AuthContext caller, ManifestPlannedStep planned, CancellationToken token)
        {
            PromptTemplate? template = await _Database.PromptTemplates.ReadByNameAsync(planned.TemplateName!, token).ConfigureAwait(false);
            if (template == null) return "Prompt template " + planned.TemplateName + " is gone. Preview the manifest again.";
            string before = template.Content;
            template.Content = planned.TemplateContent!;
            template.LastUpdateUtc = DateTime.UtcNow;
            await _Database.PromptTemplates.UpdateAsync(template, token).ConfigureAwait(false);
            planned.Step.Inverse = new ManifestInverse
            {
                Kind = ManifestInverseKindEnum.RestoreTemplate,
                TemplateName = template.Name,
                TemplateContent = before,
                AppliedContentHash = EmployeeDefinition.HashText(template.Content)
            };
            await _Employees.RecordTemplateTextAsync(caller, template.Name, token).ConfigureAwait(false);
            return null;
        }

        private async Task<string?> CreateAsync(AuthContext caller, ManifestPlannedStep planned, EmployeeChangeNote note, ManifestContext context, CancellationToken token)
        {
            Employee draft = planned.Draft!;
            if (planned.ManagerName != null)
            {
                Employee? manager = context.Employee(planned.ManagerName);
                if (manager == null) return "Its manager " + planned.ManagerName + " was not hired, so it was not either.";
                draft.ParentEmployeeId = manager.Id;
            }

            if (CallerKinds.IsRun(caller)) return await HireAsync(caller, planned, draft, note, context, token).ConfigureAwait(false);
            EmployeeWriteResult result;
            if (draft.HasOffice)
            {
                PersonProof.Require(caller, "create an executive");
                result = await _Employees.CreateAsync(caller, draft, note, new List<AuthorityItem>(), token).ConfigureAwait(false);
            }
            else
            {
                result = await _Employees.CreateAsync(caller, draft, note, token).ConfigureAwait(false);
            }

            if (result.Status != EmployeeWriteStatusEnum.Ok) return result.Message;
            context.Remember(result.Employee!);
            planned.Step.EmployeeId = result.Employee!.Id;
            planned.Step.Inverse = new ManifestInverse { Kind = ManifestInverseKindEnum.Retire, EmployeeId = result.Employee.Id, AppliedRevisionId = result.Revision?.Id };
            return null;
        }

        // A run hires as hire_employee does: inside its authority, through the guards, and recorded as the hirer.
        private async Task<string?> HireAsync(AuthContext caller, ManifestPlannedStep planned, Employee draft, EmployeeChangeNote note, ManifestContext context, CancellationToken token)
        {
            if (Hiring == null) return "This Admiral cannot hire from a manifest. Hire " + draft.Name + " with hire_employee.";
            HireRequest request = new HireRequest
            {
                Name = draft.Name, Title = draft.Title, Description = draft.Description, Duties = draft.Duties.ToList(), PromptTemplateName = draft.PromptTemplateName,
                ParentEmployeeId = draft.ParentEmployeeId, DefaultCaptainId = draft.DefaultCaptainId, CaptainPriorities = draft.CaptainPriorities.ToList(), Reason = note.Reason
            };
            AuthorityResult<HireResult> hired = await Hiring.HireAsync(caller, request, note, token).ConfigureAwait(false);
            if (hired.Value == null) return hired.Message;
            if (hired.Value.Employee == null) return hired.Value.Message ?? "It waits for a person.";
            context.Remember(hired.Value.Employee);
            planned.Step.EmployeeId = hired.Value.Employee.Id;
            planned.Step.Inverse = new ManifestInverse { Kind = ManifestInverseKindEnum.Retire, EmployeeId = hired.Value.Employee.Id, AppliedRevisionId = hired.Value.Revision?.Id };
            return null;
        }

        private async Task<string?> ChangeAsync(AuthContext caller, ManifestPlannedStep planned, EmployeeChangeNote note, CancellationToken token)
        {
            Employee? before = await _Database.Employees.ReadAsync(planned.Step.EmployeeId!, token).ConfigureAwait(false);
            if (before == null) return planned.Step.EmployeeName + " is gone.";
            EmployeeRevision? current = before.CurrentRevisionId == null ? null : await _Database.EmployeeRevisions.ReadAsync(before.TenantId!, before.CurrentRevisionId, token).ConfigureAwait(false);
            EmployeeWriteResult result = await _Employees.UpdateAsync(caller, before.Id, planned.Update!, note, token).ConfigureAwait(false);
            if (result.Status != EmployeeWriteStatusEnum.Ok) return result.Message;
            planned.Step.Inverse = new ManifestInverse
            {
                Kind = ManifestInverseKindEnum.Rollback,
                EmployeeId = before.Id,
                RevisionNumber = result.Revision != null ? current?.Number : null,
                AppliedRevisionId = result.Revision?.Id ?? before.CurrentRevisionId,
                RestoresPlace = true,
                Title = before.Title,
                Description = before.Description,
                Shared = before.Shared
            };
            return null;
        }

        private async Task<string?> MoveAsync(AuthContext caller, ManifestPlannedStep planned, EmployeeChangeNote note, ManifestContext context, CancellationToken token)
        {
            Employee? before = await _Database.Employees.ReadAsync(planned.Step.EmployeeId!, token).ConfigureAwait(false);
            if (before == null) return planned.Step.EmployeeName + " is gone.";
            string? managerId = null;
            if (planned.ManagerName != null)
            {
                managerId = context.Employee(planned.ManagerName)?.Id;
                if (managerId == null) return "Its new manager " + planned.ManagerName + " was not hired, so it stays where it is.";
            }

            EmployeeUpdateRequest move = new EmployeeUpdateRequest { ParentEmployeeId = managerId, ParentEmployeeIdPresent = true };
            EmployeeWriteResult result = await _Employees.UpdateAsync(caller, before.Id, move, note, token).ConfigureAwait(false);
            if (result.Status != EmployeeWriteStatusEnum.Ok) return result.Message;
            context.Remember(result.Employee!);
            planned.Step.Inverse = new ManifestInverse { Kind = ManifestInverseKindEnum.Move, EmployeeId = before.Id, ParentEmployeeId = before.ParentEmployeeId };
            return null;
        }

        // Through the tree operations, so that a retirement from a manifest closes the inbox, withdraws the card, moves the
        // direct reports and revokes authority as any other does.
        private async Task<string?> RetireAsync(AuthContext caller, ManifestPlannedStep planned, ManifestApply apply, CancellationToken token)
        {
            Employee? before = await _Database.Employees.ReadAsync(planned.Step.EmployeeId!, token).ConfigureAwait(false);
            if (before == null) return planned.Step.EmployeeName + " is gone.";
            await _Tree.RetireAsync(caller, before.Id, new RetireRequest { Reason = (String.IsNullOrWhiteSpace(apply.Reason) ? "Retired by manifest" : apply.Reason!.Trim()) + " (" + apply.Id + ")." }, token).ConfigureAwait(false);
            planned.Step.Inverse = new ManifestInverse { Kind = ManifestInverseKindEnum.Restore, EmployeeId = before.Id, ParentEmployeeId = before.ParentEmployeeId };
            return null;
        }

        private async Task<string?> SetSkillsAsync(AuthContext caller, ManifestPlannedStep planned, ManifestContext context, CancellationToken token)
        {
            Employee? employee = context.Employee(planned.Step.EmployeeId ?? planned.Entry.Name);
            if (employee == null) return planned.Entry.Name + " was not hired, so it got no skills.";
            List<string> before = await _Database.EmployeeSkills.ReadSkillIdsAsync(employee.Id, token).ConfigureAwait(false);
            await _Directory.Skills.SetAsync(caller, employee.Id, new EmployeeSkillsRequest { Skills = planned.SkillIds!.ToList() }, token).ConfigureAwait(false);
            planned.Step.EmployeeId = employee.Id;
            planned.Step.Inverse = new ManifestInverse { Kind = ManifestInverseKindEnum.RestoreSkills, EmployeeId = employee.Id, Skills = before };
            return null;
        }

        private async Task<string?> SetCardAsync(AuthContext caller, ManifestPlannedStep planned, ManifestContext context, CancellationToken token)
        {
            Employee? employee = context.Employee(planned.Step.EmployeeId ?? planned.Entry.Name);
            if (employee == null) return planned.Entry.Name + " was not hired, so its card was not written.";
            AgentCardOverrides before = await _Database.AgentCardOverrides.ReadAsync(employee.Id, token).ConfigureAwait(false);
            await _Directory.Cards.UpdateAsync(caller, employee.Id, planned.Card!, token).ConfigureAwait(false);
            planned.Step.EmployeeId = employee.Id;
            planned.Step.Inverse = new ManifestInverse { Kind = ManifestInverseKindEnum.RestoreCard, EmployeeId = employee.Id, Card = before };
            return null;
        }

        private async Task<string?> ConnectAsync(AuthContext caller, ManifestPlannedStep planned, ManifestContext context, CancellationToken token)
        {
            List<string> between = planned.Connection!.Between.Where(n => n.Length > 0).ToList();
            Employee? first = context.Employee(between[0]);
            Employee? second = context.Employee(between[1]);
            if (first == null || second == null) return (first == null ? between[0] : between[1]) + " was not hired, so the teams were not joined.";
            TeamConnection connection = await _Directory.Connections.CreateAsync(caller, new TeamConnectionRequest { FirstEmployeeId = first.Id, SecondEmployeeId = second.Id, Reason = planned.Connection.Reason }, token).ConfigureAwait(false);
            planned.Step.EmployeeId = first.Id;
            planned.Step.Inverse = new ManifestInverse { Kind = ManifestInverseKindEnum.Disconnect, EmployeeId = first.Id, ItemId = connection.Id };
            return null;
        }

        private async Task<string?> SetStandingOrderAsync(AuthContext caller, ManifestPlannedStep planned, EmployeeChangeNote note, ManifestContext context, CancellationToken token)
        {
            if (_Directory.Orders == null) return "This Admiral runs no standing orders.";
            Employee? employee = context.Employee(planned.Step.EmployeeId ?? planned.Entry.Name);
            if (employee == null) return planned.Entry.Name + " was not hired, so it got no standing order.";
            StandingOrderRequest request = planned.Order!;
            request.EmployeeId = employee.Id;
            request.Reason = note.Reason;
            planned.Step.EmployeeId = employee.Id;
            if (planned.OrderId == null)
            {
                StandingOrder made = await _Directory.Orders.CreateAsync(caller, request, token).ConfigureAwait(false);
                planned.Step.Inverse = new ManifestInverse { Kind = ManifestInverseKindEnum.PauseStandingOrder, EmployeeId = employee.Id, ItemId = made.Id };
                return null;
            }

            StandingOrder? before = await _Database.StandingOrders.ReadAsync(planned.OrderId, token).ConfigureAwait(false);
            if (before == null) return "The standing order is gone. Preview the manifest again.";
            StandingOrder changed = await _Directory.Orders.UpdateAsync(caller, before.Id, request, token).ConfigureAwait(false);
            planned.Step.Inverse = new ManifestInverse { Kind = ManifestInverseKindEnum.RestoreStandingOrder, EmployeeId = employee.Id, ItemId = changed.Id, RevisionNumber = changed.Revision, StandingOrder = before.Definition };
            return null;
        }

        private async Task<string?> SetEnvelopeAsync(AuthContext caller, ManifestPlannedStep planned, ManifestContext context, CancellationToken token)
        {
            Employee? employee = context.Employee(planned.Step.EmployeeId ?? planned.Entry.Name);
            if (employee == null) return planned.Entry.Name + " was not hired, so it got no envelope.";
            EmployeeEnvelopeRequest request = planned.Envelope!;
            string key = EnvelopeScopes.KeyOf(request.Duty, request.Tier, null);
            EmployeeEnvelope? before = (await _Database.EmployeeEnvelopes.EnumerateByEmployeeAsync(context.TenantId, employee.Id, token).ConfigureAwait(false))
                .FirstOrDefault(e => String.Equals(EnvelopeScopes.KeyOf(e), key, StringComparison.Ordinal));
            await _Directory.Envelopes.SetAsync(caller, employee.Id, request, token).ConfigureAwait(false);
            planned.Step.EmployeeId = employee.Id;
            planned.Step.Inverse = new ManifestInverse
            {
                Kind = ManifestInverseKindEnum.RestoreEnvelope,
                EmployeeId = employee.Id,
                Envelope = before != null ? ManifestWorkPlanner.RequestOf(before) : new EmployeeEnvelopeRequest { Duty = request.Duty, Tier = request.Tier }
            };
            return null;
        }

        private async Task<string?> GrantAsync(AuthContext caller, ManifestPlannedStep planned, ManifestContext context, CancellationToken token)
        {
            PersonProof.Require(caller, "grant authority from a manifest");
            Employee? employee = context.Employee(planned.Entry.Name);
            if (employee == null) return planned.Entry.Name + " was not hired, so it was granted nothing.";
            AuthorityGrantRequest grant = planned.Grant!;
            grant.Scopes = grant.Scopes.Select(s => new AuthorityScope(s.Kind, context.ScopeId(s))).ToList();
            AuthorityResult<AuthorityItem> result = await _Grants.GrantAsync(caller, employee.Id, grant, token).ConfigureAwait(false);
            if (result.Value == null) return result.Message;
            planned.Step.EmployeeId = employee.Id;
            planned.Step.Inverse = new ManifestInverse { Kind = ManifestInverseKindEnum.Revoke, EmployeeId = employee.Id, ItemId = result.Value.Id };
            return null;
        }

        #endregion
    }
}
