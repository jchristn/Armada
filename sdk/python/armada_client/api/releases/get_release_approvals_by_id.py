from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.release_approval import ReleaseApproval


def _get_kwargs(
    id: str,
) -> dict[str, Any]:

    _kwargs: dict[str, Any] = {
        "method": "get",
        "url": "/api/v1/release-approvals/{id}".format(
            id=quote(str(id), safe=""),
        ),
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> ReleaseApproval:
    if response.status_code == 200:
        response_200 = ReleaseApproval.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
) -> ReleaseApproval:
    """Get a release approval

     The current and the proposed version with the reason, the other numbers and when each fits, the
    changes, the files and packages, and what cannot be undone. A card that went stale names the one
    that replaced it through its release.

    Args:
        id (str): Release approval ID (rap_ prefix)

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
) -> ReleaseApproval:
    """Get a release approval

     The current and the proposed version with the reason, the other numbers and when each fits, the
    changes, the files and packages, and what cannot be undone. A card that went stale names the one
    that replaced it through its release.

    Args:
        id (str): Release approval ID (rap_ prefix)

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
        ),
        _parse_response,
    )
