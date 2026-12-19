from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.success_result import SuccessResult


def _get_kwargs(
    id: str,
) -> dict[str, Any]:

    _kwargs: dict[str, Any] = {
        "method": "delete",
        "url": "/api/v1/chat/connections/{id}".format(
            id=quote(str(id), safe=""),
        ),
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> SuccessResult:
    if response.status_code == 200:
        response_200 = SuccessResult.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
) -> SuccessResult:
    """Delete a chat connection

     A tenant admin's act from a signed-in session. Deletes its credentials, links, linked accounts,
    events and posts. Conversations in Armada stay.

    Args:
        id (str): Connection ID (chc_ prefix) or name

    """

    return client.call(
        _get_kwargs(
            id=id,
        ),
        _parse_response,
    )


async def asyncio(
    id: str,
    *,
    client: ArmadaClient,
) -> SuccessResult:
    """Delete a chat connection

     A tenant admin's act from a signed-in session. Deletes its credentials, links, linked accounts,
    events and posts. Conversations in Armada stay.

    Args:
        id (str): Connection ID (chc_ prefix) or name

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
        ),
        _parse_response,
    )
