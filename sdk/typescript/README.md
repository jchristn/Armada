# armada-ai-client

The TypeScript client of an Armada Admiral: one function for each REST call, the types they take and return, helpers for
paged lists, and a WebSocket connection that reconnects. It has no dependencies and uses only `fetch` and `WebSocket`, so it
runs in a browser, in Node 22 or later and in React Native. The Armada dashboard, the mobile app and the VS Code extension
are built on it.

The package is `armada-ai-client` on npm, published with each release from 2.0.0 on:

```bash
npm install armada-ai-client
```

To use a version that is not on npm yet, install it from a checkout of the repository:

```bash
cd sdk/typescript && npm ci && npm run build
npm install /path/to/armada/sdk/typescript   # from your own project
```

## Sign in

The examples read the address and the account from the environment:

```ts
import { authenticate, configureClient, listAll, listVessels, setAuthToken } from 'armada-ai-client';

const { ARMADA_URL, ARMADA_EMAIL, ARMADA_PASSWORD } = process.env as Record<string, string>;
configureClient({ baseUrl: ARMADA_URL }); // for example http://localhost:7890

const session = await authenticate({ email: ARMADA_EMAIL, password: ARMADA_PASSWORD, tenantId: 'default' });
setAuthToken(session.token ?? null);
```

The client talks to one Admiral at a time: `configureClient` and `setAuthToken` apply to every call that follows. A program that
runs on its own uses a personal token (`armada token create`) and does not sign in:
`configureClient({ baseUrl, headers: { Authorization: 'Bearer ...' } })`.

## List and dispatch

A list call returns one page. `listAll` reads all of them. A voyage is a group of missions, and creating it dispatches them:

```ts
import { createVoyage, getVoyage } from 'armada-ai-client';

const vessels = await listAll(listVessels);
console.log(vessels.objects.map((vessel) => vessel.name));

const voyage = await createVoyage({
  title: 'Tidy the docs',
  vesselId: vessels.objects[0].id,
  missions: [{ title: 'Fix the links', description: 'Find the broken links in docs/ and repair them.' }],
});
const progress = await getVoyage(voyage.id);
console.log(progress.completedMissions, 'of', progress.totalMissions, 'missions are complete');
```

## First employee

Every tenant starts with one executive, the `CEO`, and the built-in staff under it. This hires an engineer who reports to the
executive and may build and test:

```ts
import { createEmployee, getEmployeeByName, getOrganizationSubtree } from 'armada-ai-client';

const executive = await getEmployeeByName('CEO');
const engineer = await createEmployee({
  name: 'Docs engineer',
  title: 'Documentation',
  parentEmployeeId: executive.id,
  duties: ['Build', 'Test'],
  reason: 'First hire',
});
const team = await getOrganizationSubtree(executive.id);
console.log(engineer.name, 'is one of', team.reports.length, 'direct reports');
```

[SDKS.md](../../docs/SDKS.md) shows one program in this language, in Python and in .NET.

## When an act needs the password

Some acts, such as creating a token, need a person who just gave their password. Set `askPassword` and the client asks once for
calls that are refused together, keeps the elevation in memory, and sends each refused call again. Without it the call fails with
`403` and the code `ElevationRequired`. A token gets the code `PersonOnly`: sign in instead. `refusalMessage` sets your own
words for both codes, and `sendElevated` does the same for a `fetch` of your own.

```ts
configureClient({ askPassword: async (failure) => prompt(failure === 'wrong' ? 'Wrong password. Again:' : 'Password:') });
```

A client that can keep a secret behind the device's own check (the mobile app does, behind Face ID or a fingerprint) sends a random
`elevationSecret` of at least 32 characters with `authenticate`, and answers `askPassword` with `{ elevationSecret }`.

| Import | Holds |
|---|---|
| `armada-ai-client` | Everything below |
| `armada-ai-client/paging` | `listAll`, `fetchAllPages` and `readPages` follow `continuationToken` to the end of a list; `pageAt` and `pageCount` give a numbered pager its `maxResults` and `skip` and its page count. A list call returns one page, and the Admiral caps its size |
| `armada-ai-client/socket` | `ArmadaSocket` and the functions that build its URL |
| `armada-ai-client/contract` | The contract version of this client and `compareContract` |
| `armada-ai-client/types/models`, `blackbox`, `operator`, `reliability`, `storage` | Types only |

`downloadBackup` and `downloadBlackBox` need a `platform` adapter in `configureClient` whose `saveFile` stores the file.

`callAdmiral('GET', '/api/v1/...')` reaches a route by its address, with the same sign-in, checks and errors as a named function.

## Errors

| Error | When |
|---|---|
| `ApiError` | The Admiral answered with an error. `status`, `data`, and `apiErrorCode(err)` for the code |
| `ElevationRequiredError` | The act needs a person who just gave their password. An `ApiError` too |
| `ContractMismatchError` | The Admiral speaks another contract. An `ApiError` too |
| `NetworkError` | No answer arrived. `cause` is the original error |
| `TimeoutError` | No answer within the call's timeout (30 seconds for most calls) |
| `RequestCancelledError` | Your own `AbortSignal` ended the call |

## The contract check

Client and Admiral work together when the major versions of their contracts are equal. The client sends its version in the
`X-Armada-Contract` header of every request. Before its first call to a server it also reads the Admiral's version from
`GET /api/v1/status/health`, and when the major differs the call fails with a `ContractMismatchError` and is not sent:

```ts
try {
  await listVessels();
} catch (err) {
  if (err instanceof ContractMismatchError) console.error(err.side, err.message); // 'admiral' or 'client': what to update
}
```

The check runs once for each server, and again after a mismatch. Call `resetContractCheck()` when another Admiral starts to
answer at the same URL. `configureClient({ checkContract: false })` turns the check off; the header is still sent, and an
Admiral that refuses it still causes a `ContractMismatchError`.

## The event socket

```ts
import { ArmadaSocket, buildSocketUrlForServer } from 'armada-ai-client/socket';

const socket = new ArmadaSocket({
  url: () => buildSocketUrlForServer('http://localhost:7890', session.token),
  onMessage: (event) => console.log(event),
  onReconnected: () => refetch(), // events were missed while it was down
});
socket.start();
```

A browser cannot send headers when it opens a WebSocket, so the socket carries no contract version there and relies on the
REST check. Where the WebSocket can send them, pass a `factory`: it receives the URL and the contract header.

## Work on it

```bash
npm ci
npm run typecheck
npm test
npm run build      # dist/: JavaScript modules and type declarations
```

The apps in this repository depend on the package with `file:../../sdk/typescript` and compile its source, which they get
by asking for the `armada-source` export condition. A change here is therefore in all three at once, with no build in
between, and they need no `npm ci` in this folder. Everyone else gets `dist/`.

Code here must run on every host: no `window`, `document` or `import.meta`. `npm run lint:shared` in `src/Armada.Mobile` and
in `src/Armada.VSCode` checks it. Relative imports carry their `.ts` extension, which the build turns into `.js`. A call that
an app uses goes into `src/api/client.ts`; then run the parity generators in `scripts/tui`, `scripts/mobile` and `scripts/vscode`. A call that
only other programs use goes into `src/api/operator.ts`. `Docs.RouteCoverage` fails when a route has neither.
