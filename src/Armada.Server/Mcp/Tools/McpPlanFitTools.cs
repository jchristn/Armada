namespace Armada.Server.Mcp.Tools
{
    using System;
    using System.Text.Json;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;

    /// <summary>
    /// MCP tools for the fit check of plans (AG-6.3), the target of a slice (AG-6.2) and employee envelopes (AG-6.1).
    /// </summary>
    public static class McpPlanFitTools
    {
        private static readonly JsonSerializerOptions _JsonOptions = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true,
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            Converters = { new System.Text.Json.Serialization.JsonStringEnumConverter() }
        };

        /// <summary>
        /// Register the tools.
        /// </summary>
        /// <param name="register">Registration delegate.</param>
        /// <param name="plans">Fit check, with the envelope service it reads.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public static void Register(RegisterToolDelegate register, PlanFitService plans)
        {
            ArgumentNullException.ThrowIfNull(register);
            ArgumentNullException.ThrowIfNull(plans);
            object reason = new { type = "string", description = "Why" };
            object tier = new { type = "string", @enum = Enum.GetNames<CaptainTierEnum>() };

            register("preview_fit",
                "Check whether a draft plan fits before you submit or dispatch it. Each slice answers Fits, TooLarge, NoCandidate or Unknown (no estimate, or no envelope to compare it with), with its limit; findings name the slice and the field. Changes nothing.",
                new
                {
                    type = "object",
                    properties = new
                    {
                        plan = new { type = "object", description = "The plan as armada_submit_plan takes it, with contractVersion 5" },
                        vesselId = new { type = "string", description = "Vessel the plan is for (vsl_ prefix); its WorkerEnvelope is a ceiling" },
                        executive = new { type = "string", description = "Executive that would dispatch it, whose ChooseCaptain scope is checked (default: you)" }
                    },
                    required = new[] { "plan" }
                },
                async args =>
                {
                    PlanFitToolArgs request = Read(args);
                    return await plans.PreviewAsync(Caller(), new PlanFitPreviewRequest { Plan = request.Plan, VesselId = request.VesselId, Executive = request.Executive }, McpToolHelpers.CallToken).ConfigureAwait(false);
                });

            register("set_slice_target",
                "Change the employee, captain or tier of one slice of a plan that waits to be dispatched, and read the plan's fit with the change. Your choice wins over the planner's. Needs ChooseCaptain.",
                new
                {
                    type = "object",
                    properties = new
                    {
                        planId = new { type = "string", description = "The plan: its Plan stage mission (msn_ prefix)" },
                        sliceNumber = new { type = "integer", description = "Slice number, from 1" },
                        employee = new { type = "string", description = "Employee ID, name or handle that does the slice" },
                        captainTarget = McpCaptainTargetSchema.Build("Captain, login or runtime the slice runs on"),
                        tier,
                        reason
                    },
                    required = new[] { "planId", "sliceNumber" }
                },
                async args =>
                {
                    PlanFitToolArgs request = Read(args);
                    return await plans.SetSliceTargetAsync(Caller(), request.PlanId ?? "", request.SliceNumber,
                        new SliceTargetRequest { Employee = request.Employee, CaptainTarget = request.CaptainTarget, Tier = request.Tier, Reason = request.Reason }, McpToolHelpers.CallToken).ConfigureAwait(false);
                });

            register("set_employee_envelope",
                "Set the largest task an employee below you does reliably, for a duty and tier or a captain target. The fit check compares each slice's estimate with it. The same scope again replaces it, no limit clears it, and acceptMeasured takes the limits measured from its own record. Answers the configured and measured envelopes. Needs Retune with the Envelope class.",
                new
                {
                    type = "object",
                    properties = new
                    {
                        employeeId = new { type = "string", description = "Employee ID (emp_ prefix)" },
                        duty = new { type = "string", @enum = Enum.GetNames<DutyEnum>(), description = "Leave out for every duty" },
                        tier,
                        captainTarget = McpCaptainTargetSchema.Build("Captain target the envelope is for, instead of a tier"),
                        maxFiles = new { type = "integer", description = "Most files changed" },
                        maxSteps = new { type = "integer", description = "Most steps" },
                        maxContextTokens = new { type = "integer", description = "Most context tokens the task needs" },
                        capabilities = new { type = "array", items = new { type = "string", @enum = new[] { "tools", "mcp" } }, description = "What the captain must offer" },
                        acceptMeasured = new { type = "boolean", description = "Take the measured limits for the duty and tier" },
                        reason
                    },
                    required = new[] { "employeeId" }
                },
                async args =>
                {
                    PlanFitToolArgs request = Read(args);
                    return await plans.Envelopes.SetAsync(Caller(), request.EmployeeId ?? "", new EmployeeEnvelopeRequest
                    {
                        Duty = request.Duty, Tier = request.Tier, CaptainTarget = request.CaptainTarget, MaxFiles = request.MaxFiles, MaxSteps = request.MaxSteps,
                        MaxContextTokens = request.MaxContextTokens, Capabilities = request.Capabilities, AcceptMeasured = request.AcceptMeasured, Reason = request.Reason
                    }, McpToolHelpers.CallToken).ConfigureAwait(false);
                });
        }

        private static AuthContext Caller()
        {
            return McpToolHelpers.ResolveCallerContext();
        }

        private static PlanFitToolArgs Read(JsonElement? args)
        {
            return args.HasValue ? JsonSerializer.Deserialize<PlanFitToolArgs>(args.Value, _JsonOptions) ?? new PlanFitToolArgs() : new PlanFitToolArgs();
        }
    }
}
