namespace Armada.Server.Mcp.Tools
{
    using System;
    using System.Text.Json;
    using System.Text.Json.Serialization;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;

    /// <summary>
    /// The MCP tools of assigning work: assign_work, for a manager's run, and get_agent_task. The list is the enumerate type
    /// agent_tasks.
    /// </summary>
    public static class McpAgentTaskTools
    {
        private static readonly JsonSerializerOptions _JsonOptions = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true,
            Converters = { new JsonStringEnumConverter() }
        };

        /// <summary>
        /// Register the tools.
        /// </summary>
        /// <param name="register">Tool registration delegate.</param>
        /// <param name="tasks">Task service.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public static void Register(RegisterToolDelegate register, AgentTaskService tasks)
        {
            ArgumentNullException.ThrowIfNull(register);
            ArgumentNullException.ThrowIfNull(tasks);

            register("assign_work",
                "Assign work to one of your direct reports. Kinds: Question (answered by its next turn; needs instructions), Objective (it plans and assigns the work itself; needs objectiveId), "
                + "Mission (one mission it runs; needs vesselId and instructions) and Voyage (a voyage on a pipeline; needs vesselId). A Mission or a Voyage is dispatched now and needs your Dispatch "
                + "authority; without it the call is refused with AuthorityRequired, and you ask your manager or use request_authority. Question and Objective go to an employee that runs turns "
                + "(the Manage duty, or an office). Returns the task (tsk_); when it ends, its result comes back to you as a note. Assignments nested deeper than the delegation depth are refused with GuardTripped. "
                + "To reach an employee who is not your direct report, look it up in the directory (find_employees, get_agent_card) and consult it; work itself goes down the tree. "
                + "Fan-out: name several direct reports in employees (up to the fan-out width, 8 by default) to give each the same assignment, for example to ask three reviewers. "
                + "join says when they are done together: All (default; every one completes), Any (the first that completes) or Quorum (quorum of them complete). "
                + "When Any or the quorum is met, or the join can no longer be met, or timeLimitMinutes (default 1440) passes, the assignments still running are cancelled "
                + "and every result comes back to you as one note. A fan-out returns the fan-out (tfo_) and its tasks. Every branch counts toward your lineage's guards.",
                new
                {
                    type = "object",
                    properties = new
                    {
                        employee = new { type = "string", description = "Your direct report, by id (emp_ prefix) or name. Leave it out when employees names several" },
                        employees = new { type = "array", items = new { type = "string" }, description = "Several direct reports, by id or name, for a fan-out: each gets the same assignment" },
                        join = new { type = "string", @enum = Enum.GetNames<JoinPolicyEnum>(), description = "How a fan-out joins: All (default), Any, or Quorum" },
                        quorum = new { type = "integer", description = "Assignments that must complete for a Quorum join, 1 to the number of employees" },
                        timeLimitMinutes = new { type = "integer", description = "Minutes a fan-out waits for its join before it cancels what is still running; default 1440, at most 10080" },
                        kind = new { type = "string", @enum = Enum.GetNames<AgentTaskKindEnum>(), description = "What you assign" },
                        title = new { type = "string", description = "Short title. Defaults to the first line of the instructions" },
                        instructions = new { type = "string", description = "What to do or answer" },
                        objectiveId = new { type = "string", description = "Objective (obj_ prefix); required for an Objective" },
                        vesselId = new { type = "string", description = "Vessel (vsl_ prefix); required for a Mission or a Voyage" },
                        pipeline = new { type = "string", description = "Pipeline id (ppl_ prefix) or name for a Voyage; defaults to the vessel's" }
                    },
                    required = new[] { "kind" }
                },
                async args =>
                {
                    AssignWorkRequest request = args.HasValue ? JsonSerializer.Deserialize<AssignWorkRequest>(args.Value, _JsonOptions) ?? new AssignWorkRequest() : new AssignWorkRequest();
                    AssignWorkResult result = await tasks.AssignAsync(McpToolHelpers.ResolveCallerContext(), request, McpToolHelpers.CallToken).ConfigureAwait(false);
                    if (result.FanOut != null) return new AgentTaskFanOutDetail { FanOut = result.FanOut, Tasks = result.Tasks };
                    if (result.Task != null) return result.Task;
                    McpToolError error = result.Status switch
                    {
                        EmployeeWriteStatusEnum.NotFound => McpToolError.NotFound(result.Message, result.Code),
                        EmployeeWriteStatusEnum.Forbidden => McpToolError.Forbidden(result.Message, result.Code),
                        _ => McpToolError.InvalidArgument(result.Message, result.Code)
                    };
                    if (result.Decision != null) error.Authority = AuthorityErrorDetail.From(result.Decision);
                    return error;
                });

            register("get_agent_task",
                "Read a task with its history: who assigned what to whom, its state (A2A's: Submitted, Working, InputRequired, AuthRequired, Completed, Failed, Canceled, Rejected), the voyage, mission or conversation it stands for, and its result.",
                new { type = "object", properties = new { taskId = new { type = "string", description = "Task ID (tsk_ prefix)" } }, required = new[] { "taskId" } },
                async args =>
                {
                    AgentTaskToolArgs request = args.HasValue ? JsonSerializer.Deserialize<AgentTaskToolArgs>(args.Value, _JsonOptions) ?? new AgentTaskToolArgs() : new AgentTaskToolArgs();
                    if (String.IsNullOrWhiteSpace(request.TaskId)) return McpToolError.InvalidArgument("taskId is required");
                    AgentTaskDetail detail = await tasks.ReadAsync(McpToolHelpers.ResolveCallerContext(), request.TaskId, McpToolHelpers.CallToken).ConfigureAwait(false);
                    // The text of a step already says what its payload holds; an agent's context does not carry it twice.
                    foreach (AgentTaskEvent step in detail.Events) step.Payload = null;
                    return detail;
                });

            register("cancel_agent_task",
                "Cancel a task that has not ended: the voyage it stands for is cancelled with it, and a question not yet read is withdrawn. Only whoever asked for the task, or an administrator, may cancel it. A task that has ended is refused.",
                new { type = "object", properties = new { taskId = new { type = "string", description = "Task ID (tsk_ prefix)" } }, required = new[] { "taskId" } },
                async args =>
                {
                    AgentTaskToolArgs request = args.HasValue ? JsonSerializer.Deserialize<AgentTaskToolArgs>(args.Value, _JsonOptions) ?? new AgentTaskToolArgs() : new AgentTaskToolArgs();
                    if (String.IsNullOrWhiteSpace(request.TaskId)) return McpToolError.InvalidArgument("taskId is required");
                    return await tasks.CancelAsync(McpToolHelpers.ResolveCallerContext(), request.TaskId, McpToolHelpers.CallToken).ConfigureAwait(false);
                });
        }

