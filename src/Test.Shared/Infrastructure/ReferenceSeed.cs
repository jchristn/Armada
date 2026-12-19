namespace Test.Shared.Infrastructure
{
    using System;
    using System.Collections.Generic;
    using System.Threading.Tasks;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// One record of every kind that the body of a write can name, in one tenant.
    /// </summary>
    internal static class ReferenceSeed
    {
        /// <summary>
        /// Write the records.
        /// </summary>
        /// <param name="db">Database.</param>
        /// <param name="tenant">Tenant.</param>
        /// <param name="user">Person of that tenant.</param>
        /// <returns>Id by the name of the record.</returns>
        internal static async Task<Dictionary<string, string>> CreateAsync(DatabaseDriver db, string tenant, string user)
        {
            Dictionary<string, string> ids = (await OrganizationSeed.CreateAsync(db, tenant, user).ConfigureAwait(false)).Ids;
            string name = "ref-" + Guid.NewGuid().ToString("N").Substring(0, 8);
            string vessel = ids["vessel"];
            ids["user"] = user;
            ids["fleet"] = (await db.Fleets.CreateAsync(new Fleet(name) { TenantId = tenant, UserId = user }).ConfigureAwait(false)).Id;
            ids["harbor"] = (await db.Harbors.CreateAsync(new Harbor { Name = name, TenantId = tenant, UserId = user }).ConfigureAwait(false)).Id;
            ids["login"] = (await db.RuntimeLogins.CreateAsync(new RuntimeLogin { Name = name, TenantId = tenant, UserId = user }).ConfigureAwait(false)).Id;
            ids["captain"] = (await db.Captains.CreateAsync(new Captain(name) { TenantId = tenant, UserId = user }).ConfigureAwait(false)).Id;
            Pipeline pipeline = await db.Pipelines.CreateAsync(new Pipeline(name) { TenantId = tenant, UserId = user, Scope = ScopeEnum.TenantWide }).ConfigureAwait(false);
            ids["pipeline"] = pipeline.Id;
            ids["pipelinename"] = pipeline.Name;
            ids["playbook"] = (await db.Playbooks.CreateAsync(new Playbook { FileName = name + ".md", Content = name, TenantId = tenant, UserId = user }).ConfigureAwait(false)).Id;
            ids["workflowprofile"] = (await db.WorkflowProfiles.CreateAsync(new WorkflowProfile { Name = name, TenantId = tenant, UserId = user, LintCommand = "true" }).ConfigureAwait(false)).Id;
            ids["projectprofile"] = (await db.ProjectProfiles.CreateAsync(new ProjectProfile { Name = name, TenantId = tenant, UserId = user }).ConfigureAwait(false)).Id;
            ids["environment"] = (await db.Environments.CreateAsync(new DeploymentEnvironment { Name = name, TenantId = tenant, UserId = user, VesselId = vessel }).ConfigureAwait(false)).Id;
            ids["deployment"] = (await db.Deployments.CreateAsync(new Deployment { Title = name, TenantId = tenant, UserId = user, VesselId = vessel }).ConfigureAwait(false)).Id;
            ids["incident"] = (await db.Incidents.CreateAsync(new Incident { Title = name, TenantId = tenant, UserId = user, VesselId = vessel }).ConfigureAwait(false)).Id;
            ids["checkrun"] = (await db.CheckRuns.CreateAsync(new CheckRun { TenantId = tenant, UserId = user, VesselId = vessel }).ConfigureAwait(false)).Id;
            ids["modelendpoint"] = (await db.ModelEndpoints.CreateAsync(new ModelEndpoint { Name = name, BaseUrl = "https://example.invalid/", Model = "m", TenantId = tenant, UserId = user }).ConfigureAwait(false)).Id;
            ids["modelprofile"] = (await db.ModelProfiles.CreateAsync(new ModelProfile { Identity = new ModelProfileIdentity { Runtime = "Mux", Model = name }, TenantId = tenant }, name).ConfigureAwait(false)).Id;
            ids["dock"] = (await db.Docks.CreateAsync(new Dock(vessel) { TenantId = tenant, UserId = user }).ConfigureAwait(false)).Id;
            ids["clipermission"] = (await db.CliPermissionRules.CreateAsync(new CliPermissionRule { Scope = CliPermissionRuleScopeEnum.Vessel, VesselId = vessel, Pattern = "Bash(ls:*)", TenantId = tenant }).ConfigureAwait(false)).Id;
            ids["fleetaction"] = (await db.FleetActions.CreateAsync(new FleetAction { Name = name, CommandText = "true", TenantId = tenant, UserId = user }).ConfigureAwait(false)).Id;
            ids["runbook"] = ids["playbook"];
            return ids;
        }
    }
}
