namespace Armada.Server.References
{
    using System;
    using System.Collections.Generic;

    /// <summary>
    /// The fields of write requests that name another record and that <see cref="BodyReferenceGuard"/> looks up before the route
    /// runs. A field that its route or service looks up itself, with its own answer, or ignores, is not here.
    /// <c>E2E.ReferenceIsolation</c> calls every such field of every write with another tenant's record, and fails when a write
    /// takes an id that it does not know.
    /// </summary>
    internal static class BodyReferenceCatalog
    {
        private const string Incident = "EnvironmentId=Environment DeploymentId=Deployment ReleaseId=Release VesselId=Vessel MissionId=Mission VoyageId=Voyage RollbackDeploymentId=Deployment RescueMissionIds=Mission";
        private const string Memory = "SourceVoyageId=Voyage SourceMissionId=Mission SourceVesselId=Vessel VesselId=Vessel";
        private const string Mission = "RequestedCaptainId=Captain DependsOnMissionId=Mission SelectedPlaybooks.PlaybookId=Playbook CaptainId=Captain DockId=Dock AssignedHarborId=Harbor"
            + " ArchitectSourceMissionId=Mission TieredUpFromCaptainId=Captain TieredUpFromLoginId=Login";
        private const string Objective = "SuggestedPipelineId=Pipeline SuggestedPlaybooks.PlaybookId=Playbook";
        private const string ProjectProfile = "FleetId=Fleet VesselId=Vessel DefaultPipelineId=Pipeline WorkflowProfileId=WorkflowProfile EmployeeOverrides.EmployeeId=Employee";
        private const string Routing = "CaptainPriorities.CaptainId=Captain CaptainPriorities.LoginId=Login";
        private const string Template = "SuggestedRouting.CaptainId=Captain SuggestedRouting.LoginId=Login";
        private const string Vessel = "FleetId=Fleet PreferredHarborId=Harbor DefaultPipelineId=Pipeline";
        private const string Check = "MissionId=Mission VoyageId=Voyage DeploymentId=Deployment";

        private static readonly Dictionary<string, Dictionary<string, ReferenceKindEnum>> _Fields = Parse(new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["POST /api/v1/captain-selection/employee-priorities/preview"] = Routing,
            ["POST /api/v1/captains"] = "ModelEndpointId=ModelEndpoint ModelProfileId=ModelProfile",
            ["PUT /api/v1/captains/{id}"] = "ModelEndpointId=ModelEndpoint ModelProfileId=ModelProfile",
            ["POST /api/v1/captains/{id}/evaluate"] = "ModelEndpointId=ModelEndpoint EvaluatorCaptainId=Captain",
            ["POST /api/v1/model-endpoints/{id}/evaluate"] = "CaptainId=Captain EvaluatorCaptainId=Captain",
            ["POST /api/v1/check-runs"] = Check + " WorkflowProfileId=WorkflowProfile",
            ["POST /api/v1/check-runs/import"] = Check,
            ["POST /api/v1/check-runs/sync/github-actions"] = "WorkflowProfileId=WorkflowProfile DeploymentId=Deployment",
            ["POST /api/v1/conversations"] = "SelectedPlaybooks.PlaybookId=Playbook",
            ["PUT /api/v1/conversations/{id}"] = "SelectedPlaybooks.PlaybookId=Playbook",
            ["POST /api/v1/employee-templates"] = Template,
            ["PUT /api/v1/employee-templates/{id}"] = Template,
            ["PUT /api/v1/employees/{id}/envelopes"] = "CaptainTarget.CaptainId=Captain CaptainTarget.LoginId=Login",
            ["POST /api/v1/employees/{id}/memory"] = "VesselId=Vessel",
            ["PUT /api/v1/employees/{id}/memory/{memoryId}"] = "VesselId=Vessel",
            ["POST /api/v1/employees/hire/preview"] = "DefaultCaptainId=Captain " + Routing,
            ["POST /api/v1/fleet-actions"] = "PipelineId=Pipeline",
            ["PUT /api/v1/fleet-actions/{id}"] = "PipelineId=Pipeline",
            ["POST /api/v1/fleet-actions/run"] = "Overrides.PipelineId=Pipeline Definition.PipelineId=Pipeline",
            ["POST /api/v1/fleet-actions/{id}/run"] = "Overrides.PipelineId=Pipeline Definition.PipelineId=Pipeline",
            ["POST /api/v1/fleets"] = "DefaultPipelineId=Pipeline",
            ["PUT /api/v1/fleets/{id}"] = "DefaultPipelineId=Pipeline",
            ["POST /api/v1/incidents"] = Incident,
            ["PUT /api/v1/incidents/{id}"] = Incident,
            ["POST /api/v1/memories"] = Memory,
            ["PUT /api/v1/memories/{id}"] = Memory,
            ["POST /api/v1/merge-queue"] = "MissionId=Mission VesselId=Vessel",
            ["POST /api/v1/missions"] = Mission,
            ["POST /api/v1/missions/lint-brief"] = "DependsOnMissionId=Mission VoyageId=Voyage",
            ["POST /api/v1/objectives"] = Objective,
            ["PUT /api/v1/objectives/{id}"] = Objective,
            ["POST /api/v1/pipelines"] = "Stages.EmployeeId=Employee",
            ["PUT /api/v1/pipelines/{name}"] = "Stages.EmployeeId=Employee",
            ["POST /api/v1/pipelines/compose"] = "Stages.EmployeeId=Employee",
            ["POST /api/v1/project-profiles"] = ProjectProfile,
            ["PUT /api/v1/project-profiles/{id}"] = ProjectProfile,
            ["POST /api/v1/project-profiles/validate"] = ProjectProfile,
            ["POST /api/v1/releases/preview"] = "EmployeeId=Employee",
            ["POST /api/v1/releases/start"] = "EmployeeId=Employee",
            ["POST /api/v1/runbooks"] = "WorkflowProfileId=WorkflowProfile EnvironmentId=Environment",
            ["PUT /api/v1/runbooks/{id}"] = "WorkflowProfileId=WorkflowProfile EnvironmentId=Environment",
            ["POST /api/v1/runbooks/{id}/executions"] = "WorkflowProfileId=WorkflowProfile EnvironmentId=Environment DeploymentId=Deployment IncidentId=Incident",
            ["POST /api/v1/standing-orders"] = "VesselId=Vessel",
            ["PUT /api/v1/standing-orders/{id}"] = "VesselId=Vessel",
            ["POST /api/v1/vessels"] = Vessel,
            ["PUT /api/v1/vessels/{id}"] = Vessel,
            ["POST /api/v1/vessels/{id}/build-context"] = "CaptainId=Captain",
            ["POST /api/v1/vessels/{id}/overlap-preview"] = "DependsOnMissionId=Mission ExcludeMissionId=Mission",
            ["POST /api/v1/vessels/import"] = "Defaults.DefaultPipelineId=Pipeline Categorization.CaptainId=Captain",
            ["POST /api/v1/vessels/import/batches/{id}/categorize"] = "CaptainId=Captain",
            ["POST /api/v1/vessels/scaffold/preview"] = "FleetId=Fleet",
            ["POST /api/v1/voyages"] = "PipelineId=Pipeline Missions.RequestedCaptainId=Captain CaptainAssignments.EmployeeId=Employee",
            ["POST /api/v1/workflow-profiles/validate"] = "FleetId=Fleet VesselId=Vessel"
        });

