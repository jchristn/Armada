from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.wake import Wake


def _get_kwargs(
    id: str,
) -> dict[str, Any]:

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/wakes/{id}/cancel".format(
            id=quote(str(id), safe=""),
        ),
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> Wake:
    if response.status_code == 200:
        response_200 = Wake.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
) -> Wake:
    """Cancel a one-time wake

     Ends a one-time wake that still waits, with the outcome Skipped. Cancelling it again changes
    nothing. 409 once it has started or ended, and for a wake of a standing order: pause the order. The
    person it was asked for, the owner of the employee or a tenant admin may cancel it.

    Args:
        id (str): Wake ID (wak_ prefix)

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
) -> Wake:
    """Cancel a one-time wake

     Ends a one-time wake that still waits, with the outcome Skipped. Cancelling it again changes
    nothing. 409 once it has started or ended, and for a wake of a standing order: pause the order. The
    person it was asked for, the owner of the employee or a tenant admin may cancel it.

    Args:
        id (str): Wake ID (wak_ prefix)

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
        ),
        _parse_response,
    )
