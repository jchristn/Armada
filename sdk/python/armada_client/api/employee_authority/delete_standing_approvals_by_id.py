from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.standing_approval import StandingApproval


def _get_kwargs(
    id: str,
) -> dict[str, Any]:

    _kwargs: dict[str, Any] = {
        "method": "delete",
        "url": "/api/v1/standing-approvals/{id}".format(
            id=quote(str(id), safe=""),
        ),
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> StandingApproval:
    if response.status_code == 200:
        response_200 = StandingApproval.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
) -> StandingApproval:
    """Revoke a standing approval

     Stops the standing approval at once. A tenant admin, or the person who turned it on, may, without an
    elevation. It stays in the list as a record.

    Args:
        id (str): Standing approval ID (sap_ prefix)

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
) -> StandingApproval:
    """Revoke a standing approval

     Stops the standing approval at once. A tenant admin, or the person who turned it on, may, without an
    elevation. It stays in the list as a record.

    Args:
        id (str): Standing approval ID (sap_ prefix)

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
        ),
        _parse_response,
    )
