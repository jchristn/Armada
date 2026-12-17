from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.user_master import UserMaster
from ...models.user_upsert_request import UserUpsertRequest


def _get_kwargs(
    *,
    body: UserUpsertRequest,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/users",
    }

    _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> UserMaster:
    if response.status_code == 201:
        response_201 = UserMaster.from_dict(response.json())

        return response_201

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    body: UserUpsertRequest,
) -> UserMaster:
    """Create user (admin only)

    Args:
        body (UserUpsertRequest):

    """

    return client.call(
        _get_kwargs(
            body=body,
        ),
        _parse_response,
    )


async def asyncio(
    *,
    client: ArmadaClient,
    body: UserUpsertRequest,
) -> UserMaster:
    """Create user (admin only)

    Args:
        body (UserUpsertRequest):

    """

    return await client.call_async(
        _get_kwargs(
            body=body,
        ),
        _parse_response,
    )
