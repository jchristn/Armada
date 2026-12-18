from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError


def _get_kwargs(
    id: str,
    user_id: str,
) -> dict[str, Any]:

    _kwargs: dict[str, Any] = {
        "method": "delete",
        "url": "/api/v1/executives/{id}/members/{user_id}".format(
            id=quote(str(id), safe=""),
            user_id=quote(str(user_id), safe=""),
        ),
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> None:
    if response.status_code == 204:
        return None

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    user_id: str,
    *,
    client: ArmadaClient,
) -> None:
    """Remove a member from an office

     Takes the person out of the office. The person keeps the conversations they started, which take no
    more messages while the executive has an owner. The executive's owner or a tenant admin.

    Args:
        id (str): Executive ID (emp_ prefix)
        user_id (str): User ID (usr_ prefix)

    """

    return client.call(
        _get_kwargs(
            id=id,
            user_id=user_id,
        ),
        _parse_response,
    )


async def asyncio(
    id: str,
    user_id: str,
    *,
    client: ArmadaClient,
) -> None:
    """Remove a member from an office

     Takes the person out of the office. The person keeps the conversations they started, which take no
    more messages while the executive has an owner. The executive's owner or a tenant admin.

    Args:
        id (str): Executive ID (emp_ prefix)
        user_id (str): User ID (usr_ prefix)

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            user_id=user_id,
        ),
        _parse_response,
    )
