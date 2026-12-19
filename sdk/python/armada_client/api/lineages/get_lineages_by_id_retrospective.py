from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.lineage_retrospective import LineageRetrospective


def _get_kwargs(
    id: str,
) -> dict[str, Any]:

    _kwargs: dict[str, Any] = {
        "method": "get",
        "url": "/api/v1/lineages/{id}/retrospective".format(
            id=quote(str(id), safe=""),
        ),
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> LineageRetrospective:
    if response.status_code == 200:
        response_200 = LineageRetrospective.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
) -> LineageRetrospective:
    """Get the retrospective of a lineage

     What a lineage took: missions, turns, rework rounds, findings and what became of them, guard trips,
    decisions by people and how long they waited, tokens and elapsed time. Armada stores it when the
    lineage closes; the one of a root counts every lineage under it. For an open lineage it is counted
    now, with Final false. Findings.Recorded is false when this server records no findings.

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
) -> LineageRetrospective:
    """Get the retrospective of a lineage

     What a lineage took: missions, turns, rework rounds, findings and what became of them, guard trips,
    decisions by people and how long they waited, tokens and elapsed time. Armada stores it when the
    lineage closes; the one of a root counts every lineage under it. For an open lineage it is counted
    now, with Final false. Findings.Recorded is false when this server records no findings.

    Args:
        id (str): Lineage ID (lin_ prefix)

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
        ),
        _parse_response,
    )
