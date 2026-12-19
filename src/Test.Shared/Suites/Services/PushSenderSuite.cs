namespace Test.Shared.Suites.Services
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Text;
    using System.Threading.Tasks;
    using Armada.Server.A2A;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;
    using static Test.Shared.Infrastructure.Asserts;

    /// <summary>
    /// Services.PushSender (AG-4.34): the signature on an A2A push notification. Delivery, the retry after a refused attempt,
    /// the trace and the delivery log run against a live Admiral in E2E.A2AConformance, push_signed_and_logged.
    /// </summary>
    public sealed class PushSenderSuite : IArmadaTestSuite
    {
        private const string SuiteId = "Services.PushSender";

        /// <summary>
        /// Build the descriptor for the suite.
        /// </summary>
        /// <returns>The suite descriptor.</returns>
        public TestSuiteDescriptor Build()
        {
            return new TestSuiteDescriptor(SuiteId, "A2A push signatures (AG-4.11)", new List<TestCaseDescriptor>
            {
                Case("known_signature", "The signature of a known body, key and time is the one openssl computes", () =>
                {
                    AssertEqual("t=1700000000,v1=2ca9484d0c409cd2998fd115eb688d50af3c4591f30a5124d6262b43877ed809", Sign("hook-secret", 1700000000, "{\"a\":1}"));
                }),
                Case("each_part_is_signed", "Another key, time or body gives another signature, so a captured request cannot be changed or re-dated", () =>
                {
                    string[] signatures = new[] { Sign("k", 1, "a"), Sign("k2", 1, "a"), Sign("k", 2, "a"), Sign("k", 1, "b") }.Select(s => s.Split(",v1=")[1]).ToArray();
                    AssertEqual(4, signatures.Distinct(StringComparer.Ordinal).Count(), String.Join(" ", signatures));
                })
            });
        }

        private static string Sign(string key, long time, string body)
        {
            return Armada.Core.Services.NotificationSigner.Sign(key, time, Encoding.UTF8.GetBytes(body));
        }

        private static TestCaseDescriptor Case(string id, string name, Action body)
        {
            return new TestCaseDescriptor(SuiteId, id, name, _ =>
            {
                body();
                return Task.CompletedTask;
            }, tags: new List<string> { TestTags.Positive });
        }
    }
}
