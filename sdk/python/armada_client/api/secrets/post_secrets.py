from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.idempotent_replay_notice import IdempotentReplayNotice
from ...models.secret import Secret
from ...models.secret_write_request import SecretWriteRequest
from ...types import UNSET, Unset


def _get_kwargs(
    *,
    body: SecretWriteRequest,
    idempotency_key: str | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}
    if not isinstance(idempotency_key, Unset):
        headers["Idempotency-Key"] = idempotency_key

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/secrets",
    }

    _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> IdempotentReplayNotice | Secret:
    if response.status_code == 201:
        response_201 = Secret.from_dict(response.json())

        return response_201

    if response.status_code == 208:
        response_208 = IdempotentReplayNotice.from_dict(response.json())

        return response_208

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    body: SecretWriteRequest,
    idempotency_key: str | Unset = UNSET,
) -> IdempotentReplayNotice | Secret:
    """Create a secret

     Tenant admins, from an elevated session: no token writes a secret. The value is encrypted under the
    master key and never returned by this route, a list or a read. Name: letters, digits, dot, dash and
    underscore, unique in the tenant. HarborId makes it a secret that only that Harbor holds: send no
    Value, and enter it on that computer. Provider and ReferenceKey point to a value that is somewhere
    else: a variable or file of the host, an outside secret manager, or a credential minted for each
    run. A hosted Admiral keeps no registry key, file or key pair itself. Refused through the remote-
    access Proxy. The program of a LeaseCommand secret and the revoke command of a lease are stored
    commands, run on the host that holds the secret. Creating or changing a stored command takes a
    signed-in person with an elevation, at the Admiral and not through the remote-access Proxy: a token
    is refused (403 PersonOnly, ElevationRequired or AccountHeld). Where the command can run on the
    Admiral's own host, while it holds more than one tenant, server admins only (403
    AdmiralHostAdminOnly). A change that sets no new command, and running a stored command later, are
    not held.

    Args:
        idempotency_key (str | Unset): A key the caller chooses for this call. A repeat with the
            same key and request gets the first answer and runs nothing; another request under the key
            is 409 IdempotencyConflict.
        body (SecretWriteRequest):

    """

    return client.call(
        _get_kwargs(
            body=body,
            idempotency_key=idempotency_key,
        ),
        _parse_response,
    )


async def asyncio(
    *,
    client: ArmadaClient,
    body: SecretWriteRequest,
    idempotency_key: str | Unset = UNSET,
) -> IdempotentReplayNotice | Secret:
    """Create a secret

     Tenant admins, from an elevated session: no token writes a secret. The value is encrypted under the
    master key and never returned by this route, a list or a read. Name: letters, digits, dot, dash and
    underscore, unique in the tenant. HarborId makes it a secret that only that Harbor holds: send no
    Value, and enter it on that computer. Provider and ReferenceKey point to a value that is somewhere
    else: a variable or file of the host, an outside secret manager, or a credential minted for each
    run. A hosted Admiral keeps no registry key, file or key pair itself. Refused through the remote-
    access Proxy. The program of a LeaseCommand secret and the revoke command of a lease are stored
    commands, run on the host that holds the secret. Creating or changing a stored command takes a
    signed-in person with an elevation, at the Admiral and not through the remote-access Proxy: a token
    is refused (403 PersonOnly, ElevationRequired or AccountHeld). Where the command can run on the
    Admiral's own host, while it holds more than one tenant, server admins only (403
    AdmiralHostAdminOnly). A change that sets no new command, and running a stored command later, are
    not held.

    Args:
        idempotency_key (str | Unset): A key the caller chooses for this call. A repeat with the
            same key and request gets the first answer and runs nothing; another request under the key
            is 409 IdempotencyConflict.
        body (SecretWriteRequest):

    """

    return await client.call_async(
        _get_kwargs(
            body=body,
            idempotency_key=idempotency_key,
        ),
        _parse_response,
    )
