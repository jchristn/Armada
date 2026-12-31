namespace Armada.Core.Services.Organization
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Armada.Core.Database;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// The company structure every tenant starts with: a CEO that people talk to, VP Engineering with an Engineering Manager
    /// over the engineers and the Security Engineer, a Release Engineer and a DevOps Engineer, and VP Product over the Product
    /// Manager, the UX Designer, the Technical Writer, the Researcher and the Triager. The one owner of which built-in employee holds which place, what it is called and what it was called before.
    /// Behavior never follows these names: stages resolve by duty (<see cref="DutyCatalog"/>, <see cref="StageEmployeeResolver"/>).
    /// </summary>
    public static class CompanyStructure
    {
        #region Public-Members

        /// <summary>
        /// Key of the executive's role.
        /// </summary>
        public const string CeoKey = "ceo";

        /// <summary>
        /// What follows the name of a built-in employee, and before a closing parenthesis or a number, when another employee of
        /// the tenant has its name: <c>DevOps Engineer (built-in)</c>.
        /// </summary>
        public const string BuiltInNameSuffix = " (built-in";

        /// <summary>
        /// Prompt template of VP Engineering.
        /// </summary>
        public const string VpEngineeringTemplate = "employee.vp_engineering";

        /// <summary>
        /// Prompt template of the Engineering Manager.
        /// </summary>
        public const string EngineeringManagerTemplate = "employee.engineering_manager";

        /// <summary>
        /// Prompt template of VP Product.
        /// </summary>
        public const string VpProductTemplate = "employee.vp_product";

        /// <summary>
        /// Every role, each after the one it reports to.
        /// </summary>
        public static IReadOnlyList<CompanyRole> Roles { get; } = Build();

        #endregion

        #region Public-Methods

        /// <summary>
        /// A role by key.
        /// </summary>
        /// <param name="key">Key.</param>
        /// <returns>The role, or null.</returns>
        public static CompanyRole? Find(string? key)
        {
            return Roles.FirstOrDefault(r => String.Equals(r.Key, key, StringComparison.Ordinal));
        }

        /// <summary>
        /// The staff role of a duty.
        /// </summary>
        /// <param name="duty">Duty.</param>
        /// <returns>The role, or null when no built-in employee holds the duty.</returns>
        public static CompanyRole? ForDuty(DutyEnum duty)
        {
            return Roles.FirstOrDefault(r => r.StaffDuty == duty);
        }

        /// <summary>
        /// The role whose built-in employee had a name before the company structure: <c>Ask Armada</c> for the CEO,
        /// <c>Worker</c> for the Software Engineer and so on. Case does not matter.
        /// </summary>
        /// <param name="name">Name, or null.</param>
        /// <returns>The role, or null for a name no built-in employee had.</returns>
        public static CompanyRole? ForPreviousName(string? name)
        {
            if (String.IsNullOrWhiteSpace(name)) return null;
            string wanted = Armada.Core.Database.LegacyPersonaDuties.NormalizeName(name);
            return Roles.FirstOrDefault(r => r.PreviousName != null && !String.Equals(r.PreviousName, r.Name, StringComparison.OrdinalIgnoreCase)
                && String.Equals(r.PreviousName, wanted, StringComparison.OrdinalIgnoreCase));
        }

        /// <summary>
        /// The employee that holds a role: the oldest built-in executive for the CEO, the built-in employee with the duty for a
        /// staff role (or, when a person took the duty away, the one still called by the role's previous name or created as
        /// "Name (built-in)" because the name was taken), and the built-in manager on the role's prompt template for a manager.
        /// The built-in employee of another role, which a person gave the duty too, does not hold a role that is new since 1.x.
        /// Active employees come before retired ones.
        /// </summary>
        /// <param name="role">Role.</param>
        /// <param name="employees">Employees of one tenant.</param>
        /// <returns>The holder, or null when the tenant has none.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public static Employee? FindHolder(CompanyRole role, IEnumerable<Employee> employees)
        {
            ArgumentNullException.ThrowIfNull(role);
            ArgumentNullException.ThrowIfNull(employees);
            List<Employee> builtIn = employees.Where(e => e.IsBuiltIn).OrderBy(e => e.Status == EmployeeStatusEnum.Retired).ThenBy(e => e.CreatedUtc).ToList();
            if (role.IsExecutive) return builtIn.Where(e => e.HasOffice).OrderBy(e => e.CreatedUtc).FirstOrDefault();
            List<Employee> staff = builtIn.Where(e => !e.HasOffice).ToList();
            if (role.StaffDuty.HasValue)
            {
                return staff.FirstOrDefault(e => e.Duties.Contains(role.StaffDuty.Value) && (role.PreviousName != null || !Roles.Any(r => r != role && IsNamedFor(r, e))))
                    ?? staff.FirstOrDefault(e => LegacyPersonaDuties.Matches(e.Name, role.PreviousName ?? role.Name))
                    ?? staff.FirstOrDefault(e => e.Name.StartsWith(role.Name + BuiltInNameSuffix, StringComparison.OrdinalIgnoreCase));
            }

            return staff.FirstOrDefault(e => String.Equals(e.PromptTemplateName, role.PromptTemplateName, StringComparison.Ordinal));
        }

        /// <summary>
        /// Whether an employee has the name of a role: the present one, the one before the company structure, or
        /// "Name (built-in)".
        /// </summary>
        /// <param name="role">Role.</param>
        /// <param name="employee">Employee.</param>
        /// <returns>True when it has.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public static bool IsNamedFor(CompanyRole role, Employee employee)
        {
            ArgumentNullException.ThrowIfNull(role);
            ArgumentNullException.ThrowIfNull(employee);
            return LegacyPersonaDuties.Matches(employee.Name, role.Name)
                || (role.PreviousName != null && LegacyPersonaDuties.Matches(employee.Name, role.PreviousName))
                || employee.Name.StartsWith(role.Name + BuiltInNameSuffix, StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// Whether a tenant has adopted the company structure: it holds a built-in manager of it.
        /// </summary>
        /// <param name="employees">Employees of one tenant.</param>
        /// <returns>True when it has.</returns>
        /// <exception cref="ArgumentNullException">Thrown when employees is null.</exception>
        public static bool IsAdopted(IEnumerable<Employee> employees)
        {
            ArgumentNullException.ThrowIfNull(employees);
            List<Employee> list = employees.ToList();
            return Roles.Where(r => r.IsManager).Any(r => FindHolder(r, list) != null);
        }

        #endregion

        #region Private-Methods

        private static IReadOnlyList<CompanyRole> Build()
        {
            return new List<CompanyRole>
            {
                new CompanyRole(CeoKey, BuiltInEmployeeNames.Ceo)
                {
                    Title = "Chief Executive Officer",
                    Description = "The executive people talk to. Hands work to VP Engineering and VP Product and reports what came of it.",
                    PreviousDescription = "The built-in executive. The built-in employees report to it.",
                    Duties = new[] { DutyEnum.Converse, DutyEnum.Manage },
                    PromptTemplateName = EmployeeSeedService.ExecutiveTemplateName,
                    PreviousName = BuiltInEmployeeNames.PreviousExecutive,
                    IsExecutive = true
                },
                Manager("vp-engineering", BuiltInEmployeeNames.VpEngineering, CeoKey, VpEngineeringTemplate,
                    "Makes engineering execution predictable, healthy and scalable: hands engineering work to the Engineering Manager, releases to the Release Engineer and operations to the DevOps Engineer.",
                    "Makes engineering execution predictable, healthy and scalable: hands engineering work to the Engineering Manager and the Release Engineer."),
                Manager("engineering-manager", BuiltInEmployeeNames.EngineeringManager, "vp-engineering", EngineeringManagerTemplate,
                    "Turns product and technical plans into reliable team execution: assigns work to the engineers, the architect, QA, code quality and review, and security reviews to the Security Engineer.",
                    "Turns product and technical plans into reliable team execution: assigns work to the engineers, the architect, QA, code quality and review."),
                Staff("software-engineer", DutyEnum.Build, "engineering-manager", "Software Engineer",
                    "Writes code, makes changes and commits the work of a mission.",
                    "Standard mission executor -- writes code, makes changes, commits work."),
                Staff("principal-architect", DutyEnum.Plan, "engineering-manager", "Principal Architect",
                    "Plans voyages and decomposes work into right-sized missions."),
                Staff("qa-engineer", DutyEnum.Test, "engineering-manager", "QA Engineer",
                    "Writes and updates the tests for a mission's changes.", "Writes and updates tests for mission changes."),
                Staff("code-quality-engineer", DutyEnum.Lint, "engineering-manager", "Code Quality Engineer",
                    "Evaluates changed code and documentation for style and correctness, corrects clear in-scope violations, and reports findings."),
                Staff("code-reviewer", DutyEnum.Judge, "engineering-manager", "Code Reviewer",
                    "Reviews completed mission diffs for correctness and completeness."),
                Staff("security-engineer", DutyEnum.SecurityReview, "engineering-manager", "Security Engineer",
                    "Reviews code, configuration and dependencies for security defects, and reports findings, exploit paths and recommended fixes. Fixes nothing itself.", added: true),
                Staff("release-engineer", DutyEnum.Release, "vp-engineering", "Release Engineer",
                    "Prepares releases and publishes what another employee verified, only with the release commands it is given.", added: true),
                Staff("devops-engineer", DutyEnum.Operate, "vp-engineering", "DevOps Engineer",
                    "Builds and pushes container images, deploys, operates servers and environments, runs scripts, and changes Dockerfiles, compose files, CI and Kubernetes files.", added: true),
                Manager("vp-product", BuiltInEmployeeNames.VpProduct, CeoKey, VpProductTemplate,
                    "Turns market opportunity and company strategy into a coherent product: hands work to the Product Manager, the UX Designer, the Technical Writer, the Researcher and the Triager.",
                    "Turns market opportunity and company strategy into a coherent product: hands work to the Product Manager, the UX Designer and the Technical Writer."),
                Staff("product-manager", DutyEnum.Specify, "vp-product", "Product Manager",
                    "Shapes the whole product picture, clarifies user outcomes, and turns dispatched work into durable requirements."),
                Staff("ux-designer", DutyEnum.ReviewUsability, "vp-product", "UX Designer",
                    "Improves usability, edge-case experience, and consistency with the surrounding product."),
                Staff("technical-writer", DutyEnum.Record, "vp-product", "Technical Writer",
                    "Writes and updates README files, guides, API documents and changelogs, and records what a voyage learned as memories in the vessel model context, the Armada memory store and external memory facilities.",
                    "Reviews the voyage conversation and distills durable memories (episodic, semantic, procedural) into the vessel model context, the Armada memory store, and external memory facilities.",
                    also: DutyEnum.Document, olderDescription: "Reviews the voyage conversation and distills durable memories (episodic/semantic/procedural) into the vessel model context, the Armada memory store, and external memory facilities."),
                Staff("researcher", DutyEnum.Research, "vp-product", "Researcher",
                    "Finds out facts about a question or a codebase and reports them with sources. Changes nothing.", added: true),
                Staff("triager", DutyEnum.Triage, "vp-product", "Triager",
                    "Sorts incoming items: gives each a classification and a priority, finds duplicates and decides the routing. Changes nothing.", added: true)
            }.AsReadOnly();
        }

        private static CompanyRole Manager(string key, string name, string managerKey, string template, string description, string? previousDescription = null)
        {
            return new CompanyRole(key, name)
            {
                Title = name,
                Description = description,
                PreviousDescription = previousDescription,
                Duties = new[] { DutyEnum.Manage },
                ManagerKey = managerKey,
                PromptTemplateName = template,
                AddedByCompanyStructure = true
            };
        }

        private static CompanyRole Staff(string key, DutyEnum duty, string managerKey, string title, string description, string? previousDescription = null, bool added = false, DutyEnum? also = null, string? olderDescription = null)
        {
            DutyDefinition row = DutyCatalog.For(duty);
            return new CompanyRole(key, DutyCatalog.BuiltInEmployeeName(duty))
            {
                Title = title,
                Description = description,
                PreviousDescription = previousDescription,
                OlderDescription = olderDescription,
                Duties = also.HasValue ? new[] { duty, also.Value } : new[] { duty },
                ManagerKey = managerKey,
                PromptTemplateName = row.PromptTemplateName ?? throw new InvalidOperationException("The duty " + duty + " has no prompt template."),
                PreviousName = row.PreviousBuiltInEmployeeName,
                StaffDuty = duty,
                AddedByCompanyStructure = added
            };
        }

        #endregion
    }
}
