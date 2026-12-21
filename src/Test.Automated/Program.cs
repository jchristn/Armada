namespace Test.Automated
{
    using System;
    using System.Collections.Generic;
    using System.Threading.Tasks;
    using Test.Shared;
    using Test.Shared.Infrastructure;
    using Touchstone.Cli;
    using Touchstone.Core;

    /// <summary>
    /// Console/CLI runner for the shared Armada Touchstone test descriptors. Runs every discovered suite via
    /// the Touchstone console runner, printing colored tabular results and returning a non-zero exit code if
    /// any test fails.
    ///
    /// Suites can be narrowed with the ARMADA_TEST_SUITES environment variable (comma-separated suiteId
    /// prefixes, e.g. ARMADA_TEST_SUITES=E2E,Database), or with --suites on the command line.
    ///
    /// <c>--part 2/4</c> runs the second of four parts of the selected suites, so that a full run can be split over machines.
    /// Why a test failed is printed when it fails, and again at the end.
    ///
    /// The database provider can be selected with --db-type (postgresql | sqlite) plus
    /// --db-host, --db-port, --db-user, --db-pass, and --db-name. These map onto the ARMADA_TEST_DB_*
    /// environment variables the shared harness reads, so the same suite runs unchanged against a real
    /// server. SQLite (the default) needs no connection arguments.
    ///
    /// <c>--generate-api-surface &lt;dir&gt;</c> runs no tests: it boots a throwaway in-process Admiral and rewrites
    /// api-surface-2.0.json and API_SURFACE_2.0.md in the directory (scripts/common/generate-api-surface.sh).
    ///
    /// <c>--generate-blackbox-schema &lt;dir&gt;</c> runs no tests: it writes blackbox-record.schema.json, generated from
    /// the black box models, into the directory (scripts/common/generate-blackbox-schema.sh).
    ///
    /// <c>--generate-openapi &lt;file&gt;</c> runs no tests: it writes the OpenAPI document of a throwaway Admiral
    /// (scripts/common/generate-python-sdk.sh). <c>--serve-admiral &lt;file&gt;</c> starts a throwaway Admiral, writes how to
    /// reach it to the file, and runs until standard input ends (the tests of sdk/python). <c>--serve-a2a-admiral &lt;file&gt;</c>
    /// does the same with an employee exposed over A2A behind a scripted captain (scripts/common/a2a-interop).
    /// </summary>
    public static class Program
    {
        /// <summary>
        /// Entry point. Accepts <c>--results &lt;path&gt;</c>, <c>--suites &lt;prefixes&gt;</c>, <c>--part &lt;n/count&gt;</c>, and the
        /// <c>--db-*</c> connection arguments described on the class.
        /// </summary>
        /// <param name="args">Command-line arguments.</param>
        /// <returns>Process exit code: 0 when all tests pass, non-zero otherwise.</returns>
        public static async Task<int> Main(string[] args)
        {
            string? resultsPath = null;
            string? surfaceDirectory = null;
            string? blackBoxSchemaDirectory = null;
            string? openApiPath = null;
            string? admiralInfoPath = null;
            string? a2aInfoPath = null;
            string? part = null;

            for (int i = 0; i < args.Length; i++)
            {
                string current = args[i];
                string? next = i + 1 < args.Length ? args[i + 1] : null;

                switch (current)
                {
                    case "--results":
                        if (next != null) resultsPath = next;
                        break;
                    case "--suites":
                        if (String.IsNullOrWhiteSpace(next))
                        {
                            Console.Error.WriteLine("--suites needs suite ids or prefixes, separated by commas.");
                            return 2;
                        }
                        Environment.SetEnvironmentVariable("ARMADA_TEST_SUITES", next);
                        break;
                    case "--part":
                        part = next ?? "";
                        break;
                    case "--db-type":
                        if (next != null) Environment.SetEnvironmentVariable("ARMADA_TEST_DB_TYPE", next);
                        break;
                    case "--db-host":
                        if (next != null) Environment.SetEnvironmentVariable("ARMADA_TEST_DB_HOST", next);
                        break;
                    case "--db-port":
                        if (next != null) Environment.SetEnvironmentVariable("ARMADA_TEST_DB_PORT", next);
                        break;
                    case "--db-user":
                        if (next != null) Environment.SetEnvironmentVariable("ARMADA_TEST_DB_USER", next);
                        break;
                    case "--db-pass":
                        if (next != null) Environment.SetEnvironmentVariable("ARMADA_TEST_DB_PASS", next);
                        break;
                    case "--generate-api-surface":
                        if (next != null) surfaceDirectory = next;
                        break;
                    case "--generate-blackbox-schema":
                        if (next != null) blackBoxSchemaDirectory = next;
                        break;
                    case "--generate-openapi":
                        if (next != null) openApiPath = next;
                        break;
                    case "--serve-admiral":
                        if (next != null) admiralInfoPath = next;
                        break;
                    case "--serve-a2a-admiral":
                        if (next != null) a2aInfoPath = next;
                        break;
                    case "--db-name":
                        if (next != null) Environment.SetEnvironmentVariable("ARMADA_TEST_DB_NAME", next);
                        break;
                    default:
                        // A value of the option before it, or an option this runner does not know. The second must not start every suite.
                        if (current.StartsWith("--", StringComparison.Ordinal))
                        {
                            Console.Error.WriteLine("Unknown option " + current + ". Run selected suites with --suites <ids>, and all of them with no option.");
                            return 2;
                        }
                        break;
                }
            }

            if (blackBoxSchemaDirectory != null)
            {
                System.IO.Directory.CreateDirectory(blackBoxSchemaDirectory);
                string schemaPath = System.IO.Path.Combine(blackBoxSchemaDirectory, "blackbox-record.schema.json");
                System.IO.File.WriteAllText(schemaPath, Armada.Core.BlackBox.BlackBoxSchemaGenerator.GenerateJson());
                Console.WriteLine("Black box schema written to " + System.IO.Path.GetFullPath(schemaPath));
                return 0;
            }

            if (openApiPath != null)
            {
                await Test.Shared.Infrastructure.ThrowawayAdmiral.WriteOpenApiDocumentAsync(openApiPath).ConfigureAwait(false);
                Console.WriteLine("OpenAPI document written to " + System.IO.Path.GetFullPath(openApiPath));
                return 0;
            }

            if (admiralInfoPath != null)
            {
                await Test.Shared.Infrastructure.ThrowawayAdmiral.ServeAsync(admiralInfoPath, Console.In).ConfigureAwait(false);
                return 0;
            }

            if (a2aInfoPath != null)
            {
                await Test.Shared.Infrastructure.A2AInteropAdmiral.ServeAsync(a2aInfoPath, Console.In).ConfigureAwait(false);
                return 0;
            }

            if (surfaceDirectory != null)
            {
                Test.Shared.Infrastructure.ApiSurface.ApiSurfaceDocument surface = await Test.Shared.Infrastructure.ApiSurface.ApiSurfaceFiles.GenerateAsync(surfaceDirectory).ConfigureAwait(false);
                Console.WriteLine("API surface written to " + System.IO.Path.GetFullPath(surfaceDirectory) + ": "
                    + surface.Rest.Count + " REST routes, " + surface.Mcp.Count + " MCP tools, "
                    + surface.WebSocket.Commands.Count + " WebSocket commands, " + surface.WebSocket.Events.Count + " WebSocket events, "
                    + surface.Cli.Count + " CLI commands, " + surface.Settings.Count + " settings keys");
                return 0;
            }

            IReadOnlyList<TestSuiteDescriptor> suites = ArmadaTestSuites.All;
            if (part != null)
            {
                try
                {
                    suites = TestRunSelection.Part(suites, part);
                }
                catch (ArgumentException e)
                {
                    Console.Error.WriteLine(e.Message);
                    return 2;
                }
            }

            return await ConsoleRunner.RunAsync(TestRunSelection.WithReasonsAtOnce(suites, Console.WriteLine), resultsPath: resultsPath).ConfigureAwait(false);
        }
    }
}
