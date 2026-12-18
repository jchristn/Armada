from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError


def _get_kwargs(
    pack_id: str,
) -> dict[str, Any]:

    _kwargs: dict[str, Any] = {
        "method": "delete",
        "url": "/api/v1/evaluation-sets/{pack_id}".format(
            pack_id=quote(str(pack_id), safe=""),
        ),
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> None:
    if response.status_code == 204:
        return None

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    pack_id: str,
    *,
    client: ArmadaClient,
) -> None:
    """Withdraw an evaluation set

     Withdraws the approval of a battery pack. A signed-in person's act (PersonOnly).

    Args:
        pack_id (str): Battery pack id

    """

    return client.call(
        _get_kwargs(
            pack_id=pack_id,
        ),
        _parse_response,
    )


async def asyncio(
    pack_id: str,
    *,
    client: ArmadaClient,
) -> None:
    """Withdraw an evaluation set

     Withdraws the approval of a battery pack. A signed-in person's act (PersonOnly).

    Args:
        pack_id (str): Battery pack id

    """

    return await client.call_async(
        _get_kwargs(
            pack_id=pack_id,
        ),
        _parse_response,
    )
