from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.idempotent_replay_notice import IdempotentReplayNotice
from ...models.team_connection import TeamConnection
from ...models.team_connection_request import TeamConnectionRequest
from ...types import UNSET, Unset


def _get_kwargs(
    *,
    body: TeamConnectionRequest,
    idempotency_key: str | Unset = UNSET,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}
    if not isinstance(idempotency_key, Unset):
        headers["Idempotency-Key"] = idempotency_key

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/team-connections",
    }

    _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> IdempotentReplayNotice | TeamConnection:
    if response.status_code == 201:
        response_201 = TeamConnection.from_dict(response.json())

        return response_201

    if response.status_code == 208:
        response_208 = IdempotentReplayNotice.from_dict(response.json())

        return response_208

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    body: TeamConnectionRequest,
    idempotency_key: str | Unset = UNSET,
) -> IdempotentReplayNotice | TeamConnection:
    """Connect two teams

     Joins the subtrees under two employees, so that their employees reach each other directly. The
    common manager of the two connects teams below it; across organizations, or when no employee is
    above both, a tenant admin or a person who may edit both does. Two employees in one line of
    management need no connection.

    Args:
        idempotency_key (str | Unset): A key the caller chooses for this call. A repeat with the
            same key and request gets the first answer and runs nothing; another request under the key
            is 409 IdempotencyConflict.
        body (TeamConnectionRequest):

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
    body: TeamConnectionRequest,
    idempotency_key: str | Unset = UNSET,
) -> IdempotentReplayNotice | TeamConnection:
    """Connect two teams

     Joins the subtrees under two employees, so that their employees reach each other directly. The
    common manager of the two connects teams below it; across organizations, or when no employee is
    above both, a tenant admin or a person who may edit both does. Two employees in one line of
    management need no connection.

    Args:
        idempotency_key (str | Unset): A key the caller chooses for this call. A repeat with the
            same key and request gets the first answer and runs nothing; another request under the key
            is 409 IdempotencyConflict.
        body (TeamConnectionRequest):

    """

    return await client.call_async(
        _get_kwargs(
            body=body,
            idempotency_key=idempotency_key,
        ),
        _parse_response,
    )
