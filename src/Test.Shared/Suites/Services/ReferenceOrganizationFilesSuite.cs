namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Armada.Core.Services;
    using Test.Shared.Infrastructure;
    using Test.Shared.Infrastructure.ApiSurface;
    using Test.Shared.Infrastructure.Scenarios;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// AG-10.1, AG-10.5, AG-10.7: the library under examples/organizations is complete, validates against the published schema,
    /// asks for no more than it says, and is where the executive templates come from.
    /// </summary>
    public sealed class ReferenceOrganizationFilesSuite : IArmadaTestSuite
    {
        private const string _Suite = "Services.ReferenceOrganizationFiles";

        /// <summary>
        /// Build the descriptor for the suite.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            List<string> unit = new List<string> { TestTags.Positive };
            return new TestSuiteDescriptor(_Suite, "The library of reference organizations (AG-10.1)", new List<TestCaseDescriptor>
            {
                new TestCaseDescriptor(_Suite, "published_schema", "Every manifest validates against the JSON Schema that is published", ct => SchemaAsync(), tags: unit),
                new TestCaseDescriptor(_Suite, "schema_refuses", "The schema check finds an unknown field, a wrong kind and a missing name", ct => RefusesAsync(), tags: new List<string> { TestTags.Negative }),
                new TestCaseDescriptor(_Suite, "readme_says_it", "Each organization has a scenario, a walkthrough and a README that names each authority it asks for and what a person does after applying it", ct => ReadmeAsync(), tags: unit),
                new TestCaseDescriptor(_Suite, "least_authority", "None asks to publish, post, create repositories, pass authority on or act after a stranger's text; anywhere is for work without a repository; landing is by pull request", ct => AuthorityAsync(), tags: unit),
                new TestCaseDescriptor(_Suite, "templates", "The executive templates carry the title, description and instructions of their manifests", ct => TemplatesAsync(), tags: unit)
            });
        }

        private static Task SchemaAsync()
        {
            foreach (string file in Directory.GetFiles(OrganizationLibrary.Root, "*.yaml", SearchOption.AllDirectories))
                AssertEqual("", String.Join(" | ", ManifestSchema.Check(File.ReadAllText(file))), file);
            return Task.CompletedTask;
        }

        private static Task RefusesAsync()
        {
            const string head = "apiVersion: armada.organization/v1\nkind: Organization\nemployees:\n";
            AssertEqual(0, ManifestSchema.Check(head + "  - name: A\n").Count, "the smallest one");
            AssertTrue(ManifestSchema.Check(head + "  - name: A\n    naem: B\n").Count > 0, "an unknown field");
            AssertTrue(ManifestSchema.Check(head + "  - name: A\n    authority:\n      - kind: Everything\n").Count > 0, "an unknown authority");
            AssertTrue(ManifestSchema.Check(head + "  - title: A\n").Count > 0, "no name");
            AssertTrue(ManifestSchema.Check(head.Replace("/v1", "/v9", StringComparison.Ordinal) + "  - name: A\n").Count > 0, "another version");
            return Task.CompletedTask;
        }

        private static Task ReadmeAsync()
        {
            string index = File.ReadAllText(Path.Combine(OrganizationLibrary.Root, "README.md"));
            string guides = Path.Combine(ApiSurfaceFiles.FindRepositoryRoot(), "docs", "walkthroughs");
            string pages = File.ReadAllText(Path.Combine(guides, "README.md"));
            List<string> directories = Directory.GetDirectories(OrganizationLibrary.Root).Select(d => Path.GetFileName(d)!).OrderBy(d => d, StringComparer.Ordinal).ToList();
            AssertEqual(String.Join(",", directories), String.Join(",", OrganizationLibrary.Names()), "every directory has a scenario");
            foreach (string name in directories)
            {
                string readme = OrganizationLibrary.Text(name, "README.md");
                AssertContains("## What it may do without asking you", readme);
                AssertContains("## What you do after applying it, in order\n\n1. ", readme.Replace("\r\n", "\n"));
                AssertContains("examples/organizations/" + name + "/manifest.yaml", readme);
                foreach (ManifestEmployee employee in OrganizationLibrary.Manifest(name).Manifest!.Employees)
                {
                    foreach (ManifestAuthorityRequest asked in employee.Authority)
                        AssertTrue(readme.Contains("| " + employee.Name + " | `" + asked.Kind + "`", StringComparison.Ordinal), name + " names " + asked.Kind + " of " + employee.Name);
                    if (employee.Executive) AssertTrue(readme.Contains("| " + employee.Name + " |", StringComparison.Ordinal), name + " names " + employee.Name);
                }

                AssertContains("](" + name + "/README.md)", index);
                AssertContains("](" + name + ".md)", pages);
                AssertContains("What you see.", File.ReadAllText(Path.Combine(guides, name + ".md")));
            }

            return Task.CompletedTask;
        }

        private static Task AuthorityAsync()
        {
            List<AuthorityKindEnum> never = new List<AuthorityKindEnum>
            {
                AuthorityKindEnum.Publish, AuthorityKindEnum.PostOutward, AuthorityKindEnum.CreateVessel, AuthorityKindEnum.Retire, AuthorityKindEnum.ActForTeam, AuthorityKindEnum.ConsultOutside
            };
            foreach (string name in OrganizationLibrary.Names())
            {
                foreach (ManifestEmployee employee in OrganizationLibrary.Manifest(name).Manifest!.Employees)
                {
                    foreach (ManifestAuthorityRequest asked in employee.Authority)
                    {
                        string what = name + ": " + employee.Name + " " + asked.Kind;
                        AssertFalse(never.Contains(asked.Kind!.Value) || asked.Delegable || asked.AfterUntrusted, what);
                        AssertFalse(String.IsNullOrWhiteSpace(asked.Reason), what + " says why");
                        bool anywhere = asked.Scopes.Any(s => s.Kind is AuthorityScopeKindEnum.Fleet or AuthorityScopeKindEnum.Vessel && s.Value == AuthorityScope.Any);
                        bool apart = asked.Scopes.Any(s => s.Kind == AuthorityScopeKindEnum.WorkspaceKind)
                            && asked.Scopes.Where(s => s.Kind == AuthorityScopeKindEnum.WorkspaceKind).All(s => s.Value is nameof(WorkspaceKindEnum.None) or nameof(WorkspaceKindEnum.Scratch));
                        AssertTrue(!anywhere || apart, what + " reaches every repository");
                        if (asked.Kind == AuthorityKindEnum.Dispatch) AssertTrue(asked.ParallelLimit > 0, what + " has a limit");
                        if (asked.Kind == AuthorityKindEnum.Hire) AssertTrue(asked.HeadcountLimit > 0 && asked.DepthLimit > 0, what + " has limits");
                        if (asked.Kind == AuthorityKindEnum.Land) AssertEqual("PullRequest", String.Join(",", asked.Scopes.Where(s => s.Kind == AuthorityScopeKindEnum.LandingMode).Select(s => s.Value)), what);
                    }
                }
            }

            return Task.CompletedTask;
        }

        private static Task TemplatesAsync()
        {
            Dictionary<string, string> from = new Dictionary<string, string>(StringComparer.Ordinal)
            {
                ["VpOfProduct"] = "vp-of-product", ["ReleaseDesk"] = "release-engineering", ["Watcher"] = "watcher", ["ResearchLead"] = "research-team",
                ["SupportDesk"] = "customer-support", ["SiteReliability"] = "site-reliability-org", ["ChiefOfStaff"] = "chief-of-staff"
            };
            AssertEqual(String.Join(",", from.Keys), String.Join(",", ExecutiveTemplateCatalog.All().Select(t => t.Id)));
            foreach (ExecutiveTemplate template in ExecutiveTemplateCatalog.All())
            {
                ManifestEmployee executive = OrganizationLibrary.Manifest(from[template.Id]).Manifest!.Employees.First(e => e.Executive);
                AssertEqual(executive.Title, template.Title);
                AssertEqual(executive.Description, template.Description);
                if (executive.Instructions == null) AssertEqual(executive.PromptTemplate, template.PromptTemplateName);
                else AssertEqual(executive.Instructions, ExecutiveTemplateCatalog.Prompts[template.PromptTemplateName]);
            }

            return Task.CompletedTask;
        }
    }
}
