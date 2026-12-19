namespace Test.Shared.Suites.Client
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Reflection;
    using System.Text.Json;
    using System.Text.Json.Serialization;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Client;
    using Armada.Client.Models;
    using Armada.Core.Enums;
    using Armada.Core.Models;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// What a client reads is whole: a picker or a total reads every page, a list that shows one page says so, and every
    /// enum value of the settings and of a stage outcome reads back, with a value of a newer server failing nothing.
    /// </summary>
    public sealed class ClientWholeReadSuite : IArmadaTestSuite
    {
        private const string Suite = "Client.WholeReads";

        /// <inheritdoc />
        public TestSuiteDescriptor Build()
        {
            return new TestSuiteDescriptor(Suite, "Clients read whole lists and every enum value", new List<TestCaseDescriptor>
            {
                new TestCaseDescriptor(Suite, "read_whole_follows_every_page", "ReadWholeAsync reads 2,037 rows of a list that answers at most 1,000",
                    async (CancellationToken ct) => await ReadWholeAsync().ConfigureAwait(false), new List<string> { TestTags.Positive }),
                new TestCaseDescriptor(Suite, "settings_and_outcome_enums_read_back", "Every value of every enum in the server settings and a stage outcome reads back and is written the same",
                    (CancellationToken ct) => { EnumsReadBack(); return Task.CompletedTask; }, new List<string> { TestTags.Positive }),
                new TestCaseDescriptor(Suite, "unknown_enum_value_breaks_no_read", "A stage outcome with values this build does not know reads, and is written back unchanged",
                    (CancellationToken ct) => { UnknownValue(); return Task.CompletedTask; }, new List<string> { TestTags.Negative }),
                ClientContract.Case(Suite, this, "cli", "The CLI says how to see the rest of a list, and finds an entry by name beyond the first page", async (c, fx) => await CliAsync(c, fx).ConfigureAwait(false))
            });
        }

        private static async Task ReadWholeAsync()
        {
            int calls = 0;
            EnumerationResult<Fleet>? whole = await ArmadaPaging.ReadWholeAsync<Fleet, PagedQuery>(null, (query, ct) =>
            {
                calls++;
                int skip = query.ContinuationToken == null ? 0 : Int32.Parse(query.ContinuationToken);
                List<Fleet> rows = Enumerable.Range(skip, Math.Min(query.Limit, 2037 - skip)).Select(i => new Fleet("f" + i)).ToList();
                int next = skip + rows.Count;
                return Task.FromResult<EnumerationResult<Fleet>?>(new EnumerationResult<Fleet> { Objects = rows, TotalRecords = 2037, ContinuationToken = next < 2037 ? next.ToString() : null });
            }).ConfigureAwait(false);
            AssertEqual(2037, whole!.Objects.Count);
            AssertEqual(2037L, (long)whole.TotalRecords);
            AssertEqual(2037, whole.Objects.Select(f => f.Name).Distinct().Count(), "no row twice");
            AssertEqual(3, calls);
        }

        private static void EnumsReadBack()
        {
            JsonSerializerOptions server = new JsonSerializerOptions();
            server.Converters.Add(new JsonStringEnumConverter());
            HashSet<Type> seen = new HashSet<Type>();
            Collect(typeof(SettingsData), seen);
            Collect(typeof(StageOutcome), seen);
            List<Type> enums = seen.Where(t => t.IsEnum).ToList();
            AssertTrue(enums.Count >= 15, "enums found: " + enums.Count);
            List<string> problems = new List<string>();
            foreach (Type type in enums)
            {
                foreach (object value in Enum.GetValues(type))
                {
                    string sent = JsonSerializer.Serialize(value, type, server);
                    object? read = JsonSerializer.Deserialize(sent, type, ArmadaJson.Options);
                    if (!value.Equals(read)) problems.Add(type.Name + "." + value + " read as " + read);
                    if (JsonSerializer.Serialize(read, type, ArmadaJson.Options) != sent) problems.Add(type.Name + "." + value + " written otherwise");
                }
            }

            AssertEqual("", String.Join("; ", problems));
        }

        private static void UnknownValue()
        {
            string json = "{\"Id\":\"sto_1\",\"Duty\":\"Forecast\",\"Disposition\":\"Parked\",\"SuspectedCause\":\"ModelTimeout\",\"EmployeeName\":\"Ada\"}";
            StageOutcome outcome = ArmadaJson.Deserialize<StageOutcome>(json)!;
            AssertEqual("Ada", outcome.EmployeeName, "the rest of the record reads");
            AssertFalse(Enum.IsDefined(outcome.Disposition), "an unknown value is none of the known ones");
            AssertTrue(outcome.Duty.HasValue && !Enum.IsDefined(outcome.Duty.Value), "also in a nullable member");
            string written = ArmadaJson.Serialize(outcome);
            AssertContains("\"Parked\"", written, "written back as it came");
            AssertContains("\"Forecast\"", written);
        }

        private static async Task CliAsync(ArmadaClient client, E2EServerFixture fx)
        {
            string[] target = new[] { "--server", fx.BaseUrl, "--token", fx.AdminToken };
            for (int i = 0; i < 12; i++) await client.Fleets.CreateAsync(new Fleet("whole-" + i.ToString("00"))).ConfigureAwait(false);
            HelmCliRun list = await HelmCliHarness.RunCapturedAsync(new[] { "fleet", "list" }.Concat(target).ToArray()).ConfigureAwait(false);
            AssertEqual(0, list.ExitCode, list.Output);
            AssertContains("10 of ", list.Output, "how many are shown of how many");
            AssertContains("Next records: --", list.Output, "and how to see the rest");
            HelmCliRun removed = await HelmCliHarness.RunCapturedAsync(new[] { "fleet", "remove", "whole-00", "--yes" }.Concat(target).ToArray()).ConfigureAwait(false);
            AssertEqual(0, removed.ExitCode, "the oldest fleet is on the second page: " + removed.Output + removed.StandardError);
        }

        private static void Collect(Type type, HashSet<Type> seen)
        {
            Type actual = Nullable.GetUnderlyingType(type) ?? type;
            if (actual.IsArray) { Collect(actual.GetElementType()!, seen); return; }
            foreach (Type argument in actual.GetGenericArguments()) Collect(argument, seen);
            bool own = actual.Namespace != null && actual.Namespace.StartsWith("Armada", StringComparison.Ordinal);
            if (!own || !seen.Add(actual) || actual.IsEnum) return;
            foreach (PropertyInfo property in actual.GetProperties(BindingFlags.Public | BindingFlags.Instance))
            {
                if (property.GetCustomAttribute<JsonIgnoreAttribute>()?.Condition != JsonIgnoreCondition.Always) Collect(property.PropertyType, seen);
            }
        }
    }
}
