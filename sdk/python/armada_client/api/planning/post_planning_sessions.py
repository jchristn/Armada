from typing import Any

import httpx2

from ...client import ArmadaClient
from ...exceptions import UnexpectedAnswerError
from ...models.planning_session_create_request import PlanningSessionCreateRequest
from ...models.planning_session_detail import PlanningSessionDetail


def _get_kwargs(
    *,
    body: PlanningSessionCreateRequest,
) -> dict[str, Any]:
    headers: dict[str, Any] = {}

    _kwargs: dict[str, Any] = {
        "method": "post",
        "url": "/api/v1/planning-sessions",
    }

    _kwargs["json"] = body.to_dict()

    headers["Content-Type"] = "application/json"

    _kwargs["headers"] = headers
    return _kwargs


def _parse_response(response: httpx2.Response) -> PlanningSessionDetail:
    if response.status_code == 201:
        response_201 = PlanningSessionDetail.from_dict(response.json())

        return response_201

    raise UnexpectedAnswerError(response.status_code, response.content)


def sync(
    *,
    client: ArmadaClient,
    body: PlanningSessionCreateRequest,
) -> PlanningSessionDetail:
    """Create a planning session

     Creates a planning session, reserves a captain, and provisions a planning dock.

    Args:
        body (PlanningSessionCreateRequest):

    """

    return client.call(
        _get_kwargs(
            body=body,
        ),
        _parse_response,
    )


async def asyncio(
    *,
    client: ArmadaClient,
    body: PlanningSessionCreateRequest,
) -> PlanningSessionDetail:
    """Create a planning session

     Creates a planning session, reserves a captain, and provisions a planning dock.

    Args:
        body (PlanningSessionCreateRequest):

    """

    return await client.call_async(
        _get_kwargs(
            body=body,
        ),
        _parse_response,
    )
