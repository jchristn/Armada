from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.authority_grant_request_input import AuthorityGrantRequestInput
from ...models.authority_item import AuthorityItem
from ...models.idempotent_replay_notice import IdempotentReplayNotice
from ...types import UNSET, Unset


def _get_kwargs(
    id: str,
    *,
    body: AuthorityGrantRequestInput,
    idempotency_key: str | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}
    if not isinstance(idempotency_key, Unset):
        headers["Idempotency-Key"] = idempotency_key

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/employees/{id}/authority".format(
            id=quote(str(id), safe=""),
        ),
    }

    _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> AuthorityItem | IdempotentReplayNotice:
    if response.status_code == 201:
        response_201 = AuthorityItem.from_dict(response.json())

        return response_201

    if response.status_code == 208:
        response_208 = IdempotentReplayNotice.from_dict(response.json())

        return response_208

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
    body: AuthorityGrantRequestInput,
    idempotency_key: str | Unset = UNSET,
) -> AuthorityItem | IdempotentReplayNotice:
    """Grant an authority

     Lets the employee do one kind of act without asking, where the scopes reach. Only a signed-in person
    who could do the act may grant it, and every token is refused with PersonOnly. The item stops
    applying when that person loses the right, and the owner of the employee's organization is told. A
    kind that needs a place takes the value * for any.

    Args:
        id (str): Employee ID (emp_ prefix)
        idempotency_key (str | Unset): A key the caller chooses for this call. A repeat with the
            same key and request gets the first answer and runs nothing; another request under the key
            is 409 IdempotencyConflict.
        body (AuthorityGrantRequestInput):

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
    body: AuthorityGrantRequestInput,
    idempotency_key: str | Unset = UNSET,
) -> AuthorityItem | IdempotentReplayNotice:
    """Grant an authority

     Lets the employee do one kind of act without asking, where the scopes reach. Only a signed-in person
    who could do the act may grant it, and every token is refused with PersonOnly. The item stops
    applying when that person loses the right, and the owner of the employee's organization is told. A
    kind that needs a place takes the value * for any.

    Args:
        id (str): Employee ID (emp_ prefix)
        idempotency_key (str | Unset): A key the caller chooses for this call. A repeat with the
            same key and request gets the first answer and runs nothing; another request under the key
            is 409 IdempotencyConflict.
        body (AuthorityGrantRequestInput):

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            body=body,
            idempotency_key=idempotency_key,
        ),
        _parse_response,
    )
