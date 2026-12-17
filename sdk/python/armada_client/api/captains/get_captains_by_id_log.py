from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.captain_log_page import CaptainLogPage


def _get_kwargs(
    id: str,
) -> dict[str, Any]:

    _kwargs: dict[str, Any] = {
        "method": "get",
        "url": "/api/v1/captains/{id}/log".format(
            id=quote(str(id), safe=""),
        ),
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> CaptainLogPage:
    if response.status_code == 200:
        response_200 = CaptainLogPage.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
) -> CaptainLogPage:
    """Get current log for a captain

     Returns the current session log for a captain, resolved via the .current pointer file. Supports
    pagination via ?lines=N (default 50) and ?offset=N.

    Args:
        id (str): Captain ID (cpt_ prefix)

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
) -> CaptainLogPage:
    """Get current log for a captain

     Returns the current session log for a captain, resolved via the .current pointer file. Supports
    pagination via ?lines=N (default 50) and ?offset=N.

    Args:
        id (str): Captain ID (cpt_ prefix)

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
        ),
        _parse_response,
    )
