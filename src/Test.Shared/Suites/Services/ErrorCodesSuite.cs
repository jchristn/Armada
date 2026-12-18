namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Core.Enums;
    using Armada.Core.Errors;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// The registry of codes: complete, unambiguous, and readable by the caller it is for. Services.SourceGuards
    /// codes_are_registered reads the source for codes that are not enum members.
    /// </summary>
    public sealed class ErrorCodesSuite : IArmadaTestSuite
    {
        private const string _Suite = "Services.ErrorCodes";

        /// <summary>
        /// Build the descriptor for the suite.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            List<TestCaseDescriptor> cases = new List<TestCaseDescriptor>();

            cases.Add(Case("every_enum_code_is_registered", "Every member of the enums that carry a code is in the registry and raised, not planned", () =>
            {
                foreach (Type type in new[] { typeof(ApiStatusErrorCodeEnum), typeof(McpToolErrorCodeEnum), typeof(WebSocketCommandErrorCodeEnum), typeof(MissionAssignmentBlockerReasonEnum), typeof(VoyageBlockerReasonEnum), typeof(OrganizationTreeRefusalEnum) })
                    foreach (string code in Enum.GetNames(type))
                    {
                        ErrorCodeEntry? entry = ErrorCodeRegistry.Find(code);
                        AssertNotNull(entry, type.Name + "." + code + " has a row");
                        AssertNull(entry!.PlannedBy, code + " is raised, so its row names no plan item");
                    }
            }));

            cases.Add(Case("waits_are_waits", "Every reason a mission or a voyage waits is registered as a wait", () =>
            {
                foreach (string code in Enum.GetNames<MissionAssignmentBlockerReasonEnum>().Concat(Enum.GetNames<VoyageBlockerReasonEnum>()))
                    AssertTrue(ErrorCodeRegistry.Find(code)!.Kind == ErrorCodeKindEnum.Wait || ErrorCodeRegistry.Find(code)!.AlsoWait, code);
            }));

            cases.Add(Case("rows_are_complete", "Codes are unique whatever their case, and every row tells the caller what to do", () =>
            {
                AssertEqual(ErrorCodeRegistry.Entries.Count, ErrorCodeRegistry.Entries.Select(e => e.Code).Distinct(StringComparer.OrdinalIgnoreCase).Count(), "unique codes");
                foreach (ErrorCodeEntry entry in ErrorCodeRegistry.Entries)
                {
                    AssertTrue(entry.Meaning.EndsWith(".") && entry.CallerAction.EndsWith("."), entry.Code + " has whole sentences");
                    if (entry.PlannedBy != null) AssertTrue(entry.PlannedBy.StartsWith("AG-"), entry.Code + " names its item");
                }
            }));

            cases.Add(Case("every_kind_has_a_field", "Every kind of code has one field on every surface, and no surface uses a field twice", () =>
            {
                foreach (ErrorSurfaceEnum surface in Enum.GetValues<ErrorSurfaceEnum>())
                {
                    List<string> fields = Enum.GetValues<ErrorCodeKindEnum>().Select(kind => ErrorCodeRegistry.FieldFor(kind, surface)).ToList();
                    AssertEqual(fields.Count, fields.Distinct(StringComparer.Ordinal).Count(), surface + " fields");
                }

                AssertNull(ErrorCodeRegistry.Find("NoSuchCode"), "an unknown code");
                AssertNull(ErrorCodeRegistry.Find(null), "no code");
            }));

            return new TestSuiteDescriptor(suiteId: _Suite, displayName: "Error code registry", cases: cases);
        }

        private static TestCaseDescriptor Case(string caseId, string displayName, Action body)
        {
            return new TestCaseDescriptor(
                suiteId: _Suite,
                caseId: caseId,
                displayName: displayName,
                executeAsync: (CancellationToken ct) =>
                {
                    body();
                    return Task.CompletedTask;
                },
                tags: new List<string> { TestTags.Positive });
        }
    }
}
