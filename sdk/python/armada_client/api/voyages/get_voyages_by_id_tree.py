from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.voyage_tree import VoyageTree


def _get_kwargs(
    id: str,
) -> dict[str, Any]:

    _kwargs: dict[str, Any] = {
        "method": "get",
        "url": "/api/v1/voyages/{id}/tree".format(
            id=quote(str(id), safe=""),
        ),
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> VoyageTree:
    if response.status_code == 200:
        response_200 = VoyageTree.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
) -> VoyageTree:
    """Get a voyage's mission tree

     Returns the voyage's missions arranged as logical missions. Each node holds the root mission
    (MissionSummary), its pipeline stages in order (missions reached by DependsOnMissionId), and its
    child logical missions (ParentMissionId). Roots lists the top-level logical missions in creation
    order.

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
) -> VoyageTree:
    """Get a voyage's mission tree

     Returns the voyage's missions arranged as logical missions. Each node holds the root mission
    (MissionSummary), its pipeline stages in order (missions reached by DependsOnMissionId), and its
    child logical missions (ParentMissionId). Roots lists the top-level logical missions in creation
    order.

    Args:
        id (str): Voyage ID (vyg_ prefix)

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
        ),
        _parse_response,
    )
