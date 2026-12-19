namespace Test.Shared.Infrastructure.Docs
{
    using System;
    using System.Collections.Generic;
    using System.Threading.Tasks;
    using Armada.Client;
    using Armada.Client.Models;
    using Armada.Core.Models;

    /// <summary>
    /// The .NET program of docs/SDKS.md. Docs.Examples compares the page with the lines between the markers, and runs it.
    /// </summary>
    internal static class SdkSample
    {
        /// <summary>
        /// Run the program of the page.
        /// </summary>
        /// <param name="url">Value of ARMADA_URL.</param>
        /// <param name="token">Value of ARMADA_TOKEN.</param>
        /// <param name="say">Takes what the program prints.</param>
        internal static async Task RunAsync(string url, string token, Action<string> say)
        {
            // <sample>
            using ArmadaClient client = new ArmadaClient(new ArmadaClientOptions { BaseUrl = url, BearerToken = token });

            List<Vessel> vessels = await ArmadaPaging.ReadAllAsync(new ArmadaPageQuery(100), (query, ct) => client.Vessels.ListAsync(query, ct));
            say(vessels.Count + " vessels");

            Voyage voyage = (await client.Voyages.CreateAsync(new VoyageCreateRequest
            {
                Title = "Tidy the docs",
                VesselId = vessels[0].Id,
                Missions = new List<DispatchRequest> { new DispatchRequest { Title = "Fix the links", Description = "Find the broken links in docs/ and repair them." } }
            }))!;
            VoyageProgress progress = (await client.Voyages.GetDetailAsync(voyage.Id))!;
            say(progress.CompletedMissions + " of " + progress.TotalMissions + " missions are complete");

            try
            {
                await client.Users.CreateAsync(new UserUpsertRequest { Email = "new@example.com", Password = "a long enough password" });
            }
            catch (ArmadaApiException error) when (error.Code == "PersonOnly")
            {
                say("A person has to do this: " + error.Message);
            }
            // </sample>
        }
    }
}
