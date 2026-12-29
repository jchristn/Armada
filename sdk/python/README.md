# armada-ai-client

The Python client of an Armada Admiral: one typed function for each REST call, the types they take and return, whole lists
without page arithmetic, typed errors, and a socket for events and commands. Every call has a plain and an `asyncio` form.
It needs Python 3.11 or later and an Admiral of release 2.

## Install

The package is `armada-ai-client` on PyPI, imported as `armada_client`. It is published with each release from 2.0.0 on:

```bash
pip install armada-ai-client
```

To use a version that is not on PyPI yet, install it from a checkout of the repository: `pip install /path/to/armada/sdk/python`.

Another package on PyPI, `armada-client` (an unrelated project also called Armada), uses the same module name
`armada_client`. Do not install both in one environment.

## Sign in

The examples read the address and the account from the environment:

```python
import os

from armada_client import ArmadaClient

client = ArmadaClient(os.environ["ARMADA_URL"])  # for example http://localhost:7890
session = client.sign_in(os.environ["ARMADA_EMAIL"], os.environ["ARMADA_PASSWORD"], tenant_id="default")
print("signed in until", session.expires_utc)
```

`sign_in` keeps the session token and sends it with every call that follows. When the session ends,
sign in again. When `session.password_change_required` is true, the Admiral refuses everything else until the
password has changed (`api.authentication.put_account_password`).

A few acts, such as creating a token, ask for the password again (the error code `ElevationRequired`). Call
`client.elevate(password)` first. The client keeps the proof in memory only.

A program that runs on its own uses a personal token (`armada token create`) and does not sign in:
`ArmadaClient(url, token="...")`. A token cannot do what is left to a person. Close a client with `close()`, or use it in a `with` block.

## List

Each route is a module in `armada_client.api`, in the folder of its area. Its name is the method and the path:
`GET /api/v1/vessels/{id}` is `vessels.get_vessels_by_id`. `sync` calls it, and `asyncio` is the same for `await`.

```python
from armada_client import iterate
from armada_client.api.missions import post_missions_enumerate
from armada_client.api.vessels import get_vessels, get_vessels_by_id
from armada_client.models import EnumerationQuery

page = get_vessels.sync(client=client, max_results=25)
print(page.total_records, "vessels")

for vessel in iterate(get_vessels.sync, client=client):
    print(vessel.id, vessel.name)

failed = EnumerationQuery(status="Failed")
for mission in iterate(post_missions_enumerate.sync, client=client, body=failed):
    print(mission.title, mission.status)

first = get_vessels_by_id.sync(page.objects[0].id, client=client)
```

A list call answers with one page, and the Admiral caps its size. `iterate` reads all of them, one page at a time, and
`iterate_async` does it for an `asyncio` function. A field the Admiral left out is `UNSET`, which is false in a condition.
Times arrive with their zone, UTC. A time you send without a zone counts as local time.

## Dispatch

A voyage is a group of missions, and creating it dispatches them:

```python
from armada_client.api.missions import get_missions
from armada_client.api.voyages import get_voyages_by_id, post_voyages
from armada_client.models import MissionRequest, VoyageRequest

voyage = post_voyages.sync(
    client=client,
    body=VoyageRequest(
        title="Tidy the docs",
        vessel_id=first.id,
        missions=[MissionRequest(title="Fix the links", description="Find the broken links in docs/ and repair them.")],
    ),
)
progress = get_voyages_by_id.sync(voyage.id, client=client)
print(progress.completed_missions, "of", progress.total_missions, "missions are complete")
missions = list(iterate(get_missions.sync, client=client, voyage_id=voyage.id))
```

## First employee

Every tenant starts with one executive, the `CEO`, and the built-in staff under it. This hires an engineer who
reports to the executive and may build and test:

```python
from armada_client.api.employees import get_employees_by_name_by_name, post_employees
from armada_client.api.organization import get_organization_tree_by_id
from armada_client.models import DutyEnum, EmployeeCreateRequest

executive = get_employees_by_name_by_name.sync("CEO", client=client)
engineer = post_employees.sync(
    client=client,
    body=EmployeeCreateRequest(
        name="Docs engineer",
        title="Documentation",
        parent_employee_id=executive.id,
        duties=[DutyEnum.BUILD, DutyEnum.TEST],
        reason="First hire",
    ),
)
tree = get_organization_tree_by_id.sync(executive.id, client=client)
print([node.employee.name for node in tree.reports])
```

A new definition makes a new revision: `put_employees_by_id` changes an employee, and
`post_employees_by_id_revisions_by_number_rollback` brings an earlier definition back.

