from typing import Any
from urllib.parse import quote

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.objective_refinement_message_request import ObjectiveRefinementMessageRequest
from ...models.objective_refinement_session_detail import ObjectiveRefinementSessionDetail


def _get_kwargs(
    id: str,
    *,
    body: ObjectiveRefinementMessageRequest,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/objective-refinement-sessions/{id}/messages".format(
            id=quote(str(id), safe=""),
        ),
    }

    _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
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
    body: ObjectiveRefinementMessageRequest,
) -> ObjectiveRefinementSessionDetail:
    """Send an objective refinement message

     Appends a user message to the refinement transcript and launches the next refinement turn.

    Args:
        id (str): Objective refinement session ID (ors_ prefix)
        body (ObjectiveRefinementMessageRequest):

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
    body: ObjectiveRefinementMessageRequest,
) -> ObjectiveRefinementSessionDetail:
    """Send an objective refinement message

     Appends a user message to the refinement transcript and launches the next refinement turn.

    Args:
        id (str): Objective refinement session ID (ors_ prefix)
        body (ObjectiveRefinementMessageRequest):

    """

    return await client.call_async(
        _get_kwargs(
            id=id,
            body=body,
        ),
        _parse_response,
    )
