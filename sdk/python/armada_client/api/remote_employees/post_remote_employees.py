from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.idempotent_replay_notice import IdempotentReplayNotice
from ...models.remote_employee import RemoteEmployee
from ...models.remote_employee_request import RemoteEmployeeRequest
from ...types import UNSET, Unset


def _get_kwargs(
    *,
    body: RemoteEmployeeRequest,
    idempotency_key: str | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}
    if not isinstance(idempotency_key, Unset):
        headers["Idempotency-Key"] = idempotency_key

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/remote-employees",
    }

    _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> IdempotentReplayNotice | RemoteEmployee:
    if response.status_code == 201:
        response_201 = RemoteEmployee.from_dict(response.json())

        return response_201

    if response.status_code == 208:
        response_208 = IdempotentReplayNotice.from_dict(response.json())

        return response_208

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    body: RemoteEmployeeRequest,
    idempotency_key: str | Unset = UNSET,
) -> IdempotentReplayNotice | RemoteEmployee:
    """Add a remote employee

     Hires an agent outside Armada as an employee with runtime kind Remote. For A2A, its Agent Card is
    fetched from the endpoint under the outbound address policy and its signature checked when it has
    one; a signature that does not verify is refused. For MCP, McpTool names the tool that takes the
    work. CredentialSecretId names the secret in the vault that Armada sends to that agent, and no other
    secret ever reaches it. A remote employee takes only duties that need no repository and manages no
    one.

    Args:
        idempotency_key (str | Unset): A key the caller chooses for this call. A repeat with the
            same key and request gets the first answer and runs nothing; another request under the key
            is 409 IdempotencyConflict.
        body (RemoteEmployeeRequest):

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
    body: RemoteEmployeeRequest,
    idempotency_key: str | Unset = UNSET,
) -> IdempotentReplayNotice | RemoteEmployee:
    """Add a remote employee

     Hires an agent outside Armada as an employee with runtime kind Remote. For A2A, its Agent Card is
    fetched from the endpoint under the outbound address policy and its signature checked when it has
    one; a signature that does not verify is refused. For MCP, McpTool names the tool that takes the
    work. CredentialSecretId names the secret in the vault that Armada sends to that agent, and no other
    secret ever reaches it. A remote employee takes only duties that need no repository and manages no
    one.

    Args:
        idempotency_key (str | Unset): A key the caller chooses for this call. A repeat with the
            same key and request gets the first answer and runs nothing; another request under the key
            is 409 IdempotencyConflict.
        body (RemoteEmployeeRequest):

    """

    return await client.call_async(
        _get_kwargs(
            body=body,
            idempotency_key=idempotency_key,
        ),
        _parse_response,
    )