## Events

```python
from armada_client import ArmadaSocket
from armada_client.models import ArmadaStatus, Mission

with ArmadaSocket(client) as socket:
    status = socket.command("status", ArmadaStatus)
    print(status.total_captains, "captains")

    for event in socket.events(timeout=5):
        if event.type == "mission.changed":
            mission = Mission.from_dict(event.data)
            print(mission.title, mission.status)
```

`events()` waits for ever without a `timeout`. The socket connects again when the connection drops; events were missed
then, so read again what you follow. The first event is `status.snapshot`, and it comes again after each reconnect. The
socket ends with an `AuthenticationError` when the session is over.

`command` runs an act of the REST API over the same connection, from any thread. The second argument is the type of the
answer: what the command's route returns. [WEBSOCKET_API.md](../../docs/WEBSOCKET_API.md) lists the commands and events.

## Files

```python
from pathlib import Path

from armada_client import upload_artifact
from armada_client.api.artifacts import get_artifacts_by_id_content

Path("notes.md").write_text("# Notes")
with open("notes.md", "rb") as file:
    artifact = upload_artifact(client, "notes.md", file)
print(artifact.id, artifact.size_bytes, "bytes")
text = get_artifacts_by_id_content.sync(artifact.id, client=client).payload.read()
```

`upload_artifact` sends the file as a form, and `mission_id` gives it to a mission. `upload_artifact_async` is its asynchronous
form. [ARTIFACTS.md](../../docs/ARTIFACTS.md) says what is refused.

## Errors

| Error | When |
|---|---|
| `ArmadaApiError` | The Admiral answered with an error. `status`, `category`, `code`, `message`, `data`, `retry_after` |
| `AuthenticationError` | Status 401: no valid credential. An `ArmadaApiError` too |
| `ElevationRequiredError` | The act needs the password again: call `client.elevate(password)`. An `ArmadaApiError` too |
| `ContractMismatchError` | The Admiral speaks another contract. An `ArmadaApiError` too |
| `ArmadaConnectionError` | No answer arrived. `__cause__` is the original error |
| `ArmadaTimeoutError` | No answer within the client's `timeout` (30 seconds unless set). An `ArmadaConnectionError` too |
| `UnexpectedAnswerError` | An answer with a success status that the package cannot read |

All of them are an `ArmadaError`. Branch on `code`, which has a member of `ErrorCode` for every registered reason, and not
on the message:

```python
from armada_client import ArmadaApiError
from armada_client.models import ErrorCode

try:
    get_vessels_by_id.sync("vsl_none", client=client)
except ArmadaApiError as error:
    if error.code == ErrorCode.DUPLICATE_ENTITY:
        print("exists already")
    elif error.status == 404:
        print("no such vessel")
```

A minor release of the Admiral may add codes, enum values and fields. The package reads them: a value it does not know
compares equal to its text, and a field it does not know is in `additional_properties`.

## The contract check

Client and Admiral work together when the major versions of their contracts are equal. The client sends its version in the
`X-Armada-Contract` header of every request. Before its first call it also reads the Admiral's version from
`GET /api/v1/status/health`, and when the major differs the call fails with a `ContractMismatchError` and is not sent. Its
`side` says what to update: `admiral` or `client`.

The check runs once, and again after a mismatch. `reset_contract_check()` repeats it when another Admiral starts to answer
at the same address. `ArmadaClient(url, check_contract=False)` turns it off; the header is still sent.

## Work on it

`armada_client/api`, `armada_client/models` and `armada_client/types.py` are generated from the OpenAPI document the Admiral
serves. Never edit them. After a route or a type of the Admiral changed, run from the root of the repository:

```bash
scripts/common/generate-python-sdk.sh           # regenerate
scripts/common/generate-python-sdk.sh --check   # change nothing, and fail when the committed code is not current
```

It installs the pinned tools of `requirements-dev.txt` into `sdk/python/.venv`, starts a throwaway Admiral for its document,
and fails when a route would get no method or one without types. The rest of the package is written by hand. The templates
in `generator/templates` connect the two; compare them with the originals when the generator is upgraded.

```bash
cd sdk/python
.venv/bin/pip install -e .   # once
.venv/bin/mypy
.venv/bin/ruff check . && .venv/bin/ruff format --check .
.venv/bin/pytest             # starts its own throwaway Admiral
```

The tests run the Python examples of this page as well. They need the .NET SDK and git, and use temporary directories and
free ports. `ARMADA_SDK_TEST_NO_BUILD=1` skips the build of `src/Test.Automated` when it is current.
