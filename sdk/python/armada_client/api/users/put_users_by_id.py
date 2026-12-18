from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.user_master import UserMaster
from ...models.user_upsert_request import UserUpsertRequest


def _get_kwargs(
    id: str,
    *,
    body: UserUpsertRequest,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "put",
        "url": "/api/v1/users/{id}".format(
            id=quote(str(id), safe=""),
        ),
    }

    _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> UserMaster:
    if response.status_code == 200:
        response_200 = UserMaster.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
    body: UserUpsertRequest,
) -> UserMaster:
    """Update user (admin only)

     Changes a user. A new password ends the user's sessions, except the one that makes the change.

    Args:
        id (str): User ID (usr_ prefix)
        body (UserUpsertRequest):

    """

    return client.call(
        _get_kwargs(
            id=id,
            body=body,
        ),
        _parse_response,
    )


async def asyncio(
    id: str,
    *,
    client: ArmadaClient,
    body: UserUpsertRequest,
) -> UserMaster:
    """Update user (admin only)

     Changes a user. A new password ends the user's sessions, except the one that makes the change.

    Args:
        id (str): User ID (usr_ prefix)
        body (UserUpsertRequest):

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            body=body,
        ),
        _parse_response,
    )
