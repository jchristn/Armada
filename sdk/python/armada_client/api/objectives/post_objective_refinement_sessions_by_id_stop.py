from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.objective_refinement_session_detail import ObjectiveRefinementSessionDetail


def _get_kwargs(
    id: str,
) -> dict[str, Any]:

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/objective-refinement-sessions/{id}/stop".format(
            id=quote(str(id), safe=""),
        ),
    }

    return _kwargs


def _parse_response(response: httpx2.Response) -> ObjectiveRefinementSessionDetail:
    if response.status_code == 200:
        response_200 = ObjectiveRefinementSessionDetail.from_dict(response.json())

        return response_200

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
) -> ObjectiveRefinementSessionDetail:
    """Stop an objective refinement session

     Stops an active refinement session and releases the selected captain.

    Args:
        id (str): Objective refinement session ID (ors_ prefix)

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
) -> ObjectiveRefinementSessionDetail:
    """Stop an objective refinement session

     Stops an active refinement session and releases the selected captain.

    Args:
        id (str): Objective refinement session ID (ors_ prefix)

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
        ),
        _parse_response,
    )
