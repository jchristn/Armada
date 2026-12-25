# Client libraries

Armada has a client library for .NET, TypeScript and Python. All three call the same REST API and the same socket, and each has a
method for every route. Choose by the language of your program. From a shell, use the [CLI](CLI_REFERENCE.md); from a coding agent,
use [MCP](MCP_API.md).

| | .NET | TypeScript | Python |
|---|---|---|---|
| Package | None: reference the project | `armada-ai-client` on npm | `armada-ai-client` on PyPI, imported as `armada_client` |
| In the repository | `src/Armada.Client` | `sdk/typescript` | `sdk/python` |
| Runs on | .NET 10 | Node 22, browsers, React Native | Python 3.11 |
| How a call looks | `client.Vessels.ListAsync(query)` | `listVessels(page)` | `get_vessels.sync(client=client)` |
| Where the calls are | One class for each area | One function for each route | One module for each route, in the folder of its area |
| Asynchronous | Always | Always | Both: `sync` and `asyncio` |
| Admirals at a time | One for each `ArmadaClient` | One for the whole program | One for each `ArmadaClient` |
| Whole lists | `ArmadaPaging.ReadAllAsync` | `listAll` | `iterate` |
| Events | `ArmadaSocket`, a handler for each event type | `ArmadaSocket`, one handler | `ArmadaSocket`, a loop |
| Asks for the password when an act needs it | `AskPassword` | `askPassword` | Call `client.elevate(password)` yourself |
| Guide | This page, and the comments of the code | [README](../sdk/typescript/README.md) | [README](../sdk/python/README.md) |

The TypeScript and Python packages are published with the 2.0.0 release. Coming from 1.x, read
[SDK_MIGRATION_2.0.md](SDK_MIGRATION_2.0.md).

## Before you start

Give the program a token of its own. It acts as you, except for what only a person may do:

```bash
armada login
armada token create --name my-program
```

The programs below read the address from `ARMADA_URL`, for example `http://localhost:7890`, and the token from `ARMADA_TOKEN`.

## The same program in each language

It lists the repositories, dispatches a voyage of one mission to the first, reads how far it is, and then tries something that a
token may not do. It creates real work, so run it on a repository where that is welcome. On an Admiral without a repository, add
one first: `armada vessel add`.

### .NET

Reference the project `src/Armada.Client`. Then:

```csharp
using Armada.Client;
using Armada.Client.Models;
using Armada.Core.Models;

string url = Environment.GetEnvironmentVariable("ARMADA_URL")!;
string token = Environment.GetEnvironmentVariable("ARMADA_TOKEN")!;
Action<string> say = Console.WriteLine;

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
```

### TypeScript

`npm install armada-ai-client` (until 2.0.0 is on npm: `npm install /path/to/armada/sdk/typescript`, after `npm ci && npm run build`
in that folder). Then, in an ES module:

```ts
import { ApiError, apiErrorCode, configureClient, createUser, createVoyage, getVoyage, listAll, listVessels } from 'armada-ai-client';

configureClient({
  baseUrl: process.env.ARMADA_URL!,
  headers: { Authorization: `Bearer ${process.env.ARMADA_TOKEN}` },
});

const vessels = await listAll(listVessels);
console.log(vessels.objects.length, 'vessels');

const voyage = await createVoyage({
  title: 'Tidy the docs',
  vesselId: vessels.objects[0].id,
  missions: [{ title: 'Fix the links', description: 'Find the broken links in docs/ and repair them.' }],
});
const progress = await getVoyage(voyage.id);
console.log(progress.completedMissions, 'of', progress.totalMissions, 'missions are complete');

try {
  await createUser({ email: 'new@example.com', password: 'a long enough password' });
} catch (error) {
  if (!(error instanceof ApiError) || apiErrorCode(error) !== 'PersonOnly') throw error;
  console.log('A person has to do this:', error.message);
}
```

### Python

`pip install armada-ai-client` (until 2.0.0 is on PyPI: `pip install /path/to/armada/sdk/python`). Then:

```python
import os

from armada_client import ArmadaApiError, ArmadaClient, iterate
from armada_client.api.users import post_users
from armada_client.api.vessels import get_vessels
from armada_client.api.voyages import get_voyages_by_id, post_voyages
from armada_client.models import ErrorCode, MissionRequest, UserUpsertRequest, VoyageRequest

with ArmadaClient(os.environ["ARMADA_URL"], token=os.environ["ARMADA_TOKEN"]) as client:
    vessels = list(iterate(get_vessels.sync, client=client))
    print(len(vessels), "vessels")

    voyage = post_voyages.sync(
        client=client,
        body=VoyageRequest(
            title="Tidy the docs",
            vessel_id=vessels[0].id,
            missions=[MissionRequest(title="Fix the links", description="Find the broken links in docs/ and repair them.")],
        ),
    )
    progress = get_voyages_by_id.sync(voyage.id, client=client)
    print(progress.completed_missions, "of", progress.total_missions, "missions are complete")

    try:
        post_users.sync(client=client, body=UserUpsertRequest(email="new@example.com", password="a long enough password"))
    except ArmadaApiError as error:
        if error.code != ErrorCode.PERSON_ONLY:
            raise
        print("A person has to do this:", error.message)
```

## What they have in common

- **Errors carry a code.** Branch on it and show the message to a person. [ERRORS.md](ERRORS.md) lists the codes.
- **A new minor release may add** fields, codes and enum values. A program that ignores what it does not know keeps working.
- **The contract is checked** before the first call. A client of another major version stops with an error that says which side to
  update.
- **A session or a token.** A token is for a program. To do what only a person may do, sign in with an email address and a password,
  and give the password again where the Admiral asks ([AUTHORITY.md](AUTHORITY.md#acts-that-stay-with-a-person)).

To talk to an executive and follow the work it starts, see [EXECUTIVES.md](EXECUTIVES.md#talking-to-one-from-a-program).

The tests run the three programs of this page as they are written here (`Docs.Examples`, and `sdk/python/tests/test_readme.py`).
