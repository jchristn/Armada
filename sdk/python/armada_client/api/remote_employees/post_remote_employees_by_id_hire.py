from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.idempotent_replay_notice import IdempotentReplayNotice
from ...models.remote_employee import RemoteEmployee
from ...models.remote_hire_request import RemoteHireRequest
from ...types import UNSET, Unset


def _get_kwargs(
    id: str,
    *,
    body: RemoteHireRequest | Unset = UNSET,
    idempotency_key: str | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}
    if not isinstance(idempotency_key, Unset):
        headers["Idempotency-Key"] = idempotency_key

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/remote-employees/{id}/hire".format(
            id=quote(str(id), safe=""),
        ),
    }

    if not isinstance(body, Unset):
        _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> IdempotentReplayNotice | RemoteEmployee:
    if response.status_code == 200:
        response_200 = RemoteEmployee.from_dict(response.json())

        return response_200

    if response.status_code == 208:
        response_208 = IdempotentReplayNotice.from_dict(response.json())

        return response_208

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
    body: RemoteHireRequest | Unset = UNSET,
    idempotency_key: str | Unset = UNSET,
) -> IdempotentReplayNotice | RemoteEmployee:
    """Accept an announced remote employee

     Accepts a draft employee that a peer announced into a tree, under ParentEmployeeId, with the duties
    given. A person who owns the manager or an admin does it; so does an executive with Hire.

    Args:
        id (str): Employee ID (emp_ prefix) or name
        idempotency_key (str | Unset): A key the caller chooses for this call. A repeat with the
            same key and request gets the first answer and runs nothing; another request under the key
            is 409 IdempotencyConflict.
        body (RemoteHireRequest | Unset):

    """

    return client.call(
        _get_kwargs(
            id=id,
            body=body,
            idempotency_key=idempotency_key,
        ),
        _parse_response,
    )


async def asyncio(
    id: str,
    *,
    client: ArmadaClient,
    body: RemoteHireRequest | Unset = UNSET,
    idempotency_key: str | Unset = UNSET,
) -> IdempotentReplayNotice | RemoteEmployee:
    """Accept an announced remote employee

     Accepts a draft employee that a peer announced into a tree, under ParentEmployeeId, with the duties
    given. A person who owns the manager or an admin does it; so does an executive with Hire.

    Args:
        id (str): Employee ID (emp_ prefix) or name
        idempotency_key (str | Unset): A key the caller chooses for this call. A repeat with the
            same key and request gets the first answer and runs nothing; another request under the key
            is 409 IdempotencyConflict.
        body (RemoteHireRequest | Unset):

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            body=body,
            idempotency_key=idempotency_key,
        ),
        _parse_response,
    )
