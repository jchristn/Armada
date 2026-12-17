from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.objective_refinement_session_create_request import ObjectiveRefinementSessionCreateRequest
from ...models.objective_refinement_session_detail import ObjectiveRefinementSessionDetail


def _get_kwargs(
    id: str,
    *,
    body: ObjectiveRefinementSessionCreateRequest,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/backlog/{id}/refinement-sessions".format(
            id=quote(str(id), safe=""),
        ),
    }

    _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> ObjectiveRefinementSessionDetail:
    if response.status_code == 201:
        response_201 = ObjectiveRefinementSessionDetail.from_dict(response.json())

        return response_201

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    id: str,
    *,
    client: ArmadaClient,
    body: ObjectiveRefinementSessionCreateRequest,
) -> ObjectiveRefinementSessionDetail:
    """Create a backlog refinement session

     Creates a refinement session for a backlog item using an explicitly selected captain.

    Args:
        id (str): Backlog item ID (obj_ prefix)
        body (ObjectiveRefinementSessionCreateRequest):

    """

    return client.call(
        _get_kwargs(
            id=id,
            body=body,
        ),
        _parse_response,
    )


async def asyncio(
    id: str,
    *,
    client: ArmadaClient,
    body: ObjectiveRefinementSessionCreateRequest,
) -> ObjectiveRefinementSessionDetail:
    """Create a backlog refinement session

     Creates a refinement session for a backlog item using an explicitly selected captain.

    Args:
        id (str): Backlog item ID (obj_ prefix)
        body (ObjectiveRefinementSessionCreateRequest):

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            body=body,
        ),
        _parse_response,
    )
