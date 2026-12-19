from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.lineage_summary import LineageSummary


def _get_kwargs(
    id: str,
) -> dict[str, Any]:

    _kwargs: dict[str, Any] = {
        "method": "get",
        "url": "/api/v1/lineages/{id}/summary".format(
            id=quote(str(id), safe=""),
        ),
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> LineageSummary:
    if response.status_code == 200:
        response_200 = LineageSummary.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
) -> LineageSummary:
    """Get the summary of a lineage

     One lineage in numbers: what opened it, its employees, hops, depth, turns, missions, rework rounds,
    guards, acts of people, tokens, API-equivalent cost and how it ended. Stored when it closes and
    counted now while it is open. The summary of a root counts everything that was opened under it.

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
) -> LineageSummary:
    """Get the summary of a lineage

     One lineage in numbers: what opened it, its employees, hops, depth, turns, missions, rework rounds,
    guards, acts of people, tokens, API-equivalent cost and how it ended. Stored when it closes and
    counted now while it is open. The summary of a root counts everything that was opened under it.

    Args:
        id (str): Lineage ID (lin_ prefix)

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
        ),
        _parse_response,
    )
