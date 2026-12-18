from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.lineage_detail import LineageDetail


def _get_kwargs(
    id: str,
) -> dict[str, Any]:

    _kwargs: dict[str, Any] = {
        "method": "get",
        "url": "/api/v1/lineages/{id}".format(
            id=quote(str(id), safe=""),
        ),
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> LineageDetail:
    if response.status_code == 200:
        response_200 = LineageDetail.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
) -> LineageDetail:
    """Get a lineage

     Returns a lineage with its missions, the lineages it opened, the totals of its root, the freeze that
    holds it and the guards that tripped, at most 100 of each.

    Args:
        id (str): Lineage ID (lin_ prefix)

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
) -> LineageDetail:
    """Get a lineage

     Returns a lineage with its missions, the lineages it opened, the totals of its root, the freeze that
    holds it and the guards that tripped, at most 100 of each.

    Args:
        id (str): Lineage ID (lin_ prefix)

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
        ),
        _parse_response,
    )
