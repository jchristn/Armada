namespace Armada.Core.Services.Organization
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// The standing orders and envelopes of a manifest: checks them, plans one step for each that differs from what the
    /// employee has, and writes them back on an export.
    /// </summary>
    internal sealed class ManifestWorkPlanner
    {
        #region Private-Members

        private readonly DatabaseDriver _Database;

        #endregion

        #region Constructors-and-Factories

        internal ManifestWorkPlanner(DatabaseDriver database)
        {
            _Database = database ?? throw new ArgumentNullException(nameof(database));
        }

        #endregion

        #region Internal-Methods

        // What can be checked before any step is planned: the counts, the keys and the vessels.
        internal static void CheckFields(ManifestDocument document, ManifestEmployee entry, string path, ManifestContext context)
        {
            if (entry.StandingOrders.Count > OrganizationManifest.MaxStandingOrders) document.Error(path + ".standingOrders", "An employee has at most " + OrganizationManifest.MaxStandingOrders + " standing orders in a manifest.");
            if (entry.Envelopes.Count > EmployeeEnvelope.MaxPerEmployee) document.Error(path + ".envelope", "An employee has at most " + EmployeeEnvelope.MaxPerEmployee + " envelopes.");
            HashSet<string> titles = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            for (int index = 0; index < entry.StandingOrders.Count; index++)
            {
                ManifestStandingOrder order = entry.StandingOrders[index];
                string at = path + ".standingOrders[" + index + "]";
                if (!titles.Add(order.Title)) document.Error(at + ".title", "Two standing orders of " + entry.Name + " have the title " + order.Title + ".");
                if (!String.IsNullOrWhiteSpace(order.Vessel) && VesselOf(order.Vessel, context) == null)
                    document.Error(at + ".vessel", "Vessel " + order.Vessel + " does not exist on this Admiral. Add it first, or leave the order out.");
            }

            HashSet<string> scopes = new HashSet<string>(StringComparer.Ordinal);
            for (int index = 0; index < entry.Envelopes.Count; index++)
            {
                if (!scopes.Add(EnvelopeScopes.KeyOf(entry.Envelopes[index].Duty, entry.Envelopes[index].Tier, null)))
                    document.Error(path + ".envelope[" + index + "]", "Two envelopes of " + entry.Name + " are for the same duty and tier.");
            }
        }

        internal async Task PlanAsync(ManifestDocument document, ManifestEmployee entry, Employee? existing, string path, ManifestContext context, List<ManifestPlannedStep> steps, CancellationToken token)
        {
            if (entry.StandingOrders.Count > 0)
            {
                List<StandingOrder> held = existing == null ? new List<StandingOrder>() : await ReadOrdersAsync(existing, context, token).ConfigureAwait(false);
                for (int index = 0; index < entry.StandingOrders.Count; index++)
                    PlanOrder(document, entry, existing, path + ".standingOrders[" + index + "]", entry.StandingOrders[index], held, context, steps);
            }

            if (entry.Envelopes.Count == 0) return;
            List<EmployeeEnvelope> envelopes = existing == null ? new List<EmployeeEnvelope>()
                : await _Database.EmployeeEnvelopes.EnumerateByEmployeeAsync(context.TenantId, existing.Id, token).ConfigureAwait(false);
            for (int index = 0; index < entry.Envelopes.Count; index++)
                PlanEnvelope(document, entry, existing, path + ".envelope[" + index + "]", entry.Envelopes[index], envelopes, steps);
        }

        internal async Task ExportAsync(ManifestEmployee entry, Employee employee, ManifestContext context, ManifestExport export, CancellationToken token)
        {
            HashSet<string> titles = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (StandingOrder order in await ReadOrdersAsync(employee, context, token).ConfigureAwait(false))
            {
                if (!titles.Add(order.Definition.Title))
                {
                    export.Notes.Add(employee.Name + " has more than one standing order titled " + order.Definition.Title + ". Only the oldest is written.");
                    continue;
                }

                StandingOrderDefinition definition = order.Definition;
                entry.StandingOrders.Add(new ManifestStandingOrder
                {
                    Title = definition.Title,
                    Objective = definition.Objective,
                    Healthy = definition.Healthy,
                    MayDo = definition.MayDo,
                    EscalateTo = definition.EscalateTo,
                    Schedule = definition.Schedule == StandingOrderScheduleEnum.Interval ? null : definition.Schedule,
                    MinIntervalMinutes = definition.MinIntervalMinutes,
                    MaxIntervalMinutes = definition.MaxIntervalMinutes,
                    CronExpression = definition.CronExpression,
                    TimeZone = definition.TimeZone,
                    Action = definition.Action == StandingOrderActionEnum.Wake ? null : definition.Action,
                    Vessel = definition.VesselId == null ? null : VesselOf(definition.VesselId, context)?.Name ?? definition.VesselId,
                    Pipeline = definition.Pipeline == null ? null : context.ScopeName(new AuthorityScope(AuthorityScopeKindEnum.Pipeline, definition.Pipeline)),
                    WorkEmployee = WorkerName(definition, context),
                    WorkDuty = definition.WorkDuty,
                    Instructions = definition.Instructions,
                    CatchUp = definition.CatchUp == WakeCatchUpEnum.Skip ? null : definition.CatchUp,
                    // A paused order does not start by itself where the file is applied.
                    State = order.State == StandingOrderStateEnum.Draft || order.State == StandingOrderStateEnum.Paused ? StandingOrderStateEnum.Draft : null
                });
            }

            foreach (EmployeeEnvelope envelope in await _Database.EmployeeEnvelopes.EnumerateByEmployeeAsync(context.TenantId, employee.Id, token).ConfigureAwait(false))
            {
                if (envelope.CaptainTarget != null)
                {
                    export.Notes.Add("The envelope of " + employee.Name + " for " + envelope.CaptainTarget.Describe() + " is not written: it names a captain of this Admiral.");
                    continue;
                }

                entry.Envelopes.Add(EntryOf(envelope));
            }
        }

        internal static ManifestEnvelope EntryOf(EmployeeEnvelope envelope)
        {
            return new ManifestEnvelope
            {
                Duty = envelope.Duty, Tier = envelope.Tier, MaxFiles = envelope.MaxFiles, MaxSteps = envelope.MaxSteps, MaxContextTokens = envelope.MaxContextTokens,
                Capabilities = envelope.Capabilities.ToList(), Reason = envelope.Reason
            };
        }

        #endregion

        #region Private-Methods

        private async Task<List<StandingOrder>> ReadOrdersAsync(Employee employee, ManifestContext context, CancellationToken token)
        {
            return (await _Database.StandingOrders.EnumeratePageAsync(new EnumerationQuery { MaxResults = CollectionLimits.MaxPageSize, Order = EnumerationOrderEnum.CreatedAscending },
                ScopedEnumerationFilter.ForTenant(context.TenantId), new StandingOrderCriteria { EmployeeId = employee.Id }, token).ConfigureAwait(false)).Objects;
        }

        private static void PlanOrder(ManifestDocument document, ManifestEmployee entry, Employee? existing, string path, ManifestStandingOrder wanted, List<StandingOrder> held, ManifestContext context, List<ManifestPlannedStep> steps)
        {
            StandingOrder? current = held.FirstOrDefault(o => String.Equals(o.Definition.Title, wanted.Title, StringComparison.OrdinalIgnoreCase));
            StandingOrderRequest request = new StandingOrderRequest
            {
                Title = wanted.Title,
                Objective = wanted.Objective,
                Healthy = Written(document, path, "healthy", wanted.Healthy),
                MayDo = Written(document, path, "mayDo", wanted.MayDo),
                EscalateTo = Written(document, path, "escalateTo", wanted.EscalateTo),
                Schedule = wanted.Schedule,
                MinIntervalMinutes = wanted.MinIntervalMinutes,
                MaxIntervalMinutes = wanted.MaxIntervalMinutes,
                CronExpression = Written(document, path, "cronExpression", wanted.CronExpression),
                TimeZone = Written(document, path, "timeZone", wanted.TimeZone),
                Action = wanted.Action,
                VesselId = Written(document, path, "vessel", VesselOf(wanted.Vessel, context)?.Id),
                Pipeline = Written(document, path, "pipeline", wanted.Pipeline),
                WorkEmployee = Written(document, path, "workEmployee", wanted.WorkEmployee),
                WorkDuty = wanted.WorkDuty,
                Instructions = Written(document, path, "instructions", wanted.Instructions),
                CatchUp = wanted.CatchUp,
                State = current == null ? wanted.State : null
            };
            StandingOrderDefinition before = current?.Definition ?? new StandingOrderDefinition();
            StandingOrderDefinition after;
            try
            {
                after = StandingOrderService.Apply(before.Clone(), request);
            }
            catch (ArgumentException ex)
            {
                document.Error(path, ex.Message);
                return;
            }

            ManifestStep step = Step(ManifestStepKindEnum.SetStandingOrder, entry, existing, document.LineOf(path));
            string field = "standingOrders." + wanted.Title;
            if (current == null) step.Changes.Add(new ManifestFieldChange { Field = field, After = after.Objective });
            else
            {
                Differ(step, field + ".title", before.Title, after.Title);
                Differ(step, field + ".objective", before.Objective, after.Objective);
                Differ(step, field + ".healthy", before.Healthy, after.Healthy);
                Differ(step, field + ".mayDo", before.MayDo, after.MayDo);
                Differ(step, field + ".escalateTo", before.EscalateTo, after.EscalateTo);
                Differ(step, field + ".schedule", before.Schedule.ToString(), after.Schedule.ToString());
                Differ(step, field + ".minIntervalMinutes", Number(before.MinIntervalMinutes), Number(after.MinIntervalMinutes));
                Differ(step, field + ".maxIntervalMinutes", Number(before.MaxIntervalMinutes), Number(after.MaxIntervalMinutes));
                Differ(step, field + ".cronExpression", before.CronExpression, after.CronExpression);
                Differ(step, field + ".timeZone", before.TimeZone, after.TimeZone);
                Differ(step, field + ".action", before.Action.ToString(), after.Action.ToString());
                Differ(step, field + ".vessel", VesselOf(before.VesselId, context)?.Name ?? before.VesselId, VesselOf(after.VesselId, context)?.Name ?? after.VesselId);
                Differ(step, field + ".pipeline", before.Pipeline, after.Pipeline);
                Differ(step, field + ".workEmployee", WorkerName(before, context), WorkerName(after, context));
                Differ(step, field + ".workDuty", before.WorkDuty?.ToString(), after.WorkDuty?.ToString());
                Differ(step, field + ".instructions", before.Instructions, after.Instructions);
                Differ(step, field + ".catchUp", before.CatchUp.ToString(), after.CatchUp.ToString());
                if (step.Changes.Count == 0) return;
            }

            try
            {
                StandingOrderService.Check(after, DateTime.UtcNow);
            }
            catch (ArgumentException ex)
            {
                step.Outcome = ManifestStepOutcomeEnum.Refused;
                step.Message = ex.Message;
            }

            steps.Add(new ManifestPlannedStep(step, entry) { Order = request, OrderId = current?.Id });
        }

        private static string? WorkerName(StandingOrderDefinition definition, ManifestContext context)
        {
            return definition.WorkEmployeeId == null ? null : context.Employee(definition.WorkEmployeeId)?.Name ?? definition.WorkEmployeeId;
        }

        private static void PlanEnvelope(ManifestDocument document, ManifestEmployee entry, Employee? existing, string path, ManifestEnvelope wanted, List<EmployeeEnvelope> held, List<ManifestPlannedStep> steps)
        {
            string key = EnvelopeScopes.KeyOf(wanted.Duty, wanted.Tier, null);
            EmployeeEnvelope? current = held.FirstOrDefault(e => String.Equals(EnvelopeScopes.KeyOf(e), key, StringComparison.Ordinal));
            EmployeeEnvelopeRequest request = new EmployeeEnvelopeRequest
            {
                Duty = wanted.Duty,
                Tier = wanted.Tier,
                MaxFiles = document.Has(path + ".maxFiles") ? wanted.MaxFiles : current?.MaxFiles,
                MaxSteps = document.Has(path + ".maxSteps") ? wanted.MaxSteps : current?.MaxSteps,
                MaxContextTokens = document.Has(path + ".maxContextTokens") ? wanted.MaxContextTokens : current?.MaxContextTokens,
                Capabilities = (document.Has(path + ".capabilities") ? wanted.Capabilities : current?.Capabilities ?? new List<string>()).Distinct(StringComparer.Ordinal).OrderBy(c => c, StringComparer.Ordinal).ToList(),
                Reason = document.Has(path + ".reason") ? wanted.Reason : current?.Reason
            };
            string? was = current == null ? null : Limits(current.MaxFiles, current.MaxSteps, current.MaxContextTokens, current.Capabilities);
            string will = Limits(request.MaxFiles, request.MaxSteps, request.MaxContextTokens, request.Capabilities);
            if (String.Equals(was, will, StringComparison.Ordinal)) return;
            ManifestStep step = Step(ManifestStepKindEnum.SetEnvelope, entry, existing, document.LineOf(path));
            step.Changes.Add(new ManifestFieldChange { Field = "envelope." + EnvelopeScopes.Describe(new EmployeeEnvelope { Duty = wanted.Duty, Tier = wanted.Tier }), Before = was, After = will });
            steps.Add(new ManifestPlannedStep(step, entry) { Envelope = request });
        }

        private static string Limits(int? files, int? steps, int? tokens, List<string> capabilities)
        {
            return EnvelopeScopes.DescribeLimits(files, steps, tokens) + (capabilities.Count == 0 ? "" : "; needs " + String.Join(", ", capabilities.OrderBy(c => c, StringComparer.Ordinal)));
        }

        // A field the file leaves out stays as it is (null), and one written empty is cleared.
        private static string? Written(ManifestDocument document, string path, string name, string? value)
        {
            return document.Has(path + "." + name) ? value ?? "" : null;
        }

        private static Vessel? VesselOf(string? nameOrId, ManifestContext context)
        {
            if (String.IsNullOrWhiteSpace(nameOrId)) return null;
            string id = context.ScopeId(new AuthorityScope(AuthorityScopeKindEnum.Vessel, nameOrId.Trim()));
            return context.Vessels.FirstOrDefault(v => String.Equals(v.Id, id, StringComparison.Ordinal));
        }

        private static ManifestStep Step(ManifestStepKindEnum kind, ManifestEmployee entry, Employee? existing, int line)
        {
            return new ManifestStep { Kind = kind, EmployeeName = existing?.Name ?? entry.Name, EmployeeId = existing?.Id, Line = line };
        }

        private static void Differ(ManifestStep step, string field, string? before, string? after)
        {
            if (!String.Equals(before, after, StringComparison.Ordinal)) step.Changes.Add(new ManifestFieldChange { Field = field, Before = before, After = after });
        }

        private static string? Number(int? value)
        {
            return value?.ToString(CultureInfo.InvariantCulture);
        }

        #endregion
    }
}
