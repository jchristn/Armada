namespace Test.Shared.Suites.Client
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Threading.Tasks;
    using Armada.Client;
    using Armada.Client.Models;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// Armada.Client contract against a live server: configuration (employees, pipelines, prompt templates, skills,
    /// project and workflow profiles, memories, harbors, model endpoints, playbooks), administration (tenants, users,
    /// credentials, password change), and server settings, OpenAPI, backup download, rebuild status, and Mux endpoints.
    /// </summary>
    public sealed class ClientContractConfigSuite : IArmadaTestSuite
    {
        #region Private-Members

        private const string Suite = "Client.Contract.Config";

        #endregion

        #region Public-Methods

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>();

            cases.Add(Case("voyage_approval_options", "SDK persists per-run approval choices on bare voyages and rejects invalid countdowns", async (c, fx) =>
            {
                Voyage voyage = (await c.Voyages.CreateAsync(new VoyageCreateRequest { Title = "Approval contract " + ClientContract.Suffix(), Draft = true, ApprovalOptions = new RunApprovalOptions { ApproveAll = true, TimeoutSeconds = 45, TimeoutDecision = ApprovalTimeoutDecisionEnum.Approve } }))!;
                Voyage detail = (await c.Voyages.GetDetailAsync(voyage.Id))!.Voyage!;
                AssertTrue(detail.ApprovalOptions!.ApproveAll);
                AssertEqual(45, detail.ApprovalOptions.TimeoutSeconds);
                AssertEqual(ApprovalTimeoutDecisionEnum.Approve, detail.ApprovalOptions.TimeoutDecision);
                await AssertThrowsAsync<ArmadaApiException>(() => c.Voyages.CreateAsync(new VoyageCreateRequest { Title = "Bad countdown", Draft = true, ApprovalOptions = new RunApprovalOptions { TimeoutSeconds = 1 } }));
            }));

            cases.Add(Case("employees_pipelines_prompts", "Employee, pipeline, and prompt template create, get, update, reset, delete", async (c, fx) =>
            {
                string s = ClientContract.Suffix();
                Employee builtIn = (await c.Employees.EnumerateAsync())!.Objects.First();
                Employee employee = (await c.Employees.CreateAsync(new EmployeeCreateRequest { Name = "ContractEmployee" + s, PromptTemplateName = builtIn.PromptTemplateName, Duties = new List<DutyEnum> { DutyEnum.General }, Description = "contract" }))!;
                AssertEqual("ContractEmployee" + s, (await c.Employees.GetByNameAsync(employee.Name))?.Name, "get employee");
                employee.CaptainPriorities.Add(new EmployeeCaptainPriority { Runtime = AgentRuntimeEnum.Codex, MinimumTier = CaptainTierEnum.Premium });
                employee.CaptainPriorities.Add(new EmployeeCaptainPriority { Runtime = AgentRuntimeEnum.ApiEndpoint, Model = "gpt-oss:120b", Endpoint = "mep_specific" });
                employee.PriorityAvailability = EmployeePriorityAvailabilityEnum.WaitForFirstPriority;
                employee.PriorityExhaustion = EmployeePriorityExhaustionEnum.Wait;
                await c.Employees.UpdateAsync(employee.Id, new EmployeeUpdateRequest { CaptainPriorities = employee.CaptainPriorities, PriorityAvailability = employee.PriorityAvailability, PriorityExhaustion = employee.PriorityExhaustion });
                Employee routedEmployee = (await c.Employees.GetAsync(employee.Id))!;
                AssertEqual(2, routedEmployee.CaptainPriorities.Count, "SDK round-trips ordered priorities");
                AssertEqual(AgentRuntimeEnum.Codex, routedEmployee.CaptainPriorities[0].Runtime, "SDK preserves first runtime");
                AssertEqual("mep_specific", routedEmployee.CaptainPriorities[1].Endpoint, "SDK preserves specific API endpoint");
                AssertEqual("gpt-oss:120b", routedEmployee.CaptainPriorities[1].Model, "SDK preserves model");
                AssertEqual(EmployeePriorityAvailabilityEnum.WaitForFirstPriority, routedEmployee.PriorityAvailability, "SDK preserves availability policy");
                AssertEqual(0, (await c.Employees.UpdateAsync(employee.Id, new EmployeeUpdateRequest { CaptainPriorities = new List<EmployeeCaptainPriority>() }))!.CaptainPriorities.Count, "SDK clears hierarchy with empty list");
                AssertEqual("updated", (await c.Employees.UpdateAsync(employee.Id, new EmployeeUpdateRequest { Description = "updated" }))?.Description, "update employee");
                AssertEqual(30, (await c.Employees.UpdateAsync(employee.Id, new EmployeeUpdateRequest { StageBudgetMinutes = 30 }))?.StageBudgetMinutes, "SDK sets an employee budget");
                AssertNull((await c.Employees.UpdateAsync(employee.Id, new EmployeeUpdateRequest { StageBudgetMinutesPresent = true }))?.StageBudgetMinutes, "SDK clears an employee budget with null (the TUI's blank field)");

                Pipeline pipeline = new Pipeline("ContractPipeline" + s);
                pipeline.Stages.Add(new PipelineStage(1, "Worker"));
                Pipeline createdPipeline = (await c.Pipelines.CreateAsync(pipeline))!;
                AssertEqual(1, (await c.Pipelines.GetAsync(createdPipeline.Name))?.Stages.Count ?? 0, "get pipeline");
                createdPipeline.Description = "updated";
                AssertEqual("updated", (await c.Pipelines.UpdateAsync(createdPipeline.Name, createdPipeline))?.Description, "update pipeline");
                createdPipeline.MaxArchitectSlices = 2;
                createdPipeline.MaxParallelSlices = 3;
                createdPipeline.Stages[0].StageBudgetMinutes = 15;
                Pipeline capped = (await c.Pipelines.UpdateAsync(createdPipeline.Name, createdPipeline))!;
                AssertEqual(2, capped.MaxArchitectSlices, "SDK sets a slice cap");
                AssertEqual(3, capped.MaxParallelSlices, "SDK sets a parallel slice limit");
                AssertEqual(15, capped.Stages[0].StageBudgetMinutes, "SDK sets a stage budget");
                capped.MaxArchitectSlices = null;
                capped.MaxParallelSlices = null;
                capped.Stages[0].StageBudgetMinutes = null;
                Pipeline cleared = (await c.Pipelines.UpdateAsync(capped.Name, capped))!;
                AssertNull(cleared.MaxArchitectSlices, "SDK clears the slice cap with null");
                AssertNull(cleared.MaxParallelSlices, "SDK clears the parallel slice limit with null");
                AssertNull(cleared.Stages[0].StageBudgetMinutes, "SDK clears a stage budget with null");
                cleared.Description = "kept";
                cleared.MaxArchitectSlices = 0;
                cleared.MaxParallelSlices = 0;
                Pipeline unlimited = (await c.Pipelines.UpdateAsync(cleared.Name, cleared))!;
                AssertEqual(0, unlimited.MaxArchitectSlices, "0 (unlimited) is stored");
                AssertEqual(0, unlimited.MaxParallelSlices, "0 (no slice limit) is stored");
                await c.Pipelines.DeleteAsync(createdPipeline.Name);
                AssertEqual(EmployeeStatusEnum.Retired, (await c.Employees.RetireAsync(employee.Id))?.Status, "retire employee");

                PromptTemplate builtInTemplate = (await c.PromptTemplates.ListAsync())!.Objects.First(t => t.IsBuiltIn);
                PromptTemplate? template = await c.PromptTemplates.GetAsync(builtInTemplate.Name);
                AssertEqual(builtInTemplate.Name, template?.Name, "get template");
                PromptTemplateUpdateRequest update = new PromptTemplateUpdateRequest();
                update.Content = template!.Content + "\n<!-- contract -->";
                AssertContains("<!-- contract -->", (await c.PromptTemplates.UpdateAsync(template.Name, update))?.Content ?? "", "update template");
                AssertFalse(((await c.PromptTemplates.ResetAsync(template.Name))?.Content ?? "").Contains("<!-- contract -->"), "reset template");

                PromptTemplateCreateRequest create = new PromptTemplateCreateRequest();
                create.Name = "contract.template." + s;
                create.Category = builtInTemplate.Category;
                create.Content = "Hello {{Name}}";
                AssertEqual(create.Name, (await c.PromptTemplates.CreateAsync(create))?.Name, "create template");
            }));

            cases.Add(Case("skills_memories_playbooks", "Skill, memory, and playbook create, get, list, update, delete", async (c, fx) =>
            {
                string s = ClientContract.Suffix();
                Skill skill = new Skill();
                skill.Name = "contract-skill-" + s;
                skill.Content = "# Skill";
                Skill createdSkill = (await c.Skills.CreateAsync(skill))!;
                AssertEqual(skill.Name, (await c.Skills.GetAsync(createdSkill.Id))?.Name, "get skill");
                createdSkill.Description = "updated";
                AssertEqual("updated", (await c.Skills.UpdateAsync(createdSkill.Id, createdSkill))?.Description, "update skill");
                await c.Skills.DeleteAsync(createdSkill.Id);

                Memory memory = new Memory();
                memory.Content = "Contract memory " + s;
                memory.Topic = "contract";
                Memory createdMemory = (await c.Memories.CreateAsync(memory))!;
                AssertEqual(memory.Content, (await c.Memories.GetAsync(createdMemory.Id))?.Content, "get memory");
                createdMemory.Summary = "updated";
                AssertEqual("updated", (await c.Memories.UpdateAsync(createdMemory.Id, createdMemory))?.Summary, "update memory");
                MemoryEnumerateRequest memoryQuery = new MemoryEnumerateRequest();
                memoryQuery.Search = "Contract memory " + s;
                memoryQuery.SortBy = MemorySortEnum.Updated;
                memoryQuery.MaxResults = 5;
                EnumerationResult<Memory> enumerated = (await c.Memories.EnumerateAsync(memoryQuery))!;
                AssertEqual(1L, enumerated.TotalRecords, "enumerate memories total");
                AssertEqual(createdMemory.Id, enumerated.Objects.Single().Id, "enumerate memories match");
                AssertNotNull(await c.Memories.EnumerateAsync(), "enumerate memories default");
                await c.Memories.DeleteAsync(createdMemory.Id);

                Playbook playbook = (await c.Playbooks.CreateAsync(new Playbook { FileName = "contract-" + s + ".md", Content = "# Steps" }))!;
                AssertEqual(playbook.FileName, (await c.Playbooks.GetAsync(playbook.Id))?.FileName, "get playbook");
                AssertTrue((await c.Playbooks.ListAsync(new ArmadaPageQuery(100)))!.Objects.Any(p => p.Id == playbook.Id), "list playbooks");
                await c.Playbooks.DeleteAsync(playbook.Id);
            }));

            cases.Add(Case("project_and_workflow_profiles", "Project and workflow profiles: CRUD, validate, resolve, preview", async (c, fx) =>
            {
                string s = ClientContract.Suffix();
                VesselSetup setup = await LiveServerSetup.CreateVesselAsync(c, "profiles");

                ProjectProfile project = new ProjectProfile();
                project.Name = "contract-project-" + s;
                project.Scope = ProjectProfileScopeEnum.Vessel;
                project.VesselId = setup.Vessel.Id;
                AssertTrue((await c.ProjectProfiles.ValidateAsync(project))?.IsValid == true, "validate project profile");
                ProjectProfile createdProject = (await c.ProjectProfiles.CreateAsync(project))!;
                AssertEqual(project.Name, (await c.ProjectProfiles.GetAsync(createdProject.Id))?.Name, "get project profile");
                createdProject.Description = "updated";
                AssertEqual("updated", (await c.ProjectProfiles.UpdateAsync(createdProject.Id, createdProject))?.Description, "update project profile");
                AssertNotNull(await c.ProjectProfiles.ResolveForVesselAsync(setup.Vessel.Id, createdProject.Id), "resolve project profile");
                EmployeePromptPreview? preview = await c.ProjectProfiles.PreviewEmployeePromptAsync(createdProject.Id, "Worker");
                AssertEqual("Worker", preview?.EmployeeName, "employee preview");
                await c.ProjectProfiles.DeleteAsync(createdProject.Id);

                WorkflowProfile workflow = new WorkflowProfile();
                workflow.Name = "contract-workflow-" + s;
                workflow.Scope = WorkflowProfileScopeEnum.Vessel;
                workflow.VesselId = setup.Vessel.Id;
                workflow.BuildCommand = "echo build";
                AssertTrue((await c.WorkflowProfiles.ValidateAsync(workflow))?.IsValid == true, "validate workflow profile");
                WorkflowProfile createdWorkflow = (await c.WorkflowProfiles.CreateAsync(workflow))!;
                AssertEqual(workflow.Name, (await c.WorkflowProfiles.GetAsync(createdWorkflow.Id))?.Name, "get workflow profile");
                createdWorkflow.Description = "updated";
                AssertEqual("updated", (await c.WorkflowProfiles.UpdateAsync(createdWorkflow.Id, createdWorkflow))?.Description, "update workflow profile");
                AssertEqual(createdWorkflow.Id, (await c.WorkflowProfiles.PreviewForVesselAsync(setup.Vessel.Id, createdWorkflow.Id))?.ResolvedProfile?.Id, "preview workflow profile");
                AssertEqual(createdWorkflow.Id, (await c.WorkflowProfiles.ResolveAsync(setup.Vessel.Id, createdWorkflow.Id))?.Id, "resolve workflow profile");
                EnumerationResult<WorkflowProfile>? enumeratedWorkflows = await c.WorkflowProfiles.EnumerateAsync(new WorkflowProfileQuery { VesselId = setup.Vessel.Id, Search = workflow.Name });
                AssertEqual(createdWorkflow.Id, enumeratedWorkflows?.Objects.Single().Id, "enumerate workflow profiles filters by vessel and search");
                await c.WorkflowProfiles.DeleteAsync(createdWorkflow.Id);
                AssertEqual(0, (await c.WorkflowProfiles.EnumerateAsync(new WorkflowProfileQuery { VesselId = setup.Vessel.Id, Search = workflow.Name }))?.Objects.Count, "deleted workflow profile no longer enumerated");

                WorkflowProfile batchWorkflow = new WorkflowProfile();
                batchWorkflow.Name = "contract-workflow-batch-" + s;
                batchWorkflow.BuildCommand = "echo build";
                WorkflowProfile createdBatchWorkflow = (await c.WorkflowProfiles.CreateAsync(batchWorkflow))!;
                BatchDeleteResult? batchDeleted = await c.WorkflowProfiles.DeleteBatchAsync(new List<string> { createdBatchWorkflow.Id, "wfp_missing_" + s });
                AssertEqual(1, batchDeleted?.Deleted, "batch delete workflow profiles deletes the existing id");
                AssertEqual(1, batchDeleted?.Skipped.Count, "batch delete workflow profiles skips the missing id");
                await AssertThrowsAsync<ArmadaApiException>(() => c.WorkflowProfiles.GetAsync(createdBatchWorkflow.Id), "batch-deleted workflow profile is gone");
            }));

            cases.Add(Case("harbors_and_endpoints", "Harbor CRUD, enable and disable, metrics, and jobs; model endpoint CRUD, validate, and health sweep", async (c, fx) =>
            {
                string s = ClientContract.Suffix();
                Harbor harbor = (await c.Harbors.CreateAsync(new Harbor { Name = "contract-harbor-" + s }))!;
                AssertEqual(harbor.Name, (await c.Harbors.GetAsync(harbor.Id))?.Name, "get harbor");
                AssertFalse((await c.Harbors.DisableAsync(harbor.Id))?.Enabled ?? true, "disabled");
                AssertTrue((await c.Harbors.EnableAsync(harbor.Id))?.Enabled ?? false, "enabled");
                harbor.MaxConcurrentJobs = 3;
                AssertEqual(3, (await c.Harbors.UpdateAsync(harbor.Id, harbor))?.MaxConcurrentJobs ?? 0, "update harbor");
                HarborMetrics? metrics = await c.Harbors.GetMetricsAsync(harbor.Id, "1h");
                AssertEqual(harbor.Id, metrics?.HarborId, "harbor metrics");
                AssertEqual(60, metrics?.BucketCount ?? 0, "1h in 1-minute buckets");
                AssertEqual(3, metrics?.Slots.MaxConcurrentJobs ?? 0, "capacity in the slot series");
                AssertEqual("24h", (await c.Harbors.GetMetricsAsync(harbor.Id))?.Range, "24h by default");
                EnumerationResult<HarborJobRecord>? jobs = await c.Harbors.ListJobsAsync(harbor.Id, true, new ArmadaPageQuery { MaxResults = 5 });
                AssertEqual(0L, jobs?.TotalRecords ?? -1, "a new Harbor has no recorded jobs");
                AssertEqual(5, jobs?.MaxResults ?? 0, "the page size is echoed");
                await AssertThrowsAsync<ArmadaApiException>(() => c.Harbors.StopJobAsync(harbor.Id, "hjob_missing"));
                await c.Harbors.DeleteAsync(harbor.Id);

                ModelEndpoint endpoint = new ModelEndpoint();
                endpoint.Name = "contract-endpoint-" + s;
                endpoint.Kind = ModelEndpointKindEnum.Inference;
                endpoint.Provider = ModelProviderEnum.OpenAICompatible;
                endpoint.BaseUrl = "http://127.0.0.1:9";
                endpoint.Model = "contract-model";
                endpoint.TimeoutMs = 2000;
                endpoint.InferenceOptions = new InferenceOptions { ToolsEnabled = false, McpToolsEnabled = false, ReadOnlyTools = true, RequireHarbor = true, MaxIterations = 7, MaxTokens = 123, Temperature = 0.3, TopP = 0.8, AllowedTools = new List<string> { "read_file" } };
                ModelEndpoint createdEndpoint = (await c.ModelEndpoints.CreateAsync(endpoint, "sk-contract"))!;
                AssertEqual(false, createdEndpoint.InferenceOptions.ToolsEnabled, "SDK/REST policy round-trip");
                AssertEqual(7, createdEndpoint.InferenceOptions.MaxIterations, "SDK/REST generation round-trip");
                AssertEqual("read_file", createdEndpoint.InferenceOptions.AllowedTools![0], "SDK/REST exact tool allowlist");
                AssertTrue(createdEndpoint.InferenceOptions.RequireHarbor, "SDK/REST Harbor requirement");
                AssertTrue(createdEndpoint.HasApiKey, "api key stored");
                AssertNull(createdEndpoint.ApiKey, "api key never returned");
                AssertEqual(endpoint.Name, (await c.ModelEndpoints.GetAsync(createdEndpoint.Id))?.Name, "get endpoint");
                FirstResponseObservation? endpointFirst = await c.ModelEndpoints.GetFirstResponseAsync(createdEndpoint.Id);
                AssertEqual("endpoint", endpointFirst?.SubjectKind, "endpoint first response");
                ModelEndpoint omittedPolicy = new ModelEndpoint { Name = endpoint.Name, Kind = endpoint.Kind, Provider = endpoint.Provider, BaseUrl = endpoint.BaseUrl, Model = endpoint.Model };
                ModelEndpoint preservedPolicy = (await c.ModelEndpoints.UpdateAsync(createdEndpoint.Id, omittedPolicy))!;
                AssertEqual(7, preservedPolicy.InferenceOptions.MaxIterations, "SDK omitted policy is preserved");
                AssertEqual(false, preservedPolicy.InferenceOptions.ToolsEnabled, "SDK omitted policy cannot re-enable tools");
                createdEndpoint.Model = "contract-model-2";
                AssertEqual("contract-model-2", (await c.ModelEndpoints.UpdateAsync(createdEndpoint.Id, createdEndpoint))?.Model, "update endpoint");
                ModelEndpoint copyInput = new ModelEndpoint { Name = "copied-endpoint-" + s, Kind = endpoint.Kind, Provider = endpoint.Provider, BaseUrl = endpoint.BaseUrl, Model = "copied-model" };
                ModelEndpoint copy = (await c.ModelEndpoints.DuplicateAsync(createdEndpoint.Id, copyInput))!;
                AssertTrue(copy.Id != createdEndpoint.Id, "SDK duplicate creates a fresh identity");
                AssertTrue(copy.HasApiKey, "SDK duplicate inherits credentials"); AssertNull(copy.ApiKey, "SDK duplicate response hides credentials");
                AssertEqual(7, copy.InferenceOptions.MaxIterations, "SDK duplicate inherits omitted policy");
                AssertEqual("copied-model", copy.Model, "SDK duplicate saves edited model");
                await c.ModelEndpoints.DeleteAsync(copy.Id);
                ModelEndpointProbeResult? probe = await c.ModelEndpoints.ValidateAsync(createdEndpoint.Id);
                AssertFalse(probe?.Success ?? true, "nothing listens on port 9");
                AssertNotNull(await c.ModelEndpoints.HealthCheckAsync(), "health sweep");
                await c.ModelEndpoints.DeleteAsync(createdEndpoint.Id);
            }));

            cases.Add(Case("tenants_users_credentials_password", "Tenant, user, and credential CRUD; a new user changes its password", async (c, fx) =>
            {
                string s = ClientContract.Suffix();
                TenantMetadata tenant = (await c.Tenants.CreateAsync(new TenantMetadata("contract-tenant-" + s)))!;
                tenant.Name = "contract-tenant-renamed-" + s;
                AssertEqual(tenant.Name, (await c.Tenants.UpdateAsync(tenant.Id, tenant))?.Name, "update tenant");

                UserUpsertRequest user = new UserUpsertRequest();
                user.TenantId = "default";
                user.Email = "contract-" + s + "@armada.test";
                user.Password = "Contract-Pass-1";
                user.Active = true;
                UserMaster createdUser = (await c.Users.CreateAsync(user))!;
                user.FirstName = "Contract";
                AssertEqual("Contract", (await c.Users.UpdateAsync(createdUser.Id, user))?.FirstName, "update user");

                using (ArmadaClient session = new ArmadaClient(fx.BaseUrl))
                {
                    AuthenticateResult? auth = await session.Auth.AuthenticateAsync(new AuthenticateRequest { Email = user.Email, Password = user.Password, TenantId = "default" });
                    AssertTrue(auth?.Success == true, "new user signs in");
                    session.SetToken(auth!.Token);
                    WhoAmIResult? changed = await session.Auth.ChangePasswordAsync(new PasswordChangeRequest { CurrentPassword = "Contract-Pass-1", NewPassword = "Contract-Pass-2" });
                    AssertEqual(user.Email, changed?.User?.Email, "password changed");
                }

                using (ArmadaClient session = new ArmadaClient(fx.BaseUrl))
                {
                    AuthenticateResult? again = await session.Auth.AuthenticateAsync(new AuthenticateRequest { Email = user.Email, Password = "Contract-Pass-2", TenantId = "default" });
                    AssertTrue(again?.Success == true, "the new password works");
                }

                await c.Users.DeleteAsync(createdUser.Id);
                await c.Tenants.DeleteAsync(tenant.Id);
            }));

            cases.Add(Case("standing_approvals", "An elevated session turns auto-approve on, lists it and revokes it; a token and a session without an elevation are refused", async (c, fx) =>
            {
                using ArmadaClient person = new ArmadaClient(fx.BaseUrl);
                AuthenticateResult? signedIn = await person.Auth.AuthenticateAsync(new AuthenticateRequest { Email = "admin@armada", Password = TestAdmin.Password, TenantId = "default" });
                person.SetToken(signedIn!.Token);
                StandingApprovalRequest wanted = new StandingApprovalRequest { Scope = StandingApprovalScopeEnum.Tenant, Acts = new List<HostCommandActKindEnum> { HostCommandActKindEnum.CheckCommand }, Reason = "contract" };
                ArmadaApiException refused = await ClientContract.ExpectErrorAsync(() => person.Authority.CreateStandingApprovalAsync(wanted), "a session that is not elevated", 403, 403);
                AssertEqual(Armada.Core.Models.ActRefusal.ElevationRequired, refused.Code);
                using ArmadaClient token = new ArmadaClient(new ArmadaClientOptions(fx.BaseUrl) { BearerToken = fx.AdminToken });
                refused = await ClientContract.ExpectErrorAsync(() => token.Authority.CreateStandingApprovalAsync(wanted), "a token", 403, 403);
                AssertEqual(Armada.Core.Models.ActRefusal.PersonOnly, refused.Code);

                ElevationResult? elevated = await person.Auth.ElevateAsync(new ElevateRequest { Password = TestAdmin.Password });
                person.Options.Elevation = elevated!.Elevation;
                StandingApproval created = (await person.Authority.CreateStandingApprovalAsync(wanted))!;
                try
                {
                    AssertTrue(created.Id.StartsWith("sap_", StringComparison.Ordinal), "an sap_ id");
                    AssertTrue(created.Active, "on");
                    EnumerationResult<StandingApproval> page = (await token.Authority.EnumerateStandingApprovalsAsync(new EnumerationQuery { MaxResults = 100 }))!;
                    AssertTrue(page.Objects.Any(a => a.Id == created.Id), "listed for the token too");
                }
                finally
                {
                    StandingApproval revoked = (await token.Authority.RevokeStandingApprovalAsync(created.Id))!;
                    AssertFalse(revoked.Active, "revoked without an elevation");
                }
            }));

            cases.Add(Case("credentials_lifecycle", "An elevated session makes every kind of credential, replaces, reveals and deletes one, and signs out", async (c, fx) =>
            {
                using ArmadaClient person = new ArmadaClient(fx.BaseUrl);
                AuthenticateResult? signedIn = await person.Auth.AuthenticateAsync(new AuthenticateRequest { Email = "admin@armada", Password = TestAdmin.Password, TenantId = "default" });
                person.SetToken(signedIn!.Token);
                Credential wanted = new Credential { TenantId = "default", UserId = "default", Name = "contract-credential" };
                ArmadaApiException refused = await ClientContract.ExpectErrorAsync(() => person.Credentials.CreateAsync(wanted), "a session that is not elevated", 403, 403);
                AssertEqual(Armada.Core.Models.ActRefusal.ElevationRequired, refused.Code);
                using ArmadaClient token = new ArmadaClient(new ArmadaClientOptions(fx.BaseUrl) { BearerToken = fx.AdminToken });
                refused = await ClientContract.ExpectErrorAsync(() => token.Credentials.CreateAsync(wanted), "a token", 403, 403);
                AssertEqual(Armada.Core.Models.ActRefusal.PersonOnly, refused.Code);

                ElevationResult? elevated = await person.Auth.ElevateAsync(new ElevateRequest { Password = TestAdmin.Password });
                person.Options.Elevation = elevated!.Elevation;
                Credential created = (await person.Credentials.CreateAsync(wanted))!;
                AssertFalse(String.IsNullOrEmpty(created.BearerToken), "the value comes once");
                created.Name = "renamed";
                AssertEqual("renamed", (await person.Credentials.UpdateAsync(created.Id, created))?.Name, "update");
                Credential rotated = (await person.Credentials.RotateAsync(created.Id))!;
                AssertNotEqual(created.BearerToken, rotated.BearerToken, "a new value");
                RevealedCredential revealed = (await person.Credentials.RevealAsync(rotated.Id, "contract"))!;
                AssertEqual(rotated.BearerToken, revealed.BearerToken, "the same value again");
                AssertTrue((await person.Credentials.ListRevealsAsync())!.Objects.Any(o => o.Id == revealed.RevealId), "listed");
                AssertTrue((await person.Credentials.EnumerateRevealsAsync())!.Objects.Any(o => o.Id == revealed.RevealId), "enumerated");
                AssertEqual(0, (await person.Credentials.RotateIssuedBeforeUpgradeAsync())!.Remaining, "nothing from an upgrade");

                Credential harbor = (await person.Credentials.CreateHarborAsync(new CredentialIssueRequest { Name = "contract-harbor", HarborId = "hbr_contract" }))!;
                AssertEqual("hbr_contract", harbor.Scope, "for one Harbor");
                Credential harness = (await person.Credentials.CreateHarnessAsync(new CredentialIssueRequest { Name = "contract-harness" }))!;
                AssertEqual(CredentialKindEnum.Harness, harness.Kind);
                await ClientContract.ExpectErrorAsync(() => person.Credentials.CreateProvisioningAsync(new CredentialIssueRequest { Name = "contract-provisioning" }), "only a hosted Admiral has these");

                OneTimeCode code = (await person.Credentials.CreateEnrollmentCodeAsync(new CredentialIssueRequest { Name = "contract-enrolled" }))!;
                using ArmadaClient machine = new ArmadaClient(fx.BaseUrl);
                Credential enrolled = (await machine.Credentials.EnrollAsync(new EnrollRequest { Code = code.Code }))!;
                AssertFalse(String.IsNullOrEmpty(enrolled.BearerToken), "a code gives one token");
                await ClientContract.ExpectErrorAsync(() => machine.Credentials.EnrollAsync(new EnrollRequest { Code = code.Code }), "and only one", 401, 401);

                foreach (string id in new[] { created.Id, harbor.Id, harness.Id, enrolled.Id }) await person.Credentials.DeleteAsync(id);
                await person.Auth.SignOutAsync();
                await ClientContract.ExpectErrorAsync(() => person.Auth.WhoamiAsync(), "the session ended", 401, 401);
            }));

            cases.Add(Case("server_settings_and_tools", "Settings round trip, OpenAPI document, backup download, rebuild status, Mux endpoints, proxy calls against an Admiral", async (c, fx) =>
            {
                SettingsData settings = (await c.Server.GetSettingsAsync())!;
                int original = settings.MaxCaptains ?? 0;
                settings.MaxCaptains = original + 1;
                AssertEqual(original + 1, (await c.Server.UpdateSettingsAsync(settings))?.MaxCaptains ?? 0, "settings saved");
                settings.MaxCaptains = original;
                await c.Server.UpdateSettingsAsync(settings);

                AssertEqual(LandingModeEnum.MergeAndPush, (await c.Server.GetSettingsAsync())?.LandingMode, "the global landing mode defaults to MergeAndPush");
                SettingsData landing = new SettingsData();
                landing.LandingMode = LandingModeEnum.LocalMerge;
                AssertEqual(LandingModeEnum.LocalMerge, (await c.Server.UpdateSettingsAsync(landing))?.LandingMode, "PUT returns the new global landing mode");
                AssertEqual(LandingModeEnum.LocalMerge, (await c.Server.GetSettingsAsync())?.LandingMode, "GET reads it back");
                AssertEqual(original, (await c.Server.GetSettingsAsync())?.MaxCaptains ?? -1, "a landing-only PUT leaves other settings alone");
                landing.LandingMode = LandingModeEnum.MergeAndPush;
                AssertEqual(LandingModeEnum.MergeAndPush, (await c.Server.UpdateSettingsAsync(landing))?.LandingMode, "restored");

                ArmadaRawJson? openApi = await c.Support.GetOpenApiDocumentAsync();
                AssertNotNull(openApi, "OpenAPI document");
                ClientOpenApiDocument openApiDocument = JsonHelper.Deserialize<ClientOpenApiDocument>(openApi!.Json);
                AssertTrue(openApiDocument.Paths != null && openApiDocument.Paths.TryGetValue("/api/v1/events/{id}", out ClientOpenApiPathItem? eventPath) && eventPath.Get != null, "OpenAPI lists GET /api/v1/events/{id}");
                BackupFile backup = await c.Server.DownloadBackupAsync();
                AssertTrue(backup.Content.Length > 0, "backup bytes");
                AssertTrue(backup.FileName.EndsWith(".zip", StringComparison.OrdinalIgnoreCase), "backup file name: " + backup.FileName);
                AssertNotNull(await c.Server.GetRebuildStatusAsync(), "rebuild status");

                string muxDir = TestTemp.NewDirectory("mux-config");
                try
                {
                    MuxEndpointPage? mux = await c.MuxEndpoints.ListAsync(muxDir);
                    AssertNotNull(mux, "mux list reply");
                    MuxEndpointPage? muxPage = await c.MuxEndpoints.EnumerateAsync(muxDir, new PagedQuery { MaxResults = 5 });
                    AssertNotNull(await c.MuxEndpoints.ListAllAsync(muxDir), "mux picker list");
                    AssertNotNull(muxPage, "mux page reply");
                }
                catch (ArmadaApiException ex)
                {
                    AssertTrue(ex.StatusCode >= 400, "mux unavailable maps to an error reply: " + ex.StatusCode);
                }

                await ClientContract.ExpectErrorAsync(() => c.MuxEndpoints.GetAsync("contract-missing", muxDir), "unknown mux endpoint");

                AssertNull(await c.Auth.GetProxySessionContextAsync(), "not behind Armada.Proxy");
                await c.Auth.LogoutProxyAsync();
                await ClientContract.ExpectErrorAsync(() => c.Auth.ClearProxySessionInstanceAsync(), "proxy route absent on an Admiral", 404, 404);
            }));

            return new TestSuiteDescriptor(suiteId: Suite, displayName: "Armada.Client contract: configuration and administration (live server)", cases: cases);
        }

        #endregion

        #region Private-Methods

        private TestCaseDescriptor Case(string id, string name, Func<ArmadaClient, E2EServerFixture, Task> body)
        {
            return ClientContract.Case(Suite, this, id, name, body);
        }

        #endregion
    }
}
