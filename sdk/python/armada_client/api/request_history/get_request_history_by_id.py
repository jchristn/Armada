from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.request_history_record import RequestHistoryRecord


def _get_kwargs(
    id: str,
) -> dict[str, Any]:

    _kwargs: dict[str, Any] = {
        "method": "get",
        "url": "/api/v1/request-history/{id}".format(
            id=quote(str(id), safe=""),
        ),
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> RequestHistoryRecord:
    if response.status_code == 200:
        response_200 = RequestHistoryRecord.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
) -> RequestHistoryRecord:
    """Get one request-history entry

     Returns one captured request with expanded headers, parameters, and body snapshots.

    Args:
        id (str): Request history ID (req_ prefix)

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
) -> RequestHistoryRecord:
    """Get one request-history entry

     Returns one captured request with expanded headers, parameters, and body snapshots.

    Args:
        id (str): Request history ID (req_ prefix)

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
        ),
        _parse_response,
    )
