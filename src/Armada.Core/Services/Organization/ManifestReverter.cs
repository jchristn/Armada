namespace Armada.Core.Services.Organization
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services.Authority;

    /// <summary>
    /// Undoes the steps of a manifest apply that ran, last first. A step whose employee or template changed again since is
    /// left as it is, with the reason, so that a revert never throws away a later change.
    /// </summary>
    internal sealed class ManifestReverter
    {
        #region Private-Members

        private readonly DatabaseDriver _Database;
        private readonly EmployeeService _Employees;
        private readonly AuthorityGrantService _Grants;
        private readonly TreeOperationService _Tree;
        private readonly ManifestDirectoryServices _Directory;

        #endregion

        #region Constructors-and-Factories

        internal ManifestReverter(DatabaseDriver database, EmployeeService employees, AuthorityGrantService grants, TreeOperationService tree, ManifestDirectoryServices directory)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
            _Employees = employees ?? throw new ArgumentNullException(nameof(employees));
            _Grants = grants ?? throw new ArgumentNullException(nameof(grants));
            _Tree = tree ?? throw new ArgumentNullException(nameof(tree));
            _Directory = directory ?? throw new ArgumentNullException(nameof(directory));
        }

        #endregion

        #region Internal-Methods

        internal async Task RunAsync(AuthContext caller, ManifestApply apply, string? reason, CancellationToken token)
        {
            EmployeeChangeNote note = new EmployeeChangeNote
            {
                Reason = (String.IsNullOrWhiteSpace(reason) ? "Reverted manifest apply" : reason!.Trim()) + " (" + apply.Id + ").",
                Evidence = new List<string> { apply.Id }
            };
            foreach (ManifestStep step in apply.Steps.Where(s => s.Outcome == ManifestStepOutcomeEnum.Applied).Reverse())
            {
                string? left;
                try
                {
                    left = await UndoAsync(caller, step.Inverse ?? new ManifestInverse(), note, token).ConfigureAwait(false);
                }
                catch (Exception ex) when (!(ex is OperationCanceledException))
                {
                    left = ex.Message;
                }

                step.Outcome = left == null ? ManifestStepOutcomeEnum.Reverted : ManifestStepOutcomeEnum.NotReverted;
                step.Message = left ?? (step.Inverse?.Kind == ManifestInverseKindEnum.None && step.Inverse.TemplateName != null
                    ? "Prompt template " + step.Inverse.TemplateName + " stays; delete it by hand when no employee uses it." : null);
            }

            bool any = apply.Steps.Any(s => s.Outcome == ManifestStepOutcomeEnum.NotReverted);
            apply.Status = any ? ManifestApplyStatusEnum.PartlyReverted : ManifestApplyStatusEnum.Reverted;
            apply.RevertedUtc = DateTime.UtcNow;
            apply.RevertedByUserId = caller.UserId;
            apply.RevertReason = String.IsNullOrWhiteSpace(reason) ? null : reason.Trim();
        }

        #endregion

        #region Private-Methods

        // Null when the step was undone, else why it was left.
        private async Task<string?> UndoAsync(AuthContext caller, ManifestInverse inverse, EmployeeChangeNote note, CancellationToken token)
        {
            switch (inverse.Kind)
            {
                case ManifestInverseKindEnum.None:
                    return null;
                case ManifestInverseKindEnum.Retire:
                {
                    Employee? employee = await _Database.Employees.ReadAsync(inverse.EmployeeId!, token).ConfigureAwait(false);
                    if (employee == null || employee.Status == EmployeeStatusEnum.Retired) return null;
                    await _Tree.RetireAsync(caller, employee.Id, new RetireRequest { Reason = note.Reason }, token).ConfigureAwait(false);
                    return null;
                }
                case ManifestInverseKindEnum.Rollback:
                {
                    Employee? employee = await _Database.Employees.ReadAsync(inverse.EmployeeId!, token).ConfigureAwait(false);
                    if (employee == null) return "The employee is gone.";
                    if (!String.Equals(employee.CurrentRevisionId, inverse.AppliedRevisionId, StringComparison.Ordinal))
                        return employee.Name + " changed again after the apply, so its definition stays. Roll it back by hand from its revisions.";
                    if (inverse.RevisionNumber.HasValue)
                    {
                        EmployeeWriteResult rolled = await _Employees.RollbackAsync(caller, employee.Id, inverse.RevisionNumber.Value, note, token).ConfigureAwait(false);
                        if (rolled.Status != EmployeeWriteStatusEnum.Ok) return rolled.Message;
                    }

                    if (!inverse.RestoresPlace) return null;
                    EmployeeUpdateRequest place = new EmployeeUpdateRequest { Title = inverse.Title ?? "", Description = inverse.Description ?? "", Shared = inverse.Shared };
                    EmployeeWriteResult placed = await _Employees.UpdateAsync(caller, employee.Id, place, note, token).ConfigureAwait(false);
                    return placed.Status == EmployeeWriteStatusEnum.Ok ? null : placed.Message;
                }
                case ManifestInverseKindEnum.Move:
                {
                    EmployeeUpdateRequest move = new EmployeeUpdateRequest { ParentEmployeeId = inverse.ParentEmployeeId, ParentEmployeeIdPresent = true };
                    EmployeeWriteResult result = await _Employees.UpdateAsync(caller, inverse.EmployeeId!, move, note, token).ConfigureAwait(false);
                    return result.Status == EmployeeWriteStatusEnum.Ok ? null : result.Message;
                }
                case ManifestInverseKindEnum.Restore:
                {
                    Employee? employee = await _Database.Employees.ReadAsync(inverse.EmployeeId!, token).ConfigureAwait(false);
                    if (employee == null) return "The employee is gone.";
                    if (employee.Status != EmployeeStatusEnum.Retired) return null;
                    Employee? manager = inverse.ParentEmployeeId == null ? null : await _Database.Employees.ReadAsync(inverse.ParentEmployeeId, token).ConfigureAwait(false);
                    string? managerId = manager != null && manager.Status != EmployeeStatusEnum.Retired ? manager.Id : null;
                    await _Tree.RestoreAsync(caller, employee.Id, new RestoreRequest { ManagerId = managerId, Reason = note.Reason }, token).ConfigureAwait(false);
                    return null;
                }
                case ManifestInverseKindEnum.RestoreSkills:
                    await _Directory.Skills.SetAsync(caller, inverse.EmployeeId!, new EmployeeSkillsRequest { Skills = inverse.Skills ?? new List<string>() }, token).ConfigureAwait(false);
                    return null;
                case ManifestInverseKindEnum.RestoreCard:
                    await _Directory.Cards.UpdateAsync(caller, inverse.EmployeeId!, inverse.Card ?? new AgentCardOverrides(), token).ConfigureAwait(false);
                    return null;
                case ManifestInverseKindEnum.Disconnect:
                    await _Directory.Connections.DeleteAsync(caller, inverse.ItemId!, token).ConfigureAwait(false);
                    return null;
                case ManifestInverseKindEnum.PauseStandingOrder:
                    if (_Directory.Orders == null) return "This Admiral runs no standing orders.";
                    await _Directory.Orders.PauseAsync(caller, inverse.ItemId, note.Reason, token).ConfigureAwait(false);
                    return null;
                case ManifestInverseKindEnum.RestoreStandingOrder:
                    if (_Directory.Orders == null) return "This Admiral runs no standing orders.";
                    await _Directory.Orders.RestoreAsync(caller, inverse.ItemId!, inverse.StandingOrder!, inverse.RevisionNumber, note.Reason, token).ConfigureAwait(false);
                    return null;
                case ManifestInverseKindEnum.RestoreEnvelope:
                    ManifestEnvelope was = inverse.Envelope!;
                    await _Directory.Envelopes.SetAsync(caller, inverse.EmployeeId!, new EmployeeEnvelopeRequest
                    {
                        Duty = was.Duty, Tier = was.Tier, MaxFiles = was.MaxFiles, MaxSteps = was.MaxSteps, MaxContextTokens = was.MaxContextTokens, Capabilities = was.Capabilities, Reason = was.Reason
                    }, token).ConfigureAwait(false);
                    return null;
                case ManifestInverseKindEnum.Revoke:
                {
                    AuthorityResult<AuthorityItem> result = await _Grants.RevokeAsync(caller, inverse.EmployeeId!, inverse.ItemId!, token).ConfigureAwait(false);
                    return result.Value != null ? null : result.Message;
                }
                case ManifestInverseKindEnum.RestoreTemplate:
                {
                    PromptTemplate? template = await _Database.PromptTemplates.ReadByNameAsync(inverse.TemplateName!, token).ConfigureAwait(false);
                    if (template == null) return "Prompt template " + inverse.TemplateName + " is gone.";
                    if (!String.Equals(EmployeeDefinition.HashText(template.Content), inverse.AppliedContentHash, StringComparison.Ordinal))
                        return "Prompt template " + template.Name + " changed again after the apply, so its text stays.";
                    template.Content = inverse.TemplateContent ?? "";
                    template.LastUpdateUtc = DateTime.UtcNow;
                    await _Database.PromptTemplates.UpdateAsync(template, token).ConfigureAwait(false);
                    await _Employees.RecordTemplateTextAsync(caller, template.Name, token).ConfigureAwait(false);
                    return null;
                }
                default:
                    return null;
            }
        }

        #endregion
    }
}
