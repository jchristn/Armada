from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.black_box_cascade_graph import BlackBoxCascadeGraph


def _get_kwargs(
    id: str,
) -> dict[str, Any]:

    _kwargs: dict[str, Any] = {
        "method": "get",
        "url": "/api/v1/voyages/{id}/blackbox/cascade".format(
            id=quote(str(id), safe=""),
        ),
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> BlackBoxCascadeGraph:
    if response.status_code == 200:
        response_200 = BlackBoxCascadeGraph.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
) -> BlackBoxCascadeGraph:
    """Get a voyage's black box cascade graph

     The voyage's missions (status, failure kind, current black box entry; at most 200, oldest first) and
    the edges between them: DependsOn, CancelledBecause (a dependent stopped because its dependency
    failed), BlockedBy (a dependent held behind a failed dependency) and Sibling (from the cascade root,
    the earliest failure with no failed dependency, to the voyage's other independent failures). At most
    1000 edges; truncated is set when a cap applied.

    Args:
        id (str): Voyage ID (vyg_ prefix)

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
) -> BlackBoxCascadeGraph:
    """Get a voyage's black box cascade graph

     The voyage's missions (status, failure kind, current black box entry; at most 200, oldest first) and
    the edges between them: DependsOn, CancelledBecause (a dependent stopped because its dependency
    failed), BlockedBy (a dependent held behind a failed dependency) and Sibling (from the cascade root,
    the earliest failure with no failed dependency, to the voyage's other independent failures). At most
    1000 edges; truncated is set when a cap applied.

    Args:
        id (str): Voyage ID (vyg_ prefix)

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
        ),
        _parse_response,
    )