        // Arguments of MCP tools that the tool does not look up itself.
        private static readonly Dictionary<string, Dictionary<string, ReferenceKindEnum>> _Arguments = Parse(new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["add_vessel"] = "defaultPipelineId=Pipeline",
            ["compose_pipeline"] = "stages.employeeId=Employee",
            ["create_captain"] = "modelEndpointId=ModelEndpoint",
            ["create_fleet_action"] = "pipelineId=Pipeline",
            ["create_mission"] = "requestedCaptainId=Captain selectedPlaybooks.playbookId=Playbook",
            ["create_objective"] = Objective,
            ["create_pipeline"] = "stages.employeeId=Employee",
            ["create_standing_order"] = "vesselId=Vessel",
            ["dispatch"] = "pipelineId=Pipeline missions.requestedCaptainId=Captain captainAssignments.employeeId=Employee",
            ["evaluate_captain"] = "modelEndpointId=ModelEndpoint evaluatorCaptainId=Captain",
            ["import_vessels"] = "defaultPipelineId=Pipeline captainId=Captain",
            ["preview_employee_priorities"] = Routing,
            ["preview_hire"] = "defaultCaptainId=Captain " + Routing,
            ["preview_vessel_scaffold"] = "fleetId=Fleet",
            ["run_check"] = "missionId=Mission voyageId=Voyage workflowProfileId=WorkflowProfile",
            ["run_fleet_action"] = "pipelineId=Pipeline",
            ["set_employee_envelope"] = "captainTarget.captainId=Captain captainTarget.loginId=Login",
            ["start_runbook_execution"] = "workflowProfileId=WorkflowProfile environmentId=Environment deploymentId=Deployment incidentId=Incident",
            ["update_captain"] = "modelEndpointId=ModelEndpoint",
            ["update_fleet"] = "defaultPipelineId=Pipeline",
            ["update_fleet_action"] = "pipelineId=Pipeline",
            ["update_objective"] = Objective,
            ["update_pipeline"] = "stages.employeeId=Employee",
            ["update_standing_order"] = "vesselId=Vessel",
            ["update_vessel"] = "defaultPipelineId=Pipeline"
        });

        /// <summary>
        /// The arguments of an MCP tool, as <see cref="Find"/> gives the fields of a route.
        /// </summary>
        /// <param name="tool">Tool name.</param>
        /// <returns>Kind by path, or null.</returns>
        internal static IReadOnlyDictionary<string, ReferenceKindEnum>? FindTool(string tool)
        {
            return _Arguments.TryGetValue(tool, out Dictionary<string, ReferenceKindEnum>? fields) ? fields : null;
        }

        /// <summary>
        /// The fields of a route, by their path without places in lists and whatever the case, or null when it has none.
        /// </summary>
        /// <param name="method">HTTP method in upper case.</param>
        /// <param name="template">Route template.</param>
        /// <returns>Kind by path, or null.</returns>
        internal static IReadOnlyDictionary<string, ReferenceKindEnum>? Find(string method, string template)
        {
            return _Fields.TryGetValue(method + " " + template, out Dictionary<string, ReferenceKindEnum>? fields) ? fields : null;
        }

        private static Dictionary<string, Dictionary<string, ReferenceKindEnum>> Parse(Dictionary<string, string> routes)
        {
            Dictionary<string, Dictionary<string, ReferenceKindEnum>> parsed = new Dictionary<string, Dictionary<string, ReferenceKindEnum>>(StringComparer.Ordinal);
            foreach (KeyValuePair<string, string> route in routes)
            {
                // A request may write a field name in any case, so the lookup takes any.
                Dictionary<string, ReferenceKindEnum> fields = new Dictionary<string, ReferenceKindEnum>(StringComparer.OrdinalIgnoreCase);
                foreach (string field in route.Value.Split(' '))
                {
                    string[] pair = field.Split('=');
                    fields.Add(pair[0], Enum.Parse<ReferenceKindEnum>(pair[1]));
                }

                parsed.Add(route.Key, fields);
            }

            return parsed;
        }
    }
}
