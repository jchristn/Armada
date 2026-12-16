namespace Test.Shared.Suites.Onboarding
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using Armada.Onboarding.Services;
    using Test.Shared.Infrastructure;
    using Touchstone.Core;

    /// <summary>
    /// Helpers shared by the onboarding suites.
    /// </summary>
    public static class OnboardingCases
    {
        /// <summary>
        /// A case that runs against a fresh harness.
        /// </summary>
        /// <param name="suiteId">Suite id.</param>
        /// <param name="caseId">Case id.</param>
        /// <param name="displayName">Display name.</param>
        /// <param name="tag">Tag.</param>
        /// <param name="body">Body.</param>
        /// <param name="billing">Use the fake payment provider.</param>
        /// <param name="configure">Settings changes.</param>
        /// <returns>Descriptor.</returns>
        public static TestCaseDescriptor Case(string suiteId, string caseId, string displayName, string tag, Func<OnboardingTestHarness, Task> body, bool billing = false, Action<Armada.Onboarding.Settings.OnboardingSettings>? configure = null)
        {
            return new TestCaseDescriptor(
                suiteId: suiteId,
                caseId: caseId,
                displayName: displayName,
                executeAsync: async (CancellationToken ct) =>
                {
                    await using (OnboardingTestHarness harness = await OnboardingTestHarness.CreateAsync(billing, configure).ConfigureAwait(false))
                    {
                        await body(harness).ConfigureAwait(false);
                    }
                },
                tags: new List<string> { tag, "onboarding" });
        }

        /// <summary>
        /// A case without a harness.
        /// </summary>
        /// <param name="suiteId">Suite id.</param>
        /// <param name="caseId">Case id.</param>
        /// <param name="displayName">Display name.</param>
        /// <param name="tag">Tag.</param>
        /// <param name="body">Body.</param>
        /// <returns>Descriptor.</returns>
        public static TestCaseDescriptor Plain(string suiteId, string caseId, string displayName, string tag, Func<Task> body)
        {
            return new TestCaseDescriptor(
                suiteId: suiteId,
                caseId: caseId,
                displayName: displayName,
                executeAsync: (CancellationToken ct) => body(),
                tags: new List<string> { tag, "onboarding" });
        }

        /// <summary>
        /// Expect an <see cref="OnboardingException"/> with a status code.
        /// </summary>
        /// <param name="status">Expected status.</param>
        /// <param name="action">Action.</param>
        /// <param name="label">Label.</param>
        /// <returns>The exception.</returns>
        public static async Task<OnboardingException> ExpectStatusAsync(int status, Func<Task> action, string label)
        {
            try
            {
                await action().ConfigureAwait(false);
            }
            catch (OnboardingException e)
            {
                Asserts.AssertEqual(status, e.StatusCode, label + " (" + e.Message + ")");
                return e;
            }

            throw new AssertionException(label + ": expected " + status + " but the call succeeded");
        }
    }
}
