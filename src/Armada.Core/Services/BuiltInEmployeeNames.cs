namespace Armada.Core.Services
{
    /// <summary>
    /// The names the built-in employees of the company structure are created with, and the names they had before it
    /// (<see cref="Armada.Core.Database.LegacyPersonaDuties"/> has the 1.x persona names). Names are for display, seeding and
    /// finding an employee by an old name. Behavior is never decided by them: it is decided by the duty's row in
    /// <see cref="DutyCatalog"/>.
    /// </summary>
    public static class BuiltInEmployeeNames
    {
        /// <summary>
        /// The executive people talk to.
        /// </summary>
        public const string Ceo = "CEO";

        /// <summary>
        /// What the executive was called before the company structure.
        /// </summary>
        public const string PreviousExecutive = "Ask Armada";

        /// <summary>
        /// Manager of engineering, below the CEO.
        /// </summary>
        public const string VpEngineering = "VP Engineering";

        /// <summary>
        /// Manager of the engineers, below VP Engineering.
        /// </summary>
        public const string EngineeringManager = "Engineering Manager";

        /// <summary>
        /// Manager of product, below the CEO.
        /// </summary>
        public const string VpProduct = "VP Product";

        /// <summary>
        /// Built-in employee with the Build duty.
        /// </summary>
        public const string SoftwareEngineer = "Software Engineer";

        /// <summary>
        /// Built-in employee with the Plan duty.
        /// </summary>
        public const string PrincipalArchitect = "Principal Architect";

        /// <summary>
        /// Built-in employee with the Test duty.
        /// </summary>
        public const string QaEngineer = "QA Engineer";

        /// <summary>
        /// Built-in employee with the Lint duty.
        /// </summary>
        public const string CodeQualityEngineer = "Code Quality Engineer";

        /// <summary>
        /// Built-in employee with the Judge duty.
        /// </summary>
        public const string CodeReviewer = "Code Reviewer";

        /// <summary>
        /// Built-in employee with the Release duty.
        /// </summary>
        public const string ReleaseEngineer = "Release Engineer";

        /// <summary>
        /// Built-in employee with the Operate duty.
        /// </summary>
        public const string DevOpsEngineer = "DevOps Engineer";

        /// <summary>
        /// Built-in employee with the SecurityReview duty.
        /// </summary>
        public const string SecurityEngineer = "Security Engineer";

        /// <summary>
        /// Built-in employee with the Research duty.
        /// </summary>
        public const string Researcher = "Researcher";

        /// <summary>
        /// Built-in employee with the Triage duty.
        /// </summary>
        public const string Triager = "Triager";

        /// <summary>
        /// Built-in employee with the Specify duty. The name did not change.
        /// </summary>
        public const string ProductManager = "Product Manager";

        /// <summary>
        /// Built-in employee with the ReviewUsability duty.
        /// </summary>
        public const string UxDesigner = "UX Designer";

        /// <summary>
        /// Built-in employee with the Record and the Document duty.
        /// </summary>
        public const string TechnicalWriter = "Technical Writer";
    }
}
