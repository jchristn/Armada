from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.team_connection import TeamConnection


def _get_kwargs(
    id: str,
) -> dict[str, Any]:

    _kwargs: dict[str, Any] = {
        "method": "delete",
        "url": "/api/v1/team-connections/{id}".format(
            id=quote(str(id), safe=""),
        ),
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> TeamConnection:
    if response.status_code == 200:
        response_200 = TeamConnection.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
) -> TeamConnection:
    """Disconnect two teams

     Removes a team connection. Whoever may connect the two teams removes it, and so does the employee
    that made it.

    Args:
        id (str): Team connection ID (tcn_ prefix)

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
) -> TeamConnection:
    """Disconnect two teams

     Removes a team connection. Whoever may connect the two teams removes it, and so does the employee
    that made it.

    Args:
        id (str): Team connection ID (tcn_ prefix)

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
        ),
        _parse_response,
    )
