# armada-ai-client

The TypeScript client of an Armada Admiral: one function for each REST call, the types they take and return, helpers for
paged lists, and a WebSocket connection that reconnects. It has no dependencies and uses only `fetch` and `WebSocket`, so it
runs in a browser, in Node 22 or later and in React Native. The Armada dashboard, the mobile app and the VS Code extension
are built on it.

The package is not published yet, and its name is a working name. Until it is, use it from a checkout of the repository:

```bash
cd sdk/typescript && npm ci && npm run build
npm install /path/to/armada/sdk/typescript   # from your own project
```

## Use

```ts
import { authenticate, configureClient, listAll, listVessels, setAuthToken } from 'armada-ai-client';

configureClient({ baseUrl: 'http://localhost:7890' });

const session = await authenticate({ email: 'admin@armada', password: 'password', tenantId: 'default' });
setAuthToken(session.token ?? null);

const vessels = await listAll(listVessels);
console.log(vessels.objects.map((vessel) => vessel.name));
```

The client talks to one Admiral at a time: `configureClient` and `setAuthToken` apply to every call that follows. A
personal token goes in `headers` instead: `configureClient({ baseUrl, headers: { Authorization: 'Bearer ...' } })`.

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
