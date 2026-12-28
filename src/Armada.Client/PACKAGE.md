# Armada.Client

The .NET client for the REST API and the WebSocket of an [Armada](https://github.com/jchristn/Armada) server. It needs .NET 10.

```bash
dotnet add package Armada.Client
```

```csharp
using Armada.Client;
using Armada.Client.Models;
using Armada.Core.Models;

string url = Environment.GetEnvironmentVariable("ARMADA_URL")!;     // for example http://localhost:7890
string token = Environment.GetEnvironmentVariable("ARMADA_TOKEN")!; // from: armada token create --name my-program

using ArmadaClient client = new ArmadaClient(new ArmadaClientOptions { BaseUrl = url, BearerToken = token });

List<Vessel> vessels = await ArmadaPaging.ReadAllAsync(new ArmadaPageQuery(100), (query, ct) => client.Vessels.ListAsync(query, ct));
foreach (Vessel vessel in vessels) Console.WriteLine(vessel.Id + " " + vessel.Name);
```

- [Client libraries guide](https://github.com/jchristn/Armada/blob/main/docs/SDKS.md)
- [REST API](https://github.com/jchristn/Armada/blob/main/docs/REST_API.md)
- [Moving from 1.x](https://github.com/jchristn/Armada/blob/main/docs/SDK_MIGRATION_2.0.md)
