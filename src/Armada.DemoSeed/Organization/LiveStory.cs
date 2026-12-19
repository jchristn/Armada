namespace Armada.DemoSeed.Organization
{
    using System;
    using System.Diagnostics;
    using System.Linq;
    using System.Threading.Tasks;
    using Armada.Client;
    using Armada.Core;
    using Armada.Core.Enums;
    using Armada.Core.Models;

    /// <summary>
    /// Lets the running Admiral do the last part of the story itself, with the stand-ins: a release that waits for its version, and a
    /// hire that waits for an answer. Both are real work of this Admiral, so answering them continues them.
    /// </summary>
    public sealed class LiveStory
    {
        private readonly string _BaseUrl;
        private readonly string _Password;

        /// <summary>
        /// Create the story.
        /// </summary>
        /// <param name="baseUrl">Address of the Admiral.</param>
        /// <param name="password">Password of its administrator.</param>
        public LiveStory(string baseUrl, string password)
        {
            _BaseUrl = baseUrl ?? throw new ArgumentNullException(nameof(baseUrl));
            _Password = password ?? throw new ArgumentNullException(nameof(password));
        }

        /// <summary>
        /// Make a token for the command line and the terminal UI of the review, so that nobody signs in there.
        /// </summary>
        /// <returns>The token.</returns>
        /// <exception cref="InvalidOperationException">Thrown when the Admiral gives none.</exception>
        public async Task<string> CreateTokenAsync()
        {
            using ArmadaClient person = await SignInAsync().ConfigureAwait(false);
            Credential? token = await person.Credentials.CreateAsync(new Credential { Name = "Command line of the review" }).ConfigureAwait(false);
            return token?.BearerToken ?? throw new InvalidOperationException("The Admiral gave no token.");
        }

        /// <summary>
        /// Play it.
        /// </summary>
        /// <returns>Task.</returns>
        /// <exception cref="InvalidOperationException">Thrown when the Admiral does not do what it should.</exception>
        public async Task PlayAsync()
        {
            using ArmadaClient person = await SignInAsync().ConfigureAwait(false);

            EnumerationResult<Employee> employees = (await person.Employees.EnumerateAsync(new EmployeeEnumerateRequest { MaxResults = 100 }).ConfigureAwait(false))!;
            EnumerationResult<Vessel> vessels = (await person.Vessels.ListAsync(new Armada.Client.Models.ArmadaPageQuery (100)).ConfigureAwait(false))!;
            Employee executive = employees.Objects.Single(e => e.Name == DemoStory.Executive);

            Conversation hiring = (await person.Conversations.CreateAsync(new ConversationCreateRequest { EmployeeId = executive.Id, Title = "Who is missing in the team", Shared = true }).ConfigureAwait(false))!;
            await person.Conversations.SendMessageAsync(hiring.Id, "More and more people shop with the keyboard only. Please hire somebody for accessibility.").ConfigureAwait(false);

            ReleaseRun run = (await person.Releases.StartAsync(new ReleaseStartRequest { VesselId = vessels.Objects.Single(v => v.Name == "design-kit").Id, EmployeeId = employees.Objects.Single(e => e.Name == "Release Engineer").Id }).ConfigureAwait(false))!;
            Stopwatch watch = Stopwatch.StartNew();
            while (run.State == ReleaseRunStateEnum.Running && watch.Elapsed < TimeSpan.FromMinutes(2))
            {
                await Task.Delay(1000).ConfigureAwait(false);
                run = (await person.Releases.GetRunAsync(run.ReleaseId).ConfigureAwait(false))!;
            }

            if (run.State != ReleaseRunStateEnum.WaitingForPerson) throw new InvalidOperationException("The release of the design kit is " + run.State + ": " + run.Message);
        }

        private async Task<ArmadaClient> SignInAsync()
        {
            using ArmadaClient door = new ArmadaClient(new ArmadaClientOptions(_BaseUrl));
            AuthenticateResult? session = await door.Auth.AuthenticateAsync(new AuthenticateRequest { TenantId = Constants.DefaultTenantId, Email = Constants.DefaultUserEmail, Password = _Password }).ConfigureAwait(false);
            return new ArmadaClient(new ArmadaClientOptions(_BaseUrl) { BearerToken = session?.Token ?? throw new InvalidOperationException("The sign-in was refused."), AskPassword = _ => Task.FromResult<string?>(_Password) });
        }
    }
}