        /// <summary>
        /// Register set_employee_exposure, which only lowers an employee's exposure (AG-4.24). Raising it is a person's act and
        /// has no tool.
        /// </summary>
        /// <param name="register">Tool registration delegate.</param>
        /// <param name="exposure">Exposure service.</param>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public static void RegisterExposure(RegisterToolDelegate register, EmployeeExposureService exposure)
        {
            ArgumentNullException.ThrowIfNull(register);
            ArgumentNullException.ThrowIfNull(exposure);
            register("set_employee_exposure",
                "Lower who outside the tree may reach an employee over A2A: Public to Tenant or None, Tenant to None. Raising it is a person's act and is refused here with PersonOnly. The owner and the tenant's administrators may change it.",
                new
                {
                    type = "object",
                    properties = new
                    {
                        employeeId = new { type = "string", description = "Employee ID (emp_ prefix)" },
                        exposure = new { type = "string", @enum = Enum.GetNames<EmployeeExposureEnum>(), description = "The lower exposure" }
                    },
                    required = new[] { "employeeId", "exposure" }
                },
                async args =>
                {
                    ExposureToolArgs request = args.HasValue ? JsonSerializer.Deserialize<ExposureToolArgs>(args.Value, _JsonOptions) ?? new ExposureToolArgs() : new ExposureToolArgs();
                    if (String.IsNullOrWhiteSpace(request.EmployeeId) || request.Exposure == null) return McpToolError.InvalidArgument("employeeId and exposure are required");
                    return await exposure.SetAsync(McpToolHelpers.ResolveCallerContext(), request.EmployeeId, request.Exposure.Value, true, McpToolHelpers.CallToken).ConfigureAwait(false);
                });
        }
    }
}
