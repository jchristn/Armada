from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.hire_request_record import HireRequestRecord


def _get_kwargs(
    id: str,
) -> dict[str, Any]:

    _kwargs: dict[str, Any] = {
        "method": "get",
        "url": "/api/v1/hire-requests/{id}".format(
            id=quote(str(id), safe=""),
        ),
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> HireRequestRecord:
    if response.status_code == 200:
        response_200 = HireRequestRecord.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
) -> HireRequestRecord:
    """Get a hire request

     One hire request with the hire it asks for.

    Args:
        id (str): Hire request ID, a proposal ID (aap_ prefix)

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
) -> HireRequestRecord:
    """Get a hire request

     One hire request with the hire it asks for.

    Args:
        id (str): Hire request ID, a proposal ID (aap_ prefix)

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
        ),
        _parse_response,
    )
